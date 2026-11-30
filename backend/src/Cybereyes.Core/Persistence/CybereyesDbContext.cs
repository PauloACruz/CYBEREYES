using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Cybereyes.Core.Apps;
using Cybereyes.Core.Assistant;
using Cybereyes.Core.Audit;
using Cybereyes.Core.Identity;
using Cybereyes.Core.Inventory;
using Cybereyes.Core.Notifications;
using Cybereyes.Core.Projects;
using Cybereyes.Core.Reports;
using Cybereyes.Core.Rmm;
using Cybereyes.Core.Tickets;

namespace Cybereyes.Core.Persistence;

public sealed class CybereyesDbContext(DbContextOptions<CybereyesDbContext> options)
    : IdentityDbContext<AppUser, AppRole, Guid>(options), IDataProtectionKeyContext
{
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();
    public DbSet<ApiKey> ApiKeys => Set<ApiKey>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<Client> Clients => Set<Client>();
    public DbSet<Site> Sites => Set<Site>();
    public DbSet<Agent> Agents => Set<Agent>();
    public DbSet<AgentSoftware> AgentSoftware => Set<AgentSoftware>();
    public DbSet<InstallerToken> InstallerTokens => Set<InstallerToken>();
    public DbSet<Deployment> Deployments => Set<Deployment>();
    public DbSet<Script> Scripts => Set<Script>();
    public DbSet<ScriptSnippet> ScriptSnippets => Set<ScriptSnippet>();
    public DbSet<GlobalKey> GlobalKeys => Set<GlobalKey>();
    public DbSet<UrlAction> UrlActions => Set<UrlAction>();
    public DbSet<AgentHistory> AgentHistory => Set<AgentHistory>();
    public DbSet<Policy> Policies => Set<Policy>();
    public DbSet<Check> Checks => Set<Check>();
    public DbSet<CheckResult> CheckResults => Set<CheckResult>();
    public DbSet<CheckHistory> CheckHistory => Set<CheckHistory>();
    public DbSet<AutomatedTask> Tasks => Set<AutomatedTask>();
    public DbSet<TaskResult> TaskResults => Set<TaskResult>();
    public DbSet<TaskDispatch> TaskDispatches => Set<TaskDispatch>();
    public DbSet<Alert> Alerts => Set<Alert>();
    public DbSet<AlertTemplate> AlertTemplates => Set<AlertTemplate>();
    public DbSet<WinUpdate> WinUpdates => Set<WinUpdate>();
    public DbSet<PatchPolicy> PatchPolicies => Set<PatchPolicy>();
    public DbSet<PendingAction> PendingActions => Set<PendingAction>();
    public DbSet<AgentSpeedTest> AgentSpeedTests => Set<AgentSpeedTest>();
    public DbSet<AgentPeripheralTest> AgentPeripheralTests => Set<AgentPeripheralTest>();
    public DbSet<CoreSettings> CoreSettings => Set<CoreSettings>();
    public DbSet<TicketQueue> TicketQueues => Set<TicketQueue>();
    public DbSet<Ticket> Tickets => Set<Ticket>();
    public DbSet<TicketRotationMember> TicketRotationMembers => Set<TicketRotationMember>();
    public DbSet<TicketMessage> TicketMessages => Set<TicketMessage>();
    public DbSet<TicketAttachment> TicketAttachments => Set<TicketAttachment>();
    public DbSet<TicketAttachmentData> TicketAttachmentData => Set<TicketAttachmentData>();
    public DbSet<TimeEntry> TimeEntries => Set<TimeEntry>();
    public DbSet<SlaRule> SlaRules => Set<SlaRule>();
    public DbSet<TrayToken> TrayTokens => Set<TrayToken>();
    public DbSet<Asset> Assets => Set<Asset>();
    public DbSet<Person> People => Set<Person>();
    public DbSet<AssetAssignment> AssetAssignments => Set<AssetAssignment>();
    public DbSet<Network> Networks => Set<Network>();
    public DbSet<IpRecord> IpRecords => Set<IpRecord>();
    public DbSet<Diagram> Diagrams => Set<Diagram>();
    public DbSet<Credential> Credentials => Set<Credential>();
    public DbSet<DocPage> DocPages => Set<DocPage>();
    public DbSet<DocAttachment> DocAttachments => Set<DocAttachment>();
    public DbSet<DocAttachmentData> DocAttachmentData => Set<DocAttachmentData>();
    public DbSet<CareRun> CareRuns => Set<CareRun>();
    public DbSet<CareRunEvent> CareRunEvents => Set<CareRunEvent>();
    public DbSet<AgentHealth> AgentHealth => Set<AgentHealth>();
    public DbSet<SystemLog> SystemLogs => Set<SystemLog>();
    public DbSet<LogAlertRule> LogAlertRules => Set<LogAlertRule>();
    public DbSet<SnmpDevice> SnmpDevices => Set<SnmpDevice>();
    public DbSet<SnmpInterface> SnmpInterfaces => Set<SnmpInterface>();
    public DbSet<SnmpSensor> SnmpSensors => Set<SnmpSensor>();
    public DbSet<SnmpSample> SnmpSamples => Set<SnmpSample>();
    public DbSet<ReportRun> ReportRuns => Set<ReportRun>();
    public DbSet<ReportSchedule> ReportSchedules => Set<ReportSchedule>();
    public DbSet<ReportDispatch> ReportDispatches => Set<ReportDispatch>();
    public DbSet<OidcProvider> OidcProviders => Set<OidcProvider>();
    public DbSet<RemoteSession> RemoteSessions => Set<RemoteSession>();
    public DbSet<RemoteTransfer> RemoteTransfers => Set<RemoteTransfer>();
    public DbSet<RemotePolicy> RemotePolicies => Set<RemotePolicy>();
    public DbSet<AgentProcedure> AgentProcedures => Set<AgentProcedure>();
    public DbSet<UserClient> UserClients => Set<UserClient>();
    public DbSet<RoleClient> RoleClients => Set<RoleClient>();
    public DbSet<AppServer> AppServers => Set<AppServer>();
    public DbSet<WebApp> WebApps => Set<WebApp>();
    public DbSet<WebAppCheck> WebAppChecks => Set<WebAppCheck>();
    public DbSet<AppCommand> AppCommands => Set<AppCommand>();
    public DbSet<AppRun> AppRuns => Set<AppRun>();
    public DbSet<PushSubscription> PushSubscriptions => Set<PushSubscription>();
    public DbSet<FaqEntry> FaqEntries => Set<FaqEntry>();
    public DbSet<AssistantSession> AssistantSessions => Set<AssistantSession>();
    public DbSet<LogInsightReport> LogInsightReports => Set<LogInsightReport>();
    public DbSet<KeyCaptureSession> KeyCaptureSessions => Set<KeyCaptureSession>();
    public DbSet<KeyCaptureEntry> KeyCaptureEntries => Set<KeyCaptureEntry>();
    public DbSet<WebcamSessionLog> WebcamSessions => Set<WebcamSessionLog>();
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<ProjectClient> ProjectClients => Set<ProjectClient>();
    public DbSet<ProjectSite> ProjectSites => Set<ProjectSite>();
    public DbSet<ProjectAgent> ProjectAgents => Set<ProjectAgent>();
    public DbSet<ProjectTask> ProjectTasks => Set<ProjectTask>();
    public DbSet<ProjectCycle> ProjectCycles => Set<ProjectCycle>();
    public DbSet<ProjectNote> ProjectNotes => Set<ProjectNote>();
    public DbSet<ProjectAttachment> ProjectAttachments => Set<ProjectAttachment>();
    public DbSet<ProjectAttachmentData> ProjectAttachmentData => Set<ProjectAttachmentData>();
    public DbSet<ConfigPolicy> ConfigPolicies => Set<ConfigPolicy>();
    public DbSet<ConfigPolicyFile> ConfigPolicyFiles => Set<ConfigPolicyFile>();
    public DbSet<ConfigPolicyFileData> ConfigPolicyFileData => Set<ConfigPolicyFileData>();
    public DbSet<AgentConfigState> AgentConfigStates => Set<AgentConfigState>();

    // Escopo de clientes do usuario da requisicao. Nulo = sem restricao (agentes, servicos internos e
    // usuarios com acesso a todos os clientes). Os filtros globais de ConfigureClientScope leem estes campos.
    private int[]? scopeClientIds;
    private Guid? scopeUserId;
    private string? scopeUsername;

    /// <summary>Restringe as consultas deste contexto aos clientes informados, inclusive dados ligados a eles.</summary>
    public void RestrictToClients(IEnumerable<int> clientIds, Guid userId, string username)
    {
        scopeClientIds = clientIds.Distinct().ToArray();
        scopeUserId = userId;
        scopeUsername = username;
    }

    public bool IsClientRestricted => scopeClientIds is not null;

    /// <summary>Clientes visiveis, ou nulo quando o contexto nao tem restricao.</summary>
    public IReadOnlyCollection<int>? VisibleClientIds => scopeClientIds;

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<AppUser>(e =>
        {
            e.Property(u => u.FullName).HasMaxLength(200);
            e.Property(u => u.PhoneNumber).Metadata.SetMaxLength(null);
        });

        // A versao 3 do esquema do Identity (passkeys) tambem limita estas colunas a 128; ficam como antes, sem limite, para nao
        // cortar o "sub" de provedores SSO ja gravado.
        builder.Entity<Microsoft.AspNetCore.Identity.IdentityUserLogin<Guid>>(e =>
        {
            e.Property(l => l.LoginProvider).Metadata.SetMaxLength(null);
            e.Property(l => l.ProviderKey).Metadata.SetMaxLength(null);
        });
        builder.Entity<Microsoft.AspNetCore.Identity.IdentityUserToken<Guid>>(e =>
        {
            e.Property(t => t.LoginProvider).Metadata.SetMaxLength(null);
            e.Property(t => t.Name).Metadata.SetMaxLength(null);
        });

        builder.Entity<AppRole>(e =>
        {
            e.Property(r => r.Permissions).HasColumnType("text[]");
        });

        builder.Entity<DataProtectionKey>(e => e.ToTable("data_protection_keys"));

        builder.Entity<ApiKey>(e =>
        {
            e.ToTable("api_keys");
            e.Property(k => k.Name).HasMaxLength(100);
            e.Property(k => k.Prefix).HasMaxLength(16);
            e.Property(k => k.KeyHash).HasMaxLength(64);
            e.HasIndex(k => k.KeyHash).IsUnique();
            e.HasOne(k => k.User).WithMany().HasForeignKey(k => k.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<AuditLog>(e =>
        {
            e.ToTable("audit_logs");
            e.Property(a => a.Username).HasMaxLength(256);
            e.Property(a => a.Action).HasMaxLength(64);
            e.Property(a => a.ObjectType).HasMaxLength(64);
            e.Property(a => a.ObjectId).HasMaxLength(64);
            e.Property(a => a.Message).HasMaxLength(2000);
            e.Property(a => a.IpAddress).HasMaxLength(64);
            e.Property(a => a.Agent).HasMaxLength(200);
            e.HasIndex(a => a.Timestamp);
            e.HasIndex(a => new { a.Username, a.Timestamp });
            e.HasIndex(a => new { a.Action, a.Timestamp });
        });
    
        ConfigureRmm(builder);

        builder.Entity<UserClient>(e =>
        {
            e.ToTable("user_clients");
            e.HasKey(x => new { x.UserId, x.ClientId });
            e.HasIndex(x => x.ClientId);
            e.HasOne<AppUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<Client>().WithMany().HasForeignKey(x => x.ClientId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<RoleClient>(e =>
        {
            e.ToTable("role_clients");
            e.HasKey(x => new { x.RoleId, x.ClientId });
            e.HasIndex(x => x.ClientId);
            e.HasOne<AppRole>().WithMany().HasForeignKey(x => x.RoleId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<Client>().WithMany().HasForeignKey(x => x.ClientId).OnDelete(DeleteBehavior.Cascade);
        });

        ConfigureApps(builder);
        ConfigureProjects(builder);
        ConfigureConfigPolicies(builder);
        ConfigureClientScope(builder);
    }

    private static void ConfigureConfigPolicies(ModelBuilder builder)
    {
        builder.Entity<ConfigPolicy>(e =>
        {
            e.ToTable("config_policies");
            e.Property(x => x.Name).HasMaxLength(200);
            e.Property(x => x.Description).HasMaxLength(4000);
            e.Property(x => x.Target).HasMaxLength(16);
            e.Property(x => x.MachineType).HasMaxLength(16);
            e.Property(x => x.Mode).HasMaxLength(16);
            e.Property(x => x.OsFilter).HasMaxLength(16);
            e.Property(x => x.Chassis).HasMaxLength(16);
            e.Property(x => x.Exceptions).HasColumnType("jsonb");
            e.Property(x => x.UserFilter).HasColumnType("jsonb");
            e.Property(x => x.Window).HasColumnType("jsonb");
            e.Property(x => x.Settings).HasColumnType("jsonb");
            e.Property(x => x.UpdatedBy).HasMaxLength(200);
            e.HasIndex(x => x.ClientId);
            e.HasOne<Client>().WithMany().HasForeignKey(x => x.ClientId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<ConfigPolicyFile>(e =>
        {
            e.ToTable("config_policy_files");
            e.Property(x => x.Token).HasMaxLength(64);
            e.Property(x => x.FileName).HasMaxLength(255);
            e.Property(x => x.ContentType).HasMaxLength(64);
            e.Property(x => x.Sha256).HasMaxLength(64);
            e.Property(x => x.UploadedBy).HasMaxLength(200);
            e.HasIndex(x => x.Token).IsUnique();
            e.HasIndex(x => x.ClientId);
            e.HasOne<Client>().WithMany().HasForeignKey(x => x.ClientId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<ConfigPolicyFileData>(e =>
        {
            e.ToTable("config_policy_file_data");
            e.HasKey(x => x.FileId);
            e.HasOne<ConfigPolicyFile>().WithOne().HasForeignKey<ConfigPolicyFileData>(x => x.FileId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<AgentConfigState>(e =>
        {
            e.ToTable("agent_config_states");
            e.HasKey(x => x.AgentId);
            e.Property(x => x.DesiredHash).HasMaxLength(64);
            e.Property(x => x.AppliedHash).HasMaxLength(64);
            e.Property(x => x.Status).HasMaxLength(16);
            e.Property(x => x.Applied).HasColumnType("jsonb");
            e.Property(x => x.Results).HasColumnType("jsonb");
            e.Property(x => x.Error).HasMaxLength(4000);
            e.HasOne<Agent>().WithOne().HasForeignKey<AgentConfigState>(x => x.AgentId).OnDelete(DeleteBehavior.Cascade);
        });
    }

    private static void ConfigureProjects(ModelBuilder builder)
    {
        builder.Entity<Project>(e =>
        {
            e.ToTable("projects");
            e.Property(x => x.Name).HasMaxLength(200);
            e.Property(x => x.Description).HasMaxLength(20000);
            e.Property(x => x.Status).HasMaxLength(16);
            e.Property(x => x.Recurrence).HasMaxLength(16);
            e.Property(x => x.CreatedByName).HasMaxLength(200);
            e.HasIndex(x => x.Status);
            e.HasIndex(x => x.OwnerId);
            e.HasOne<AppUser>().WithMany().HasForeignKey(x => x.OwnerId).OnDelete(DeleteBehavior.SetNull);
            e.HasOne<AppUser>().WithMany().HasForeignKey(x => x.CreatedById).OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<ProjectClient>(e =>
        {
            e.ToTable("project_clients");
            e.HasKey(x => new { x.ProjectId, x.ClientId });
            e.HasIndex(x => x.ClientId);
            e.HasOne<Project>().WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<Client>().WithMany().HasForeignKey(x => x.ClientId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<ProjectSite>(e =>
        {
            e.ToTable("project_sites");
            e.HasKey(x => new { x.ProjectId, x.SiteId });
            e.HasIndex(x => x.SiteId);
            e.HasOne<Project>().WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<Site>().WithMany().HasForeignKey(x => x.SiteId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<ProjectAgent>(e =>
        {
            e.ToTable("project_agents");
            e.Property(x => x.Hostname).HasMaxLength(255);
            e.Property(x => x.Status).HasMaxLength(16);
            e.Property(x => x.Note).HasMaxLength(2000);
            e.Property(x => x.DoneByName).HasMaxLength(200);
            e.HasIndex(x => new { x.ProjectId, x.AgentId }).IsUnique();
            e.HasIndex(x => x.AgentId);
            e.HasOne<Project>().WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<Agent>().WithMany().HasForeignKey(x => x.AgentId).OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<ProjectTask>(e =>
        {
            e.ToTable("project_tasks");
            e.Property(x => x.Title).HasMaxLength(300);
            e.Property(x => x.Description).HasMaxLength(4000);
            e.Property(x => x.Status).HasMaxLength(16);
            e.Property(x => x.Note).HasMaxLength(2000);
            e.Property(x => x.DoneByName).HasMaxLength(200);
            e.HasIndex(x => new { x.ProjectId, x.Position });
            e.HasIndex(x => x.AssigneeId);
            e.HasOne<Project>().WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<AppUser>().WithMany().HasForeignKey(x => x.AssigneeId).OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<ProjectCycle>(e =>
        {
            e.ToTable("project_cycles");
            e.Property(x => x.ClosedByName).HasMaxLength(200);
            e.Property(x => x.Summary).HasMaxLength(4000);
            e.Property(x => x.Items).HasColumnType("jsonb");
            e.HasIndex(x => new { x.ProjectId, x.Number }).IsUnique();
            e.HasOne<Project>().WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<ProjectNote>(e =>
        {
            e.ToTable("project_notes");
            e.Property(x => x.Kind).HasMaxLength(16);
            e.Property(x => x.Subject).HasMaxLength(300);
            e.Property(x => x.ItemStatus).HasMaxLength(16);
            e.Property(x => x.Body).HasMaxLength(20000);
            e.Property(x => x.AuthorName).HasMaxLength(200);
            e.HasIndex(x => new { x.ProjectId, x.CreatedAt });
            e.HasIndex(x => x.ProjectAgentId);
            e.HasIndex(x => x.ProjectTaskId);
            e.HasOne<Project>().WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<ProjectAgent>().WithMany().HasForeignKey(x => x.ProjectAgentId).OnDelete(DeleteBehavior.SetNull);
            e.HasOne<ProjectTask>().WithMany().HasForeignKey(x => x.ProjectTaskId).OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<ProjectAttachment>(e =>
        {
            e.ToTable("project_attachments");
            e.Property(x => x.FileName).HasMaxLength(255);
            e.Property(x => x.ContentType).HasMaxLength(128);
            e.Property(x => x.UploadedBy).HasMaxLength(200);
            e.HasIndex(x => x.ProjectId);
            e.HasIndex(x => x.NoteId);
            e.HasOne<Project>().WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<ProjectNote>().WithMany().HasForeignKey(x => x.NoteId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<ProjectAttachmentData>(e =>
        {
            e.ToTable("project_attachment_data");
            e.HasKey(x => x.AttachmentId);
            e.HasOne<ProjectAttachment>().WithOne().HasForeignKey<ProjectAttachmentData>(x => x.AttachmentId).OnDelete(DeleteBehavior.Cascade);
        });
    }

    private static void ConfigureApps(ModelBuilder builder)
    {
        builder.Entity<AppServer>(e =>
        {
            e.ToTable("app_servers");
            e.Property(x => x.Name).HasMaxLength(200);
            e.Property(x => x.Host).HasMaxLength(255);
            e.Property(x => x.Username).HasMaxLength(100);
            e.Property(x => x.AuthMethod).HasMaxLength(16);
            e.Property(x => x.PasswordEncrypted).HasMaxLength(2000);
            e.Property(x => x.PrivateKeyEncrypted).HasMaxLength(20000);
            e.Property(x => x.PassphraseEncrypted).HasMaxLength(2000);
            e.Property(x => x.HostKeyFingerprint).HasMaxLength(100);
            e.Property(x => x.HostKeyAlgorithm).HasMaxLength(64);
            e.Property(x => x.Provider).HasMaxLength(100);
            e.Property(x => x.Notes).HasMaxLength(5000);
            e.HasIndex(x => x.ClientId);
            e.HasOne<Client>().WithMany().HasForeignKey(x => x.ClientId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<WebApp>(e =>
        {
            e.ToTable("web_apps");
            e.Property(x => x.Name).HasMaxLength(200);
            e.Property(x => x.Environment).HasMaxLength(50);
            e.Property(x => x.Stack).HasMaxLength(100);
            e.Property(x => x.Url).HasMaxLength(2000);
            e.Property(x => x.Notes).HasMaxLength(5000);
            e.Property(x => x.CheckType).HasMaxLength(8);
            e.Property(x => x.CheckTarget).HasMaxLength(2000);
            e.Property(x => x.Method).HasMaxLength(8);
            e.Property(x => x.ExpectedStatus).HasMaxLength(100);
            e.Property(x => x.Keyword).HasMaxLength(500);
            e.Property(x => x.AlertSeverity).HasMaxLength(16);
            e.Property(x => x.Status).HasMaxLength(16);
            e.Property(x => x.LastError).HasMaxLength(1000);
            e.Property(x => x.DeployPath).HasMaxLength(1000);
            e.Property(x => x.RepoUrl).HasMaxLength(2000);
            e.Property(x => x.Branch).HasMaxLength(200);
            e.Property(x => x.DeployScript).HasMaxLength(32768);
            e.HasIndex(x => x.ClientId);
            e.HasIndex(x => x.ServerId);
            e.HasIndex(x => new { x.MonitorEnabled, x.NextCheckAt });
            e.HasOne<Client>().WithMany().HasForeignKey(x => x.ClientId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<AppServer>().WithMany().HasForeignKey(x => x.ServerId).OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<WebAppCheck>(e =>
        {
            e.ToTable("web_app_checks");
            e.Property(x => x.Error).HasMaxLength(1000);
            e.HasIndex(x => new { x.WebAppId, x.Time });
            e.HasIndex(x => x.Time);
            e.HasOne<WebApp>().WithMany().HasForeignKey(x => x.WebAppId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<AppCommand>(e =>
        {
            e.ToTable("app_commands");
            e.Property(x => x.Name).HasMaxLength(200);
            e.Property(x => x.Script).HasMaxLength(32768);
            e.Property(x => x.Description).HasMaxLength(1000);
            e.Property(x => x.UpdatedBy).HasMaxLength(200);
            e.HasIndex(x => x.ServerId);
            e.HasIndex(x => x.WebAppId);
            e.HasOne<AppServer>().WithMany().HasForeignKey(x => x.ServerId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<WebApp>().WithMany().HasForeignKey(x => x.WebAppId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<AppRun>(e =>
        {
            e.ToTable("app_runs");
            e.Property(x => x.Kind).HasMaxLength(16);
            e.Property(x => x.Title).HasMaxLength(200);
            e.Property(x => x.Status).HasMaxLength(16);
            e.Property(x => x.Error).HasMaxLength(1000);
            e.Property(x => x.StartedBy).HasMaxLength(200);
            e.HasIndex(x => new { x.ServerId, x.StartedAt });
            e.HasIndex(x => new { x.WebAppId, x.StartedAt });
            e.HasIndex(x => x.Status);
            e.HasOne<AppServer>().WithMany().HasForeignKey(x => x.ServerId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<WebApp>().WithMany().HasForeignKey(x => x.WebAppId).OnDelete(DeleteBehavior.SetNull);
            e.HasOne<AppCommand>().WithMany().HasForeignKey(x => x.CommandId).OnDelete(DeleteBehavior.SetNull);
        });
    }

    /// <summary>
    /// Filtros globais do escopo de clientes: sem restricao a condicao some do SQL; com restricao, tudo que pertence
    /// a um cliente (direto, pelo site, pelo agente ou pelo dispositivo SNMP) fica invisivel fora da lista.
    /// </summary>
    private void ConfigureClientScope(ModelBuilder builder)
    {
        builder.Entity<Client>().HasQueryFilter(c => scopeClientIds == null || scopeClientIds.Contains(c.Id));
        builder.Entity<Site>().HasQueryFilter(s => scopeClientIds == null || scopeClientIds.Contains(s.ClientId));
        builder.Entity<Agent>().HasQueryFilter(a => scopeClientIds == null || scopeClientIds.Contains(a.Site!.ClientId));
        builder.Entity<Deployment>().HasQueryFilter(d => scopeClientIds == null || scopeClientIds.Contains(d.Site!.ClientId));

        builder.Entity<AgentSoftware>().HasQueryFilter(x => scopeClientIds == null || Agents.Any(a => a.Id == x.AgentId));
        builder.Entity<AgentHistory>().HasQueryFilter(x => scopeClientIds == null || Agents.Any(a => a.Id == x.AgentId));
        builder.Entity<AgentHealth>().HasQueryFilter(x => scopeClientIds == null || Agents.Any(a => a.Id == x.AgentId));
        builder.Entity<CheckResult>().HasQueryFilter(x => scopeClientIds == null || Agents.Any(a => a.Id == x.AgentId));
        builder.Entity<CheckHistory>().HasQueryFilter(x => scopeClientIds == null || Agents.Any(a => a.Id == x.AgentId));
        builder.Entity<TaskResult>().HasQueryFilter(x => scopeClientIds == null || Agents.Any(a => a.Id == x.AgentId));
        builder.Entity<WinUpdate>().HasQueryFilter(x => scopeClientIds == null || Agents.Any(a => a.Id == x.AgentId));
        builder.Entity<PendingAction>().HasQueryFilter(x => scopeClientIds == null || Agents.Any(a => a.Id == x.AgentId));
        builder.Entity<AgentSpeedTest>().HasQueryFilter(x => scopeClientIds == null || Agents.Any(a => a.Id == x.AgentId));
        builder.Entity<AgentPeripheralTest>().HasQueryFilter(x => scopeClientIds == null || Agents.Any(a => a.Id == x.AgentId));
        builder.Entity<CareRun>().HasQueryFilter(x => scopeClientIds == null || Agents.Any(a => a.Id == x.AgentId));
        builder.Entity<RemoteSession>().HasQueryFilter(x => scopeClientIds == null || Agents.Any(a => a.Id == x.AgentId));
        builder.Entity<RemoteTransfer>().HasQueryFilter(x => scopeClientIds == null || Agents.Any(a => a.Id == x.AgentId));
        builder.Entity<AgentProcedure>().HasQueryFilter(x => scopeClientIds == null || scopeClientIds.Contains(x.ClientId));
        builder.Entity<KeyCaptureSession>().HasQueryFilter(x => scopeClientIds == null || Agents.Any(a => a.Id == x.AgentId));
        builder.Entity<WebcamSessionLog>().HasQueryFilter(x => scopeClientIds == null || Agents.Any(a => a.Id == x.AgentId));
        // Politica e arquivo globais (sem cliente) so aparecem para quem ve todos os clientes.
        builder.Entity<ConfigPolicy>().HasQueryFilter(x => scopeClientIds == null || (x.ClientId != null && scopeClientIds.Contains(x.ClientId.Value)));
        builder.Entity<ConfigPolicyFile>().HasQueryFilter(x => scopeClientIds == null || (x.ClientId != null && scopeClientIds.Contains(x.ClientId.Value)));
        builder.Entity<AgentConfigState>().HasQueryFilter(x => scopeClientIds == null || Agents.Any(a => a.Id == x.AgentId));

        // Checks, tarefas e politicas de patch sem agente pertencem a politicas, que sao globais.
        builder.Entity<Check>().HasQueryFilter(x => scopeClientIds == null || x.AgentId == null || Agents.Any(a => a.Id == x.AgentId));
        builder.Entity<AutomatedTask>().HasQueryFilter(x => scopeClientIds == null || x.AgentId == null || Agents.Any(a => a.Id == x.AgentId));
        builder.Entity<PatchPolicy>().HasQueryFilter(x => scopeClientIds == null || x.AgentId == null || Agents.Any(a => a.Id == x.AgentId));
        builder.Entity<Alert>().HasQueryFilter(x => scopeClientIds == null ||
            (x.AgentId == null || Agents.Any(a => a.Id == x.AgentId)) && (x.SnmpDeviceId == null || SnmpDevices.Any(d => d.Id == x.SnmpDeviceId)) &&
            (x.WebAppId == null || WebApps.Any(w => w.Id == x.WebAppId)));

        // Chamado sem cliente (aberto sem maquina) fica visivel so para quem abriu ou para o responsavel.
        builder.Entity<Ticket>().HasQueryFilter(t => scopeClientIds == null ||
            (t.ClientId != null ? scopeClientIds.Contains(t.ClientId.Value) : t.CreatedById == scopeUserId || t.AssignedToId == scopeUserId));
        builder.Entity<TicketMessage>().HasQueryFilter(x => scopeClientIds == null || Tickets.Any(t => t.Id == x.TicketId));
        builder.Entity<TicketAttachment>().HasQueryFilter(x => scopeClientIds == null || Tickets.Any(t => t.Id == x.TicketId));
        builder.Entity<TimeEntry>().HasQueryFilter(x => scopeClientIds == null || Tickets.Any(t => t.Id == x.TicketId));

        builder.Entity<Asset>().HasQueryFilter(x => scopeClientIds == null || scopeClientIds.Contains(x.ClientId));
        builder.Entity<Person>().HasQueryFilter(x => scopeClientIds == null || scopeClientIds.Contains(x.ClientId));
        builder.Entity<AssetAssignment>().HasQueryFilter(x => scopeClientIds == null || Assets.Any(a => a.Id == x.AssetId));
        builder.Entity<Network>().HasQueryFilter(x => scopeClientIds == null || scopeClientIds.Contains(x.ClientId));
        builder.Entity<IpRecord>().HasQueryFilter(x => scopeClientIds == null || Networks.Any(n => n.Id == x.NetworkId));
        builder.Entity<Diagram>().HasQueryFilter(x => scopeClientIds == null || scopeClientIds.Contains(x.ClientId));
        builder.Entity<Credential>().HasQueryFilter(x => scopeClientIds == null || scopeClientIds.Contains(x.ClientId));
        builder.Entity<DocPage>().HasQueryFilter(x => scopeClientIds == null || scopeClientIds.Contains(x.ClientId));
        builder.Entity<DocAttachment>().HasQueryFilter(x => scopeClientIds == null ||
            (x.OwnerType == DocOwner.Asset && Assets.Any(a => a.Id == x.OwnerId)) ||
            (x.OwnerType == DocOwner.Network && Networks.Any(n => n.Id == x.OwnerId)) ||
            (x.OwnerType == DocOwner.Page && DocPages.Any(p => p.Id == x.OwnerId)));

        builder.Entity<SystemLog>().HasQueryFilter(x => scopeClientIds == null || scopeClientIds.Contains(x.ClientId));
        builder.Entity<LogAlertRule>().HasQueryFilter(x => scopeClientIds == null || x.ClientId == null || scopeClientIds.Contains(x.ClientId.Value));
        builder.Entity<FaqEntry>().HasQueryFilter(x => scopeClientIds == null || x.ClientId == null || scopeClientIds.Contains(x.ClientId.Value));
        builder.Entity<SnmpDevice>().HasQueryFilter(x => scopeClientIds == null || scopeClientIds.Contains(x.ClientId));
        builder.Entity<SnmpInterface>().HasQueryFilter(x => scopeClientIds == null || SnmpDevices.Any(d => d.Id == x.DeviceId));
        builder.Entity<SnmpSensor>().HasQueryFilter(x => scopeClientIds == null || SnmpDevices.Any(d => d.Id == x.DeviceId));
        builder.Entity<SnmpSample>().HasQueryFilter(x => scopeClientIds == null || SnmpDevices.Any(d => d.Id == x.DeviceId));

        builder.Entity<AppServer>().HasQueryFilter(x => scopeClientIds == null || scopeClientIds.Contains(x.ClientId));
        builder.Entity<WebApp>().HasQueryFilter(x => scopeClientIds == null || scopeClientIds.Contains(x.ClientId));
        builder.Entity<WebAppCheck>().HasQueryFilter(x => scopeClientIds == null || WebApps.Any(w => w.Id == x.WebAppId));
        builder.Entity<AppCommand>().HasQueryFilter(x => scopeClientIds == null ||
            (x.ServerId == null || AppServers.Any(s => s.Id == x.ServerId)) && (x.WebAppId == null || WebApps.Any(w => w.Id == x.WebAppId)));
        builder.Entity<AppRun>().HasQueryFilter(x => scopeClientIds == null || AppServers.Any(s => s.Id == x.ServerId));

        // Relatorio sem cliente cobre todos: so quem o gerou (ja dentro do proprio escopo) o enxerga.
        builder.Entity<ReportRun>().HasQueryFilter(x => scopeClientIds == null ||
            (x.ClientId != null ? scopeClientIds.Contains(x.ClientId.Value) : x.RequestedBy == scopeUsername));
        builder.Entity<ReportSchedule>().HasQueryFilter(x => scopeClientIds == null || (x.ClientId != null && scopeClientIds.Contains(x.ClientId.Value)));

        // Projeto visivel so quando todos os clientes envolvidos estao no escopo; sem cliente, nao expoe dado de cliente e fica visivel.
        // ProjectClient nao tem filtro: com filtro, o NOT EXISTS abaixo nunca acharia o cliente fora do escopo.
        builder.Entity<Project>().HasQueryFilter(p => scopeClientIds == null ||
            !ProjectClients.Any(pc => pc.ProjectId == p.Id && !scopeClientIds.Contains(pc.ClientId)));
        builder.Entity<ProjectSite>().HasQueryFilter(x => scopeClientIds == null || Projects.Any(p => p.Id == x.ProjectId));
        builder.Entity<ProjectAgent>().HasQueryFilter(x => scopeClientIds == null || Projects.Any(p => p.Id == x.ProjectId));
        builder.Entity<ProjectTask>().HasQueryFilter(x => scopeClientIds == null || Projects.Any(p => p.Id == x.ProjectId));
        builder.Entity<ProjectCycle>().HasQueryFilter(x => scopeClientIds == null || Projects.Any(p => p.Id == x.ProjectId));
        builder.Entity<ProjectNote>().HasQueryFilter(x => scopeClientIds == null || Projects.Any(p => p.Id == x.ProjectId));
        builder.Entity<ProjectAttachment>().HasQueryFilter(x => scopeClientIds == null || Projects.Any(p => p.Id == x.ProjectId));
    }

    private static void ConfigureRmm(ModelBuilder builder)
    {
        builder.Entity<Client>(e =>
        {
            e.ToTable("clients");
            e.Property(c => c.Name).HasMaxLength(255);
            e.HasIndex(c => c.Name).IsUnique();
        });

        builder.Entity<Site>(e =>
        {
            e.ToTable("sites");
            e.Property(s => s.Name).HasMaxLength(255);
            e.HasIndex(s => new { s.ClientId, s.Name }).IsUnique();
            e.HasOne(s => s.Client).WithMany(c => c.Sites).HasForeignKey(s => s.ClientId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Agent>(e =>
        {
            e.ToTable("agents");
            e.Property(a => a.AgentId).HasMaxLength(200);
            e.HasIndex(a => a.AgentId).IsUnique();
            e.Property(a => a.Hostname).HasMaxLength(255);
            e.Property(a => a.MonitoringType).HasMaxLength(30);
            e.Property(a => a.Description).HasMaxLength(255);
            e.Property(a => a.GoArch).HasMaxLength(32);
            e.Property(a => a.Plat).HasMaxLength(32);
            e.Property(a => a.Version).HasMaxLength(64);
            e.Property(a => a.OperatingSystem).HasMaxLength(255);
            e.Property(a => a.Status).HasMaxLength(16);
            e.Property(a => a.PublicIp).HasMaxLength(255);
            e.Property(a => a.LoggedInUsername).HasMaxLength(255);
            e.Property(a => a.LastLoggedInUser).HasMaxLength(255);
            e.Property(a => a.Disks).HasColumnType("jsonb");
            e.Property(a => a.Services).HasColumnType("jsonb");
            e.Property(a => a.WmiDetail).HasColumnType("jsonb");
            e.Property(a => a.TokenHash).HasMaxLength(64);
            e.HasIndex(a => a.TokenHash).IsUnique();
            e.Property(a => a.NatsPasswordHash).HasMaxLength(80);
            e.HasIndex(a => a.Status);
            e.HasOne(a => a.Site).WithMany(s => s.Agents).HasForeignKey(a => a.SiteId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<AgentSoftware>(e =>
        {
            e.ToTable("agent_software");
            e.HasKey(s => s.AgentId);
            e.Property(s => s.Software).HasColumnType("jsonb");
            e.HasOne(s => s.Agent).WithOne().HasForeignKey<AgentSoftware>(s => s.AgentId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<InstallerToken>(e =>
        {
            e.ToTable("installer_tokens");
            e.Property(t => t.TokenHash).HasMaxLength(64);
            e.HasIndex(t => t.TokenHash).IsUnique();
            e.Property(t => t.CreatedBy).HasMaxLength(256);
        });

        builder.Entity<Script>(e =>
        {
            e.ToTable("scripts");
            e.Property(x => x.Name).HasMaxLength(255);
            e.HasIndex(x => x.Name).IsUnique();
            e.Property(x => x.Description).HasMaxLength(1000);
            e.Property(x => x.Category).HasMaxLength(100);
            e.Property(x => x.Shell).HasMaxLength(32);
            e.Property(x => x.DefaultArgs).HasColumnType("text[]");
            e.Property(x => x.EnvVars).HasColumnType("text[]");
            e.Property(x => x.Platforms).HasColumnType("text[]");
            e.Property(x => x.CreatedBy).HasMaxLength(256);
        });

        builder.Entity<ScriptSnippet>(e =>
        {
            e.ToTable("script_snippets");
            e.Property(x => x.Name).HasMaxLength(100);
            e.HasIndex(x => x.Name).IsUnique();
            e.Property(x => x.Description).HasMaxLength(1000);
            e.Property(x => x.Shell).HasMaxLength(32);
        });

        builder.Entity<GlobalKey>(e =>
        {
            e.ToTable("global_keys");
            e.Property(x => x.Name).HasMaxLength(100);
            e.HasIndex(x => x.Name).IsUnique();
        });

        builder.Entity<UrlAction>(e =>
        {
            e.ToTable("url_actions");
            e.Property(x => x.Name).HasMaxLength(100);
            e.HasIndex(x => x.Name).IsUnique();
            e.Property(x => x.Description).HasMaxLength(1000);
            e.Property(x => x.Pattern).HasMaxLength(2000);
        });

        builder.Entity<AgentHistory>(e =>
        {
            e.ToTable("agent_history");
            e.Property(x => x.Type).HasMaxLength(32);
            e.Property(x => x.Username).HasMaxLength(256);
            e.Property(x => x.ScriptName).HasMaxLength(255);
            e.Property(x => x.ScriptResults).HasColumnType("jsonb");
            e.HasIndex(x => new { x.AgentId, x.Time });
            e.HasOne(x => x.Agent).WithMany().HasForeignKey(x => x.AgentId).OnDelete(DeleteBehavior.Cascade);
        });

        ConfigureMonitoring(builder);

        builder.Entity<Deployment>(e =>
        {
            e.ToTable("deployments");
            e.HasIndex(d => d.Uid).IsUnique();
            e.Property(d => d.MonitoringType).HasMaxLength(30);
            e.Property(d => d.GoArch).HasMaxLength(32);
            e.Property(d => d.CreatedBy).HasMaxLength(256);
            e.HasOne(d => d.Site).WithMany().HasForeignKey(d => d.SiteId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(d => d.InstallerToken).WithMany().HasForeignKey(d => d.InstallerTokenId).OnDelete(DeleteBehavior.Cascade);
        });
    }

    private static void ConfigureMonitoring(ModelBuilder builder)
    {
        builder.Entity<Policy>(e =>
        {
            e.ToTable("policies");
            e.Property(x => x.Name).HasMaxLength(255);
            e.HasIndex(x => x.Name).IsUnique();
            e.Property(x => x.Description).HasMaxLength(1000);
        });

        builder.Entity<Check>(e =>
        {
            e.ToTable("checks");
            e.Property(x => x.CheckType).HasMaxLength(32);
            e.Property(x => x.Name).HasMaxLength(255);
            e.Property(x => x.AlertSeverity).HasMaxLength(16);
            e.Property(x => x.Disk).HasMaxLength(64);
            e.Property(x => x.Ip).HasMaxLength(255);
            e.Property(x => x.SvcName).HasMaxLength(255);
            e.Property(x => x.LogName).HasMaxLength(32);
            e.Property(x => x.EventType).HasMaxLength(32);
            e.Property(x => x.EventSource).HasMaxLength(255);
            e.Property(x => x.FailWhen).HasMaxLength(16);
            e.HasIndex(x => x.AgentId);
            e.HasIndex(x => x.PolicyId);
            e.HasOne<Agent>().WithMany().HasForeignKey(x => x.AgentId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<Policy>().WithMany().HasForeignKey(x => x.PolicyId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<Script>().WithMany().HasForeignKey(x => x.ScriptId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<CheckResult>(e =>
        {
            e.ToTable("check_results");
            e.HasIndex(x => new { x.AgentId, x.CheckId }).IsUnique();
            e.Property(x => x.Status).HasMaxLength(16);
            e.Property(x => x.AlertSeverity).HasMaxLength(16);
            e.Property(x => x.ExtraDetails).HasColumnType("jsonb");
            e.HasOne<Agent>().WithMany().HasForeignKey(x => x.AgentId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<Check>().WithMany().HasForeignKey(x => x.CheckId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<CheckHistory>(e =>
        {
            e.ToTable("check_history");
            e.Property(x => x.Status).HasMaxLength(16);
            e.HasIndex(x => new { x.CheckId, x.AgentId, x.Time });
            e.HasIndex(x => x.Time);
        });

        builder.Entity<AutomatedTask>(e =>
        {
            e.ToTable("tasks");
            e.Property(x => x.Name).HasMaxLength(255);
            e.Property(x => x.AlertSeverity).HasMaxLength(16);
            e.Property(x => x.Actions).HasColumnType("jsonb");
            e.Property(x => x.ScheduleType).HasMaxLength(32);
            e.Property(x => x.Time).HasMaxLength(5);
            e.HasIndex(x => x.AgentId);
            e.HasIndex(x => x.PolicyId);
            e.HasOne<Agent>().WithMany().HasForeignKey(x => x.AgentId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<Policy>().WithMany().HasForeignKey(x => x.PolicyId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<Check>().WithMany().HasForeignKey(x => x.AssignedCheckId).OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<TaskResult>(e =>
        {
            e.ToTable("task_results");
            e.HasIndex(x => new { x.AgentId, x.TaskId }).IsUnique();
            e.Property(x => x.Status).HasMaxLength(16);
            e.HasOne<Agent>().WithMany().HasForeignKey(x => x.AgentId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<AutomatedTask>().WithMany().HasForeignKey(x => x.TaskId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<TaskDispatch>(e =>
        {
            e.ToTable("task_dispatches");
            e.HasIndex(x => new { x.TaskId, x.AgentId, x.Slot }).IsUnique();
            e.HasIndex(x => x.Slot);
        });

        builder.Entity<Alert>(e =>
        {
            e.ToTable("alerts");
            e.Property(x => x.AlertType).HasMaxLength(16);
            e.Property(x => x.Severity).HasMaxLength(16);
            e.Property(x => x.Message).HasMaxLength(2000);
            e.HasIndex(x => new { x.Resolved, x.CreatedAt });
            e.HasIndex(x => new { x.AgentId, x.CheckId, x.TaskId, x.Resolved });
            e.HasOne(x => x.Agent).WithMany().HasForeignKey(x => x.AgentId).OnDelete(DeleteBehavior.Cascade);
            e.Property(x => x.SubjectKey).HasMaxLength(64);
            e.HasIndex(x => new { x.SnmpDeviceId, x.Resolved });
            e.HasOne(x => x.SnmpDevice).WithMany().HasForeignKey(x => x.SnmpDeviceId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.WebAppId, x.Resolved });
            e.HasOne(x => x.WebApp).WithMany().HasForeignKey(x => x.WebAppId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<AlertTemplate>(e =>
        {
            e.ToTable("alert_templates");
            e.Property(x => x.Name).HasMaxLength(255);
            e.HasIndex(x => x.Name).IsUnique();
            e.Property(x => x.EmailRecipients).HasColumnType("text[]");
            e.Property(x => x.EmailSeverities).HasColumnType("text[]");
            e.Property(x => x.WebhookSeverities).HasColumnType("text[]");
            e.Property(x => x.DashboardSeverities).HasColumnType("text[]");
            e.Property(x => x.WebhookUrl).HasMaxLength(2000);
        });

        builder.Entity<WinUpdate>(e =>
        {
            e.ToTable("win_updates");
            e.Property(x => x.UpdateGuid).HasMaxLength(64);
            e.Property(x => x.Kb).HasMaxLength(32);
            e.Property(x => x.Severity).HasMaxLength(32);
            e.Property(x => x.Action).HasMaxLength(16);
            e.Property(x => x.Result).HasMaxLength(16);
            e.HasIndex(x => new { x.AgentId, x.UpdateGuid }).IsUnique();
            e.HasOne<Agent>().WithMany().HasForeignKey(x => x.AgentId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<PatchPolicy>(e =>
        {
            e.ToTable("patch_policies");
            e.HasIndex(x => x.PolicyId).IsUnique();
            e.HasIndex(x => x.AgentId).IsUnique();
            e.HasOne<Agent>().WithMany().HasForeignKey(x => x.AgentId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<Policy>().WithMany().HasForeignKey(x => x.PolicyId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<PendingAction>(e =>
        {
            e.ToTable("pending_actions");
            e.Property(x => x.Type).HasMaxLength(32);
            e.Property(x => x.Status).HasMaxLength(16);
            e.Property(x => x.Details).HasColumnType("jsonb");
            e.HasIndex(x => new { x.AgentId, x.Status });
            e.HasOne<Agent>().WithMany().HasForeignKey(x => x.AgentId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<AgentSpeedTest>(e =>
        {
            e.ToTable("agent_speed_tests");
            e.Property(x => x.Mode).HasMaxLength(16);
            e.Property(x => x.Status).HasMaxLength(16);
            e.Property(x => x.Phase).HasMaxLength(16);
            e.Property(x => x.RequestedBy).HasMaxLength(200);
            e.Property(x => x.Report).HasColumnType("jsonb");
            e.Property(x => x.Error).HasMaxLength(1000);
            e.HasIndex(x => new { x.AgentId, x.CreatedAt });
            e.HasOne<Agent>().WithMany().HasForeignKey(x => x.AgentId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<AgentPeripheralTest>(e =>
        {
            e.ToTable("agent_peripheral_tests");
            e.Property(x => x.Section).HasMaxLength(16);
            e.Property(x => x.Status).HasMaxLength(16);
            e.Property(x => x.RequestedBy).HasMaxLength(200);
            e.Property(x => x.Username).HasMaxLength(256);
            e.Property(x => x.EndedBy).HasMaxLength(200);
            e.Property(x => x.State).HasColumnType("jsonb");
            e.HasIndex(x => new { x.AgentId, x.CreatedAt });
            e.HasOne<Agent>().WithMany().HasForeignKey(x => x.AgentId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<CoreSettings>(e =>
        {
            e.ToTable("core_settings");
            e.Property(x => x.Id).ValueGeneratedNever();
            e.Property(x => x.TimeZone).HasMaxLength(64);
            e.Property(x => x.IncidentSeverities).HasColumnType("text[]");
            e.Property(x => x.IncidentPriority).HasMaxLength(16);
            e.Property(x => x.SelfServiceTasks).HasColumnType("text[]");
        });

        ConfigureTickets(builder);
        ConfigureInventory(builder);
        ConfigureCare(builder);
        ConfigureLogsSnmp(builder);
        ConfigureReportsSso(builder);
        ConfigureAssistant(builder);

        builder.Entity<Client>().HasOne<Policy>().WithMany().HasForeignKey(c => c.ServerPolicyId).OnDelete(DeleteBehavior.SetNull);
        builder.Entity<Client>().HasOne<Policy>().WithMany().HasForeignKey(c => c.WorkstationPolicyId).OnDelete(DeleteBehavior.SetNull);
        builder.Entity<Client>().HasOne<AlertTemplate>().WithMany().HasForeignKey(c => c.AlertTemplateId).OnDelete(DeleteBehavior.SetNull);
        builder.Entity<Site>().HasOne<Policy>().WithMany().HasForeignKey(c => c.ServerPolicyId).OnDelete(DeleteBehavior.SetNull);
        builder.Entity<Site>().HasOne<Policy>().WithMany().HasForeignKey(c => c.WorkstationPolicyId).OnDelete(DeleteBehavior.SetNull);
        builder.Entity<Site>().HasOne<AlertTemplate>().WithMany().HasForeignKey(c => c.AlertTemplateId).OnDelete(DeleteBehavior.SetNull);
        builder.Entity<Agent>().HasOne<Policy>().WithMany().HasForeignKey(a => a.PolicyId).OnDelete(DeleteBehavior.SetNull);
        builder.Entity<Agent>().HasOne<AlertTemplate>().WithMany().HasForeignKey(a => a.AlertTemplateId).OnDelete(DeleteBehavior.SetNull);
    }

    private static void ConfigureTickets(ModelBuilder builder)
    {
        builder.Entity<TicketQueue>(e =>
        {
            e.ToTable("ticket_queues");
            e.Property(x => x.Name).HasMaxLength(100);
            e.Property(x => x.Description).HasMaxLength(500);
            e.HasIndex(x => x.Name).IsUnique();
        });

        builder.Entity<Ticket>(e =>
        {
            e.ToTable("tickets");
            e.Property(x => x.Type).HasMaxLength(16);
            e.Property(x => x.Title).HasMaxLength(200);
            e.Property(x => x.Description).HasMaxLength(20000);
            e.Property(x => x.Status).HasMaxLength(16);
            e.Property(x => x.Priority).HasMaxLength(16);
            e.Property(x => x.RequesterName).HasMaxLength(200);
            e.Property(x => x.RequesterUsername).HasMaxLength(256);
            e.Property(x => x.RequesterEmail).HasMaxLength(256);
            e.Property(x => x.Source).HasMaxLength(16);
            e.Property(x => x.LastMessageAuthor).HasMaxLength(16);
            e.Property(x => x.ResolutionKind).HasMaxLength(16);
            e.Property(x => x.Resolution).HasMaxLength(20000);
            e.HasIndex(x => new { x.Status, x.UpdatedAt });
            e.HasIndex(x => new { x.AssignedToId, x.Status });
            e.HasIndex(x => new { x.AgentId, x.RequesterUsername });
            e.HasIndex(x => x.AlertId);
            e.HasOne(x => x.Queue).WithMany().HasForeignKey(x => x.QueueId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Agent>().WithMany().HasForeignKey(x => x.AgentId).OnDelete(DeleteBehavior.SetNull);
            e.HasOne<Client>().WithMany().HasForeignKey(x => x.ClientId).OnDelete(DeleteBehavior.SetNull);
            e.HasOne<Site>().WithMany().HasForeignKey(x => x.SiteId).OnDelete(DeleteBehavior.SetNull);
            e.HasOne<AppUser>().WithMany().HasForeignKey(x => x.AssignedToId).OnDelete(DeleteBehavior.SetNull);
            e.HasOne<AppUser>().WithMany().HasForeignKey(x => x.CreatedById).OnDelete(DeleteBehavior.SetNull);
            e.HasOne<AppUser>().WithMany().HasForeignKey(x => x.ResolvedById).OnDelete(DeleteBehavior.SetNull);
            e.HasOne<Alert>().WithMany().HasForeignKey(x => x.AlertId).OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<TicketRotationMember>(e =>
        {
            e.ToTable("ticket_rotation_members");
            e.HasKey(x => x.UserId);
            e.Property(x => x.QueueIds).HasColumnType("integer[]");
            e.HasOne<AppUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<TicketMessage>(e =>
        {
            e.ToTable("ticket_messages");
            e.Property(x => x.AuthorType).HasMaxLength(16);
            e.Property(x => x.AuthorName).HasMaxLength(200);
            e.Property(x => x.Body).HasMaxLength(20000);
            e.HasIndex(x => new { x.TicketId, x.CreatedAt });
            e.HasOne<Ticket>().WithMany().HasForeignKey(x => x.TicketId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<TicketAttachment>(e =>
        {
            e.ToTable("ticket_attachments");
            e.Property(x => x.FileName).HasMaxLength(255);
            e.Property(x => x.ContentType).HasMaxLength(128);
            e.Property(x => x.UploadedBy).HasMaxLength(200);
            e.HasIndex(x => x.TicketId);
            e.HasIndex(x => x.MessageId);
            e.HasOne<Ticket>().WithMany().HasForeignKey(x => x.TicketId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<TicketMessage>().WithMany().HasForeignKey(x => x.MessageId).OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<TicketAttachmentData>(e =>
        {
            e.ToTable("ticket_attachment_data");
            e.HasKey(x => x.AttachmentId);
            e.HasOne<TicketAttachment>().WithOne().HasForeignKey<TicketAttachmentData>(x => x.AttachmentId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<TimeEntry>(e =>
        {
            e.ToTable("time_entries");
            e.Property(x => x.Description).HasMaxLength(1000);
            e.HasIndex(x => x.TicketId);
            e.HasOne<Ticket>().WithMany().HasForeignKey(x => x.TicketId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<AppUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<SlaRule>(e =>
        {
            e.ToTable("sla_rules");
            e.HasKey(x => x.Priority);
            e.Property(x => x.Priority).HasMaxLength(16);
            e.HasData(SlaRule.Defaults());
        });

        builder.Entity<TrayToken>(e =>
        {
            e.ToTable("tray_tokens");
            e.Property(x => x.Username).HasMaxLength(256);
            e.Property(x => x.TokenHash).HasMaxLength(64);
            e.HasIndex(x => x.TokenHash).IsUnique();
            e.HasIndex(x => x.ExpiresAt);
            e.HasOne<Agent>().WithMany().HasForeignKey(x => x.AgentId).OnDelete(DeleteBehavior.Cascade);
        });
    }

    private static void ConfigureInventory(ModelBuilder builder)
    {
        builder.Entity<Asset>(e =>
        {
            e.ToTable("assets");
            e.Property(x => x.Type).HasMaxLength(32);
            e.Property(x => x.Name).HasMaxLength(200);
            e.Property(x => x.Manufacturer).HasMaxLength(200);
            e.Property(x => x.Model).HasMaxLength(200);
            e.Property(x => x.SerialNumber).HasMaxLength(200);
            e.Property(x => x.AssetTag).HasMaxLength(100);
            e.Property(x => x.Status).HasMaxLength(16);
            e.Property(x => x.Location).HasMaxLength(200);
            e.Property(x => x.IpAddress).HasMaxLength(64);
            e.Property(x => x.MacAddress).HasMaxLength(32);
            e.Property(x => x.Notes).HasMaxLength(5000);
            e.HasIndex(x => x.AgentId).IsUnique();
            e.HasIndex(x => new { x.ClientId, x.Type });
            e.HasIndex(x => x.AssetTag);
            e.HasOne<Client>().WithMany().HasForeignKey(x => x.ClientId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<Site>().WithMany().HasForeignKey(x => x.SiteId).OnDelete(DeleteBehavior.SetNull);
            e.HasOne<Agent>().WithMany().HasForeignKey(x => x.AgentId).OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<Person>(e =>
        {
            e.ToTable("people");
            e.Property(x => x.Name).HasMaxLength(200);
            e.Property(x => x.Email).HasMaxLength(256);
            e.Property(x => x.Phone).HasMaxLength(64);
            e.Property(x => x.Department).HasMaxLength(200);
            e.Property(x => x.JobTitle).HasMaxLength(200);
            e.Property(x => x.Username).HasMaxLength(256);
            e.HasIndex(x => new { x.ClientId, x.Username });
            e.HasOne<Client>().WithMany().HasForeignKey(x => x.ClientId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<AssetAssignment>(e =>
        {
            e.ToTable("asset_assignments");
            e.Property(x => x.AssignedBy).HasMaxLength(200);
            e.Property(x => x.Notes).HasMaxLength(1000);
            e.HasIndex(x => new { x.AssetId, x.AssignedAt });
            e.HasIndex(x => x.AssetId).IsUnique().HasFilter("\"UnassignedAt\" IS NULL").HasDatabaseName("IX_asset_assignments_open");
            e.HasIndex(x => x.PersonId);
            e.HasOne<Asset>().WithMany().HasForeignKey(x => x.AssetId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<Person>().WithMany().HasForeignKey(x => x.PersonId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Network>(e =>
        {
            e.ToTable("networks");
            e.Property(x => x.Name).HasMaxLength(200);
            e.Property(x => x.Cidr).HasMaxLength(64);
            e.Property(x => x.VlanName).HasMaxLength(100);
            e.Property(x => x.Gateway).HasMaxLength(64);
            e.Property(x => x.DnsServers).HasMaxLength(500);
            e.Property(x => x.DhcpRange).HasMaxLength(200);
            e.Property(x => x.Description).HasMaxLength(5000);
            e.HasIndex(x => x.ClientId);
            e.HasOne<Client>().WithMany().HasForeignKey(x => x.ClientId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<Site>().WithMany().HasForeignKey(x => x.SiteId).OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<IpRecord>(e =>
        {
            e.ToTable("ip_records");
            e.Property(x => x.Address).HasMaxLength(64);
            e.Property(x => x.Hostname).HasMaxLength(200);
            e.Property(x => x.MacAddress).HasMaxLength(32);
            e.Property(x => x.Kind).HasMaxLength(16);
            e.Property(x => x.Description).HasMaxLength(1000);
            e.HasIndex(x => new { x.NetworkId, x.Address }).IsUnique();
            e.HasIndex(x => x.AssetId);
            e.HasOne<Network>().WithMany().HasForeignKey(x => x.NetworkId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<Asset>().WithMany().HasForeignKey(x => x.AssetId).OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<Diagram>(e =>
        {
            e.ToTable("diagrams");
            e.Property(x => x.Name).HasMaxLength(200);
            e.Property(x => x.Data).HasColumnType("jsonb");
            e.Property(x => x.UpdatedBy).HasMaxLength(200);
            e.HasIndex(x => x.ClientId);
            e.HasOne<Client>().WithMany().HasForeignKey(x => x.ClientId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<Site>().WithMany().HasForeignKey(x => x.SiteId).OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<Credential>(e =>
        {
            e.ToTable("credentials");
            e.Property(x => x.Name).HasMaxLength(200);
            e.Property(x => x.Username).HasMaxLength(256);
            e.Property(x => x.Url).HasMaxLength(2000);
            e.Property(x => x.Notes).HasMaxLength(5000);
            e.Property(x => x.UpdatedBy).HasMaxLength(200);
            e.HasIndex(x => x.ClientId);
            e.HasIndex(x => x.AssetId);
            e.HasOne<Client>().WithMany().HasForeignKey(x => x.ClientId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<Site>().WithMany().HasForeignKey(x => x.SiteId).OnDelete(DeleteBehavior.SetNull);
            e.HasOne<Asset>().WithMany().HasForeignKey(x => x.AssetId).OnDelete(DeleteBehavior.SetNull);
            e.HasIndex(x => x.WebAppId);
            e.HasIndex(x => x.AppServerId);
            e.HasOne<WebApp>().WithMany().HasForeignKey(x => x.WebAppId).OnDelete(DeleteBehavior.SetNull);
            e.HasOne<AppServer>().WithMany().HasForeignKey(x => x.AppServerId).OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<DocPage>(e =>
        {
            e.ToTable("doc_pages");
            e.Property(x => x.Title).HasMaxLength(200);
            e.Property(x => x.Body).HasMaxLength(200000);
            e.Property(x => x.UpdatedBy).HasMaxLength(200);
            e.HasIndex(x => x.ClientId);
            e.HasOne<Client>().WithMany().HasForeignKey(x => x.ClientId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<Site>().WithMany().HasForeignKey(x => x.SiteId).OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<DocAttachment>(e =>
        {
            e.ToTable("doc_attachments");
            e.Property(x => x.OwnerType).HasMaxLength(16);
            e.Property(x => x.FileName).HasMaxLength(255);
            e.Property(x => x.ContentType).HasMaxLength(128);
            e.Property(x => x.UploadedBy).HasMaxLength(200);
            e.HasIndex(x => new { x.OwnerType, x.OwnerId });
        });

        builder.Entity<DocAttachmentData>(e =>
        {
            e.ToTable("doc_attachment_data");
            e.HasKey(x => x.AttachmentId);
            e.HasOne<DocAttachment>().WithOne().HasForeignKey<DocAttachmentData>(x => x.AttachmentId).OnDelete(DeleteBehavior.Cascade);
        });
    }

    private static void ConfigureCare(ModelBuilder builder)
    {
        builder.Entity<CareRun>(e =>
        {
            e.ToTable("care_runs");
            e.Property(x => x.RunId).HasMaxLength(40);
            e.Property(x => x.Module).HasMaxLength(64);
            e.Property(x => x.Tasks).HasColumnType("text[]");
            e.Property(x => x.Params).HasColumnType("jsonb");
            e.Property(x => x.Status).HasMaxLength(16);
            e.Property(x => x.RequestedBy).HasMaxLength(256);
            e.Property(x => x.Source).HasMaxLength(16);
            e.Property(x => x.Error).HasMaxLength(2000);
            e.HasIndex(x => x.RunId).IsUnique();
            e.HasIndex(x => new { x.AgentId, x.StartedAt });
            e.HasIndex(x => x.Status);
            e.HasOne<Agent>().WithMany().HasForeignKey(x => x.AgentId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<CareRunEvent>(e =>
        {
            e.ToTable("care_run_events");
            e.Property(x => x.RunId).HasMaxLength(40);
            e.Property(x => x.Type).HasMaxLength(16);
            e.Property(x => x.Data).HasColumnType("jsonb");
            e.HasIndex(x => new { x.RunId, x.Seq }).IsUnique();
            e.HasOne<CareRun>().WithMany().HasForeignKey(x => x.RunId).HasPrincipalKey(x => x.RunId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<RemoteSession>(e =>
        {
            e.ToTable("remote_sessions");
            e.Property(x => x.SessionId).HasMaxLength(32);
            e.Property(x => x.Username).HasMaxLength(256);
            e.Property(x => x.Channels).HasMaxLength(32);
            e.Property(x => x.ConsentMode).HasMaxLength(16);
            e.Property(x => x.ConsentResult).HasMaxLength(16);
            e.Property(x => x.State).HasMaxLength(16);
            e.Property(x => x.EndReason).HasMaxLength(32);
            e.Property(x => x.ViewerIp).HasMaxLength(64);
            e.HasIndex(x => x.SessionId).IsUnique();
            e.HasIndex(x => new { x.AgentId, x.StartedAt });
            e.HasIndex(x => new { x.UserId, x.StartedAt });
            e.HasIndex(x => x.State);
            e.HasOne<Agent>().WithMany().HasForeignKey(x => x.AgentId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<AgentProcedure>(e =>
        {
            e.ToTable("agent_procedures");
            e.Property(x => x.Hostname).HasMaxLength(255);
            e.Property(x => x.Kind).HasMaxLength(32);
            e.Property(x => x.Title).HasMaxLength(500);
            e.Property(x => x.Detail).HasMaxLength(2000);
            e.Property(x => x.Status).HasMaxLength(16);
            e.Property(x => x.Source).HasMaxLength(16);
            e.Property(x => x.UserName).HasMaxLength(256);
            e.Property(x => x.RefType).HasMaxLength(32);
            e.Property(x => x.RefId).HasMaxLength(64);
            e.HasIndex(x => new { x.ClientId, x.StartedAt });
            e.HasIndex(x => new { x.AgentId, x.StartedAt });
            e.HasIndex(x => new { x.UserId, x.StartedAt });
            e.HasIndex(x => x.TicketId);
            e.HasIndex(x => x.TimeEntryId);
            e.HasIndex(x => new { x.RefType, x.RefId });
            // O procedimento sobrevive ao agente, ao chamado, ao apontamento e ao usuario: o indicador nao pode sumir junto.
            e.HasOne<Agent>().WithMany().HasForeignKey(x => x.AgentId).OnDelete(DeleteBehavior.SetNull);
            e.HasOne<Client>().WithMany().HasForeignKey(x => x.ClientId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<Ticket>().WithMany().HasForeignKey(x => x.TicketId).OnDelete(DeleteBehavior.SetNull);
            e.HasOne<TimeEntry>().WithMany().HasForeignKey(x => x.TimeEntryId).OnDelete(DeleteBehavior.SetNull);
            e.HasOne<AppUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<RemoteTransfer>(e =>
        {
            e.ToTable("remote_transfers");
            e.Property(x => x.SessionId).HasMaxLength(32);
            e.Property(x => x.Username).HasMaxLength(256);
            e.Property(x => x.Direction).HasMaxLength(16);
            e.Property(x => x.RemotePath).HasMaxLength(2000);
            e.Property(x => x.Sha256).HasMaxLength(64);
            e.Property(x => x.Status).HasMaxLength(16);
            e.Property(x => x.Error).HasMaxLength(500);
            e.HasIndex(x => x.SessionId);
            e.HasIndex(x => new { x.AgentId, x.StartedAt });
            e.HasOne<Agent>().WithMany().HasForeignKey(x => x.AgentId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<RemotePolicy>(e =>
        {
            e.ToTable("remote_policies");
            e.Property(x => x.Scope).HasMaxLength(16);
            e.Property(x => x.Consent).HasMaxLength(16);
            e.Property(x => x.UpdatedBy).HasMaxLength(256);
            e.HasIndex(x => new { x.Scope, x.ScopeId }).IsUnique();
        });

        builder.Entity<WebcamSessionLog>(e =>
        {
            e.ToTable("agent_webcam_sessions");
            e.Property(x => x.SessionId).HasMaxLength(64);
            e.Property(x => x.Username).HasMaxLength(256);
            e.HasIndex(x => x.SessionId).IsUnique();
            e.HasIndex(x => new { x.AgentId, x.StartedAt });
            e.HasOne(x => x.Agent).WithMany().HasForeignKey(x => x.AgentId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<AgentHealth>(e =>
        {
            e.ToTable("agent_health");
            e.HasKey(x => x.AgentId);
            e.Property(x => x.Grade).HasMaxLength(16);
            e.Property(x => x.Report).HasColumnType("jsonb");
            e.HasOne<Agent>().WithOne().HasForeignKey<AgentHealth>(x => x.AgentId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<KeyCaptureSession>(e =>
        {
            e.ToTable("key_capture_sessions");
            e.Property(x => x.Username).HasMaxLength(256);
            e.Property(x => x.State).HasMaxLength(16);
            e.HasIndex(x => new { x.AgentId, x.StartedAt });
            e.HasIndex(x => x.State);
            e.HasOne<Agent>().WithMany().HasForeignKey(x => x.AgentId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<KeyCaptureEntry>(e =>
        {
            e.ToTable("key_capture_entries");
            e.HasIndex(x => new { x.SessionId, x.CapturedAt });
            e.HasOne<KeyCaptureSession>().WithMany().HasForeignKey(x => x.SessionId).OnDelete(DeleteBehavior.Cascade);
        });
    }

    private static void ConfigureLogsSnmp(ModelBuilder builder)
    {
        builder.Entity<CoreSettings>(e =>
        {
            e.Property(x => x.LogMinLevel).HasMaxLength(16);
            e.Property(x => x.LogWindowsLogs).HasColumnType("text[]");
        });

        // Particionada por mes: a migracao cria a tabela com SQL proprio (PARTITION BY RANGE).
        builder.Entity<SystemLog>(e =>
        {
            e.ToTable("system_logs");
            e.HasKey(x => new { x.Id, x.Time });
            e.Property(x => x.Id).UseIdentityByDefaultColumn();
            e.Property(x => x.Level).HasMaxLength(16);
            e.Property(x => x.Source).HasMaxLength(200);
            e.Property(x => x.Log).HasMaxLength(64);
            e.Property(x => x.Message).HasMaxLength(8000);
            e.Property(x => x.Host).HasMaxLength(255);
            e.HasIndex(x => new { x.AgentId, x.Time });
            e.HasIndex(x => new { x.SnmpDeviceId, x.Time });
            e.HasIndex(x => new { x.ClientId, x.Time });
            e.HasIndex(x => x.Time);
            e.HasIndex(x => new { x.Level, x.Time });
        });

        builder.Entity<LogAlertRule>(e =>
        {
            e.ToTable("log_alert_rules");
            e.Property(x => x.Name).HasMaxLength(200);
            e.Property(x => x.MinLevel).HasMaxLength(16);
            e.Property(x => x.SourceContains).HasMaxLength(200);
            e.Property(x => x.MessageContains).HasMaxLength(500);
            e.Property(x => x.Severity).HasMaxLength(16);
            e.HasOne<Client>().WithMany().HasForeignKey(x => x.ClientId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<SnmpDevice>(e =>
        {
            e.ToTable("snmp_devices");
            e.Property(x => x.Name).HasMaxLength(200);
            e.Property(x => x.Host).HasMaxLength(255);
            e.Property(x => x.Version).HasMaxLength(8);
            e.Property(x => x.CommunityEncrypted).HasMaxLength(1000);
            e.Property(x => x.V3Username).HasMaxLength(200);
            e.Property(x => x.V3SecurityLevel).HasMaxLength(16);
            e.Property(x => x.V3AuthProtocol).HasMaxLength(16);
            e.Property(x => x.V3AuthPasswordEncrypted).HasMaxLength(1000);
            e.Property(x => x.V3PrivProtocol).HasMaxLength(16);
            e.Property(x => x.V3PrivPasswordEncrypted).HasMaxLength(1000);
            e.Property(x => x.TrapSeverity).HasMaxLength(16);
            e.Property(x => x.Status).HasMaxLength(16);
            e.Property(x => x.LastError).HasMaxLength(1000);
            e.Property(x => x.SysName).HasMaxLength(255);
            e.Property(x => x.SysDescr).HasMaxLength(1000);
            e.Property(x => x.SysObjectId).HasMaxLength(255);
            e.Property(x => x.SysLocation).HasMaxLength(255);
            e.Property(x => x.SysContact).HasMaxLength(255);
            e.HasIndex(x => x.ClientId);
            e.HasIndex(x => x.CollectorAgentId);
            e.HasIndex(x => x.Host);
            e.HasOne<Client>().WithMany().HasForeignKey(x => x.ClientId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<Site>().WithMany().HasForeignKey(x => x.SiteId).OnDelete(DeleteBehavior.SetNull);
            e.HasOne<Agent>().WithMany().HasForeignKey(x => x.CollectorAgentId).OnDelete(DeleteBehavior.SetNull);
            e.HasOne<Asset>().WithMany().HasForeignKey(x => x.AssetId).OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<SnmpInterface>(e =>
        {
            e.ToTable("snmp_interfaces");
            e.HasKey(x => new { x.DeviceId, x.Index });
            e.Property(x => x.Name).HasMaxLength(255);
            e.Property(x => x.Descr).HasMaxLength(255);
            e.Property(x => x.Alias).HasMaxLength(255);
            e.Property(x => x.AdminStatus).HasMaxLength(16);
            e.Property(x => x.OperStatus).HasMaxLength(16);
            e.Property(x => x.LastIn).HasPrecision(20, 0);
            e.Property(x => x.LastOut).HasPrecision(20, 0);
            e.HasOne<SnmpDevice>().WithMany().HasForeignKey(x => x.DeviceId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<SnmpSensor>(e =>
        {
            e.ToTable("snmp_sensors");
            e.Property(x => x.Name).HasMaxLength(200);
            e.Property(x => x.Oid).HasMaxLength(255);
            e.Property(x => x.Unit).HasMaxLength(32);
            e.Property(x => x.LastText).HasMaxLength(500);
            e.HasIndex(x => x.DeviceId);
            e.HasOne<SnmpDevice>().WithMany().HasForeignKey(x => x.DeviceId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<SnmpSample>(e =>
        {
            e.ToTable("snmp_samples");
            e.HasKey(x => new { x.DeviceId, x.Metric, x.Time });
            e.Property(x => x.Metric).HasMaxLength(64);
            e.HasIndex(x => x.Time);
        });
    }

    private static void ConfigureReportsSso(ModelBuilder builder)
    {
        builder.Entity<ReportRun>(e =>
        {
            e.ToTable("report_runs");
            e.Property(x => x.Type).HasMaxLength(32);
            e.Property(x => x.Title).HasMaxLength(200);
            e.Property(x => x.Format).HasMaxLength(8);
            e.Property(x => x.Status).HasMaxLength(16);
            e.Property(x => x.Error).HasMaxLength(2000);
            e.Property(x => x.FileName).HasMaxLength(255);
            e.Property(x => x.Params).HasColumnType("jsonb");
            e.Property(x => x.RequestedBy).HasMaxLength(256);
            e.Property(x => x.EmailedTo).HasColumnType("text[]");
            e.HasIndex(x => x.CreatedAt);
            e.HasIndex(x => new { x.ScheduleId, x.CreatedAt });
            e.HasOne<ReportSchedule>().WithMany().HasForeignKey(x => x.ScheduleId).OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<ReportSchedule>(e =>
        {
            e.ToTable("report_schedules");
            e.Property(x => x.Name).HasMaxLength(200);
            e.Property(x => x.Type).HasMaxLength(32);
            e.Property(x => x.Params).HasColumnType("jsonb");
            e.Property(x => x.Format).HasMaxLength(8);
            e.Property(x => x.Frequency).HasMaxLength(16);
            e.Property(x => x.Time).HasMaxLength(5);
            e.Property(x => x.Recipients).HasColumnType("text[]");
            e.Property(x => x.LastStatus).HasMaxLength(16);
            e.Property(x => x.CreatedBy).HasMaxLength(256);
        });

        builder.Entity<ReportDispatch>(e =>
        {
            e.ToTable("report_dispatches");
            e.HasIndex(x => new { x.ScheduleId, x.Slot }).IsUnique();
            e.HasOne<ReportSchedule>().WithMany().HasForeignKey(x => x.ScheduleId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<OidcProvider>(e =>
        {
            e.ToTable("oidc_providers");
            e.Ignore(x => x.LoginProvider);
            e.Property(x => x.Name).HasMaxLength(100);
            e.Property(x => x.Authority).HasMaxLength(500);
            e.Property(x => x.ClientId).HasMaxLength(255);
            e.Property(x => x.ClientSecretEncrypted).HasMaxLength(2000);
            e.Property(x => x.Scopes).HasMaxLength(500);
            e.Property(x => x.UsernameClaim).HasMaxLength(100);
            e.Property(x => x.AllowedDomains).HasColumnType("text[]");
            e.HasIndex(x => x.Name).IsUnique();
            e.HasOne<AppRole>().WithMany().HasForeignKey(x => x.DefaultRoleId).OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<PushSubscription>(e =>
        {
            e.ToTable("push_subscriptions");
            e.Property(x => x.Endpoint).HasMaxLength(2000);
            e.Property(x => x.P256dh).HasMaxLength(200);
            e.Property(x => x.Auth).HasMaxLength(100);
            e.Property(x => x.Device).HasMaxLength(100);
            e.HasIndex(x => x.Endpoint).IsUnique();
            e.HasIndex(x => x.UserId);
            e.HasOne<AppUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<CoreSettings>(e =>
        {
            e.Property(x => x.PushPublicKey).HasMaxLength(200);
            e.Property(x => x.PushPrivateKeyProtected).HasMaxLength(2000);
        });
    }

    private static void ConfigureAssistant(ModelBuilder builder)
    {
        builder.Entity<CoreSettings>(e =>
        {
            e.Property(x => x.AnthropicKeyProtected).HasMaxLength(2000);
            e.Property(x => x.AnthropicKeyHint).HasMaxLength(16);
            e.Property(x => x.AssistantModel).HasMaxLength(64);
            e.Property(x => x.AssistantName).HasMaxLength(100);
            e.Property(x => x.AssistantAgentId).HasMaxLength(100);
            e.Property(x => x.AssistantInstructions).HasMaxLength(20000);
            e.Property(x => x.AssistantNativePermissions).HasColumnType("text[]");
            e.Property(x => x.AssistantAgentPermissions).HasColumnType("text[]");
            e.Property(x => x.AssistantChatEffort).HasMaxLength(16);
            e.Property(x => x.AssistantLogEffort).HasMaxLength(16);
            e.Property(x => x.LogInsightsMinLevel).HasMaxLength(16);
        });

        builder.Entity<Ticket>(e => e.Property(x => x.AssistantState).HasMaxLength(16));

        builder.Entity<AssistantSession>(e =>
        {
            e.ToTable("assistant_sessions");
            e.Property(x => x.Executor).HasMaxLength(16);
            e.Property(x => x.ExecutorName).HasMaxLength(200);
            e.Property(x => x.Title).HasMaxLength(200);
            e.Property(x => x.Status).HasMaxLength(24);
            e.Property(x => x.Messages).HasColumnType("jsonb");
            e.Property(x => x.Pending).HasColumnType("jsonb");
            e.Property(x => x.Error).HasMaxLength(2000);
            e.HasIndex(x => new { x.UserId, x.UpdatedAt });
            e.HasOne<AppUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<FaqEntry>(e =>
        {
            e.ToTable("faq_entries");
            e.Property(x => x.Question).HasMaxLength(300);
            e.Property(x => x.Answer).HasMaxLength(20000);
            e.Property(x => x.Tags).HasColumnType("text[]");
            e.Property(x => x.UpdatedBy).HasMaxLength(200);
            e.Property(x => x.Category).HasMaxLength(80);
            e.Property(x => x.Status).HasMaxLength(16);
            e.Property(x => x.Source).HasMaxLength(16);
            e.Property(x => x.SuggestedBy).HasMaxLength(300);
            e.Ignore(x => x.Guides);
            e.HasIndex(x => x.ClientId);
            e.HasIndex(x => x.Status);
            e.HasIndex(x => x.SourceTicketId);
            e.HasOne<Client>().WithMany().HasForeignKey(x => x.ClientId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<Ticket>().WithMany().HasForeignKey(x => x.SourceTicketId).OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<LogInsightReport>(e =>
        {
            e.ToTable("log_insight_reports");
            e.Property(x => x.Status).HasMaxLength(16);
            e.Property(x => x.Model).HasMaxLength(64);
            e.Property(x => x.Summary).HasMaxLength(8000);
            e.Property(x => x.Content).HasColumnType("jsonb");
            e.Property(x => x.Error).HasMaxLength(2000);
            e.HasIndex(x => x.CreatedAt);
        });
    }
}
