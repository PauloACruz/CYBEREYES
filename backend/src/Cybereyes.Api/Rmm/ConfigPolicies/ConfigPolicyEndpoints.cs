using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Cybereyes.Api.Infrastructure;
using Cybereyes.Api.Tickets;
using Cybereyes.Core.Audit;
using Cybereyes.Core.Persistence;
using Cybereyes.Core.Rmm;
using Cybereyes.Core.Security;

namespace Cybereyes.Api.Rmm.ConfigPolicies;

public sealed record ConfigSettingInput([property: Required, StringLength(32)] string Type, [property: StringLength(64)] string? Id, JsonObject? Config);

public sealed record SaveConfigPolicyRequest(
    int ClientId,
    [property: Required, StringLength(200, MinimumLength = 1)] string Name,
    [property: StringLength(4000)] string? Description,
    bool Enabled,
    [property: Range(0, 1000)] int Priority,
    [property: Required, StringLength(16)] string Target,
    [property: StringLength(16)] string? MachineType,
    List<int>? SiteIds,
    List<int>? AgentIds,
    List<int>? ExcludedAgentIds,
    List<ConfigSettingInput>? Settings);

public sealed record ConfigSettingDto(string Id, string Type, JsonObject Config);

public sealed record ConfigOptionSiteDto(int Id, string Name);

public sealed record ConfigOptionAgentDto(int Id, string Hostname, int SiteId, string SiteName, string Plat, string MonitoringType, bool Online);

/// <summary>Setores e maquinas do cliente, para escolher o alvo da politica.</summary>
public sealed record ConfigPolicyOptionsDto(IReadOnlyList<ConfigOptionSiteDto> Sites, IReadOnlyList<ConfigOptionAgentDto> Agents);

public sealed record ConfigFileDto(int Id, string FileName, string ContentType, long Size);

public sealed record ConfigMachineCountsDto(int Total, int Ok, int Pending, int Partial, int Error, int Offline, int Unsupported);

public sealed record ConfigPolicySummaryDto(int Id, int ClientId, string ClientName, string Name, string Description, bool Enabled, int Priority,
    string Target, string MachineType, int SiteCount, int AgentCount, int ExcludedCount, IReadOnlyList<string> SettingTypes,
    ConfigMachineCountsDto Machines, DateTimeOffset UpdatedAt, string? UpdatedBy);

public sealed record ConfigPolicyDto(int Id, int ClientId, string ClientName, string Name, string Description, bool Enabled, int Priority,
    string Target, string MachineType, IReadOnlyList<int> SiteIds, IReadOnlyList<int> AgentIds, IReadOnlyList<int> ExcludedAgentIds,
    IReadOnlyList<ConfigSettingDto> Settings, IReadOnlyList<ConfigFileDto> Files, int Revision, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt,
    string? UpdatedBy);

public sealed record ConfigMachineSettingDto(string Key, string Type, string Status, string? Message, int? PolicyId, string? PolicyName);

/// <summary>Maquina no alvo de uma politica (ou com politicas, na visao do agente) e a situacao de cada configuracao.</summary>
public sealed record ConfigMachineDto(int AgentId, string Hostname, int SiteId, string SiteName, string MonitoringType, string Plat, bool Online,
    string Status, DateTimeOffset? LastAppliedAt, DateTimeOffset? LastAttemptAt, string? Error, IReadOnlyList<ConfigMachineSettingDto> Settings);

/// <summary>Politicas de configuracao (como GPO) por cliente, com alvo em setores e maquinas, e o download das imagens pelas maquinas.</summary>
public static class ConfigPolicyEndpoints
{
    private const long MaxFileBytes = 10 * 1024 * 1024;

    public static void MapConfigPolicyEndpoints(this IEndpointRouteBuilder app)
    {
        var view = Policies.Permission(Permissions.AgentsView);
        var manage = Policies.Permission(Permissions.PoliciesManage);
        var g = app.MapGroup("/api/config-policies").WithTags("Politicas de configuracao");
        g.MapGet("/", ListAsync).RequireAuthorization(view);
        g.MapGet("/options", OptionsAsync).RequireAuthorization(view);
        g.MapGet("/{id:int}", GetAsync).RequireAuthorization(view);
        g.MapGet("/{id:int}/machines", MachinesAsync).RequireAuthorization(view);
        g.MapPost("/", CreateAsync).RequireAuthorization(manage);
        g.MapPut("/{id:int}", UpdateAsync).RequireAuthorization(manage);
        g.MapDelete("/{id:int}", DeleteAsync).RequireAuthorization(manage);
        g.MapPost("/{id:int}/apply", ApplyNowAsync).RequireAuthorization(manage);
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
        var list = planner.Policies.Where(p => clients.ContainsKey(p.ClientId))
            .OrderBy(p => clients[p.ClientId], StringComparer.CurrentCultureIgnoreCase).ThenByDescending(p => p.Priority).ThenBy(p => p.Name)
            .Select(p => new ConfigPolicySummaryDto(p.Id, p.ClientId, clients[p.ClientId], p.Name, p.Description, p.Enabled, p.Priority, p.Target,
                p.MachineType, p.SiteIds.Count, p.AgentIds.Count, p.ExcludedAgentIds.Count,
                ConfigSettings.Parse(p.Settings).Select(s => s.Type).Distinct().ToList(), Counts(planner, plans, p), p.UpdatedAt, p.UpdatedBy))
            .ToList();
        return TypedResults.Ok(list);
    }

    private static async Task<IResult> OptionsAsync(int clientId, CybereyesDbContext db, CancellationToken ct)
    {
        if (!await db.Clients.AnyAsync(c => c.Id == clientId, ct))
        {
            return Problems.NotFound("Cliente");
        }
        var sites = await db.Sites.AsNoTracking().Where(s => s.ClientId == clientId).OrderBy(s => s.Name)
            .Select(s => new ConfigOptionSiteDto(s.Id, s.Name)).ToListAsync(ct);
        var agents = await db.Agents.AsNoTracking().Where(a => a.Site!.ClientId == clientId).OrderBy(a => a.Hostname)
            .Select(a => new ConfigOptionAgentDto(a.Id, a.Hostname, a.SiteId, a.Site!.Name, a.Plat, a.MonitoringType, a.Status == AgentStatus.Online))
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
        var machines = planner.Agents.Where(a => a.ClientId == policy.ClientId && ConfigSettings.Applies(policy, a.Target, evenIfDisabled: true))
            .OrderBy(a => a.Hostname, StringComparer.CurrentCultureIgnoreCase)
            .Select(a => Machine(planner, planner.PlanFor(a), policy.Id))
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

    private static async Task<IResult> CreateAsync(SaveConfigPolicyRequest r, ClaimsPrincipal principal, CybereyesDbContext db,
        ConfigPolicyReconciler reconciler, IAuditService audit, TimeProvider time, CancellationToken ct)
    {
        var policy = new ConfigPolicy { Name = r.Name.Trim(), ClientId = r.ClientId };
        if (await ApplyRequestAsync(policy, r, db, ct) is { } error)
        {
            return error;
        }
        policy.CreatedAt = policy.UpdatedAt = time.GetUtcNow();
        policy.UpdatedBy = await TicketEndpoints.ActorNameAsync(principal, db, ct);
        db.ConfigPolicies.Add(policy);
        await db.SaveChangesAsync(ct);
        reconciler.Wake();
        await audit.LogAsync("config-policy.create", "config-policy", Id(policy.Id), $"Politica de configuracao {policy.Name} criada", cancellationToken: ct);
        return TypedResults.Created($"/api/config-policies/{policy.Id}", await ToDtoAsync(db, policy, ct));
    }

    private static async Task<IResult> UpdateAsync(int id, SaveConfigPolicyRequest r, ClaimsPrincipal principal, CybereyesDbContext db,
        ConfigPolicyReconciler reconciler, IAuditService audit, TimeProvider time, CancellationToken ct)
    {
        var policy = await db.ConfigPolicies.FirstOrDefaultAsync(p => p.Id == id, ct);
        if (policy is null)
        {
            return Problems.NotFound("Politica");
        }
        if (r.ClientId != policy.ClientId)
        {
            return Problems.Validation("clientId", "A politica nao muda de cliente: crie outra no cliente desejado");
        }
        if (await ApplyRequestAsync(policy, r, db, ct) is { } error)
        {
            return error;
        }
        policy.Revision++;
        policy.UpdatedAt = time.GetUtcNow();
        policy.UpdatedBy = await TicketEndpoints.ActorNameAsync(principal, db, ct);
        await db.SaveChangesAsync(ct);
        reconciler.Wake();
        await audit.LogAsync("config-policy.update", "config-policy", Id(id), $"Politica de configuracao {policy.Name} alterada (revisao {policy.Revision})",
            cancellationToken: ct);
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
        var targets = planner.Agents.Where(a => a.Windows && ConfigSettings.Applies(policy, a.Target)).Select(a => a.Id).ToList();
        await ForceAsync(db, targets, ct);
        reconciler.Wake();
        await audit.LogAsync("config-policy.apply", "config-policy", Id(id), $"Politica de configuracao {policy.Name}: aplicar agora em {targets.Count} maquina(s)",
            cancellationToken: ct);
        return TypedResults.Ok(new { machines = targets.Count });
    }

    private static async Task<IResult> UploadAsync([FromForm] int? clientId, [FromForm] IFormFile? file, ClaimsPrincipal principal,
        CybereyesDbContext db, CancellationToken ct)
    {
        if (clientId is null || !await db.Clients.AnyAsync(c => c.Id == clientId, ct))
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
        var name = Path.GetFileName(file.FileName);
        var stored = new ConfigPolicyFile
        {
            ClientId = clientId.Value,
            Token = Convert.ToHexString(RandomNumberGenerator.GetBytes(24)).ToLowerInvariant(),
            FileName = string.IsNullOrWhiteSpace(name) ? "imagem" : name[..Math.Min(name.Length, 255)],
            ContentType = type,
            Sha256 = Convert.ToHexString(SHA256.HashData(content)),
            Size = content.Length,
            UploadedBy = await TicketEndpoints.ActorNameAsync(principal, db, ct),
        };
        db.ConfigPolicyFiles.Add(stored);
        await db.SaveChangesAsync(ct);
        db.ConfigPolicyFileData.Add(new ConfigPolicyFileData { FileId = stored.Id, Content = content });
        await db.SaveChangesAsync(ct);
        return TypedResults.Created($"/api/config-policies/files/{stored.Id}", new ConfigFileDto(stored.Id, stored.FileName, stored.ContentType, stored.Size));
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

    /// <summary>Valida o pedido e copia para a politica. Setores e maquinas tem de ser do cliente; arquivos tambem.</summary>
    private static async Task<IResult?> ApplyRequestAsync(ConfigPolicy policy, SaveConfigPolicyRequest r, CybereyesDbContext db, CancellationToken ct)
    {
        if (!await db.Clients.AnyAsync(c => c.Id == r.ClientId, ct))
        {
            return Problems.Validation("clientId", "Cliente nao encontrado");
        }
        if (r.Target is not (ConfigPolicyTargets.All or ConfigPolicyTargets.Selection))
        {
            return Problems.Validation("target", "Alvo invalido");
        }
        var machineType = r.MachineType ?? ConfigPolicyMachineTypes.All;
        if (machineType is not (ConfigPolicyMachineTypes.All or ConfigPolicyMachineTypes.Workstation or ConfigPolicyMachineTypes.Server))
        {
            return Problems.Validation("machineType", "Tipo de maquina invalido");
        }
        var siteIds = (r.SiteIds ?? []).Distinct().ToList();
        var agentIds = (r.AgentIds ?? []).Distinct().ToList();
        var excluded = (r.ExcludedAgentIds ?? []).Distinct().ToList();
        if (siteIds.Count > 0 && await db.Sites.CountAsync(s => siteIds.Contains(s.Id) && s.ClientId == r.ClientId, ct) != siteIds.Count)
        {
            return Problems.Validation("siteIds", "Escolha setores do cliente da politica");
        }
        var allAgents = agentIds.Concat(excluded).Distinct().ToList();
        if (allAgents.Count > 0 && await db.Agents.CountAsync(a => allAgents.Contains(a.Id) && a.Site!.ClientId == r.ClientId, ct) != allAgents.Count)
        {
            return Problems.Validation("agentIds", "Escolha maquinas do cliente da politica");
        }
        if (r.Target == ConfigPolicyTargets.Selection && siteIds.Count == 0 && agentIds.Count == 0)
        {
            return Problems.Validation("siteIds", "Escolha ao menos um setor ou uma maquina");
        }
        var inputs = r.Settings ?? [];
        if (inputs.Count > ConfigSettings.MaxSettingsPerPolicy)
        {
            return Problems.Validation("settings", $"No maximo {ConfigSettings.MaxSettingsPerPolicy} configuracoes por politica");
        }
        var fileIds = await db.ConfigPolicyFiles.AsNoTracking().Where(f => f.ClientId == r.ClientId).Select(f => f.Id).ToListAsync(ct);
        var settings = new List<ConfigSetting>();
        var keys = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < inputs.Count; i++)
        {
            var input = inputs[i];
            var (normalized, field, message) = ConfigSettings.Validate(input.Type, input.Config, fileIds.Contains);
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
        policy.Priority = r.Priority;
        policy.Target = r.Target;
        policy.MachineType = machineType;
        policy.SiteIds = r.Target == ConfigPolicyTargets.Selection ? siteIds : [];
        policy.AgentIds = r.Target == ConfigPolicyTargets.Selection ? agentIds : [];
        policy.ExcludedAgentIds = excluded;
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
    private static async Task RemoveUnusedFilesAsync(CybereyesDbContext db, int clientId, CancellationToken ct)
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

    private static ConfigMachineCountsDto Counts(ConfigPlanner planner, Dictionary<int, AgentPlan> plans, ConfigPolicy policy)
    {
        int total = 0, ok = 0, pending = 0, partial = 0, error = 0, offline = 0, unsupported = 0;
        foreach (var agent in planner.Agents.Where(a => ConfigSettings.Applies(policy, a.Target, evenIfDisabled: true)))
        {
            total++;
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
        return new ConfigMachineCountsDto(total, ok, pending, partial, error, offline, unsupported);
    }

    /// <summary>Situacao da maquina e de cada configuracao (so as da politica informada, ou todas na visao do agente).</summary>
    private static ConfigMachineDto Machine(ConfigPlanner planner, AgentPlan plan, int? policyId)
    {
        var agent = plan.Agent;
        planner.States.TryGetValue(agent.Id, out var state);
        var status = agent.Windows ? planner.StatusOf(plan) : ConfigItemStatus.Unsupported;
        var current = state is not null && state.DesiredHash == plan.Hash;
        var results = planner.ResultsOf(agent.Id).ToDictionary(r => r.Key, StringComparer.Ordinal);
        var settings = new List<ConfigMachineSettingDto>();
        foreach (var e in plan.Effective.Where(e => policyId is null || e.PolicyId == policyId))
        {
            var result = current ? results.GetValueOrDefault(e.Key) : null;
            settings.Add(new ConfigMachineSettingDto(e.Key, e.Type, result?.Status ?? ConfigItemStatus.Pending, result?.Message, e.PolicyId, e.PolicyName));
        }
        foreach (var o in plan.Overridden.Where(o => policyId is null || o.Setting.PolicyId == policyId))
        {
            settings.Add(new ConfigMachineSettingDto(o.Setting.Key, o.Setting.Type, ConfigItemStatus.Overridden,
                $"Vale a politica {o.WinnerPolicyName} (maior prioridade)", o.WinnerPolicyId, o.WinnerPolicyName));
        }
        return new ConfigMachineDto(agent.Id, agent.Hostname, agent.SiteId, agent.SiteName, agent.MonitoringType, agent.Plat, agent.Online, status,
            state?.LastAppliedAt, state?.LastAttemptAt, state?.Error, settings);
    }

    private static async Task<ConfigPolicyDto> ToDtoAsync(CybereyesDbContext db, ConfigPolicy p, CancellationToken ct)
    {
        var settings = ConfigSettings.Parse(p.Settings);
        var fileIds = settings.Where(s => ConfigSettingTypes.WithFile.Contains(s.Type)).Select(s => s.Config["fileId"]?.GetValue<int>() ?? 0).ToList();
        var files = await db.ConfigPolicyFiles.AsNoTracking().Where(f => fileIds.Contains(f.Id))
            .Select(f => new ConfigFileDto(f.Id, f.FileName, f.ContentType, f.Size)).ToListAsync(ct);
        var clientName = await db.Clients.AsNoTracking().Where(c => c.Id == p.ClientId).Select(c => c.Name).FirstOrDefaultAsync(ct) ?? string.Empty;
        return new ConfigPolicyDto(p.Id, p.ClientId, clientName, p.Name, p.Description, p.Enabled, p.Priority, p.Target, p.MachineType, p.SiteIds,
            p.AgentIds, p.ExcludedAgentIds, settings.Select(s => new ConfigSettingDto(s.Id, s.Type, s.Config)).ToList(), files, p.Revision, p.CreatedAt,
            p.UpdatedAt, p.UpdatedBy);
    }

    private static string Id(int id) => id.ToString(CultureInfo.InvariantCulture);
}
