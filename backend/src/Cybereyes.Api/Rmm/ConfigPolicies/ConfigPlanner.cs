using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Cybereyes.Api.Rmm.Monitoring;
using Cybereyes.Core.Persistence;
using Cybereyes.Core.Rmm;

namespace Cybereyes.Api.Rmm.ConfigPolicies;

/// <summary>Maquina com os dados que a tela e a aplicacao precisam.</summary>
public sealed record PlannerAgent(int Id, string NatsId, string Hostname, int SiteId, string SiteName, int ClientId, string ClientName,
    string MonitoringType, string Plat, string Status, string? OperatingSystem)
{
    public ConfigTarget Target => new(Id, ClientId, SiteId, MonitoringType, Plat, ConfigTargeting.OsKindOf(OperatingSystem));
    public bool Online => Status == AgentStatus.Online;
    public bool Windows => string.Equals(Plat, "windows", StringComparison.OrdinalIgnoreCase);
}

/// <summary>
/// Plano de uma maquina: o que aplicar (com o arquivo resolvido), o que desfazer, o que espera a janela de horario e o hash do estado
/// desejado. AlertPolicies: politicas com alerta ligado que valem para a maquina.
/// </summary>
public sealed record AgentPlan(PlannerAgent Agent, List<EffectiveSetting> Effective, List<OverriddenSetting> Overridden, List<JsonObject> Apply,
    List<JsonObject> Remove, List<EffectiveSetting> Waiting, string Hash, IReadOnlySet<int> AlertPolicies)
{
    public bool Empty => Apply.Count == 0 && Remove.Count == 0;
}

/// <summary>Resultado de uma configuracao na maquina, guardado em AgentConfigState.Results.</summary>
public sealed record ConfigItemResult(string Key, string Type, int? PolicyId, string? PolicyName, string Status, string? Message);

public static class ConfigItemStatus
{
    public const string Ok = "ok";
    public const string Applied = "applied";
    public const string Removed = "removed";
    public const string Error = "error";
    public const string Unsupported = "unsupported";
    public const string Pending = "pending";
    public const string Overridden = "overridden";

    /// <summary>Modo auditar: a maquina esta diferente do pedido (nada foi mudado).</summary>
    public const string Noncompliant = "noncompliant";

    /// <summary>Filtro de equipamento (notebook ou desktop) nao bate com a maquina.</summary>
    public const string NotApplicable = "notapplicable";

    /// <summary>Mudanca esperando a janela de horario da politica.</summary>
    public const string Waiting = "waiting";
}

/// <summary>Dados carregados de uma vez para calcular os planos (politicas, maquinas, estados e arquivos).</summary>
public sealed class ConfigPlanner
{
    private readonly Dictionary<int, ConfigPolicyFile> files;
    private readonly string? publicUrl;
    private readonly List<PolicyView> views;

    private ConfigPlanner(List<PolicyView> views, List<PlannerAgent> agents, Dictionary<int, AgentConfigState> states,
        Dictionary<int, ConfigPolicyFile> files, string? publicUrl, DateTime localNow)
    {
        this.views = views;
        Agents = agents;
        States = states;
        this.files = files;
        this.publicUrl = publicUrl;
        LocalNow = localNow;
    }

    public IReadOnlyList<PolicyView> Views => views;
    public List<PlannerAgent> Agents { get; }
    public Dictionary<int, AgentConfigState> States { get; }

    /// <summary>Agora no fuso do console (exceções por data e janelas de horario).</summary>
    public DateTime LocalNow { get; }

    public DateOnly Today => DateOnly.FromDateTime(LocalNow);

    public PolicyView? View(int policyId) => views.FirstOrDefault(v => v.Policy.Id == policyId);

    /// <summary>
    /// Carrega as politicas (as do cliente informado e as globais; todas quando nulo) e as maquinas: as do cliente, ou de todos os
    /// clientes com politica (todas, havendo politica global). Inclui maquinas que ainda tem configuracoes aplicadas (politica apagada,
    /// maquina que mudou de cliente), para que sejam desfeitas.
    /// </summary>
    public static async Task<ConfigPlanner> LoadAsync(CybereyesDbContext db, IConfiguration config, int? clientId, CancellationToken ct,
        TimeProvider? time = null)
    {
        var policies = await db.ConfigPolicies.AsNoTracking().Where(p => clientId == null || p.ClientId == clientId || p.ClientId == null).ToListAsync(ct);
        var anyGlobal = policies.Any(p => p.ClientId is null);
        var clientIds = policies.Where(p => p.ClientId is not null).Select(p => p.ClientId!.Value).Distinct().ToList();
        var states = await db.AgentConfigStates.AsNoTracking().ToDictionaryAsync(s => s.AgentId, ct);
        var withApplied = states.Values.Where(s => s.Applied != "[]").Select(s => s.AgentId).ToList();
        var allClients = clientId is null && anyGlobal;
        var agents = await db.Agents.AsNoTracking()
            .Where(a => clientId == null ? allClients || clientIds.Contains(a.Site!.ClientId) || withApplied.Contains(a.Id) : a.Site!.ClientId == clientId)
            .Select(a => new PlannerAgent(a.Id, a.AgentId, a.Hostname, a.SiteId, a.Site!.Name, a.Site.ClientId, a.Site.Client!.Name, a.MonitoringType,
                a.Plat, a.Status, a.OperatingSystem))
            .ToListAsync(ct);
        var viewList = policies.Select(PolicyView.From).ToList();
        var fileIds = viewList.SelectMany(v => v.Settings).Where(s => ConfigSettingTypes.WithFile.Contains(s.Type))
            .Select(s => s.Config["fileId"]?.GetValue<int>() ?? 0).Where(id => id > 0).Distinct().ToList();
        var fileMap = await db.ConfigPolicyFiles.AsNoTracking().IgnoreQueryFilters().Where(f => fileIds.Contains(f.Id)).ToDictionaryAsync(f => f.Id, ct);
        var url = config["App:PublicUrl"] is { Length: > 0 } u ? u.TrimEnd('/') : null;
        var tz = SettingsStore.TimeZone(await SettingsStore.GetAsync(db, ct));
        var localNow = TimeZoneInfo.ConvertTime((time ?? TimeProvider.System).GetUtcNow(), tz).DateTime;
        return new ConfigPlanner(viewList, agents, states, fileMap, url, localNow);
    }

    public AgentPlan PlanFor(PlannerAgent agent)
    {
        var (effective, overridden) = agent.Windows
            ? ConfigTargeting.Resolve(views, agent.Target, LocalNow)
            : (new List<EffectiveSetting>(), new List<OverriddenSetting>());
        var applied = AppliedOf(agent.Id).ToDictionary(a => a["key"]?.GetValue<string>() ?? string.Empty, StringComparer.Ordinal);
        var apply = new List<JsonObject>();
        var waiting = new List<EffectiveSetting>();
        foreach (var e in effective)
        {
            // Fora da janela da politica nada muda: vale o que ja estava aplicado; o que nunca foi aplicado espera.
            if (!e.WindowOpen && !e.Audit)
            {
                if (applied.TryGetValue(e.Key, out var previous))
                {
                    apply.Add((JsonObject)previous.DeepClone());
                }
                else
                {
                    waiting.Add(e);
                }
                continue;
            }
            var item = new JsonObject
            {
                ["key"] = e.Key,
                ["type"] = e.Type,
                ["policyId"] = e.PolicyId,
                ["config"] = WithFile(e.Type, e.Config),
            };
            if (e.Audit)
            {
                item["audit"] = true;
            }
            if (e.Users is not null)
            {
                item["users"] = e.Users.DeepClone();
            }
            if (e.Chassis is not null)
            {
                item["chassis"] = e.Chassis;
            }
            apply.Add(item);
        }
        var keys = apply.Select(a => a["key"]!.GetValue<string>()).Concat(waiting.Select(w => w.Key)).ToHashSet(StringComparer.Ordinal);
        var remove = applied.Values.Where(a => !keys.Contains(a["key"]?.GetValue<string>() ?? string.Empty)).ToList();
        var alerts = effective.Select(e => e.PolicyId).Distinct().Where(id => View(id)?.Policy.AlertOnFailure == true).ToHashSet();
        return new AgentPlan(agent, effective, overridden, apply, remove, waiting, ConfigSettings.Hash(apply), alerts);
    }

    /// <summary>Configuracoes aplicadas com sucesso na ultima vez (base para desfazer as que sairam das politicas).</summary>
    public List<JsonObject> AppliedOf(int agentId) =>
        States.TryGetValue(agentId, out var state) && JsonNode.Parse(state.Applied) is JsonArray array
            ? array.OfType<JsonObject>().Select(o => (JsonObject)o.DeepClone()).ToList()
            : [];

    public List<ConfigItemResult> ResultsOf(int agentId) =>
        States.TryGetValue(agentId, out var state) ? JsonSerializer.Deserialize<List<ConfigItemResult>>(state.Results, JsonSerializerOptions.Web) ?? [] : [];

    /// <summary>Situacao geral da maquina: nada a aplicar, pendente (estado desejado mudou), ou a da ultima aplicacao.</summary>
    public string StatusOf(AgentPlan plan)
    {
        if (!plan.Agent.Windows || (plan.Apply.Count == 0 && plan.Remove.Count == 0))
        {
            return plan.Waiting.Count > 0 ? ConfigStateStatus.Pending : ConfigStateStatus.None;
        }
        if (!States.TryGetValue(plan.Agent.Id, out var state))
        {
            return ConfigStateStatus.Pending;
        }
        // A ultima tentativa foi para o estado desejado atual: vale o resultado dela; senao ha mudanca esperando a vez.
        if (state.DesiredHash == plan.Hash && state.Status != ConfigStateStatus.None)
        {
            return state.Status;
        }
        return state.Status == ConfigStateStatus.Error ? ConfigStateStatus.Error : ConfigStateStatus.Pending;
    }

    private JsonObject WithFile(string type, JsonObject config)
    {
        var copy = (JsonObject)config.DeepClone();
        if (!ConfigSettingTypes.WithFile.Contains(type))
        {
            return copy;
        }
        var id = config["fileId"]?.GetValue<int>() ?? 0;
        if (files.TryGetValue(id, out var file))
        {
            copy["sha256"] = file.Sha256;
            copy["ext"] = file.ContentType == "image/png" ? ".png" : ".jpg";
            copy["url"] = publicUrl is null ? null : $"{publicUrl}/api/policy-files/{file.Token}";
        }
        return copy;
    }
}
