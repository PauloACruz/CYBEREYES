using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Cybereyes.Api.Rmm.ConfigPolicies;

/// <summary>Validacao dos tipos de usuario, contas e acesso e protecao contra ameacas.</summary>
public static partial class ConfigSettings
{
    private static readonly string[] OffAuditOn = ["off", "audit", "on"];
    private static readonly string[] AsrGroups = ["standard", "office", "scripts", "usb", "ransomware"];
    private static readonly string[] FeatureFlags = ["widgets", "copilot", "gameBar", "suggestions", "webSearch"];
    private static readonly string[] DesktopIconNames = ["computer", "userFiles", "network", "controlPanel", "recycleBin"];
    private static readonly string[] ShowHide = ["show", "hide"];

    [GeneratedRegex(@"^\\\\[^\\/:*?""<>|\s][^\\/:*?""<>|]*(\\[^\\/:*?""<>|]+)+$")]
    private static partial Regex UncPath();

    [GeneratedRegex(@"^[a-zA-Z]{2,3}(-[A-Za-z0-9]{2,8})*$")]
    private static partial Regex LanguageTag();

    [GeneratedRegex(@"^[0-9A-Fa-f]{4}:[0-9A-Fa-f]{8}$")]
    private static partial Regex InputTip();

    [GeneratedRegex("^[a-p]{32}$")]
    private static partial Regex ExtensionId();

    [GeneratedRegex(@"^[^\\/:*?""<>|]+\.exe$", RegexOptions.IgnoreCase)]
    private static partial Regex ExeName();

    [GeneratedRegex(@"^[\p{L}\p{N} ._\-\\@]+$")]
    private static partial Regex AccountName();

    [GeneratedRegex(@"^[\p{L}\p{N} ._\-]+$")]
    private static partial Regex LocalUserName();

    [GeneratedRegex(@"^[\p{L}\p{N} ._\-()]+$")]
    private static partial Regex PrinterName();

    private static (JsonObject?, string?, string?) ValidateMore(string type, JsonObject c, ConfigValidationContext context) => type switch
    {
        ConfigSettingTypes.NetworkDrive => (new JsonObject
        {
            ["letter"] = DriveLetter(c),
            ["path"] = Unc(c, "path"),
            ["label"] = Optional(c, "label", 60),
        }, null, null),
        ConfigSettingTypes.Printer => PrinterSetting(c),
        ConfigSettingTypes.BrowserItems => BrowserItems(c),
        ConfigSettingTypes.Regional => Regional(c),
        ConfigSettingTypes.WindowsFeatures => Flags(c, FeatureFlags, "Escolha ao menos um recurso para desligar"),
        ConfigSettingTypes.DesktopIcons => DesktopIcons(c),
        ConfigSettingTypes.SupportAccount => SupportAccount(c, context),
        ConfigSettingTypes.LocalAdmins => (new JsonObject
        {
            ["mode"] = OneOf(c, "mode", ["add", "enforce"], "add"),
            ["members"] = Names(c, "members", 50, 256, AccountName(), "Use o nome da conta (ex.: suporte, EMPRESA\\joao)"),
        }, null, null),
        ConfigSettingTypes.BuiltinAccounts => BuiltinAccounts(c),
        ConfigSettingTypes.MicrosoftAccount => (new JsonObject { ["mode"] = OneOf(c, "mode", ["noadd", "block"], "noadd") }, null, null),
        ConfigSettingTypes.LogonScreen => Flags(c, ["requireCtrlAltDel", "hideLastUser"], "Escolha ao menos uma opcao"),
        ConfigSettingTypes.Uac => (new JsonObject { ["level"] = OneOf(c, "level", ["default", "always"], "default") }, null, null),
        ConfigSettingTypes.ScreenSaver => (new JsonObject { ["minutes"] = Int(c, "minutes", 1, 999, 10) }, null, null),
        ConfigSettingTypes.DefenderAdvanced => DefenderAdvanced(c),
        ConfigSettingTypes.SmartScreen => (new JsonObject
        {
            ["level"] = OneOf(c, "level", ["warn", "block"], "warn"),
            ["edge"] = Bool(c, "edge", true),
        }, null, null),
        ConfigSettingTypes.OfficeMacros => OfficeMacros(c),
        ConfigSettingTypes.BlockedApps => BlockedApps(c),
        ConfigSettingTypes.PowerShellV2 => ([], null, null),
        _ => (null, "type", "Tipo de configuracao desconhecido"),
    };

    private static string DriveLetter(JsonObject c)
    {
        var letter = Text(c, "letter", 1, 2).TrimEnd(':').ToUpperInvariant();
        return letter.Length == 1 && letter[0] is >= 'D' and <= 'Z' ? letter : throw new SettingException("letter", "Escolha uma letra de D a Z");
    }

    private static string Unc(JsonObject c, string field)
    {
        var path = Text(c, field, 5, 260).TrimEnd('\\');
        return UncPath().IsMatch(path) ? path : throw new SettingException(field, "Use o caminho de rede, ex.: \\\\servidor\\pasta");
    }

    private static string? Optional(JsonObject c, string field, int max)
    {
        var value = c[field]?.GetValueKind() == JsonValueKind.String ? c[field]!.GetValue<string>().Trim() : string.Empty;
        if (value.Length > max || value.Any(char.IsControl))
        {
            throw new SettingException(field, $"Maximo de {max} caracteres");
        }
        return value.Length == 0 ? null : value;
    }

    private static List<string> Strings(JsonObject c, string field) =>
        (c[field] as JsonArray ?? []).Select(n => n?.GetValueKind() == JsonValueKind.String ? n.GetValue<string>().Trim() : string.Empty)
            .Where(v => v.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

    private static JsonArray Names(JsonObject c, string field, int maxCount, int maxLength, Regex pattern, string message)
    {
        var names = Strings(c, field);
        if (names.Count > maxCount || names.Any(n => n.Length > maxLength || !pattern.IsMatch(n)))
        {
            throw new SettingException(field, names.Count > maxCount ? $"No maximo {maxCount} itens" : message);
        }
        return new JsonArray(names.Select(n => (JsonNode)n).ToArray());
    }

    private static (JsonObject?, string?, string?) Flags(JsonObject c, string[] flags, string message)
    {
        var result = new JsonObject();
        foreach (var flag in flags)
        {
            result[flag] = Bool(c, flag, false);
        }
        return flags.Any(f => result[f]!.GetValue<bool>()) ? (result, null, null) : (null, flags[0], message);
    }

    private static (JsonObject?, string?, string?) PrinterSetting(JsonObject c)
    {
        var kind = OneOf(c, "kind", ["shared", "ip"], "shared");
        if (kind == "shared")
        {
            var path = Unc(c, "path");
            return (new JsonObject { ["kind"] = kind, ["path"] = path, ["name"] = path, ["isDefault"] = Bool(c, "isDefault", false) }, null, null);
        }
        var name = Text(c, "name", 1, 100);
        if (!PrinterName().IsMatch(name))
        {
            return (null, "name", "Use letras, numeros, espaco, ponto, hifen ou parenteses");
        }
        var address = Text(c, "address", 1, 253);
        if (Uri.CheckHostName(address) == UriHostNameType.Unknown)
        {
            return (null, "address", "Informe o IP ou o nome da impressora na rede");
        }
        var driver = Text(c, "driver", 1, 200);
        return (new JsonObject
        {
            ["kind"] = kind,
            ["name"] = name,
            ["address"] = address,
            ["driver"] = driver,
            ["isDefault"] = Bool(c, "isDefault", false),
        }, null, null);
    }

    private static (JsonObject?, string?, string?) BrowserItems(JsonObject c)
    {
        var browsers = Strings(c, "browsers").Where(b => b is "edge" or "chrome").Order(StringComparer.Ordinal).ToList();
        if (browsers.Count == 0)
        {
            return (null, "browsers", "Escolha o Edge, o Chrome ou os dois");
        }
        var bookmarks = new JsonArray();
        foreach (var node in (c["bookmarks"] as JsonArray ?? []).OfType<JsonObject>())
        {
            var name = node["name"]?.GetValueKind() == JsonValueKind.String ? node["name"]!.GetValue<string>().Trim() : string.Empty;
            var url = node["url"]?.GetValueKind() == JsonValueKind.String ? node["url"]!.GetValue<string>().Trim() : string.Empty;
            if (name.Length == 0 && url.Length == 0)
            {
                continue;
            }
            if (name.Length is 0 or > 100 || !Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https"))
            {
                return (null, "bookmarks", "Cada favorito precisa de nome e de endereco http:// ou https://");
            }
            bookmarks.Add(new JsonObject { ["name"] = name, ["url"] = uri.AbsoluteUri });
        }
        if (bookmarks.Count > 100)
        {
            return (null, "bookmarks", "No maximo 100 favoritos");
        }
        var forced = Strings(c, "forcedExtensions").Select(e => e.ToLowerInvariant()).ToList();
        var blocked = Strings(c, "blockedExtensions").Select(e => e == "*" ? e : e.ToLowerInvariant()).ToList();
        if (forced.Concat(blocked).Any(e => e != "*" && !ExtensionId().IsMatch(e)) || forced.Contains("*"))
        {
            return (null, forced.Any(e => !ExtensionId().IsMatch(e)) ? "forcedExtensions" : "blockedExtensions",
                "Use o id da extensao (32 letras de a a p, como aparece na loja); para bloquear todas, use *");
        }
        if (bookmarks.Count == 0 && forced.Count == 0 && blocked.Count == 0)
        {
            return (null, "bookmarks", "Defina favoritos ou extensoes");
        }
        return (new JsonObject
        {
            ["browsers"] = new JsonArray(browsers.Select(b => (JsonNode)b).ToArray()),
            ["folder"] = Optional(c, "folder", 60) ?? "Empresa",
            ["bookmarks"] = bookmarks,
            ["forcedExtensions"] = new JsonArray(forced.Select(e => (JsonNode)e).ToArray()),
            ["blockedExtensions"] = new JsonArray(blocked.Select(e => (JsonNode)e).ToArray()),
        }, null, null);
    }

    private static (JsonObject?, string?, string?) Regional(JsonObject c)
    {
        var language = Optional(c, "language", 20);
        var format = Optional(c, "format", 20);
        var keyboard = Optional(c, "keyboard", 13);
        if (language is not null && !LanguageTag().IsMatch(language))
        {
            return (null, "language", "Use o codigo do idioma, ex.: pt-BR");
        }
        if (format is not null && !LanguageTag().IsMatch(format))
        {
            return (null, "format", "Use o codigo do formato, ex.: pt-BR");
        }
        if (keyboard is not null && !InputTip().IsMatch(keyboard))
        {
            return (null, "keyboard", "Use o codigo do teclado do Windows, ex.: 0416:00010416 (ABNT2)");
        }
        int? geoId = c["geoId"] is null || c["geoId"]!.GetValueKind() == JsonValueKind.Null ? null : Int(c, "geoId", 1, 300000, null);
        if (language is null && format is null && keyboard is null && geoId is null)
        {
            return (null, "language", "Defina o idioma, o teclado, o formato ou o pais");
        }
        return (new JsonObject { ["language"] = language, ["keyboard"] = keyboard, ["format"] = format, ["geoId"] = geoId }, null, null);
    }

    private static (JsonObject?, string?, string?) DesktopIcons(JsonObject c)
    {
        var result = new JsonObject();
        foreach (var icon in DesktopIconNames)
        {
            var value = c[icon]?.GetValueKind() == JsonValueKind.String ? c[icon]!.GetValue<string>() : null;
            if (value is not null && !ShowHide.Contains(value))
            {
                return (null, icon, "Use show ou hide");
            }
            result[icon] = value;
        }
        return DesktopIconNames.Any(i => result[i] is not null) ? (result, null, null) : (null, DesktopIconNames[0], "Escolha ao menos um icone");
    }

    /// <summary>
    /// Conta de suporte com senha fixa: a senha nova vai para o cofre (passwordEncrypted) e muda passwordVersion, o que muda o estado
    /// desejado e faz a maquina receber a senha nova sozinha. Sem senha nova, mantem a anterior (copiada pelo endpoint).
    /// </summary>
    private static (JsonObject?, string?, string?) SupportAccount(JsonObject c, ConfigValidationContext context)
    {
        var name = Text(c, "name", 1, 20);
        if (!LocalUserName().IsMatch(name) || name.EndsWith('.'))
        {
            return (null, "name", "Use letras, numeros, espaco, ponto, hifen ou sublinhado (ate 20)");
        }
        var password = c["password"]?.GetValueKind() == JsonValueKind.String ? c["password"]!.GetValue<string>() : string.Empty;
        var stored = c["passwordEncrypted"]?.GetValueKind() == JsonValueKind.String ? c["passwordEncrypted"]!.GetValue<string>() : null;
        var version = c["passwordVersion"]?.GetValueKind() == JsonValueKind.String ? c["passwordVersion"]!.GetValue<string>() : null;
        var changedAt = c["passwordChangedAt"]?.GetValueKind() == JsonValueKind.String ? c["passwordChangedAt"]!.GetValue<string>() : null;
        if (password.Length > 0)
        {
            if (password.Length is < 8 or > 127)
            {
                return (null, "password", "A senha precisa de 8 a 127 caracteres");
            }
            if (context.Encrypt is null)
            {
                return (null, "password", "O cofre nao tem chave configurada (Vault:Key): a senha nao pode ser guardada");
            }
            stored = context.Encrypt(password);
            version = Guid.NewGuid().ToString("N");
            changedAt = context.Time.GetUtcNow().ToString("O", CultureInfo.InvariantCulture);
        }
        if (stored is null || version is null)
        {
            return (null, "password", "Informe a senha da conta");
        }
        return (new JsonObject
        {
            ["name"] = name,
            ["fullName"] = Optional(c, "fullName", 100),
            ["admin"] = Bool(c, "admin", true),
            ["hidden"] = Bool(c, "hidden", true),
            ["revoke"] = OneOf(c, "revoke", ["disable", "delete"], "disable"),
            ["passwordEncrypted"] = stored,
            ["passwordVersion"] = version,
            ["passwordChangedAt"] = changedAt,
        }, null, null);
    }

    private static (JsonObject?, string?, string?) BuiltinAccounts(JsonObject c)
    {
        var rename = Optional(c, "renameAdministrator", 20);
        if (rename is not null && !LocalUserName().IsMatch(rename))
        {
            return (null, "renameAdministrator", "Use letras, numeros, espaco, ponto, hifen ou sublinhado (ate 20)");
        }
        var result = new JsonObject
        {
            ["disableGuest"] = Bool(c, "disableGuest", false),
            ["disableAdministrator"] = Bool(c, "disableAdministrator", false),
            ["renameAdministrator"] = rename,
        };
        return result["disableGuest"]!.GetValue<bool>() || result["disableAdministrator"]!.GetValue<bool>() || rename is not null
            ? (result, null, null)
            : (null, "disableGuest", "Escolha ao menos uma opcao");
    }

    private static (JsonObject?, string?, string?) DefenderAdvanced(JsonObject c)
    {
        var groups = Strings(c, "asrGroups").Where(g => AsrGroups.Contains(g)).Order(StringComparer.Ordinal).ToList();
        var asrMode = OneOf(c, "asrMode", ["off", "audit", "block"], "off");
        var exclusions = Strings(c, "exclusions");
        if (exclusions.Count > 50 || exclusions.Any(e => e.Length > 260 || e.Any(char.IsControl) || !(e.Contains('\\') || e.StartsWith('%'))))
        {
            return (null, "exclusions", "Ate 50 caminhos completos, ex.: C:\\Sistemas\\Erp ou %ProgramData%\\Erp");
        }
        int? scanDay = c["scanDay"] is null || c["scanDay"]!.GetValueKind() == JsonValueKind.Null ? null : Int(c, "scanDay", 0, 7, null);
        var result = new JsonObject
        {
            ["controlledFolders"] = OneOf(c, "controlledFolders", OffAuditOn, "off"),
            ["networkProtection"] = OneOf(c, "networkProtection", OffAuditOn, "off"),
            ["asrMode"] = asrMode,
            ["asrGroups"] = new JsonArray(groups.Select(g => (JsonNode)g).ToArray()),
            ["scanDay"] = scanDay,
            ["scanHour"] = Int(c, "scanHour", 0, 23, 12),
            ["scanType"] = OneOf(c, "scanType", ["quick", "full"], "quick"),
            ["exclusions"] = new JsonArray(exclusions.Select(e => (JsonNode)e).ToArray()),
        };
        if (asrMode != "off" && groups.Count == 0)
        {
            return (null, "asrGroups", "Escolha os grupos de regras de reducao de ataque");
        }
        var any = result["controlledFolders"]!.GetValue<string>() != "off" || result["networkProtection"]!.GetValue<string>() != "off" ||
            asrMode != "off" || scanDay is not null || exclusions.Count > 0;
        return any ? (result, null, null) : (null, "controlledFolders", "Escolha ao menos uma protecao");
    }

    private static (JsonObject?, string?, string?) OfficeMacros(JsonObject c)
    {
        var result = new JsonObject
        {
            ["blockInternet"] = Bool(c, "blockInternet", true),
            ["level"] = OneOf(c, "level", ["default", "signed", "none"], "default"),
        };
        return result["blockInternet"]!.GetValue<bool>() || result["level"]!.GetValue<string>() != "default"
            ? (result, null, null)
            : (null, "blockInternet", "Escolha ao menos uma protecao");
    }

    private static (JsonObject?, string?, string?) BlockedApps(JsonObject c)
    {
        var names = Strings(c, "names");
        if (names.Count is 0 or > 100 || names.Any(n => n.Length > 100 || !ExeName().IsMatch(n)))
        {
            return (null, "names", "De 1 a 100 programas, pelo nome do arquivo (ex.: jogo.exe), sem pasta");
        }
        return (new JsonObject { ["names"] = new JsonArray(names.Select(n => (JsonNode)n.ToLowerInvariant()).ToArray()) }, null, null);
    }

    /// <summary>Tira da configuracao o que nao pode sair do servidor (senha cifrada); o resto vai para a tela.</summary>
    public static JsonObject ForDisplay(string type, JsonObject config)
    {
        var copy = (JsonObject)config.DeepClone();
        if (type == ConfigSettingTypes.SupportAccount)
        {
            copy.Remove("passwordEncrypted");
            copy.Remove("passwordVersion");
            copy["hasPassword"] = true;
        }
        return copy;
    }
}
