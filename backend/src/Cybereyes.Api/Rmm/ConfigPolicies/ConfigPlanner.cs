using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Cybereyes.Core.Persistence;
using Cybereyes.Core.Rmm;

namespace Cybereyes.Api.Rmm.ConfigPolicies;

/// <summary>Maquina com os dados que a tela e a aplicacao precisam.</summary>
public sealed record PlannerAgent(int Id, string NatsId, string Hostname, int SiteId, string SiteName, int ClientId, string MonitoringType, string Plat,
    string Status)
{
    public ConfigTarget Target => new(Id, ClientId, SiteId, MonitoringType, Plat);
    public bool Online => Status == AgentStatus.Online;
    public bool Windows => string.Equals(Plat, "windows", StringComparison.OrdinalIgnoreCase);
}

/// <summary>Plano de uma maquina: o que aplicar (com o arquivo resolvido), o que desfazer e o hash do estado desejado.</summary>
public sealed record AgentPlan(PlannerAgent Agent, List<EffectiveSetting> Effective, List<OverriddenSetting> Overridden, List<JsonObject> Apply,
    List<JsonObject> Remove, string Hash)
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
}

/// <summary>Dados carregados de uma vez para calcular os planos (politicas, maquinas, estados e arquivos).</summary>
public sealed class ConfigPlanner
{
    private readonly Dictionary<int, ConfigPolicyFile> files;
    private readonly string? publicUrl;

    private ConfigPlanner(List<ConfigPolicy> policies, List<PlannerAgent> agents, Dictionary<int, AgentConfigState> states,
        Dictionary<int, ConfigPolicyFile> files, string? publicUrl)
    {
        Policies = policies;
        Agents = agents;
        States = states;
        this.files = files;
        this.publicUrl = publicUrl;
    }

    public List<ConfigPolicy> Policies { get; }
    public List<PlannerAgent> Agents { get; }
    public Dictionary<int, AgentConfigState> States { get; }

    /// <summary>
    /// Carrega as politicas e as maquinas dos clientes informados (todos quando nulo). Inclui maquinas de fora desses clientes que ainda
    /// tem configuracoes aplicadas (politica apagada, maquina que mudou de cliente), para que sejam desfeitas.
    /// </summary>
    public static async Task<ConfigPlanner> LoadAsync(CybereyesDbContext db, IConfiguration config, int? clientId, CancellationToken ct)
    {
        var policies = await db.ConfigPolicies.AsNoTracking().Where(p => clientId == null || p.ClientId == clientId).ToListAsync(ct);
        var clientIds = policies.Select(p => p.ClientId).Distinct().ToList();
        if (clientId is { } only && !clientIds.Contains(only))
        {
            clientIds.Add(only);
        }
        var states = await db.AgentConfigStates.AsNoTracking().ToDictionaryAsync(s => s.AgentId, ct);
        var withApplied = states.Values.Where(s => s.Applied != "[]").Select(s => s.AgentId).ToList();
        var agents = await db.Agents.AsNoTracking()
            .Where(a => clientIds.Contains(a.Site!.ClientId) || (clientId == null && withApplied.Contains(a.Id)))
            .Select(a => new PlannerAgent(a.Id, a.AgentId, a.Hostname, a.SiteId, a.Site!.Name, a.Site.ClientId, a.MonitoringType, a.Plat, a.Status))
            .ToListAsync(ct);
        var fileIds = policies.SelectMany(p => ConfigSettings.Parse(p.Settings))
            .Where(s => ConfigSettingTypes.WithFile.Contains(s.Type))
            .Select(s => s.Config["fileId"]?.GetValue<int>() ?? 0).Where(id => id > 0).Distinct().ToList();
        var files = await db.ConfigPolicyFiles.AsNoTracking().Where(f => fileIds.Contains(f.Id)).ToDictionaryAsync(f => f.Id, ct);
        var url = config["App:PublicUrl"] is { Length: > 0 } u ? u.TrimEnd('/') : null;
        return new ConfigPlanner(policies, agents, states, files, url);
    }

    public AgentPlan PlanFor(PlannerAgent agent)
    {
        var (effective, overridden) = agent.Windows
            ? ConfigSettings.Resolve(Policies, agent.Target)
            : (new List<EffectiveSetting>(), new List<OverriddenSetting>());
        var apply = effective.Select(e => new JsonObject
        {
            ["key"] = e.Key,
            ["type"] = e.Type,
            ["config"] = WithFile(e.Type, e.Config),
        }).ToList();
        var keys = apply.Select(a => a["key"]!.GetValue<string>()).ToHashSet(StringComparer.Ordinal);
        var remove = AppliedOf(agent.Id).Where(a => !keys.Contains(a["key"]?.GetValue<string>() ?? string.Empty)).ToList();
        return new AgentPlan(agent, effective, overridden, apply, remove, ConfigSettings.Hash(apply));
    }

    /// <summary>Configuracoes aplicadas com sucesso na ultima vez (base para desfazer as que sairam das politicas).</summary>
    public List<JsonObject> AppliedOf(int agentId) =>
        States.TryGetValue(agentId, out var state) && JsonNode.Parse(state.Applied) is JsonArray array ? array.OfType<JsonObject>().Select(o => (JsonObject)o.DeepClone()).ToList() : [];

    public List<ConfigItemResult> ResultsOf(int agentId) =>
        States.TryGetValue(agentId, out var state) ? JsonSerializer.Deserialize<List<ConfigItemResult>>(state.Results, JsonSerializerOptions.Web) ?? [] : [];

    /// <summary>Situacao geral da maquina: nada a aplicar, pendente (estado desejado mudou), ou a da ultima aplicacao.</summary>
    public string StatusOf(AgentPlan plan)
    {
        if (!plan.Agent.Windows || (plan.Apply.Count == 0 && plan.Remove.Count == 0))
        {
            return ConfigStateStatus.None;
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
