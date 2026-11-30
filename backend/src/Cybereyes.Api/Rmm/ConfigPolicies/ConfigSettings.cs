using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Cybereyes.Core.Rmm;

namespace Cybereyes.Api.Rmm.ConfigPolicies;

/// <summary>Tipos de configuracao das politicas (Windows). Cada um tem a sua funcao de aplicar e de desfazer no win-politicas.ps1.</summary>
public static class ConfigSettingTypes
{
    public const string Wallpaper = "wallpaper";
    public const string LockScreen = "lockscreen";
    public const string InactivityLock = "inactivitylock";
    public const string LogonMessage = "logonmessage";
    public const string UsbStorage = "usbstorage";
    public const string UserRestrictions = "userrestrictions";
    public const string Firewall = "firewall";
    public const string Defender = "defender";
    public const string Autorun = "autorun";
    public const string LocalPassword = "localpassword";
    public const string Power = "power";
    public const string TimeZone = "timezone";
    public const string Shortcut = "shortcut";
    public const string Registry = "registry";
    public const string Browser = "browser";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.Ordinal)
    {
        Wallpaper, LockScreen, InactivityLock, LogonMessage, UsbStorage, UserRestrictions, Firewall, Defender, Autorun, LocalPassword, Power,
        TimeZone, Shortcut, Registry, Browser,
    };

    /// <summary>Tipos que usam um arquivo enviado ao console (a maquina baixa pelo endereco publico).</summary>
    public static readonly IReadOnlySet<string> WithFile = new HashSet<string>(StringComparer.Ordinal) { Wallpaper, LockScreen };
}

/// <summary>Configuracao guardada na politica: id estavel (para a tela), tipo e parametros.</summary>
public sealed record ConfigSetting(string Id, string Type, JsonObject Config);

/// <summary>Configuracao que vale para uma maquina, com a politica de onde veio. Key identifica o que ela controla na maquina.</summary>
public sealed record EffectiveSetting(string Key, string Type, JsonObject Config, int PolicyId, string PolicyName);

/// <summary>Configuracao de uma politica que perdeu para outra de maior prioridade na mesma maquina.</summary>
public sealed record OverriddenSetting(EffectiveSetting Setting, int WinnerPolicyId, string WinnerPolicyName);

/// <summary>Maquina vista pelas regras de alvo.</summary>
public sealed record ConfigTarget(int AgentId, int ClientId, int SiteId, string MonitoringType, string Plat);

public static class ConfigSettings
{
    public const int MaxSettingsPerPolicy = 100;

    private static readonly string[] WallpaperStyles = ["fill", "fit", "stretch", "center", "tile", "span"];
    private static readonly string[] UsbModes = ["block", "readonly"];
    private static readonly string[] Browsers = ["edge", "chrome"];
    private static readonly string[] RegistryKinds = ["String", "ExpandString", "DWord", "QWord", "MultiString"];
    private static readonly string[] RestrictionFlags = ["controlPanel", "run", "cmd", "regedit", "taskManager"];
    private static readonly string[] PowerFields = ["monitorAcMinutes", "monitorDcMinutes", "sleepAcMinutes", "sleepDcMinutes"];

    /// <summary>Le as configuracoes guardadas numa politica (JSON).</summary>
    public static List<ConfigSetting> Parse(string json)
    {
        var list = new List<ConfigSetting>();
        if (JsonNode.Parse(string.IsNullOrWhiteSpace(json) ? "[]" : json) is not JsonArray array)
        {
            return list;
        }
        foreach (var node in array.OfType<JsonObject>())
        {
            var type = node["type"]?.GetValue<string>();
            if (type is null || !ConfigSettingTypes.All.Contains(type))
            {
                continue;
            }
            list.Add(new ConfigSetting(node["id"]?.GetValue<string>() ?? Guid.NewGuid().ToString("N"), type,
                node["config"] as JsonObject is { } config ? (JsonObject)config.DeepClone() : []));
        }
        return list;
    }

    public static string Serialize(IEnumerable<ConfigSetting> settings) =>
        new JsonArray(settings.Select(s => (JsonNode)new JsonObject { ["id"] = s.Id, ["type"] = s.Type, ["config"] = s.Config.DeepClone() }).ToArray())
            .ToJsonString();

    /// <summary>
    /// Valida e normaliza uma configuracao. Devolve a configuracao normalizada ou o erro (campo e mensagem). fileExists confere se o
    /// arquivo enviado pertence ao cliente da politica.
    /// </summary>
    public static (JsonObject? Config, string? Field, string? Error) Validate(string type, JsonObject? input, Func<int, bool> fileExists)
    {
        var c = input ?? [];
        try
        {
            return type switch
            {
                ConfigSettingTypes.Wallpaper => (new JsonObject
                {
                    ["fileId"] = FileId(c, fileExists),
                    ["style"] = OneOf(c, "style", WallpaperStyles, "fill"),
                }, null, null),
                ConfigSettingTypes.LockScreen => (new JsonObject { ["fileId"] = FileId(c, fileExists) }, null, null),
                ConfigSettingTypes.InactivityLock => (new JsonObject { ["minutes"] = Int(c, "minutes", 1, 999, null) }, null, null),
                ConfigSettingTypes.LogonMessage => (new JsonObject
                {
                    ["title"] = Text(c, "title", 1, 100),
                    ["text"] = Text(c, "text", 1, 2000),
                }, null, null),
                ConfigSettingTypes.UsbStorage => (new JsonObject { ["mode"] = OneOf(c, "mode", UsbModes, "block") }, null, null),
                ConfigSettingTypes.UserRestrictions => UserRestrictions(c),
                ConfigSettingTypes.Firewall or ConfigSettingTypes.Autorun => ([], null, null),
                ConfigSettingTypes.Defender => (new JsonObject { ["pua"] = Bool(c, "pua", true) }, null, null),
                ConfigSettingTypes.LocalPassword => (new JsonObject
                {
                    ["minLength"] = Int(c, "minLength", 0, 14, 8),
                    ["maxAgeDays"] = Int(c, "maxAgeDays", 0, 999, 0),
                    ["lockoutThreshold"] = Int(c, "lockoutThreshold", 0, 999, 0),
                    ["lockoutMinutes"] = Int(c, "lockoutMinutes", 1, 99999, 30),
                }, null, null),
                ConfigSettingTypes.Power => Power(c),
                ConfigSettingTypes.TimeZone => (new JsonObject { ["id"] = TimeZoneId(c) }, null, null),
                ConfigSettingTypes.Shortcut => (new JsonObject
                {
                    ["name"] = FileName(c, "name"),
                    ["url"] = Url(c, "url", required: true),
                }, null, null),
                ConfigSettingTypes.Registry => Registry(c),
                ConfigSettingTypes.Browser => Browser(c),
                _ => (null, "type", "Tipo de configuracao desconhecido"),
            };
        }
        catch (SettingException ex)
        {
            return (null, ex.Field, ex.Message);
        }
    }

    /// <summary>O que a configuracao controla na maquina: duas politicas com a mesma chave disputam pela prioridade.</summary>
    public static string KeyOf(string type, JsonObject config) => type switch
    {
        ConfigSettingTypes.Shortcut => $"shortcut:{Str(config, "name").ToLowerInvariant()}",
        ConfigSettingTypes.Registry =>
            $"registry:{Str(config, "hive")}\\{Str(config, "path").ToLowerInvariant()}\\{Str(config, "name").ToLowerInvariant()}",
        _ => type,
    };

    /// <summary>A politica vale para esta maquina? (cliente, alvo, exclusoes, tipo de maquina; so Windows por enquanto).</summary>
    public static bool Applies(ConfigPolicy policy, ConfigTarget target, bool evenIfDisabled = false)
    {
        if ((!policy.Enabled && !evenIfDisabled) || policy.ClientId != target.ClientId || policy.ExcludedAgentIds.Contains(target.AgentId))
        {
            return false;
        }
        if (policy.MachineType != ConfigPolicyMachineTypes.All && !string.Equals(policy.MachineType, target.MonitoringType, StringComparison.Ordinal))
        {
            return false;
        }
        return policy.Target == ConfigPolicyTargets.All || policy.SiteIds.Contains(target.SiteId) || policy.AgentIds.Contains(target.AgentId);
    }

    /// <summary>Junta as politicas que valem para a maquina: na mesma chave vence a maior prioridade; no empate, a politica mais nova.</summary>
    public static (List<EffectiveSetting> Effective, List<OverriddenSetting> Overridden) Resolve(IEnumerable<ConfigPolicy> policies, ConfigTarget target)
    {
        var effective = new Dictionary<string, EffectiveSetting>(StringComparer.Ordinal);
        var overridden = new List<OverriddenSetting>();
        foreach (var policy in policies.Where(p => Applies(p, target)).OrderByDescending(p => p.Priority).ThenByDescending(p => p.Id))
        {
            foreach (var setting in Parse(policy.Settings))
            {
                var key = KeyOf(setting.Type, setting.Config);
                var candidate = new EffectiveSetting(key, setting.Type, setting.Config, policy.Id, policy.Name);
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

    /// <summary>Hash do estado desejado (chave, tipo e config ja com o arquivo resolvido): muda quando algo precisa ser reaplicado.</summary>
    public static string Hash(IEnumerable<JsonObject> items)
    {
        var json = new JsonArray(items.Select(i => (JsonNode)i.DeepClone()).ToArray()).ToJsonString();
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(json)));
    }

    private static int FileId(JsonObject c, Func<int, bool> fileExists)
    {
        var id = Int(c, "fileId", 1, int.MaxValue, null);
        return fileExists(id) ? id : throw new SettingException("fileId", "Envie a imagem de novo: o arquivo nao foi encontrado para este cliente");
    }

    private static (JsonObject?, string?, string?) UserRestrictions(JsonObject c)
    {
        var result = new JsonObject();
        foreach (var flag in RestrictionFlags)
        {
            result[flag] = Bool(c, flag, false);
        }
        return RestrictionFlags.Any(f => result[f]!.GetValue<bool>()) ? (result, null, null) : (null, "controlPanel", "Escolha ao menos uma restricao");
    }

    private static (JsonObject?, string?, string?) Power(JsonObject c)
    {
        var result = new JsonObject();
        foreach (var field in PowerFields)
        {
            result[field] = c[field] is null || c[field]!.GetValueKind() == JsonValueKind.Null ? null : Int(c, field, 0, 999, null);
        }
        result["disableHibernate"] = Bool(c, "disableHibernate", false);
        var any = PowerFields.Any(f => result[f] is not null) || result["disableHibernate"]!.GetValue<bool>();
        return any ? (result, null, null) : (null, "monitorAcMinutes", "Defina ao menos um tempo ou desligue a hibernacao");
    }

    /// <summary>Id de fuso do Windows (ex.: E. South America Standard Time); o proprio Windows recusa um id que nao conhece.</summary>
    private static string TimeZoneId(JsonObject c)
    {
        var id = Text(c, "id", 2, 100);
        return id.All(ch => char.IsAsciiLetterOrDigit(ch) || ch is ' ' or '.' or '-' or '+' or '(' or ')' or '_')
            ? id : throw new SettingException("id", "Fuso horario do Windows invalido");
    }

    private static (JsonObject?, string?, string?) Registry(JsonObject c)
    {
        var hive = OneOf(c, "hive", ["HKLM", "HKCU"], null);
        var path = Text(c, "path", 1, 255).Trim().Trim('\\');
        var segments = path.Split('\\');
        if (segments.Any(s => s.Length == 0 || s.Trim() is "." or "..") || path.Any(char.IsControl) ||
            path.StartsWith("HKEY", StringComparison.OrdinalIgnoreCase) || path.StartsWith("HK", StringComparison.OrdinalIgnoreCase) && segments[0].Length <= 4)
        {
            return (null, "path", "Caminho da chave invalido: informe sem a raiz, por exemplo SOFTWARE\\Empresa\\App");
        }
        var name = Text(c, "name", 1, 255);
        if (name.Any(char.IsControl))
        {
            return (null, "name", "Nome do valor invalido");
        }
        var kind = OneOf(c, "kind", RegistryKinds, "String");
        var value = c["value"]?.GetValueKind() is JsonValueKind.Number ? c["value"]!.ToJsonString() : c["value"]?.GetValue<string>() ?? string.Empty;
        if (value.Length > 4096)
        {
            return (null, "value", "Valor muito longo (maximo 4096 caracteres)");
        }
        switch (kind)
        {
            case "DWord" when !uint.TryParse(value.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out _):
                return (null, "value", "DWORD aceita um numero de 0 a 4294967295");
            case "QWord" when !ulong.TryParse(value.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out _):
                return (null, "value", "QWORD aceita um numero inteiro nao negativo");
        }
        if (kind is "DWord" or "QWord")
        {
            value = value.Trim();
        }
        return (new JsonObject
        {
            ["hive"] = hive,
            ["path"] = path,
            ["name"] = name,
            ["kind"] = kind,
            ["value"] = value.Replace("\r\n", "\n", StringComparison.Ordinal),
            ["removeOnRevoke"] = Bool(c, "removeOnRevoke", true),
        }, null, null);
    }

    private static (JsonObject?, string?, string?) Browser(JsonObject c)
    {
        var browsers = (c["browsers"] as JsonArray ?? []).Select(n => n?.GetValue<string>()).Where(b => b is not null && Browsers.Contains(b))
            .Distinct().Order(StringComparer.Ordinal).ToList();
        if (browsers.Count == 0)
        {
            return (null, "browsers", "Escolha o Edge, o Chrome ou os dois");
        }
        var homepage = Url(c, "homepage", required: false);
        var blocked = (c["blockedUrls"] as JsonArray ?? []).Select(n => n?.GetValue<string>()?.Trim()).Where(u => !string.IsNullOrEmpty(u))
            .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        if (blocked.Count > 200 || blocked.Any(u => u!.Length > 500 || u.Any(char.IsControl)))
        {
            return (null, "blockedUrls", "Ate 200 enderecos bloqueados, cada um com ate 500 caracteres");
        }
        var passwordManager = Bool(c, "disablePasswordManager", false);
        if (homepage is null && blocked.Count == 0 && !passwordManager)
        {
            return (null, "homepage", "Defina a pagina inicial, enderecos bloqueados ou desligue o gerenciador de senhas");
        }
        return (new JsonObject
        {
            ["browsers"] = new JsonArray(browsers.Select(b => (JsonNode)b!).ToArray()),
            ["homepage"] = homepage,
            ["blockedUrls"] = new JsonArray(blocked.Select(b => (JsonNode)b!).ToArray()),
            ["disablePasswordManager"] = passwordManager,
        }, null, null);
    }

    private static string FileName(JsonObject c, string field)
    {
        var name = Text(c, field, 1, 100).Trim();
        if (name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || name.IndexOfAny(['\\', '/', ':', '*', '?', '"', '<', '>', '|']) >= 0 ||
            name.EndsWith('.') || name.EndsWith(' '))
        {
            throw new SettingException(field, "O nome nao pode ter \\ / : * ? \" < > | nem terminar com ponto");
        }
        return name;
    }

    private static string? Url(JsonObject c, string field, bool required)
    {
        var raw = c[field]?.GetValue<string>()?.Trim();
        if (string.IsNullOrEmpty(raw))
        {
            return required ? throw new SettingException(field, "Informe o endereco") : null;
        }
        if (raw.Length > 2000 || !Uri.TryCreate(raw, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https"))
        {
            throw new SettingException(field, "Endereco invalido: use http:// ou https://");
        }
        return uri.AbsoluteUri;
    }

    private static string Text(JsonObject c, string field, int min, int max)
    {
        var value = c[field]?.GetValueKind() == JsonValueKind.String ? c[field]!.GetValue<string>().Trim() : string.Empty;
        return value.Length < min ? throw new SettingException(field, "Campo obrigatorio")
            : value.Length > max ? throw new SettingException(field, $"Maximo de {max} caracteres") : value;
    }

    private static string OneOf(JsonObject c, string field, string[] allowed, string? fallback)
    {
        var value = c[field]?.GetValueKind() == JsonValueKind.String ? c[field]!.GetValue<string>() : null;
        if (value is null && fallback is not null)
        {
            return fallback;
        }
        return value is not null && allowed.Contains(value, StringComparer.Ordinal) ? value
            : throw new SettingException(field, $"Valor invalido (use {string.Join(", ", allowed)})");
    }

    private static int Int(JsonObject c, string field, int min, int max, int? fallback)
    {
        var node = c[field];
        if (node is null || node.GetValueKind() == JsonValueKind.Null)
        {
            return fallback ?? throw new SettingException(field, "Campo obrigatorio");
        }
        if (node.GetValueKind() != JsonValueKind.Number || !node.AsValue().TryGetValue<int>(out var value) || value < min || value > max)
        {
            throw new SettingException(field, $"Informe um numero de {min} a {max}");
        }
        return value;
    }

    private static bool Bool(JsonObject c, string field, bool fallback) =>
        c[field]?.GetValueKind() switch
        {
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            _ => fallback,
        };

    private static string Str(JsonObject c, string field) => c[field]?.GetValue<string>() ?? string.Empty;

    private sealed class SettingException(string field, string message) : Exception(message)
    {
        public string Field { get; } = field;
    }
}
