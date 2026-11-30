using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Cybereyes.Api.Infrastructure;
using Cybereyes.Api.Inventory;
using Cybereyes.Api.Tickets;
using Cybereyes.Core.Audit;
using Cybereyes.Core.Persistence;
using Cybereyes.Core.Rmm;
using Cybereyes.Core.Security;

namespace Cybereyes.Api.Rmm.ConfigPolicies;

public sealed record ConfigSettingInput([property: Required, StringLength(32)] string Type, [property: StringLength(64)] string? Id, JsonObject? Config);

public sealed record ConfigExceptionInput(int AgentId, [property: StringLength(10)] string? Until, [property: StringLength(200)] string? Reason);

public sealed record ConfigUserFilterInput([property: StringLength(16)] string? Mode, List<string>? Accounts, bool ExcludeAdmins);

public sealed record ConfigWindowInput(List<int>? Days, [property: StringLength(5)] string? Start, [property: StringLength(5)] string? End);

/// <summary>ClientId nulo = politica global (todos os clientes; so quem ve todos os clientes cria).</summary>
public sealed record SaveConfigPolicyRequest(
    int? ClientId,
    [property: Required, StringLength(200, MinimumLength = 1)] string Name,
    [property: StringLength(4000)] string? Description,
    bool Enabled,
    [property: StringLength(16)] string? Mode,
    [property: Range(0, 1000)] int Priority,
    [property: Required, StringLength(16)] string Target,
    [property: StringLength(16)] string? MachineType,
    [property: StringLength(16)] string? OsFilter,
    [property: StringLength(16)] string? Chassis,
    List<int>? SiteIds,
    List<int>? AgentIds,
    List<ConfigExceptionInput>? Exceptions,
    ConfigUserFilterInput? UserFilter,
    ConfigWindowInput? Window,
    bool AlertOnFailure,
    List<ConfigSettingInput>? Settings);

public sealed record CloneConfigPolicyRequest(int? ClientId, [property: Required, StringLength(200, MinimumLength = 1)] string Name);

public sealed record ConfigSettingDto(string Id, string Type, JsonObject Config);

public sealed record ConfigOptionSiteDto(int Id, string Name);

public sealed record ConfigOptionAgentDto(int Id, string Hostname, int SiteId, string SiteName, string ClientName, string Plat, string MonitoringType,
    bool Online);

/// <summary>Setores e maquinas do cliente (ou de todos, para a politica global), para escolher o alvo e as exceções.</summary>
public sealed record ConfigPolicyOptionsDto(IReadOnlyList<ConfigOptionSiteDto> Sites, IReadOnlyList<ConfigOptionAgentDto> Agents);

public sealed record ConfigFileDto(int Id, string FileName, string ContentType, long Size);

public sealed record ConfigExceptionDto(int AgentId, string Hostname, string? Until, string? Reason, bool Active);

public sealed record ConfigMachineCountsDto(int Total, int Ok, int Pending, int Partial, int Error, int Offline, int Unsupported, int Noncompliant,
    int Excepted);

public sealed record ConfigPolicySummaryDto(int Id, int? ClientId, string ClientName, string Name, string Description, bool Enabled, string Mode,
    int Priority, string Target, string MachineType, string OsFilter, string Chassis, int SiteCount, int AgentCount, int ExceptionCount, bool HasWindow,
    bool HasUserFilter, bool AlertOnFailure, IReadOnlyList<string> SettingTypes, ConfigMachineCountsDto Machines, DateTimeOffset UpdatedAt,
    string? UpdatedBy);

public sealed record ConfigPolicyDto(int Id, int? ClientId, string ClientName, string Name, string Description, bool Enabled, string Mode, int Priority,
    string Target, string MachineType, string OsFilter, string Chassis, IReadOnlyList<int> SiteIds, IReadOnlyList<int> AgentIds,
    IReadOnlyList<ConfigExceptionDto> Exceptions, JsonObject UserFilter, JsonObject? Window, bool AlertOnFailure, IReadOnlyList<ConfigSettingDto> Settings,
    IReadOnlyList<ConfigFileDto> Files, int Revision, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt, string? UpdatedBy);

public sealed record ConfigMachineSettingDto(string Key, string Type, string Status, string? Message, int? PolicyId, string? PolicyName);

/// <summary>Maquina no alvo de uma politica (ou com politicas, na visao do agente) e a situacao de cada configuracao.</summary>
public sealed record ConfigMachineDto(int AgentId, string Hostname, int ClientId, string ClientName, int SiteId, string SiteName, string MonitoringType,
    string Plat, bool Online, string Status, DateTimeOffset? LastAppliedAt, DateTimeOffset? LastAttemptAt, string? Error, string? Exception,
    IReadOnlyList<ConfigMachineSettingDto> Settings);

public sealed record ConfigClientComplianceDto(int ClientId, string ClientName, int Total, int Ok, int Noncompliant, int Partial, int Error, int Pending,
    int Offline);

/// <summary>Relatorio de conformidade: resumo por cliente e, com um cliente escolhido, as maquinas dele.</summary>
public sealed record ConfigComplianceDto(IReadOnlyList<ConfigClientComplianceDto> Clients, IReadOnlyList<ConfigMachineDto> Machines);

/// <summary>Politicas de configuracao (como GPO) por cliente ou globais, com alvo em setores e maquinas, e o download das imagens.</summary>
public static class ConfigPolicyEndpoints
{
    private const long MaxFileBytes = 10 * 1024 * 1024;
    private const string AllClients = "Todos os clientes";
    private static readonly string[] UserModes = ["all", "include", "exclude"];

    public static void MapConfigPolicyEndpoints(this IEndpointRouteBuilder app)
    {
        var view = Policies.Permission(Permissions.AgentsView);
        var manage = Policies.Permission(Permissions.PoliciesManage);
        var g = app.MapGroup("/api/config-policies").WithTags("Politicas de configuracao");
        g.MapGet("/", ListAsync).RequireAuthorization(view);
        g.MapGet("/options", OptionsAsync).RequireAuthorization(view);
        g.MapGet("/compliance", ComplianceAsync).RequireAuthorization(view);
        g.MapGet("/compliance.csv", ComplianceCsvAsync).RequireAuthorization(view);
        g.MapGet("/{id:int}", GetAsync).RequireAuthorization(view);
        g.MapGet("/{id:int}/machines", MachinesAsync).RequireAuthorization(view);
        g.MapPost("/", CreateAsync).RequireAuthorization(manage);
        g.MapPut("/{id:int}", UpdateAsync).RequireAuthorization(manage);
        g.MapDelete("/{id:int}", DeleteAsync).RequireAuthorization(manage);
        g.MapPost("/{id:int}/apply", ApplyNowAsync).RequireAuthorization(manage);
        g.MapPost("/{id:int}/clone", CloneAsync).RequireAuthorization(manage);
        g.MapPost("/files", UploadAsync).RequireAuthorization(manage).DisableAntiforgery();
        g.MapGet("/files/{fileId:int}", PreviewAsync).RequireAuthorization(view);

        app.MapGet("/api/agents/{id:int}/config-policies", AgentAsync).RequireAuthorization(view).WithTags("Politicas de configuracao");
        app.MapPost("/api/agents/{id:int}/config-policies/apply", AgentApplyAsync).RequireAuthorization(manage).WithTags("Politicas de configuracao");

        // A maquina baixa a imagem pelo script (sem login): o token e um segredo aleatorio por arquivo.
        app.MapGet("/api/policy-files/{token}", DownloadAsync).AllowAnonymous().ExcludeFromDescription();
    }

    private static async Task<IResult> ListAsync(int? clientId, CybereyesDbContext db, IConfiguration config, CancellationToken ct)
    {
        var planner = await ConfigPlanner.LoadAsync(db, config, clientId, ct);
        var clients = await db.Clients.AsNoTracking().ToDictionaryAsync(c => c.Id, c => c.Name, ct);
        var plans = planner.Agents.ToDictionary(a => a.Id, planner.PlanFor);
        var list = planner.Views.Where(v => v.Global || clients.ContainsKey(v.Policy.ClientId!.Value))
            .OrderBy(v => v.Global ? 0 : 1).ThenBy(v => ClientName(v.Policy, clients), StringComparer.CurrentCultureIgnoreCase)
            .ThenByDescending(v => v.Policy.Priority).ThenBy(v => v.Policy.Name)
            .Select(v =>
            {
                var p = v.Policy;
                return new ConfigPolicySummaryDto(p.Id, p.ClientId, ClientName(p, clients), p.Name, p.Description, p.Enabled, p.Mode, p.Priority, p.Target,
                    p.MachineType, p.OsFilter, p.Chassis, p.SiteIds.Count, p.AgentIds.Count, v.Exceptions.Count, v.Window is not null,
                    !ConfigTargeting.IsAllUsers(v.UserFilter), p.AlertOnFailure, v.Settings.Select(s => s.Type).Distinct().ToList(),
                    Counts(planner, plans, v), p.UpdatedAt, p.UpdatedBy);
            })
            .ToList();
        return TypedResults.Ok(list);
    }

    private static async Task<IResult> OptionsAsync(int? clientId, ClaimsPrincipal principal, CybereyesDbContext db, CancellationToken ct)
    {
        if (clientId is null && principal.VisibleClientIds() is not null)
        {
            return Problems.Forbidden("Politica global so para quem ve todos os clientes");
        }
        if (clientId is not null && !await db.Clients.AnyAsync(c => c.Id == clientId, ct))
        {
            return Problems.NotFound("Cliente");
        }
        var sites = clientId is null ? [] : await db.Sites.AsNoTracking().Where(s => s.ClientId == clientId).OrderBy(s => s.Name)
            .Select(s => new ConfigOptionSiteDto(s.Id, s.Name)).ToListAsync(ct);
        var agents = await db.Agents.AsNoTracking().Where(a => clientId == null || a.Site!.ClientId == clientId).OrderBy(a => a.Hostname)
            .Select(a => new ConfigOptionAgentDto(a.Id, a.Hostname, a.SiteId, a.Site!.Name, a.Site.Client!.Name, a.Plat, a.MonitoringType,
                a.Status == AgentStatus.Online))
            .ToListAsync(ct);
        return TypedResults.Ok(new ConfigPolicyOptionsDto(sites, agents));
    }

    private static async Task<IResult> GetAsync(int id, CybereyesDbContext db, CancellationToken ct)
    {
        var policy = await db.ConfigPolicies.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id, ct);
        return policy is null ? Problems.NotFound("Politica") : TypedResults.Ok(await ToDtoAsync(db, policy, ct));
    }

    private static async Task<IResult> MachinesAsync(int id, CybereyesDbContext db, IConfiguration config, CancellationToken ct)
    {
        var policy = await db.ConfigPolicies.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id, ct);
        if (policy is null)
        {
            return Problems.NotFound("Politica");
        }
        var planner = await ConfigPlanner.LoadAsync(db, config, policy.ClientId, ct);
        var view = planner.View(id)!;
        // Maquinas em exceção vigente aparecem, marcadas, e sem configuracoes.
        var noExceptions = view with { Exceptions = [] };
        var machines = planner.Agents.Where(a => ConfigTargeting.Applies(noExceptions, a.Target, planner.Today, evenIfDisabled: true))
            .OrderBy(a => a.ClientName, StringComparer.CurrentCultureIgnoreCase).ThenBy(a => a.Hostname, StringComparer.CurrentCultureIgnoreCase)
            .Select(a => ConfigTargeting.ActiveException(view, a.Id, planner.Today) is { } exception
                ? Excepted(a, exception)
                : Machine(planner, planner.PlanFor(a), id))
            .ToList();
        return TypedResults.Ok(machines);
    }

    private static async Task<IResult> AgentAsync(int id, CybereyesDbContext db, IConfiguration config, CancellationToken ct)
    {
        var clientId = await db.Agents.AsNoTracking().Where(a => a.Id == id).Select(a => (int?)a.Site!.ClientId).FirstOrDefaultAsync(ct);
        if (clientId is null)
        {
            return Problems.NotFound("Agente");
        }
        var planner = await ConfigPlanner.LoadAsync(db, config, clientId, ct);
        var agent = planner.Agents.First(a => a.Id == id);
        return TypedResults.Ok(Machine(planner, planner.PlanFor(agent), null));
    }

    private static async Task<IResult> AgentApplyAsync(int id, CybereyesDbContext db, ConfigPolicyReconciler reconciler, IAuditService audit,
        CancellationToken ct)
    {
        var agent = await db.Agents.AsNoTracking().Where(a => a.Id == id).Select(a => new { a.Id, a.Hostname, a.Plat }).FirstOrDefaultAsync(ct);
        if (agent is null)
        {
            return Problems.NotFound("Agente");
        }
        if (!string.Equals(agent.Plat, "windows", StringComparison.OrdinalIgnoreCase))
        {
            return Problems.Conflict("As politicas de configuracao valem so para Windows por enquanto");
        }
        await ForceAsync(db, [agent.Id], ct);
        reconciler.Wake();
        await audit.LogAsync("config-policy.apply", "agent", Id(id), $"{agent.Hostname}: aplicar as politicas de configuracao agora", cancellationToken: ct);
        return TypedResults.Accepted((string?)null);
    }

    private static async Task<IResult> CreateAsync(SaveConfigPolicyRequest r, ClaimsPrincipal principal, CybereyesDbContext db, Vault vault,
        ConfigPolicyReconciler reconciler, IAuditService audit, TimeProvider time, CancellationToken ct)
    {
        var policy = new ConfigPolicy { Name = r.Name.Trim(), ClientId = r.ClientId };
        if (await ApplyRequestAsync(policy, r, principal, db, vault, time, ct) is { } error)
        {
            return error;
        }
        policy.CreatedAt = policy.UpdatedAt = time.GetUtcNow();
        policy.UpdatedBy = await TicketEndpoints.ActorNameAsync(principal, db, ct);
        db.ConfigPolicies.Add(policy);
        await db.SaveChangesAsync(ct);
        reconciler.Wake();
        await audit.LogAsync("config-policy.create", "config-policy", Id(policy.Id),
            $"Politica de configuracao {policy.Name} criada ({ModeText(policy.Mode)})", cancellationToken: ct);
        return TypedResults.Created($"/api/config-policies/{policy.Id}", await ToDtoAsync(db, policy, ct));
    }

    private static async Task<IResult> UpdateAsync(int id, SaveConfigPolicyRequest r, ClaimsPrincipal principal, CybereyesDbContext db, Vault vault,
        ConfigPolicyReconciler reconciler, IAuditService audit, TimeProvider time, CancellationToken ct)
    {
        var policy = await db.ConfigPolicies.FirstOrDefaultAsync(p => p.Id == id, ct);
        if (policy is null)
        {
            return Problems.NotFound("Politica");
        }
        if (r.ClientId != policy.ClientId)
        {
            return Problems.Validation("clientId", "A politica nao muda de cliente: use Clonar para levar a outro cliente");
        }
        var modeBefore = policy.Mode;
        if (await ApplyRequestAsync(policy, r, principal, db, vault, time, ct) is { } error)
        {
            return error;
        }
        policy.Revision++;
        policy.UpdatedAt = time.GetUtcNow();
        policy.UpdatedBy = await TicketEndpoints.ActorNameAsync(principal, db, ct);
        await db.SaveChangesAsync(ct);
        reconciler.Wake();
        var detail = modeBefore != policy.Mode ? $", agora {ModeText(policy.Mode)}" : string.Empty;
        await audit.LogAsync("config-policy.update", "config-policy", Id(id),
            $"Politica de configuracao {policy.Name} alterada (revisao {policy.Revision}{detail})", cancellationToken: ct);
        return TypedResults.Ok(await ToDtoAsync(db, policy, ct));
    }

    private static async Task<IResult> DeleteAsync(int id, CybereyesDbContext db, ConfigPolicyReconciler reconciler, IAuditService audit,
        CancellationToken ct)
    {
        var policy = await db.ConfigPolicies.FirstOrDefaultAsync(p => p.Id == id, ct);
        if (policy is null)
        {
            return Problems.NotFound("Politica");
        }
        db.ConfigPolicies.Remove(policy);
        await db.SaveChangesAsync(ct);
        await RemoveUnusedFilesAsync(db, policy.ClientId, ct);
        reconciler.Wake();
        await audit.LogAsync("config-policy.delete", "config-policy", Id(id),
            $"Politica de configuracao {policy.Name} excluida (as configuracoes sao desfeitas nas maquinas)", cancellationToken: ct);
        return TypedResults.NoContent();
    }

    private static async Task<IResult> ApplyNowAsync(int id, CybereyesDbContext db, IConfiguration config, ConfigPolicyReconciler reconciler,
        IAuditService audit, CancellationToken ct)
    {
        var policy = await db.ConfigPolicies.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id, ct);
        if (policy is null)
        {
            return Problems.NotFound("Politica");
        }
        var planner = await ConfigPlanner.LoadAsync(db, config, policy.ClientId, ct);
        var view = planner.View(id)!;
        var targets = planner.Agents.Where(a => a.Windows && ConfigTargeting.Applies(view, a.Target, planner.Today)).Select(a => a.Id).ToList();
        await ForceAsync(db, targets, ct);
        reconciler.Wake();
        await audit.LogAsync("config-policy.apply", "config-policy", Id(id), $"Politica de configuracao {policy.Name}: aplicar agora em {targets.Count} maquina(s)",
            cancellationToken: ct);
        return TypedResults.Ok(new { machines = targets.Count });
    }

    /// <summary>
    /// Copia a politica para outro cliente (ou para global) com as mesmas configuracoes. Nasce no modo auditar, com alvo em todas as
    /// maquinas e sem exceções (setores e maquinas sao do cliente de origem). Imagens sao copiadas para o cliente novo.
    /// </summary>
    private static async Task<IResult> CloneAsync(int id, CloneConfigPolicyRequest r, ClaimsPrincipal principal, CybereyesDbContext db,
        ConfigPolicyReconciler reconciler, IAuditService audit, TimeProvider time, CancellationToken ct)
    {
        var source = await db.ConfigPolicies.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id, ct);
        if (source is null)
        {
            return Problems.NotFound("Politica");
        }
        if (r.ClientId is null ? principal.VisibleClientIds() is not null : !await db.Clients.AnyAsync(c => c.Id == r.ClientId, ct))
        {
            return Problems.Validation("clientId", r.ClientId is null ? "Politica global so para quem ve todos os clientes" : "Cliente nao encontrado");
        }
        var settings = ConfigSettings.Parse(source.Settings);
        if (source.ClientId != r.ClientId)
        {
            foreach (var setting in settings.Where(s => ConfigSettingTypes.WithFile.Contains(s.Type)))
            {
                var fileId = setting.Config["fileId"]?.GetValue<int>() ?? 0;
                if (await CopyFileAsync(db, fileId, r.ClientId, principal, ct) is { } copied)
                {
                    setting.Config["fileId"] = copied;
                }
            }
        }
        var now = time.GetUtcNow();
        var clone = new ConfigPolicy
        {
            ClientId = r.ClientId,
            Name = r.Name.Trim(),
            Description = source.Description,
            Enabled = source.Enabled,
            Mode = ConfigPolicyModes.Audit,
            Priority = source.Priority,
            Target = ConfigPolicyTargets.All,
            MachineType = source.MachineType,
            OsFilter = source.OsFilter,
            Chassis = source.Chassis,
            UserFilter = source.UserFilter,
            Window = source.Window,
            AlertOnFailure = source.AlertOnFailure,
            Settings = ConfigSettings.Serialize(settings.Select(s => s with { Id = Guid.NewGuid().ToString("N") })),
            CreatedAt = now,
            UpdatedAt = now,
            UpdatedBy = await TicketEndpoints.ActorNameAsync(principal, db, ct),
        };
        db.ConfigPolicies.Add(clone);
        await db.SaveChangesAsync(ct);
        reconciler.Wake();
        await audit.LogAsync("config-policy.clone", "config-policy", Id(clone.Id), $"Politica de configuracao {clone.Name} criada a partir de {source.Name}",
            cancellationToken: ct);
        return TypedResults.Created($"/api/config-policies/{clone.Id}", await ToDtoAsync(db, clone, ct));
    }

    private static async Task<IResult> ComplianceAsync(int? clientId, CybereyesDbContext db, IConfiguration config, CancellationToken ct)
    {
        var planner = await ConfigPlanner.LoadAsync(db, config, clientId, ct);
        var machines = planner.Agents.Where(a => a.Windows).Select(a => Machine(planner, planner.PlanFor(a), null))
            .Where(m => m.Status != ConfigStateStatus.None).ToList();
        var clients = machines.GroupBy(m => (m.ClientId, m.ClientName))
            .Select(g => new ConfigClientComplianceDto(g.Key.ClientId, g.Key.ClientName, g.Count(),
                g.Count(m => m.Status == ConfigStateStatus.Ok), g.Count(m => m.Status == ConfigStateStatus.Noncompliant),
                g.Count(m => m.Status == ConfigStateStatus.Partial), g.Count(m => m.Status == ConfigStateStatus.Error),
                g.Count(m => m.Status == ConfigStateStatus.Pending), g.Count(m => !m.Online)))
            .OrderBy(c => c.ClientName, StringComparer.CurrentCultureIgnoreCase).ToList();
        var detail = clientId is null ? [] : machines.OrderBy(m => m.Hostname, StringComparer.CurrentCultureIgnoreCase).ToList();
        return TypedResults.Ok(new ConfigComplianceDto(clients, detail));
    }

    /// <summary>Relatorio de conformidade em CSV (separado por ponto e virgula, para abrir no Excel em portugues): uma linha por configuracao.</summary>
    private static async Task<IResult> ComplianceCsvAsync(int? clientId, CybereyesDbContext db, IConfiguration config, CancellationToken ct)
    {
        var planner = await ConfigPlanner.LoadAsync(db, config, clientId, ct);
        var csv = new StringBuilder("Cliente;Setor;Maquina;Situacao da maquina;Ultima aplicacao;Configuracao;Politica;Situacao;Detalhe\r\n");
        foreach (var agent in planner.Agents.Where(a => a.Windows).OrderBy(a => a.ClientName).ThenBy(a => a.Hostname))
        {
            var machine = Machine(planner, planner.PlanFor(agent), null);
            if (machine.Status == ConfigStateStatus.None)
            {
                continue;
            }
            var last = machine.LastAppliedAt?.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) ?? string.Empty;
            foreach (var s in machine.Settings)
            {
                csv.AppendJoin(';', [Cell(machine.ClientName), Cell(machine.SiteName), Cell(machine.Hostname), machine.Status, last, s.Type,
                    Cell(s.PolicyName ?? string.Empty), s.Status, Cell(s.Message ?? string.Empty)]).Append("\r\n");
            }
        }
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv.ToString())).ToArray();
        return Results.File(bytes, "text/csv; charset=utf-8", $"conformidade-{DateTime.UtcNow:yyyyMMdd}.csv");
    }

    private static string Cell(string value) =>
        value.IndexOfAny([';', '"', '\r', '\n']) >= 0 ? $"\"{value.Replace("\"", "\"\"", StringComparison.Ordinal)}\"" : value;

    private static async Task<IResult> UploadAsync([FromForm] int? clientId, [FromForm] IFormFile? file, ClaimsPrincipal principal,
        CybereyesDbContext db, CancellationToken ct)
    {
        if (clientId is null ? principal.VisibleClientIds() is not null : !await db.Clients.AnyAsync(c => c.Id == clientId, ct))
        {
            return Problems.Validation("clientId", "Escolha o cliente da politica");
        }
        if (file is null || file.Length == 0)
        {
            return Problems.Validation("file", "Envie uma imagem");
        }
        if (file.Length > MaxFileBytes)
        {
            return Problems.Create(StatusCodes.Status413PayloadTooLarge, "Imagem maior que 10 MB", ErrorCodes.Validation);
        }
        using var buffer = new MemoryStream((int)file.Length);
        await file.CopyToAsync(buffer, ct);
        var content = buffer.ToArray();
        var type = Attachments.DetectImage(content);
        if (type is not ("image/png" or "image/jpeg"))
        {
            return Problems.Validation("file", "Use uma imagem PNG ou JPEG");
        }
        var stored = await StoreFileAsync(db, clientId, Path.GetFileName(file.FileName), type, content, principal, ct);
        return TypedResults.Created($"/api/config-policies/files/{stored.Id}", new ConfigFileDto(stored.Id, stored.FileName, stored.ContentType, stored.Size));
    }

    private static async Task<ConfigPolicyFile> StoreFileAsync(CybereyesDbContext db, int? clientId, string? name, string contentType, byte[] content,
        ClaimsPrincipal principal, CancellationToken ct)
    {
        var stored = new ConfigPolicyFile
        {
            ClientId = clientId,
            Token = Convert.ToHexString(RandomNumberGenerator.GetBytes(24)).ToLowerInvariant(),
            FileName = string.IsNullOrWhiteSpace(name) ? "imagem" : name[..Math.Min(name.Length, 255)],
            ContentType = contentType,
            Sha256 = Convert.ToHexString(SHA256.HashData(content)),
            Size = content.Length,
            UploadedBy = await TicketEndpoints.ActorNameAsync(principal, db, ct),
        };
        db.ConfigPolicyFiles.Add(stored);
        await db.SaveChangesAsync(ct);
        db.ConfigPolicyFileData.Add(new ConfigPolicyFileData { FileId = stored.Id, Content = content });
        await db.SaveChangesAsync(ct);
        return stored;
    }

    private static async Task<int?> CopyFileAsync(CybereyesDbContext db, int fileId, int? clientId, ClaimsPrincipal principal, CancellationToken ct)
    {
        var file = await db.ConfigPolicyFiles.AsNoTracking().FirstOrDefaultAsync(f => f.Id == fileId, ct);
        var content = file is null ? null : await db.ConfigPolicyFileData.AsNoTracking().Where(d => d.FileId == fileId).Select(d => d.Content).FirstOrDefaultAsync(ct);
        return file is null || content is null ? null : (await StoreFileAsync(db, clientId, file.FileName, file.ContentType, content, principal, ct)).Id;
    }

    private static async Task<IResult> PreviewAsync(int fileId, CybereyesDbContext db, CancellationToken ct)
    {
        var file = await db.ConfigPolicyFiles.AsNoTracking().FirstOrDefaultAsync(f => f.Id == fileId, ct);
        var content = file is null ? null : await db.ConfigPolicyFileData.AsNoTracking().Where(d => d.FileId == fileId).Select(d => d.Content).FirstOrDefaultAsync(ct);
        return file is null || content is null ? Problems.NotFound("Imagem") : Results.File(content, file.ContentType);
    }

    private static async Task<IResult> DownloadAsync(string token, CybereyesDbContext db, CancellationToken ct)
    {
        if (token.Length != 48)
        {
            return Results.NotFound();
        }
        var file = await db.ConfigPolicyFiles.IgnoreQueryFilters().AsNoTracking().FirstOrDefaultAsync(f => f.Token == token, ct);
        var content = file is null ? null : await db.ConfigPolicyFileData.AsNoTracking().Where(d => d.FileId == file.Id).Select(d => d.Content).FirstOrDefaultAsync(ct);
        return file is null || content is null ? Results.NotFound() : Results.File(content, file.ContentType, file.FileName);
    }

    /// <summary>Valida o pedido e copia para a politica. Setores, maquinas e imagens tem de ser do cliente; politica global so para quem ve todos.</summary>
    private static async Task<IResult?> ApplyRequestAsync(ConfigPolicy policy, SaveConfigPolicyRequest r, ClaimsPrincipal principal, CybereyesDbContext db,
        Vault vault, TimeProvider time, CancellationToken ct)
    {
        var global = r.ClientId is null;
        if (global && principal.VisibleClientIds() is not null)
        {
            return Problems.Validation("clientId", "Politica global so para quem ve todos os clientes");
        }
        if (!global && !await db.Clients.AnyAsync(c => c.Id == r.ClientId, ct))
        {
            return Problems.Validation("clientId", "Cliente nao encontrado");
        }
        var mode = r.Mode ?? ConfigPolicyModes.Audit;
        if (mode is not (ConfigPolicyModes.Audit or ConfigPolicyModes.Enforce))
        {
            return Problems.Validation("mode", "Modo invalido");
        }
        if (r.Target is not (ConfigPolicyTargets.All or ConfigPolicyTargets.Selection) || (global && r.Target != ConfigPolicyTargets.All))
        {
            return Problems.Validation("target", global ? "A politica global vale para todas as maquinas (use as exceções e os filtros)" : "Alvo invalido");
        }
        var machineType = r.MachineType ?? ConfigPolicyMachineTypes.All;
        if (machineType is not (ConfigPolicyMachineTypes.All or ConfigPolicyMachineTypes.Workstation or ConfigPolicyMachineTypes.Server))
        {
            return Problems.Validation("machineType", "Tipo de maquina invalido");
        }
        var osFilter = r.OsFilter ?? ConfigOsFilters.All;
        if (osFilter is not (ConfigOsFilters.All or ConfigOsFilters.Windows10 or ConfigOsFilters.Windows11 or ConfigOsFilters.Server))
        {
            return Problems.Validation("osFilter", "Filtro de sistema invalido");
        }
        var chassis = r.Chassis ?? ConfigChassisFilters.All;
        if (chassis is not (ConfigChassisFilters.All or ConfigChassisFilters.Laptop or ConfigChassisFilters.Desktop))
        {
            return Problems.Validation("chassis", "Filtro de equipamento invalido");
        }
        var siteIds = (r.SiteIds ?? []).Distinct().ToList();
        var agentIds = (r.AgentIds ?? []).Distinct().ToList();
        var exceptions = (r.Exceptions ?? []).GroupBy(e => e.AgentId).Select(g => g.Last()).ToList();
        if (exceptions.Count > 500)
        {
            return Problems.Validation("exceptions", "No maximo 500 exceções");
        }
        if (siteIds.Count > 0 && (global || await db.Sites.CountAsync(s => siteIds.Contains(s.Id) && s.ClientId == r.ClientId, ct) != siteIds.Count))
        {
            return Problems.Validation("siteIds", "Escolha setores do cliente da politica");
        }
        var allAgents = agentIds.Concat(exceptions.Select(e => e.AgentId)).Distinct().ToList();
        if (allAgents.Count > 0 && await db.Agents.CountAsync(a => allAgents.Contains(a.Id) && (global || a.Site!.ClientId == r.ClientId), ct) != allAgents.Count)
        {
            return Problems.Validation("agentIds", "Escolha maquinas do cliente da politica");
        }
        if (r.Target == ConfigPolicyTargets.Selection && siteIds.Count == 0 && agentIds.Count == 0)
        {
            return Problems.Validation("siteIds", "Escolha ao menos um setor ou uma maquina");
        }
        var exceptionArray = new JsonArray();
        for (var i = 0; i < exceptions.Count; i++)
        {
            var e = exceptions[i];
            string? until = null;
            if (!string.IsNullOrWhiteSpace(e.Until))
            {
                if (!DateOnly.TryParseExact(e.Until, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
                {
                    return Problems.Validation($"exceptions[{i}].until", "Data invalida");
                }
                until = date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            }
            exceptionArray.Add(new JsonObject { ["agentId"] = e.AgentId, ["until"] = until, ["reason"] = e.Reason?.Trim() is { Length: > 0 } reason ? reason : null });
        }
        var userMode = r.UserFilter?.Mode ?? "all";
        var accounts = (r.UserFilter?.Accounts ?? []).Select(a => a.Trim()).Where(a => a.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        if (!UserModes.Contains(userMode) || accounts.Count > 100 || accounts.Any(a => a.Length > 256 || a.Any(char.IsControl)))
        {
            return Problems.Validation("userFilter", "Filtro de usuarios invalido (ate 100 contas)");
        }
        if (userMode != "all" && accounts.Count == 0)
        {
            return Problems.Validation("userFilter", "Informe as contas do filtro de usuarios");
        }
        string? window = null;
        if (r.Window is { } w)
        {
            var days = (w.Days ?? []).Distinct().Order().ToList();
            if (days.Count == 0 || days.Any(d => d is < 0 or > 6) || !TimeOnly.TryParseExact(w.Start ?? string.Empty, "HH:mm", out var start) ||
                !TimeOnly.TryParseExact(w.End ?? string.Empty, "HH:mm", out var end) || start == end)
            {
                return Problems.Validation("window", "Janela invalida: escolha os dias e o horario de inicio e de fim (HH:mm)");
            }
            window = new JsonObject
            {
                ["days"] = new JsonArray(days.Select(d => (JsonNode)d).ToArray()),
                ["start"] = start.ToString("HH:mm", CultureInfo.InvariantCulture),
                ["end"] = end.ToString("HH:mm", CultureInfo.InvariantCulture),
            }.ToJsonString();
        }

        var inputs = r.Settings ?? [];
        if (inputs.Count > ConfigSettings.MaxSettingsPerPolicy)
        {
            return Problems.Validation("settings", $"No maximo {ConfigSettings.MaxSettingsPerPolicy} configuracoes por politica");
        }
        var fileIds = await db.ConfigPolicyFiles.AsNoTracking().Where(f => f.ClientId == r.ClientId).Select(f => f.Id).ToListAsync(ct);
        var previous = ConfigSettings.Parse(policy.Settings).ToDictionary(s => s.Id, StringComparer.Ordinal);
        var context = new ConfigValidationContext(fileIds.Contains, vault.Enabled ? vault.Encrypt : null, time);
        var settings = new List<ConfigSetting>();
        var keys = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < inputs.Count; i++)
        {
            var input = inputs[i];
            var config = (JsonObject?)input.Config?.DeepClone() ?? [];
            // Senha da conta de suporte: sem senha nova, fica a guardada (a tela nunca recebe a senha nem a cifra).
            config.Remove("passwordEncrypted");
            config.Remove("passwordVersion");
            config.Remove("passwordChangedAt");
            if (input.Type == ConfigSettingTypes.SupportAccount && input.Id is not null && previous.TryGetValue(input.Id, out var old) &&
                old.Type == ConfigSettingTypes.SupportAccount)
            {
                foreach (var secretField in new[] { "passwordEncrypted", "passwordVersion", "passwordChangedAt" })
                {
                    config[secretField] = old.Config[secretField]?.DeepClone();
                }
            }
            var (normalized, field, message) = ConfigSettings.Validate(input.Type, config, context);
            if (normalized is null)
            {
                return Problems.Validation($"settings[{i}].{field}", message ?? "Configuracao invalida");
            }
            if (!keys.Add(ConfigSettings.KeyOf(input.Type, normalized)))
            {
                return Problems.Validation($"settings[{i}].type", "Esta configuracao ja esta na politica");
            }
            settings.Add(new ConfigSetting(string.IsNullOrWhiteSpace(input.Id) ? Guid.NewGuid().ToString("N") : input.Id, input.Type, normalized));
        }

        policy.Name = r.Name.Trim();
        policy.Description = r.Description?.Trim() ?? string.Empty;
        policy.Enabled = r.Enabled;
        policy.Mode = mode;
        policy.Priority = r.Priority;
        policy.Target = r.Target;
        policy.MachineType = machineType;
        policy.OsFilter = osFilter;
        policy.Chassis = chassis;
        policy.SiteIds = r.Target == ConfigPolicyTargets.Selection ? siteIds : [];
        policy.AgentIds = r.Target == ConfigPolicyTargets.Selection ? agentIds : [];
        policy.Exceptions = exceptionArray.ToJsonString();
        policy.UserFilter = new JsonObject
        {
            ["mode"] = userMode,
            ["accounts"] = new JsonArray(accounts.Select(a => (JsonNode)a).ToArray()),
            ["excludeAdmins"] = r.UserFilter?.ExcludeAdmins ?? false,
        }.ToJsonString();
        policy.Window = window;
        policy.AlertOnFailure = r.AlertOnFailure;
        policy.Settings = ConfigSettings.Serialize(settings);
        return null;
    }

    private static async Task ForceAsync(CybereyesDbContext db, List<int> agentIds, CancellationToken ct)
    {
        if (agentIds.Count == 0)
        {
            return;
        }
        var existing = await db.AgentConfigStates.Where(s => agentIds.Contains(s.AgentId)).Select(s => s.AgentId).ToListAsync(ct);
        foreach (var id in agentIds.Except(existing))
        {
            db.AgentConfigStates.Add(new AgentConfigState { AgentId = id, ForceApply = true });
        }
        await db.SaveChangesAsync(ct);
        await db.AgentConfigStates.Where(s => agentIds.Contains(s.AgentId)).ExecuteUpdateAsync(s => s.SetProperty(x => x.ForceApply, true), ct);
    }

    /// <summary>Apaga as imagens do cliente que nenhuma politica usa (enviadas ha mais de um dia, para nao pegar uma politica em edicao).</summary>
    private static async Task RemoveUnusedFilesAsync(CybereyesDbContext db, int? clientId, CancellationToken ct)
    {
        var used = (await db.ConfigPolicies.AsNoTracking().Where(p => p.ClientId == clientId).Select(p => p.Settings).ToListAsync(ct))
            .SelectMany(ConfigSettings.Parse).Where(s => ConfigSettingTypes.WithFile.Contains(s.Type))
            .Select(s => s.Config["fileId"]?.GetValue<int>() ?? 0).ToHashSet();
        var limit = DateTimeOffset.UtcNow.AddDays(-1);
        var unused = await db.ConfigPolicyFiles.Where(f => f.ClientId == clientId && f.CreatedAt < limit).Select(f => f.Id).ToListAsync(ct);
        unused = unused.Where(id => !used.Contains(id)).ToList();
        if (unused.Count > 0)
        {
            await db.ConfigPolicyFiles.Where(f => unused.Contains(f.Id)).ExecuteDeleteAsync(ct);
        }
    }

    private static ConfigMachineCountsDto Counts(ConfigPlanner planner, Dictionary<int, AgentPlan> plans, PolicyView view)
    {
        int total = 0, ok = 0, pending = 0, partial = 0, error = 0, offline = 0, unsupported = 0, noncompliant = 0, excepted = 0;
        var noExceptions = view with { Exceptions = [] };
        foreach (var agent in planner.Agents.Where(a => ConfigTargeting.Applies(noExceptions, a.Target, planner.Today, evenIfDisabled: true)))
        {
            total++;
            if (ConfigTargeting.ActiveException(view, agent.Id, planner.Today) is not null)
            {
                excepted++;
                continue;
            }
            if (!agent.Windows)
            {
                unsupported++;
                continue;
            }
            if (!agent.Online)
            {
                offline++;
            }
            switch (planner.StatusOf(plans[agent.Id]))
            {
                case ConfigStateStatus.Ok:
                    ok++;
                    break;
                case ConfigStateStatus.Noncompliant:
                    noncompliant++;
                    break;
                case ConfigStateStatus.Partial:
                    partial++;
                    break;
                case ConfigStateStatus.Error:
                    error++;
                    break;
                default:
                    pending++;
                    break;
            }
        }
        return new ConfigMachineCountsDto(total, ok, pending, partial, error, offline, unsupported, noncompliant, excepted);
    }

    private static ConfigMachineDto Excepted(PlannerAgent agent, ConfigExemption exception)
    {
        var until = exception.Until is { } date ? $"até {date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)}" : "sem prazo";
        var text = string.IsNullOrWhiteSpace(exception.Reason) ? $"Exceção {until}" : $"Exceção {until}: {exception.Reason}";
        return new ConfigMachineDto(agent.Id, agent.Hostname, agent.ClientId, agent.ClientName, agent.SiteId, agent.SiteName, agent.MonitoringType,
            agent.Plat, agent.Online, "excepted", null, null, null, text, []);
    }

    /// <summary>Situacao da maquina e de cada configuracao (so as da politica informada, ou todas na visao do agente).</summary>
    private static ConfigMachineDto Machine(ConfigPlanner planner, AgentPlan plan, int? policyId)
    {
        var agent = plan.Agent;
        planner.States.TryGetValue(agent.Id, out var state);
        var status = agent.Windows ? planner.StatusOf(plan) : ConfigItemStatus.Unsupported;
        var current = state is not null && state.DesiredHash == plan.Hash;
        var results = planner.ResultsOf(agent.Id).ToDictionary(r => r.Key, StringComparer.Ordinal);
        var waiting = plan.Waiting.Select(w => w.Key).ToHashSet(StringComparer.Ordinal);
        var settings = new List<ConfigMachineSettingDto>();
        foreach (var e in plan.Effective.Where(e => policyId is null || e.PolicyId == policyId))
        {
            if (waiting.Contains(e.Key))
            {
                settings.Add(new ConfigMachineSettingDto(e.Key, e.Type, ConfigItemStatus.Waiting, "Aguardando a janela de horario da politica", e.PolicyId,
                    e.PolicyName));
                continue;
            }
            var result = current ? results.GetValueOrDefault(e.Key) : null;
            settings.Add(new ConfigMachineSettingDto(e.Key, e.Type, result?.Status ?? ConfigItemStatus.Pending, result?.Message, e.PolicyId, e.PolicyName));
        }
        foreach (var o in plan.Overridden.Where(o => policyId is null || o.Setting.PolicyId == policyId))
        {
            settings.Add(new ConfigMachineSettingDto(o.Setting.Key, o.Setting.Type, ConfigItemStatus.Overridden,
                $"Vale a politica {o.WinnerPolicyName} (maior prioridade)", o.WinnerPolicyId, o.WinnerPolicyName));
        }
        return new ConfigMachineDto(agent.Id, agent.Hostname, agent.ClientId, agent.ClientName, agent.SiteId, agent.SiteName, agent.MonitoringType,
            agent.Plat, agent.Online, status, state?.LastAppliedAt, state?.LastAttemptAt, state?.Error, null, settings);
    }

    private static async Task<ConfigPolicyDto> ToDtoAsync(CybereyesDbContext db, ConfigPolicy p, CancellationToken ct)
    {
        var view = PolicyView.From(p);
        var fileIds = view.Settings.Where(s => ConfigSettingTypes.WithFile.Contains(s.Type)).Select(s => s.Config["fileId"]?.GetValue<int>() ?? 0).ToList();
        var files = await db.ConfigPolicyFiles.AsNoTracking().Where(f => fileIds.Contains(f.Id))
            .Select(f => new ConfigFileDto(f.Id, f.FileName, f.ContentType, f.Size)).ToListAsync(ct);
        var clientName = p.ClientId is null ? AllClients
            : await db.Clients.AsNoTracking().Where(c => c.Id == p.ClientId).Select(c => c.Name).FirstOrDefaultAsync(ct) ?? string.Empty;
        var exceptionIds = view.Exceptions.Select(e => e.AgentId).ToList();
        var hostnames = await db.Agents.AsNoTracking().Where(a => exceptionIds.Contains(a.Id)).ToDictionaryAsync(a => a.Id, a => a.Hostname, ct);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var exceptions = view.Exceptions.Select(e => new ConfigExceptionDto(e.AgentId, hostnames.GetValueOrDefault(e.AgentId) ?? $"#{e.AgentId}",
            e.Until?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), e.Reason, e.Until is null || e.Until >= today)).ToList();
        return new ConfigPolicyDto(p.Id, p.ClientId, clientName, p.Name, p.Description, p.Enabled, p.Mode, p.Priority, p.Target, p.MachineType, p.OsFilter,
            p.Chassis, p.SiteIds, p.AgentIds, exceptions, view.UserFilter, p.Window is null ? null : JsonNode.Parse(p.Window) as JsonObject, p.AlertOnFailure,
            view.Settings.Select(s => new ConfigSettingDto(s.Id, s.Type, ConfigSettings.ForDisplay(s.Type, s.Config))).ToList(), files, p.Revision,
            p.CreatedAt, p.UpdatedAt, p.UpdatedBy);
    }

    private static string ClientName(ConfigPolicy p, Dictionary<int, string> clients) =>
        p.ClientId is { } id ? clients.GetValueOrDefault(id) ?? string.Empty : AllClients;

    private static string ModeText(string mode) => mode == ConfigPolicyModes.Audit ? "so auditar" : "aplicar";

    private static string Id(int id) => id.ToString(CultureInfo.InvariantCulture);
}
