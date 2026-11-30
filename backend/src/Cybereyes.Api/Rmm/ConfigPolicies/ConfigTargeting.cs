using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Cybereyes.Core.Rmm;

namespace Cybereyes.Api.Rmm.ConfigPolicies;

/// <summary>Maquina que nao recebe a politica; com data, so ate o fim daquele dia (no fuso do console).</summary>
public sealed record ConfigExemption(int AgentId, DateOnly? Until, string? Reason);

/// <summary>Janela para aplicar mudancas: dias da semana (domingo = 0) e horario; fim antes do inicio atravessa a meia-noite.</summary>
public sealed record ConfigWindow(IReadOnlyList<int> Days, TimeOnly Start, TimeOnly End)
{
    public bool IsOpen(DateTime local)
    {
        var time = TimeOnly.FromDateTime(local);
        if (Start <= End)
        {
            return Days.Contains((int)local.DayOfWeek) && time >= Start && time < End;
        }
        // Atravessa a meia-noite: depois do inicio vale o dia de hoje; antes do fim, o dia anterior.
        return time >= Start ? Days.Contains((int)local.DayOfWeek) : time < End && Days.Contains(((int)local.DayOfWeek + 6) % 7);
    }
}

/// <summary>Politica ja interpretada (configuracoes, exceçoes, filtro de usuarios e janela), para nao reler o JSON a cada maquina.</summary>
public sealed record PolicyView(ConfigPolicy Policy, List<ConfigSetting> Settings, List<ConfigExemption> Exceptions, JsonObject UserFilter,
    ConfigWindow? Window)
{
    public static PolicyView From(ConfigPolicy policy) => new(policy, ConfigSettings.Parse(policy.Settings), ConfigTargeting.ParseExceptions(policy.Exceptions),
        ConfigTargeting.ParseUserFilter(policy.UserFilter), ConfigTargeting.ParseWindow(policy.Window));

    public bool Global => Policy.ClientId is null;
    public bool Audit => Policy.Mode == ConfigPolicyModes.Audit;
}

/// <summary>Maquina vista pelas regras de alvo. OsKind: windows10, windows11, server ou nulo (desconhecido).</summary>
public sealed record ConfigTarget(int AgentId, int ClientId, int SiteId, string MonitoringType, string Plat, string? OsKind = null);

/// <summary>Configuracao que vale para uma maquina, com a politica de onde veio. Key identifica o que ela controla na maquina.</summary>
public sealed record EffectiveSetting(string Key, string Type, JsonObject Config, int PolicyId, string PolicyName, bool Audit = false,
    JsonObject? Users = null, string? Chassis = null, bool WindowOpen = true);

/// <summary>Configuracao de uma politica que perdeu para outra de maior prioridade na mesma maquina.</summary>
public sealed record OverriddenSetting(EffectiveSetting Setting, int WinnerPolicyId, string WinnerPolicyName);

public static partial class ConfigTargeting
{
    [GeneratedRegex(@"build\s*(\d{5})", RegexOptions.IgnoreCase)]
    private static partial Regex BuildNumber();

    /// <summary>Tipo de sistema pelo texto que o agente informa (ex.: "Windows 11 Pro, 64 bit (build 22631)").</summary>
    public static string? OsKindOf(string? operatingSystem)
    {
        if (string.IsNullOrWhiteSpace(operatingSystem))
        {
            return null;
        }
        if (operatingSystem.Contains("server", StringComparison.OrdinalIgnoreCase))
        {
            return ConfigOsFilters.Server;
        }
        var build = BuildNumber().Match(operatingSystem);
        if (build.Success && int.TryParse(build.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var number))
        {
            return number >= 22000 ? ConfigOsFilters.Windows11 : ConfigOsFilters.Windows10;
        }
        return operatingSystem.Contains("Windows 11", StringComparison.OrdinalIgnoreCase) ? ConfigOsFilters.Windows11
            : operatingSystem.Contains("Windows 10", StringComparison.OrdinalIgnoreCase) ? ConfigOsFilters.Windows10 : null;
    }

    /// <summary>
    /// A politica vale para esta maquina? Cliente (ou global), exceções vigentes, tipo de maquina, sistema e alvo. A politica desativada
    /// so conta com <paramref name="evenIfDisabled"/> (telas que mostram o alvo).
    /// </summary>
    public static bool Applies(PolicyView view, ConfigTarget target, DateOnly today, bool evenIfDisabled = false)
    {
        var policy = view.Policy;
        if ((!policy.Enabled && !evenIfDisabled) || (policy.ClientId is { } client && client != target.ClientId))
        {
            return false;
        }
        if (view.Exceptions.Any(e => e.AgentId == target.AgentId && (e.Until is null || e.Until >= today)))
        {
            return false;
        }
        if (policy.MachineType != ConfigPolicyMachineTypes.All && !string.Equals(policy.MachineType, target.MonitoringType, StringComparison.Ordinal))
        {
            return false;
        }
        if (policy.OsFilter != ConfigOsFilters.All && !string.Equals(policy.OsFilter, target.OsKind, StringComparison.Ordinal))
        {
            return false;
        }
        return view.Global || policy.Target == ConfigPolicyTargets.All || policy.SiteIds.Contains(target.SiteId) || policy.AgentIds.Contains(target.AgentId);
    }

    /// <summary>A maquina esta numa exceção vigente da politica? (para mostrar na tela.)</summary>
    public static ConfigExemption? ActiveException(PolicyView view, int agentId, DateOnly today) =>
        view.Exceptions.FirstOrDefault(e => e.AgentId == agentId && (e.Until is null || e.Until >= today));

    /// <summary>Junta as politicas que valem para a maquina: na mesma chave vence a maior prioridade; no empate, a politica mais nova.</summary>
    public static (List<EffectiveSetting> Effective, List<OverriddenSetting> Overridden) Resolve(IEnumerable<PolicyView> views, ConfigTarget target,
        DateTime localNow)
    {
        var today = DateOnly.FromDateTime(localNow);
        var effective = new Dictionary<string, EffectiveSetting>(StringComparer.Ordinal);
        var overridden = new List<OverriddenSetting>();
        foreach (var view in views.Where(v => Applies(v, target, today)).OrderByDescending(v => v.Policy.Priority).ThenByDescending(v => v.Policy.Id))
        {
            var windowOpen = view.Window?.IsOpen(localNow) ?? true;
            var chassis = view.Policy.Chassis == ConfigChassisFilters.All ? null : view.Policy.Chassis;
            foreach (var setting in view.Settings)
            {
                var key = ConfigSettings.KeyOf(setting.Type, setting.Config);
                var users = ConfigSettingTypes.UserScoped.Contains(setting.Type) && !IsAllUsers(view.UserFilter) ? view.UserFilter : null;
                var candidate = new EffectiveSetting(key, setting.Type, setting.Config, view.Policy.Id, view.Policy.Name, view.Audit, users, chassis,
                    windowOpen);
                if (effective.TryGetValue(key, out var winner))
                {
                    overridden.Add(new OverriddenSetting(candidate, winner.PolicyId, winner.PolicyName));
                }
                else
                {
                    effective[key] = candidate;
                }
            }
        }
        return (effective.Values.OrderBy(e => e.Key, StringComparer.Ordinal).ToList(), overridden);
    }

    public static bool IsAllUsers(JsonObject filter) =>
        (filter["mode"]?.GetValue<string>() ?? "all") == "all" && filter["excludeAdmins"]?.GetValueKind() != JsonValueKind.True;

    public static List<ConfigExemption> ParseExceptions(string json)
    {
        var list = new List<ConfigExemption>();
        if (JsonNode.Parse(string.IsNullOrWhiteSpace(json) ? "[]" : json) is not JsonArray array)
        {
            return list;
        }
        foreach (var node in array.OfType<JsonObject>())
        {
            var id = node["agentId"]?.GetValue<int>() ?? 0;
            DateOnly? until = DateOnly.TryParseExact(node["until"]?.GetValue<string>() ?? string.Empty, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var date) ? date : null;
            if (id > 0)
            {
                list.Add(new ConfigExemption(id, until, node["reason"]?.GetValue<string>()));
            }
        }
        return list;
    }

    public static JsonObject ParseUserFilter(string json) =>
        JsonNode.Parse(string.IsNullOrWhiteSpace(json) ? "{}" : json) as JsonObject ?? [];

    public static ConfigWindow? ParseWindow(string? json)
    {
        if (string.IsNullOrWhiteSpace(json) || JsonNode.Parse(json) is not JsonObject node)
        {
            return null;
        }
        var days = (node["days"] as JsonArray ?? []).Select(d => d?.GetValue<int>() ?? -1).Where(d => d is >= 0 and <= 6).Distinct().ToList();
        return days.Count > 0 && TimeOnly.TryParseExact(node["start"]?.GetValue<string>() ?? string.Empty, "HH:mm", out var start) &&
            TimeOnly.TryParseExact(node["end"]?.GetValue<string>() ?? string.Empty, "HH:mm", out var end) && start != end
            ? new ConfigWindow(days, start, end) : null;
    }
}
