using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Cybereyes.Api.Inventory;
using Cybereyes.Api.Rmm.Actions;
using Cybereyes.Api.Rmm.Monitoring;
using Cybereyes.Api.Rmm.Nats;
using Cybereyes.Core.Persistence;
using Cybereyes.Core.Rmm;

namespace Cybereyes.Api.Rmm.ConfigPolicies;

/// <summary>
/// Aplica as politicas de configuracao nas maquinas Windows online pelo script embutido win-politicas.ps1 (runscriptfull como SYSTEM,
/// qualquer versao do EYES). Reaplica quando o estado desejado muda, a pedido ("Aplicar agora") e a cada 90 minutos, para desfazer
/// mudancas feitas na maquina, como a GPO. Cada maquina e reservada no banco antes do envio: as replicas da API nao repetem o trabalho.
/// </summary>
public sealed partial class ConfigPolicyReconciler(IServiceScopeFactory scopes, IConfiguration config, TimeProvider time,
    ILogger<ConfigPolicyReconciler> logger) : BackgroundService
{
    public static readonly TimeSpan ReapplyInterval = TimeSpan.FromMinutes(90);
    public const int TimeoutSeconds = 300;
    private const int MaxParallel = 8;
    private const string JsonPrefix = "JSONB64:";

    private readonly ConcurrentDictionary<int, Task> running = new();
    private readonly SemaphoreSlim wake = new(0);

    private static readonly Lazy<string> ScriptBody = new(() =>
    {
        using var stream = typeof(ConfigPolicyReconciler).Assembly.GetManifestResourceStream("Cybereyes.Scripts.win-politicas.ps1")
            ?? throw new InvalidOperationException("Script das politicas ausente do assembly");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    });

    /// <summary>Antecipa a proxima rodada (politica salva ou "Aplicar agora").</summary>
    public void Wake()
    {
        if (wake.CurrentCount == 0)
        {
            wake.Release();
        }
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await RunOnceAsync(wait: false, stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                LogFailed(logger, ex);
            }
            try
            {
                await wake.WaitAsync(TimeSpan.FromSeconds(30), stoppingToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }

    /// <summary>Uma rodada: calcula os planos e dispara as maquinas devidas. Com wait, espera as aplicacoes terminarem (testes).</summary>
    public async Task<int> RunOnceAsync(bool wait, CancellationToken ct)
    {
        List<AgentPlan> due;
        await using (var scope = scopes.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CybereyesDbContext>();
            var planner = await ConfigPlanner.LoadAsync(db, config, null, ct, time);
            var now = time.GetUtcNow();
            due = [];
            var idle = new List<int>();
            foreach (var agent in planner.Agents.Where(a => a.Windows))
            {
                var plan = planner.PlanFor(agent);
                planner.States.TryGetValue(agent.Id, out var state);
                if (plan.Empty)
                {
                    if (state is not null && state.Status != ConfigStateStatus.None)
                    {
                        idle.Add(agent.Id);
                    }
                    continue;
                }
                if (agent.Online && !running.ContainsKey(agent.Id) && IsDue(plan, state, now))
                {
                    due.Add(plan);
                }
            }
            if (idle.Count > 0)
            {
                await db.AgentConfigStates.Where(s => idle.Contains(s.AgentId))
                    .ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, ConfigStateStatus.None).SetProperty(x => x.Results, "[]")
                        .SetProperty(x => x.Error, (string?)null).SetProperty(x => x.ForceApply, false), ct);
            }
        }

        var started = new List<Task>();
        foreach (var plan in due.Take(Math.Max(0, MaxParallel - running.Count)))
        {
            // Marca a maquina antes de comecar: a tarefa pode terminar antes de ser registrada.
            var done = new TaskCompletionSource();
            if (!running.TryAdd(plan.Agent.Id, done.Task))
            {
                continue;
            }
            started.Add(Task.Run(async () =>
            {
                try
                {
                    await ApplyAsync(plan, ct);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    LogApplyFailed(logger, plan.Agent.Hostname, ex);
                }
                finally
                {
                    running.TryRemove(plan.Agent.Id, out _);
                    done.TrySetResult();
                }
            }, CancellationToken.None));
        }
        if (wait)
        {
            await Task.WhenAll(started);
        }
        return started.Count;
    }

    private static bool IsDue(AgentPlan plan, AgentConfigState? state, DateTimeOffset now)
    {
        if (state is null || state.ForceApply)
        {
            return true;
        }
        if (state.LeaseUntil is { } lease && lease > now)
        {
            return false;
        }
        if (state.Failures > 0 && state.LastAttemptAt is { } attempt)
        {
            var backoff = TimeSpan.FromMinutes(Math.Min(120, 5 * Math.Pow(2, Math.Min(state.Failures - 1, 6))));
            if (attempt + backoff > now)
            {
                return false;
            }
        }
        return state.AppliedHash != plan.Hash || plan.Remove.Count > 0 || state.LastAppliedAt is null || now - state.LastAppliedAt >= ReapplyInterval;
    }

    private async Task ApplyAsync(AgentPlan plan, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CybereyesDbContext>();
        var rpc = scope.ServiceProvider.GetRequiredService<IAgentRpc>();
        var now = time.GetUtcNow();
        if (!await db.AgentConfigStates.AnyAsync(s => s.AgentId == plan.Agent.Id, ct))
        {
            db.AgentConfigStates.Add(new AgentConfigState { AgentId = plan.Agent.Id });
            try
            {
                await db.SaveChangesAsync(ct);
            }
            catch (DbUpdateException)
            {
                // Outra replica criou ao mesmo tempo: segue com a linha dela.
            }
            db.ChangeTracker.Clear();
        }
        var leaseUntil = now.AddSeconds(TimeoutSeconds + 60);
        var reserved = await db.AgentConfigStates.Where(s => s.AgentId == plan.Agent.Id && (s.LeaseUntil == null || s.LeaseUntil < now))
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.LeaseUntil, leaseUntil).SetProperty(x => x.LastAttemptAt, now), ct);
        if (reserved == 0)
        {
            return;
        }

        var vault = scope.ServiceProvider.GetRequiredService<Vault>();
        var (payload, envVars) = Payload(plan, await AppliedKeysAsync(db, plan.Agent.Id, ct), vault);
        var code = ScriptBody.Value.Replace("__ENTRADA__", Convert.ToBase64String(Encoding.UTF8.GetBytes(payload.ToJsonString())), StringComparison.Ordinal);
        List<ConfigItemResult>? items = null;
        string? error = null;
        try
        {
            var reply = await rpc.RequestAsync(plan.Agent.NatsId, new Dictionary<string, object?>
            {
                ["func"] = "runscriptfull",
                ["timeout"] = TimeoutSeconds,
                ["script_args"] = Array.Empty<string>(),
                ["payload"] = new Dictionary<string, string> { ["code"] = code, ["shell"] = "powershell" },
                ["run_as_user"] = false,
                ["env_vars"] = envVars,
                ["nushell_enable_config"] = false,
                ["deno_default_permissions"] = string.Empty,
                ["id"] = 0,
            }, TimeSpan.FromSeconds(TimeoutSeconds + 5), ct);
            var result = CommandEndpoints.ParseScriptResult(reply);
            items = Parse(result, plan);
            if (items is null)
            {
                var detail = result.Stderr.Trim() is { Length: > 0 } stderr ? stderr : result.Stdout.Trim();
                error = $"O script terminou com o código {result.Retcode} sem relatório: {detail[..Math.Min(detail.Length, 1500)]}";
            }
        }
        catch (AgentRpcTimeoutException)
        {
            error = "O agente não respondeu a tempo.";
        }

        // A reserva foi gravada por ExecuteUpdate: le a linha de novo, sem a copia rastreada, para que a liberacao seja salva.
        db.ChangeTracker.Clear();
        var state = await db.AgentConfigStates.FirstAsync(s => s.AgentId == plan.Agent.Id, CancellationToken.None);
        state.LeaseUntil = null;
        state.DesiredHash = plan.Hash;
        state.ForceApply = false;
        if (items is null)
        {
            state.Status = ConfigStateStatus.Error;
            state.Error = error;
            state.Failures++;
            await db.SaveChangesAsync(CancellationToken.None);
            return;
        }

        var byKey = items.ToDictionary(i => i.Key, StringComparer.Ordinal);
        string StatusOf(JsonObject item) => byKey.TryGetValue(item["key"]!.GetValue<string>(), out var r) ? r.Status : ConfigItemStatus.Error;
        var previous = JsonNode.Parse(state.Applied) is JsonArray before
            ? before.OfType<JsonObject>().ToDictionary(o => o["key"]?.GetValue<string>() ?? string.Empty, StringComparer.Ordinal)
            : [];
        // Fica como aplicado o que foi aplicado (mesmo com erro no meio, para poder desfazer) e o que nao conseguiu ser desfeito. No modo
        // auditar nada e aplicado: continua valendo o que ja estava aplicado antes, para poder desfazer depois.
        var applied = plan.Apply.Where(a => a["audit"]?.GetValue<bool>() != true && StatusOf(a) is not (ConfigItemStatus.Unsupported or ConfigItemStatus.NotApplicable))
            .Concat(plan.Apply.Where(a => a["audit"]?.GetValue<bool>() == true).Select(a => previous.GetValueOrDefault(a["key"]!.GetValue<string>())).OfType<JsonObject>())
            .Concat(plan.Remove.Where(r => StatusOf(r) == ConfigItemStatus.Error)).Select(WithoutSecrets).ToList();
        var failed = items.Any(i => i.Status == ConfigItemStatus.Error) || plan.Apply.Concat(plan.Remove).Any(i => !byKey.ContainsKey(i["key"]!.GetValue<string>()));
        state.Applied = new JsonArray(applied.Select(a => (JsonNode)a).ToArray()).ToJsonString();
        state.Results = JsonSerializer.Serialize(items, JsonSerializerOptions.Web);
        state.Error = null;
        state.Status = failed || items.Any(i => i.Status == ConfigItemStatus.Unsupported) ? ConfigStateStatus.Partial
            : items.Any(i => i.Status == ConfigItemStatus.Noncompliant) ? ConfigStateStatus.Noncompliant : ConfigStateStatus.Ok;
        if (failed)
        {
            state.Failures++;
        }
        else
        {
            state.Failures = 0;
            state.AppliedHash = plan.Hash;
            state.LastAppliedAt = now;
        }
        await db.SaveChangesAsync(CancellationToken.None);
        await AlertAsync(scope.ServiceProvider.GetRequiredService<AlertService>(), plan, items);
    }

    /// <summary>Alerta no agente quando uma politica com alerta ligado falha ou (no modo auditar) fica fora do padrao; resolve quando volta.</summary>
    private static async Task AlertAsync(AlertService alerts, AgentPlan plan, List<ConfigItemResult> items)
    {
        if (plan.AlertPolicies.Count == 0)
        {
            await alerts.ResolveSubjectAsync(plan.Agent.Id, null, AlertTypes.ConfigPolicy, AlertSubject, CancellationToken.None);
            return;
        }
        var bad = items.Where(i => i.PolicyId is { } id && plan.AlertPolicies.Contains(id) &&
            i.Status is ConfigItemStatus.Error or ConfigItemStatus.Noncompliant).ToList();
        if (bad.Count == 0)
        {
            await alerts.ResolveSubjectAsync(plan.Agent.Id, null, AlertTypes.ConfigPolicy, AlertSubject, CancellationToken.None);
            return;
        }
        var errors = bad.Count(i => i.Status == ConfigItemStatus.Error);
        var policies = string.Join(", ", bad.Select(i => i.PolicyName).Distinct());
        var message = errors > 0
            ? $"Politicas de configuracao: {errors} configuracao(oes) com erro ({policies})"
            : $"Politicas de configuracao: {bad.Count} configuracao(oes) fora do padrao ({policies})";
        await alerts.RaiseSubjectAsync(new SubjectAlertRequest(plan.Agent.Id, null, AlertSubject, AlertTypes.ConfigPolicy,
            errors > 0 ? Severity.Warning : Severity.Info, message), CancellationToken.None);
    }

    private const string AlertSubject = "politicas-configuracao";

    private static async Task<HashSet<string>> AppliedKeysAsync(CybereyesDbContext db, int agentId, CancellationToken ct)
    {
        var applied = await db.AgentConfigStates.AsNoTracking().Where(s => s.AgentId == agentId).Select(s => s.Applied).FirstOrDefaultAsync(ct);
        return applied is not null && JsonNode.Parse(applied) is JsonArray array
            ? array.OfType<JsonObject>().Select(o => o["key"]?.GetValue<string>() ?? string.Empty).ToHashSet(StringComparer.Ordinal)
            : [];
    }

    /// <summary>
    /// Plano enviado ao script: marca o que ja estava aplicado (wasApplied, para desfazer quando o filtro de equipamento nao bate) e troca a
    /// senha cifrada da conta de suporte por uma variavel de ambiente, para que ela nao fique no arquivo do script.
    /// </summary>
    internal static (JsonObject Payload, List<string> EnvVars) Payload(AgentPlan plan, IReadOnlySet<string> appliedKeys, Vault vault)
    {
        var env = new List<string>();
        var apply = new JsonArray();
        foreach (var item in plan.Apply)
        {
            var copy = (JsonObject)item.DeepClone();
            if (appliedKeys.Contains(copy["key"]!.GetValue<string>()))
            {
                copy["wasApplied"] = true;
            }
            if (copy["config"] is JsonObject config && config["passwordEncrypted"]?.GetValue<string>() is { } secret)
            {
                config.Remove("passwordEncrypted");
                if (vault.Enabled)
                {
                    var name = $"CYBEREYES_SEGREDO_{env.Count + 1}";
                    env.Add($"{name}={Convert.ToBase64String(Encoding.UTF8.GetBytes(vault.Decrypt(secret)))}");
                    config["passwordEnv"] = name;
                }
            }
            apply.Add(copy);
        }
        return (new JsonObject
        {
            ["apply"] = apply,
            ["remove"] = new JsonArray(plan.Remove.Select(a => (JsonNode)WithoutSecrets(a)).ToArray()),
        }, env);
    }

    private static JsonObject WithoutSecrets(JsonObject item)
    {
        var copy = (JsonObject)item.DeepClone();
        (copy["config"] as JsonObject)?.Remove("passwordEncrypted");
        copy.Remove("wasApplied");
        return copy;
    }

    /// <summary>Resultados da linha JSONB64, com a politica de cada configuracao; nulo quando o script nao chegou a relatar.</summary>
    internal static List<ConfigItemResult>? Parse(ScriptResultDto result, AgentPlan plan)
    {
        var line = result.Stdout.Split('\n').Select(l => l.Trim()).LastOrDefault(l => l.StartsWith(JsonPrefix, StringComparison.Ordinal));
        if (line is null)
        {
            return null;
        }
        try
        {
            var json = JsonNode.Parse(Encoding.UTF8.GetString(Convert.FromBase64String(line[JsonPrefix.Length..])));
            var sources = plan.Effective.ToDictionary(e => e.Key, StringComparer.Ordinal);
            var types = plan.Apply.Concat(plan.Remove).ToDictionary(i => i["key"]!.GetValue<string>(), i => i["type"]!.GetValue<string>(), StringComparer.Ordinal);
            return (json?["results"] as JsonArray ?? []).OfType<JsonObject>()
                .Select(r =>
                {
                    var key = r["key"]?.GetValue<string>() ?? string.Empty;
                    sources.TryGetValue(key, out var source);
                    var message = r["message"]?.GetValue<string>();
                    return new ConfigItemResult(key, types.GetValueOrDefault(key) ?? string.Empty, source?.PolicyId, source?.PolicyName,
                        r["status"]?.GetValue<string>() ?? ConfigItemStatus.Error, string.IsNullOrWhiteSpace(message) ? null : message);
                })
                .Where(r => types.ContainsKey(r.Key))
                .ToList();
        }
        catch (Exception ex) when (ex is FormatException or JsonException or InvalidOperationException)
        {
            return null;
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Falha na rodada das politicas de configuracao")]
    private static partial void LogFailed(ILogger logger, Exception ex);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Falha ao aplicar as politicas de configuracao em {Hostname}")]
    private static partial void LogApplyFailed(ILogger logger, string hostname, Exception ex);
}
