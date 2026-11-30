// Tipos espelhando docs/api/fase0-auth.md. Datas sao strings ISO 8601 UTC.

export interface ProblemDetails {
  type?: string;
  title?: string;
  status?: number;
  detail?: string;
  instance?: string;
  code?: ErrorCode;
  errors?: Record<string, string[]>;
}

export type ErrorCode =
  | 'VALIDATION_ERROR'
  | 'UNAUTHENTICATED'
  | 'INVALID_CREDENTIALS'
  | 'INVALID_CODE'
  | 'INVALID_TOKEN'
  | 'MFA_REQUIRED'
  | 'FORBIDDEN'
  | 'LOCKED_OUT'
  | 'NOT_FOUND'
  | 'CONFLICT'
  | 'RATE_LIMITED'
  | 'AGENT_TIMEOUT'
  | 'AGENT_BUSY'
  | 'VAULT_DISABLED'
  | 'VAULT_KEY_MISMATCH'
  | 'HOST_KEY_MISMATCH'
  | 'SSH_AUTH_FAILED'
  | 'SSH_UNREACHABLE'
  | 'SSH_NO_SECRET'
  | 'SSH_ERROR'
  | 'SSO_PROVIDER_ERROR'
  | 'SSO_INVALID_STATE'
  | 'SSO_INVALID_TOKEN'
  | 'SSO_USER_NOT_FOUND'
  | 'SSO_USER_DISABLED'
  | 'SSO_DOMAIN_NOT_ALLOWED'
  | 'PASSWORD_LOGIN_DISABLED'
  | 'REMOTE_DISABLED'
  | 'AGENT_OFFLINE'
  | 'REMOTE_UNSUPPORTED'
  | 'REMOTE_WAYLAND'
  | 'SESSION_LIMIT'
  | 'NO_INTERACTIVE_SESSION'
  | 'AGENT_ERROR'
  | 'SESSION_ENDED'
  | 'FILE_EXISTS'
  | 'FILE_TOO_LARGE'
  | 'INVALID_PATH';

export interface Paged<T> {
  items: T[];
  total: number;
  page: number;
  pageSize: number;
}

// Sessao

export type LoginStatus = 'ok' | 'requires2fa' | 'requires2faSetup';

export interface LoginRequest {
  username: string;
  password: string;
  rememberMe?: boolean;
}

export interface LoginResponse {
  status: LoginStatus;
}

export interface LoginTwoFactorRequest {
  code: string;
  rememberMe?: boolean;
  /** Este aparelho deixa de pedir o codigo por um prazo fixo: celular 30 dias, computador 7. */
  rememberDevice?: boolean;
  /** Tipo do aparelho, que define o prazo; sem ele o servidor usa o do computador. */
  device?: 'phone' | 'computer';
}

export interface RememberedDeviceDto {
  remembered: boolean;
  expiresAt: string | null;
}

// Biometria (passkeys / WebAuthn). Os binarios chegam em base64url, como no JSON do WebAuthn.

interface PasskeyDescriptorJson {
  id: string;
  type: string;
  transports?: string[];
}

export interface PasskeyCreationOptionsJson {
  rp: { id?: string; name: string };
  user: { id: string; name: string; displayName: string };
  challenge: string;
  pubKeyCredParams: { type: string; alg: number }[];
  timeout?: number;
  excludeCredentials?: PasskeyDescriptorJson[];
  authenticatorSelection?: Record<string, unknown>;
  attestation?: string;
}

export interface PasskeyRequestOptionsJson {
  challenge: string;
  rpId?: string;
  timeout?: number;
  allowCredentials?: PasskeyDescriptorJson[];
  userVerification?: string;
}

export interface PasskeyDto {
  id: string;
  name: string;
  createdAt: string;
  /** Copiada para a nuvem do aparelho (iCloud, Google). */
  synced: boolean;
}

export interface PasskeyRegisterRequest {
  credential: Record<string, unknown>;
  name?: string;
}

export interface PasskeyLoginRequest {
  credential: Record<string, unknown>;
  rememberMe?: boolean;
}

export interface LoginRecoveryRequest {
  recoveryCode: string;
}

export interface StatusOkResponse {
  status: 'ok';
}

export interface TwoFactorSetupDto {
  sharedKey: string;
  otpauthUri: string;
}

export interface EnableTwoFactorRequest {
  code: string;
}

export interface EnableTwoFactorResponse {
  status: 'ok';
  recoveryCodes: string[];
}

export interface ChangePasswordRequest {
  currentPassword: string;
  newPassword: string;
}

export interface MeDto {
  id: string;
  username: string;
  email: string;
  fullName: string;
  isSuperuser: boolean;
  roles: string[];
  permissions: string[];
  twoFactorEnabled: boolean;
  mfaSatisfied: boolean;
}

// Usuarios

export interface RoleRef {
  id: string;
  name: string;
}

export interface ClientRef {
  id: number;
  name: string;
}

export interface UserDto {
  id: string;
  username: string;
  email: string;
  fullName: string;
  isActive: boolean;
  twoFactorEnabled: boolean;
  roles: RoleRef[];
  lastLoginAt: string | null;
  createdAt: string;
  /** Falso: o usuário só vê os clientes de `clients` (papéis de administrador veem todos). */
  allClients: boolean;
  clients: ClientRef[];
  /** Fase 9: vinculos SSO e senha local (garantidos no GET /api/users/{id}). */
  ssoLogins?: UserSsoLogin[];
  hasPassword?: boolean;
  /** Criado por convite e ainda sem senha nem acesso. */
  invitePending: boolean;
  /** Todos os papéis do usuário são restritos: ele só vê os clientes deles (cruzados com `clients`, se restrito). */
  rolesRestrictClients: boolean;
  /** So na criacao com convite: o usuario foi criado, mas o e-mail nao saiu. */
  inviteError?: string | null;
}

export interface UserSsoLogin {
  providerId: number;
  providerName: string;
}

export interface ListUsersParams {
  page: number;
  pageSize: number;
  search?: string;
}

export interface CreateUserRequest {
  username: string;
  email: string;
  fullName: string;
  /** Omitida quando sendInvite: o proprio usuario define a senha pelo link. */
  password?: string;
  roleIds: string[];
  isActive: boolean;
  sendInvite?: boolean;
  allClients: boolean;
  /** Clientes liberados quando allClients é falso. */
  clientIds: number[];
}

export interface UpdateUserRequest {
  email: string;
  fullName: string;
  roleIds: string[];
  isActive: boolean;
  allClients: boolean;
  clientIds: number[];
}

export interface ResetPasswordRequest {
  newPassword: string;
}

export interface ForgotPasswordRequest {
  login: string;
}

export interface ResetPasswordWithTokenRequest {
  userId: string;
  token: string;
  newPassword: string;
}

export interface InviteInfoDto {
  username: string;
  fullName: string;
}

export interface AcceptInviteRequest {
  userId: string;
  token: string;
  password: string;
}

// Papeis

export interface RoleDto {
  id: string;
  name: string;
  isSuperuser: boolean;
  permissions: string[];
  userCount: number;
  /** Falso: quem só tem papéis restritos vê apenas a soma dos `clients` deles. Superusuário ignora. */
  allClients: boolean;
  clients: ClientRef[];
}

export interface PermissionDto {
  key: string;
  group: string;
  description: string;
}

export interface SaveRoleRequest {
  name: string;
  isSuperuser: boolean;
  permissions: string[];
  /** Omitidos, o acesso a clientes fica como está (papel novo: todos). */
  allClients?: boolean;
  clientIds?: number[];
}

// Chaves de API

export interface ApiKeyDto {
  id: string;
  name: string;
  prefix: string;
  username: string;
  expiresAt: string | null;
  createdAt: string;
  lastUsedAt: string | null;
}

export interface CreateApiKeyRequest {
  name: string;
  expiresAt?: string;
  /** Dono da chave quando não é quem cria (só superusuários), por exemplo o usuário de um agente de IA. */
  userId?: string;
}

export type CreatedApiKeyDto = ApiKeyDto & { key: string };

// Auditoria

export interface AuditDto {
  id: string;
  timestamp: string;
  username: string | null;
  action: string;
  objectType: string | null;
  objectId: string | null;
  message: string | null;
  ipAddress: string | null;
  /** Agente de IA que executou a ação a pedido de username (coautoria). */
  agent?: string | null;
}

export interface ListAuditParams {
  page: number;
  pageSize: number;
  username?: string;
  action?: string;
  from?: string;
  to?: string;
}

// Clientes e sites (docs/api/fase1-agente.md, secao 7)

export interface SiteDto {
  id: number;
  clientId: number;
  name: string;
  agentCount: number;
}

export interface ClientDto {
  id: number;
  name: string;
  agentCount: number;
  sites: SiteDto[];
}

export interface CreateClientRequest {
  name: string;
  siteName: string;
}

export interface NameRequest {
  name: string;
}

// Agentes

export type AgentStatus = 'online' | 'offline' | 'overdue';
export type MonitoringType = 'server' | 'workstation';
export type AgentPlat = 'windows' | 'linux' | 'darwin';
export type InstallerAgentType = 'auto' | MonitoringType;
export type GoArch = 'amd64' | '386' | 'arm64' | 'arm';

export interface AgentListItem {
  id: number;
  agentId: string;
  hostname: string;
  clientId: number;
  clientName: string;
  siteId: number;
  siteName: string;
  monitoringType: MonitoringType;
  plat: string;
  operatingSystem: string | null;
  status: AgentStatus;
  lastSeen: string | null;
  version: string;
  loggedInUsername: string | null;
  lastLoggedInUser: string | null;
  publicIp: string | null;
  needsReboot: boolean;
  description: string | null;
  /** Pessoa responsavel pelo ativo do inventario ligado ao agente. */
  responsible: PersonRef | null;
  /** Nota do ultimo Health Check (0 a 100) e a classificacao; nulas enquanto nao houver coleta. */
  healthScore?: number | null;
  healthGrade?: HealthGrade | null;
}

export interface AgentDetail extends Omit<AgentListItem, 'responsible' | 'healthScore' | 'healthGrade'> {
  // O contrato escreve "goarch"; o backend serializa "goArch". Aceitar os dois.
  goArch?: string | null;
  goarch?: string | null;
  /** Em GB. */
  totalRam: number | null;
  bootTime: string | null;
  /** JSON enviado pelo agente; validar antes de usar. */
  disks: unknown;
  services: unknown;
  wmi: unknown;
  checkInterval: number;
  offlineTime: number;
  overdueTime: number;
  createdAt: string;
  /** Fase 8: agente marcado como coletor SNMP (quando o backend informar). */
  snmpCollector?: boolean;
}

/** Colunas que a lista de agentes ordena no servidor. */
export type AgentSortColumn = 'status' | 'hostname' | 'client' | 'type' | 'os' | 'user' | 'responsible' | 'version' | 'lastSeen' | 'reboot' | 'health';

export interface ListAgentsParams {
  page: number;
  pageSize: number;
  clientId?: number;
  siteId?: number;
  status?: AgentStatus;
  search?: string;
  sortBy?: AgentSortColumn;
  sortDir?: 'asc' | 'desc';
}

export interface PingResponse {
  status: 'online' | 'offline';
}

// Instalacao e implantacoes

export interface InstallerRequest {
  siteId: number;
  agentType: InstallerAgentType;
  plat: AgentPlat;
  goarch?: GoArch;
  expiresHours: number;
}

export interface InstallerResponse {
  command: string;
  expiresAt: string;
  plat: AgentPlat;
}

export interface DeploymentDto {
  id: number;
  uid: string;
  clientId: number;
  clientName: string;
  siteId: number;
  siteName: string;
  agentType: InstallerAgentType;
  // O contrato escreve "goarch"; o backend serializa "goArch". Aceitar os dois.
  goArch?: string;
  goarch?: string;
  expiresAt: string;
  createdAt: string;
  createdBy: string;
  commands: Partial<Record<AgentPlat, string>>;
}

export interface CreateDeploymentRequest {
  siteId: number;
  agentType: InstallerAgentType;
  goarch?: GoArch;
  expiresAt: string;
}

// Tempo real (hub /hubs/console)

export interface AgentStatusChangedEvent {
  /** Identificador do agente (campo agentId), nao o id numerico. */
  agentId: string;
  status: AgentStatus;
  lastSeen: string | null;
}

// Acoes sobre o agente (docs/api/fase2-acoes.md)

export type CommandShell = 'cmd' | 'powershell' | '/bin/bash' | '/bin/sh' | '/bin/zsh';

export interface CommandRequest {
  shell: CommandShell;
  command: string;
  /** 10 a 3600 segundos. */
  timeout: number;
  runAsUser: boolean;
}

export interface CommandResponse {
  historyId: number;
  output: string;
}

export interface ScriptResults {
  stdout: string;
  stderr: string;
  retcode: number;
  executionTime: number;
}

export type AgentHistoryType = 'cmd_run' | 'script_run';

export interface AgentHistoryDto {
  id: number;
  time: string;
  type: AgentHistoryType;
  command: string | null;
  username: string | null;
  scriptId: number | null;
  scriptName: string | null;
  results: string | null;
  scriptResults: ScriptResults | null;
}

export interface RunScriptRequest {
  scriptId: number;
  args?: string[];
  envVars?: string[];
  timeout?: number;
  runAsUser?: boolean;
}

export type RunScriptResponse = ScriptResults & { historyId: number };

/** POST /api/agents/{id}/rename: a senha do dominio vai so por variavel de ambiente ao agente. */
export interface RenameComputerRequest {
  newName: string;
  restart: boolean;
  domainUser?: string;
  domainPassword?: string;
}

/** retcode do script: 0 pronto (reinicio agendado ou nada a fazer), 3010 falta reiniciar, 1 alerta, 2/3 falha. */
export interface RenameComputerResponse {
  historyId: number;
  retcode: number;
  /** Linha RESULTADO do script, sem o prefixo. */
  result: string;
  stdout: string;
  stderr: string;
}

export interface ProcessDto {
  pid: number;
  name: string;
  username: string;
  memBytes: number;
  cpuPercent: number;
}

export interface WindowsServiceDto {
  name: string;
  displayName: string;
  status: string;
  startType: string;
  autodelay: boolean;
  pid: number;
  binpath: string;
  username: string;
  description: string;
}

export type ServiceAction = 'start' | 'stop' | 'restart';
export type ServiceStartType = 'auto' | 'autodelay' | 'manual' | 'disabled';

export interface SuccessMessage {
  success: boolean;
  message: string;
}

export type EventLogName = 'Application' | 'System' | 'Security';

export interface EventLogEntry {
  source: string;
  eventType: string;
  eventId: number;
  message: string;
  time: string;
}

export type RegistryValueType = 'REG_SZ' | 'REG_EXPAND_SZ' | 'REG_MULTI_SZ' | 'REG_DWORD' | 'REG_QWORD' | 'REG_BINARY';

export interface RegistrySubkey {
  name: string;
  hasSubkeys: boolean;
}

export interface RegistryValue {
  name: string;
  /** Normalmente um RegistryValueType; o agente pode enviar outros (REG_NONE...). */
  type: string;
  data: string;
}

export interface RegistryListing {
  path: string;
  subkeys: RegistrySubkey[];
  values: RegistryValue[];
  hasMore: boolean;
}

export interface RegistryValueRequest {
  path: string;
  name: string;
  type: RegistryValueType;
  data: string;
}

export interface UrlResponse {
  url: string;
}

// Scripts e snippets

export type ScriptShell = 'powershell' | 'cmd' | 'python' | 'shell' | 'nushell' | 'deno';
export type ScriptPlatform = AgentPlat;

export interface ScriptDto {
  id: number;
  name: string;
  description: string;
  category: string;
  shell: ScriptShell;
  body?: string;
  defaultArgs: string[];
  envVars: string[];
  defaultTimeout: number;
  runAsUser: boolean;
  platforms: ScriptPlatform[];
  createdBy: string;
  updatedAt: string;
}

export interface SaveScriptRequest {
  name: string;
  description: string;
  category: string;
  shell: ScriptShell;
  body: string;
  defaultArgs: string[];
  envVars: string[];
  /** 5 a 86400 segundos. */
  defaultTimeout: number;
  runAsUser: boolean;
  platforms: ScriptPlatform[];
}

export interface SnippetDto {
  id: number;
  name: string;
  description: string;
  shell: ScriptShell;
  code: string;
}

export type SaveSnippetRequest = Omit<SnippetDto, 'id'>;

// Configuracoes

export interface KeyDto {
  id: number;
  name: string;
  value: string;
}

export type SaveKeyRequest = Omit<KeyDto, 'id'>;

export interface UrlActionDto {
  id: number;
  name: string;
  description: string;
  pattern: string;
}

export type SaveUrlActionRequest = Omit<UrlActionDto, 'id'>;

// Catalogo de permissoes

export const PERMISSIONS = {
  usersView: 'users.view',
  usersManage: 'users.manage',
  assistantUse: 'assistant.use',
  rolesManage: 'roles.manage',
  apiKeysManage: 'apikeys.manage',
  auditView: 'audit.view',
  settingsManage: 'settings.manage',
  clientsView: 'clients.view',
  clientsManage: 'clients.manage',
  agentsView: 'agents.view',
  agentsManage: 'agents.manage',
  agentsInstall: 'agents.install',
  agentsRun: 'agents.run',
  agentsControl: 'agents.control',
  agentsRemote: 'agents.remote',
  agentsFiles: 'agents.files',
  agentsWebcam: 'agents.webcam',
  scriptsView: 'scripts.view',
  scriptsManage: 'scripts.manage',
  checksManage: 'checks.manage',
  policiesManage: 'policies.manage',
  alertsView: 'alerts.view',
  alertsManage: 'alerts.manage',
  patchesManage: 'patches.manage',
  softwareManage: 'software.manage',
  ticketsView: 'tickets.view',
  ticketsManage: 'tickets.manage',
  inventoryView: 'inventory.view',
  inventoryManage: 'inventory.manage',
  docsView: 'docs.view',
  docsManage: 'docs.manage',
  credentialsReveal: 'credentials.reveal',
  credentialsManage: 'credentials.manage',
  careRun: 'care.run',
  logsView: 'logs.view',
  snmpView: 'snmp.view',
  snmpManage: 'snmp.manage',
  reportsView: 'reports.view',
  reportsManage: 'reports.manage',
  appsView: 'apps.view',
  appsManage: 'apps.manage',
  appsRun: 'apps.run',
  projectsView: 'projects.view',
  projectsManage: 'projects.manage',
} as const;

export type PermissionKey = (typeof PERMISSIONS)[keyof typeof PERMISSIONS];

// Monitoramento e automacao (docs/api/fase3-monitoramento.md)

export type Severity = 'info' | 'warning' | 'error';
export type CheckType = 'diskspace' | 'cpuload' | 'memory' | 'ping' | 'script' | 'winsvc' | 'eventlog';
export type CheckStatus = 'passing' | 'failing' | 'pending';
export type EventType = 'INFO' | 'WARNING' | 'ERROR' | 'AUDIT_SUCCESS' | 'AUDIT_FAILURE';
export type FailWhen = 'contains' | 'not_contains';

export interface CheckDto {
  id: number;
  agentId: number | null;
  policyId: number | null;
  checkType: CheckType;
  name: string;
  /** Segundos; 0 usa o intervalo do agente. */
  runInterval: number;
  failsBeforeAlert: number;
  alertSeverity: Severity;
  warningThreshold: number;
  errorThreshold: number;
  disk: string | null;
  ip: string | null;
  scriptId: number | null;
  scriptArgs: string[];
  envVars: string[];
  timeout: number | null;
  infoReturnCodes: number[];
  warningReturnCodes: number[];
  successReturnCodes: number[];
  svcName: string | null;
  passIfStartPending: boolean;
  passIfSvcNotExist: boolean;
  restartIfStopped: boolean;
  logName: EventLogName | null;
  eventId: number | null;
  eventIdIsWildcard: boolean;
  eventType: EventType | null;
  eventSource: string | null;
  eventMessage: string | null;
  failWhen: FailWhen;
  searchLastDays: number;
  numberOfEventsBeforeAlert: number;
  emailAlert: boolean;
  webhookAlert: boolean;
  dashboardAlert: boolean;
}

export type SaveCheckRequest = Omit<CheckDto, 'id'>;

export interface CheckResultDto {
  status: CheckStatus;
  alertSeverity: Severity | null;
  moreInfo: string | null;
  lastRun: string | null;
  failCount: number;
  stdout: string | null;
  stderr: string | null;
  retcode: number | null;
  executionTime: number | null;
  history: number[];
}

export interface AgentCheckDto {
  check: CheckDto;
  inherited: boolean;
  policyName: string | null;
  result: CheckResultDto | null;
}

export interface CheckHistoryPoint {
  time: string;
  value: number;
  status: CheckStatus;
  results: string | null;
}

export type TaskScheduleType = 'manual' | 'once' | 'daily' | 'weekly' | 'monthly' | 'check_failure';

export interface TaskCommandAction {
  type: 'cmd';
  command: string;
  shell: CommandShell;
  timeout: number;
}

export interface TaskScriptAction {
  type: 'script';
  scriptId: number;
  args: string[];
  envVars: string[];
  timeout: number;
  runAsUser: boolean;
}

export type TaskAction = TaskCommandAction | TaskScriptAction;

export interface TaskDto {
  id: number;
  agentId: number | null;
  policyId: number | null;
  name: string;
  enabled: boolean;
  continueOnError: boolean;
  alertSeverity: Severity;
  actions: TaskAction[];
  scheduleType: TaskScheduleType;
  /** ISO, para "once". */
  runAt: string | null;
  /** "HH:mm" no fuso das configuracoes globais. */
  time: string | null;
  /** 0 = domingo. */
  daysOfWeek: number[];
  dayOfMonth: number | null;
  everyDays?: number | null;
  assignedCheckId: number | null;
  emailAlert: boolean;
  webhookAlert: boolean;
  dashboardAlert: boolean;
}

export type SaveTaskRequest = Omit<TaskDto, 'id' | 'everyDays'>;

export interface TaskResultDto {
  status: string;
  retcode: number | null;
  stdout: string | null;
  stderr: string | null;
  executionTime: number | null;
  lastRun: string | null;
}

export interface AgentTaskDto {
  task: TaskDto;
  inherited: boolean;
  policyName: string | null;
  result: TaskResultDto | null;
  nextRun: string | null;
}

export interface PolicyDto {
  id: number;
  name: string;
  description: string;
  enabled: boolean;
  checkCount: number;
  taskCount: number;
  appliedTo: { clients: number; sites: number; agents: number };
}

export type PatchRule = 'approve' | 'ignore' | 'manual';
export type RebootAfterInstall = 'never' | 'required' | 'always';

export interface PatchPolicy {
  critical: PatchRule;
  important: PatchRule;
  moderate: PatchRule;
  low: PatchRule;
  other: PatchRule;
  runTimeDays: number[];
  runTimeHour: number;
  rebootAfterInstall: RebootAfterInstall;
}

export interface PolicyDetailDto {
  id: number;
  name: string;
  description: string;
  enabled: boolean;
  checks: CheckDto[];
  tasks: TaskDto[];
  patchPolicy: PatchPolicy | null;
}

export interface SavePolicyRequest {
  name: string;
  description: string;
  enabled: boolean;
}

export type AssignmentTarget = 'global' | 'client' | 'site' | 'agent';

export interface PolicyAssignmentRequest {
  target: AssignmentTarget;
  targetId: number | null;
  monitoringType: MonitoringType | null;
  policyId: number | null;
}

export interface PolicyAssignmentsDto {
  globalServer: number | null;
  globalWorkstation: number | null;
  clients: { id: number; name: string; serverPolicyId: number | null; workstationPolicyId: number | null; blockPolicyInheritance: boolean }[];
  sites: { id: number; clientId: number; name: string; serverPolicyId: number | null; workstationPolicyId: number | null; blockPolicyInheritance: boolean }[];
  agents: { id: number; hostname: string; policyId: number | null; blockPolicyInheritance: boolean }[];
}

export interface BlockInheritanceRequest {
  target: Exclude<AssignmentTarget, 'global'>;
  targetId: number;
  block: boolean;
}

export type PolicySource = 'agente' | 'site' | 'cliente' | 'global';

export interface EffectivePolicyDto {
  policyId: number;
  name: string;
  source: PolicySource;
}

export type AlertType =
  | 'availability'
  | 'check'
  | 'task'
  | 'log'
  | 'snmp_device'
  | 'snmp_interface'
  | 'snmp_sensor'
  | 'snmp_trap'
  | 'webapp_down'
  | 'webapp_ssl'
  | 'config_policy';
export type AlertStatusFilter = 'active' | 'resolved' | 'all';

export interface AlertDto {
  id: number;
  /** Nulo nos alertas de SNMP (associados a um dispositivo, nao a um agente). */
  agentId: number | null;
  hostname: string | null;
  /** Fase 8: presentes nos alertas de dispositivos SNMP. */
  snmpDeviceId?: number | null;
  deviceName?: string | null;
  /** Alertas de aplicacoes web (fora do ar, certificado TLS). */
  webAppId?: number | null;
  webAppName?: string | null;
  clientName: string;
  siteName: string | null;
  alertType: AlertType;
  checkId: number | null;
  taskId: number | null;
  severity: Severity;
  message: string;
  createdAt: string;
  resolved: boolean;
  resolvedAt: string | null;
  snoozedUntil: string | null;
  emailSent: boolean;
  webhookSent: boolean;
}

export interface ListAlertsParams {
  status: AlertStatusFilter;
  severity?: Severity;
  clientId?: number;
  agentId?: number;
  page: number;
  pageSize: number;
}

export type BulkAlertRequest = { ids: number[]; action: 'resolve' } | { ids: number[]; action: 'snooze'; until: string };

export interface AlertsChangedEvent {
  /** Nulo para quem vê só alguns clientes: o total geral não é enviado e o contador é recarregado pela API. */
  activeCount: number | null;
}

export interface AlertTemplateDto {
  id: number;
  name: string;
  emailRecipients: string[];
  webhookUrl: string | null;
  emailSeverities: Severity[];
  webhookSeverities: Severity[];
  dashboardSeverities: Severity[];
  notifyOnResolved: boolean;
  agentOverdueEmail: boolean;
  agentOverdueWebhook: boolean;
  agentOverdueDashboard: boolean;
}

export type SaveAlertTemplateRequest = Omit<AlertTemplateDto, 'id'>;

export interface TemplateAssignmentRequest {
  target: AssignmentTarget;
  targetId: number | null;
  templateId: number | null;
}

export interface TemplateAssignmentsDto {
  global: number | null;
  clients: { id: number; name: string; alertTemplateId: number | null }[];
  sites: { id: number; clientId: number; name: string; alertTemplateId: number | null }[];
  agents: { id: number; hostname: string; alertTemplateId: number | null }[];
}

export type UpdateAction = 'approve' | 'ignore' | 'nothing';

export interface WinUpdateDto {
  id: number;
  guid: string;
  kb: string;
  title: string;
  severity: string;
  categories: string[];
  installed: boolean;
  downloaded: boolean;
  action: UpdateAction;
  result: string;
  dateInstalled: string | null;
  moreInfoUrls: string[];
}

export interface AgentPatchPolicyDto {
  own: PatchPolicy | null;
  effective: PatchPolicy;
}

export interface SoftwareItem {
  name: string;
  version: string;
  publisher: string;
  installDate: string;
  size: string;
  source: string;
  location: string;
  uninstall: string;
  /** Entrada de desinstalacao no registro do Windows (vazia em agentes anteriores ao EYES 3.3.0). */
  key?: string;
}

export interface SoftwareInventory {
  updatedAt: string | null;
  items: SoftwareItem[];
}

/** Gerenciador de pacotes usado na instalacao pelo console. */
export type PackageManager = 'choco' | 'winget';

/** Pacote encontrado na pesquisa do Chocolatey ou do winget. */
export interface CatalogPackage {
  id: string;
  name: string;
  version: string;
  summary: string | null;
  /** So no Chocolatey. */
  downloads: number | null;
}

export interface PendingActionDto {
  id: number;
  type: string;
  /** JSON com os detalhes da acao. */
  details: string;
  status: string;
  /** Texto (chocoinstall) ou JSON SoftwareActionResult (softwareuninstall e softwarecleanup). */
  output: string | null;
  createdAt: string;
}

/** Profundidade da varredura de sobras da desinstalacao avancada. */
export type UninstallScanMode = 'safe' | 'moderate' | 'advanced';

export interface UninstallSoftwareRequest {
  name: string;
  version: string;
  publisher: string;
  location: string;
  key: string;
  mode: UninstallScanMode;
  runUninstaller: boolean;
  restorePoint: boolean;
}

export type LeftoverKind = 'key' | 'value' | 'dir' | 'file' | 'service' | 'task';

/** Sobra encontrada pelo agente depois da desinstalacao. */
export interface SoftwareLeftover {
  kind: LeftoverKind;
  /** Chave, pasta, arquivo, nome do servico ou caminho da tarefa. */
  path: string;
  /** Nome do valor (kind value). */
  name: string | null;
  detail: string | null;
  level: 'high' | 'medium' | 'low';
  /** Dados de perfil de usuario. */
  user: boolean;
}

/** Saida das acoes softwareuninstall e softwarecleanup. */
export interface SoftwareActionResult {
  ok: boolean;
  results: string;
  leftovers: SoftwareLeftover[];
  scanned: boolean;
  ranUninstaller: boolean;
  stillInstalled: boolean;
  removed: number;
  failed: number;
  backup: string | null;
  reboot: boolean;
}

export interface GlobalSettingsDto {
  smtpHost: string | null;
  smtpPort: number;
  smtpUsername: string | null;
  smtpPasswordSet: boolean;
  smtpFrom: string | null;
  smtpUseTls: boolean;
  defaultWebhookUrl: string | null;
  timeZone: string;
  checkHistoryDays: number;
  agentHistoryDays: number;
}

export interface SaveGlobalSettingsRequest extends Omit<GlobalSettingsDto, 'smtpPasswordSet'> {
  /** Enviada somente quando o usuario digita uma nova senha. */
  smtpPassword?: string;
}

// Acesso remoto proprio (docs/remoto/contrato-remoto.md)

export type RemoteChannel = 'desktop' | 'rdp' | 'files';
export type RemoteSessionState = 'starting' | 'waiting-consent' | 'active' | 'ended';
export type RemoteConsentMode = 'none' | 'notify' | 'ask';

export interface CreateRemoteSessionRequest {
  channels: RemoteChannel[];
  viewOnly?: boolean;
  ticketId?: number | null;
}

export interface RemoteSessionDto {
  sessionId: string;
  agentId: number;
  hostname: string;
  user: string;
  channels: RemoteChannel[];
  viewOnly: boolean;
  state: RemoteSessionState;
  consent: RemoteConsentMode;
  startedAt: string;
  endedAt: string | null;
  endReason: string | null;
  /** So na criacao. */
  relayUrl: string | null;
  /** So na criacao: token de uso unico do visualizador. */
  viewerToken: string | null;
  expiresAt: string | null;
  ticketId: number | null;
  firstFrameAt: string | null;
  bytesToViewer: number;
  bytesToAgent: number;
  clipboardToRemote: number;
  clipboardToLocal: number;
  /** So na criacao de sessao com o canal rdp (RDP do GNOME em Linux com Wayland). */
  rdp?: RemoteRdpAccessDto | null;
}

/** Credencial temporaria do RDP do GNOME: o EYES cria uma senha nova a cada sessao e desliga o RDP no fim. */
export interface RemoteRdpAccessDto {
  destination: string;
  username: string;
  password: string;
  user: string | null;
  /** Area de transferencia do RDP ligada (politica nos dois sentidos e sessao com controle). */
  clipboard: boolean;
}

export interface RemoteHomeDto {
  desktop: string;
  home: string;
  downloads: string;
  separator: string;
}

export interface RemoteFileEntry {
  name: string;
  path: string;
  kind: 'file' | 'dir' | 'link';
  size: number;
  modifiedAt: string;
  hidden: boolean;
}

export interface RemoteTransferDto {
  id: number;
  sessionId: string;
  agentId: number;
  hostname: string;
  username: string;
  direction: 'upload' | 'download';
  remotePath: string;
  sizeBytes: number;
  sha256: string | null;
  startedAt: string;
  finishedAt: string | null;
  status: 'running' | 'done' | 'failed';
  error: string | null;
}

export interface RemoteTransferPage {
  items: RemoteTransferDto[];
  total: number;
  page: number;
  pageSize: number;
}

export interface RemoteSessionPage {
  items: RemoteSessionDto[];
  total: number;
  page: number;
  pageSize: number;
}

export type RemotePolicyScope = 'global' | 'client' | 'site';

export interface RemotePolicyDto {
  scope: RemotePolicyScope;
  scopeId: number;
  consent: RemoteConsentMode | null;
  consentTimeoutSeconds: number | null;
  allowAtLoginScreen: boolean | null;
  clipboardToRemote: boolean | null;
  clipboardToLocal: boolean | null;
  filesUpload: boolean | null;
  filesDownload: boolean | null;
  maxFileMb: number | null;
  idleMinutes: number | null;
  maxHours: number | null;
  updatedAt: string | null;
  updatedBy: string | null;
}

// Chamados e incidentes (docs/api/fase5-chamados.md)

export type TicketType = 'request' | 'incident';
export type TicketStatus = 'new' | 'in_progress' | 'waiting_user' | 'resolved' | 'closed';
export type TicketPriority = 'low' | 'medium' | 'high' | 'critical';
export type TicketSource = 'console' | 'tray' | 'alert';
export type TicketAuthorType = 'technician' | 'requester' | 'system' | 'assistant';
/** Solucao definitiva ou solucao de contorno (workaround). */
export type TicketResolutionKind = 'solution' | 'workaround';

export interface TicketListItem {
  id: number;
  type: TicketType;
  title: string;
  status: TicketStatus;
  priority: TicketPriority;
  queueId: number;
  queueName: string;
  agentId: number | null;
  hostname: string | null;
  clientName: string | null;
  siteName: string | null;
  requesterName: string;
  /** Guid do usuario do console. */
  assignedToId: string | null;
  assignedToName: string | null;
  source: TicketSource;
  createdAt: string;
  updatedAt: string;
  firstResponseDueAt: string | null;
  resolutionDueAt: string | null;
  slaBreached: boolean;
  unreadForTechnician: boolean;
}

export interface TicketAgentDto {
  id: number;
  hostname: string;
  status: AgentStatus;
  plat: string;
  operatingSystem: string | null;
  loggedInUsername: string | null;
  publicIp: string | null;
}

export interface TicketDetail extends TicketListItem {
  clientId: number | null;
  description: string;
  requesterUsername: string | null;
  requesterEmail: string | null;
  alertId: number | null;
  createdByName: string | null;
  firstResponseAt: string | null;
  resolvedAt: string | null;
  closedAt: string | null;
  totalMinutes: number;
  agent: TicketAgentDto | null;
  /** Preenchidos ao resolver pelo botao Resolver; somem quando o chamado e reaberto. */
  resolutionKind: TicketResolutionKind | null;
  resolution: string | null;
  resolvedByName: string | null;
}

export interface ListTicketsParams {
  page: number;
  pageSize: number;
  status?: TicketStatus;
  priority?: TicketPriority;
  type?: TicketType;
  queueId?: number;
  /** "me", "unassigned" ou o id de um usuario. */
  assigned?: string;
  agentId?: number;
  search?: string;
  /** Somente new, in_progress e waiting_user. */
  open?: boolean;
}

export interface TicketSummary {
  open: number;
  unassigned: number;
  mine: number;
  breached: number;
  byStatus: Record<TicketStatus, number>;
}

export interface CreateTicketRequest {
  title: string;
  description: string;
  type: TicketType;
  priority: TicketPriority;
  queueId?: number;
  agentId?: number;
  requesterName?: string;
  requesterEmail?: string;
  assignedToId?: string;
}

export interface UpdateTicketRequest {
  title?: string;
  description?: string;
  type?: TicketType;
  priority?: TicketPriority;
  queueId?: number;
}

export interface ChangeTicketStatusRequest {
  status: TicketStatus;
  message?: string;
}

export interface ResolveTicketRequest {
  kind: TicketResolutionKind;
  resolution: string;
  /** true: o texto fica como nota interna e o usuario nao ve. */
  internal: boolean;
}

export interface TicketAssignee {
  id: string;
  name: string;
}

export interface TicketAttachmentDto {
  id: number;
  fileName: string;
  contentType: string;
  size: number;
}

export interface TicketMessageDto {
  id: number;
  ticketId: number;
  authorType: TicketAuthorType;
  authorName: string;
  body: string;
  internal: boolean;
  createdAt: string;
  attachments: TicketAttachmentDto[];
}

export interface CreateTicketMessageRequest {
  body: string;
  internal: boolean;
}

export interface TimeEntryDto {
  id: number;
  userId: string;
  userName: string;
  minutes: number;
  description: string | null;
  /** Data (AAAA-MM-DD). */
  workDate: string;
  createdAt: string;
  /** Procedimento no agente que gerou o apontamento, quando veio de um. */
  procedureId?: number | null;
}

export interface CreateTimeEntryRequest {
  minutes: number;
  description?: string;
  workDate?: string;
}

/** Técnico na fila de atendimento: recebe os chamados novos por rodízio. */
export interface TicketRotationMemberDto {
  userId: string;
  name: string;
  active: boolean;
  /** Filas de chamados que ele atende; vazia, todas. */
  queueIds: number[];
  lastAssignedAt: string | null;
  openTickets: number;
}

export interface TicketRotationOption {
  id: string;
  name: string;
}

export interface TicketRotationDto {
  enabled: boolean;
  nextUserId: string | null;
  members: TicketRotationMemberDto[];
  /** Quem pode entrar na fila e ainda não está nela. */
  candidates: TicketRotationOption[];
  queues: TicketRotationOption[];
}

export interface SaveTicketRotationRequest {
  enabled: boolean;
  members: { userId: string; active: boolean; queueIds: number[] }[];
}

export interface TicketQueueDto {
  id: number;
  name: string;
  description: string | null;
  isDefault: boolean;
  openCount: number;
}

export interface SaveTicketQueueRequest {
  name: string;
  description: string;
}

export interface SlaRuleDto {
  priority: TicketPriority;
  firstResponseMinutes: number;
  resolutionMinutes: number;
}

export interface IncidentSettingsDto {
  enabled: boolean;
  severities: Severity[];
  priority: TicketPriority;
  queueId: number | null;
  resolveWithAlert: boolean;
}

export interface TicketsChangedEvent {
  ticketId: number;
}

// Inventario e documentacao de rede (docs/api/fase6-inventario.md)

export type AssetType =
  | 'workstation'
  | 'server'
  | 'laptop'
  | 'printer'
  | 'switch'
  | 'router'
  | 'firewall'
  | 'access_point'
  | 'phone'
  | 'monitor'
  | 'ups'
  | 'other';
export type AssetStatus = 'active' | 'stock' | 'maintenance' | 'retired';
export type IpKind = 'static' | 'reserved' | 'dhcp';
export type DocOwnerType = 'asset' | 'network' | 'page';

export interface PersonRef {
  id: number;
  name: string;
}

export interface AssetListItem {
  id: number;
  clientId: number;
  clientName: string;
  siteId: number | null;
  siteName: string | null;
  agentId: number | null;
  type: AssetType;
  name: string;
  manufacturer: string | null;
  model: string | null;
  serialNumber: string | null;
  /** Numero de patrimonio. */
  assetTag: string | null;
  status: AssetStatus;
  ipAddress: string | null;
  responsible: PersonRef | null;
  agentStatus: AgentStatus | null;
  updatedAt: string;
}

export interface ListAssetsParams {
  page: number;
  pageSize: number;
  clientId?: number;
  siteId?: number;
  type?: AssetType;
  status?: AssetStatus;
  personId?: number;
  search?: string;
}

export interface AssetDetail extends AssetListItem {
  /** Data (AAAA-MM-DD). */
  purchaseDate: string | null;
  /** Data (AAAA-MM-DD). */
  warrantyUntil: string | null;
  location: string | null;
  macAddress: string | null;
  notes: string | null;
  createdAt: string;
}

export interface AssetResponsibleDto {
  personId: number;
  name: string;
  email: string | null;
  phone: string | null;
  department: string | null;
  assignedAt: string;
  assignedBy: string;
}

export interface AssetHistoryEntry {
  id: number;
  personId: number;
  personName: string;
  assignedAt: string;
  unassignedAt: string | null;
  assignedBy: string;
  notes: string | null;
}

export interface AssetHardwareDto {
  source: 'agent' | 'manual';
  makeModel: string | null;
  serialNumber: string | null;
  cpus: string[];
  gpus: string[];
  ramGb: number | null;
  disks: string[];
  localIps: string[];
  operatingSystem: string | null;
  lastLoggedInUser: string | null;
  bootTime: string | null;
}

export interface AssetAgentDto {
  id: number;
  hostname: string;
  status: AgentStatus;
  plat: string;
  lastSeen: string | null;
}

export interface AssetNetworkEntry {
  networkId: number;
  networkName: string;
  cidr: string;
  vlanId: number | null;
  address: string | null;
  kind: IpKind | null;
}

export interface AssetCredentialRef {
  id: number;
  name: string;
  username: string | null;
  url: string | null;
}

export interface DocAttachmentDto {
  id: number;
  fileName: string;
  contentType: string;
  size: number;
  createdAt: string;
}

export interface AssetTicketRef {
  id: number;
  title: string;
  status: TicketStatus;
  createdAt: string;
}

export interface AssetSheet {
  asset: AssetDetail;
  responsible: AssetResponsibleDto | null;
  suggestedPerson: PersonRef | null;
  history: AssetHistoryEntry[];
  hardware: AssetHardwareDto | null;
  software: { count: number; updatedAt: string | null } | null;
  agent: AssetAgentDto | null;
  network: AssetNetworkEntry[];
  credentials: AssetCredentialRef[];
  attachments: DocAttachmentDto[];
  tickets: { open: number; recent: AssetTicketRef[] };
}

export interface SaveAssetRequest {
  clientId: number;
  siteId?: number;
  type: AssetType;
  name: string;
  manufacturer?: string;
  model?: string;
  serialNumber?: string;
  assetTag?: string;
  status: AssetStatus;
  purchaseDate?: string;
  warrantyUntil?: string;
  location?: string;
  ipAddress?: string;
  macAddress?: string;
  notes?: string;
}

export interface SetResponsibleRequest {
  personId: number | null;
  notes?: string;
}

export interface AgentAssetDto {
  assetId: number;
}

export interface PersonListItem {
  id: number;
  clientId: number;
  clientName: string;
  name: string;
  email: string | null;
  phone: string | null;
  department: string | null;
  jobTitle: string | null;
  /** Login no sistema operacional. */
  username: string | null;
  active: boolean;
  assetCount: number;
}

export interface ListPeopleParams {
  page: number;
  pageSize: number;
  clientId?: number;
  search?: string;
  active?: boolean;
}

/** Ativo atual de uma pessoa; o contrato nao detalha o formato, so os campos basicos sao lidos. */
export interface PersonAssetRef {
  id: number;
  name: string;
  type: AssetType;
  status?: AssetStatus;
  assetTag?: string | null;
}

export interface PersonHistoryEntry {
  id: number;
  assetId: number;
  assetName: string;
  assignedAt: string;
  unassignedAt: string | null;
  assignedBy: string;
  notes: string | null;
}

export interface PersonDetail extends Omit<PersonListItem, 'clientName' | 'assetCount'> {
  clientName?: string;
  createdAt?: string;
  assets: PersonAssetRef[];
  history: PersonHistoryEntry[];
}

export interface SavePersonRequest {
  clientId: number;
  name: string;
  email?: string;
  phone?: string;
  department?: string;
  jobTitle?: string;
  username?: string;
  active: boolean;
}

export interface NetworkDto {
  id: number;
  clientId: number;
  clientName: string;
  siteId: number | null;
  siteName: string | null;
  name: string;
  cidr: string;
  vlanId: number | null;
  vlanName: string | null;
  gateway: string | null;
  dnsServers: string | null;
  dhcpRange: string | null;
  description: string | null;
  usedCount: number;
  totalHosts: number;
}

export interface IpRecordDto {
  id: number;
  networkId: number;
  address: string;
  assetId: number | null;
  assetName: string | null;
  hostname: string | null;
  macAddress: string | null;
  kind: IpKind;
  description: string | null;
}

export interface DiscoveredIpDto {
  address: string;
  assetId: number | null;
  assetName: string | null;
  source: string;
}

export interface NetworkDetail extends NetworkDto {
  ips: IpRecordDto[];
  discovered: DiscoveredIpDto[];
}

export interface SaveNetworkRequest {
  clientId: number;
  siteId?: number;
  name: string;
  cidr: string;
  vlanId?: number;
  vlanName?: string;
  gateway?: string;
  dnsServers?: string;
  dhcpRange?: string;
  description?: string;
}

export interface SaveIpRecordRequest {
  address: string;
  assetId?: number;
  hostname?: string;
  macAddress?: string;
  kind: IpKind;
  description?: string;
}

export interface DiagramListItem {
  id: number;
  clientId: number;
  clientName: string;
  siteId: number | null;
  name: string;
  updatedAt: string;
  updatedBy: string;
}

export interface DiagramDetail extends DiagramListItem {
  /** JSON do React Flow ({ nodes, edges, viewport }); validar antes de usar. */
  data: unknown;
}

export interface SaveDiagramRequest {
  clientId: number;
  siteId?: number;
  name: string;
  data: unknown;
}

export interface CredentialDto {
  id: number;
  clientId: number;
  clientName: string;
  siteId: number | null;
  assetId: number | null;
  assetName: string | null;
  /** Vinculo com o modulo Aplicacoes. */
  webAppId?: number | null;
  webAppName?: string | null;
  appServerId?: number | null;
  appServerName?: string | null;
  name: string;
  username: string | null;
  url: string | null;
  notes: string | null;
  updatedAt: string;
  updatedBy: string;
}

export interface ListCredentialsParams {
  clientId?: number;
  assetId?: number;
  search?: string;
  webAppId?: number;
  appServerId?: number;
}

export interface SaveCredentialRequest {
  clientId: number;
  siteId?: number;
  assetId?: number;
  webAppId?: number;
  appServerId?: number;
  name: string;
  username?: string;
  /** Obrigatorio na criacao; ausente no PUT mantem o atual. */
  secret?: string;
  url?: string;
  notes?: string;
}

export interface RevealedSecretDto {
  secret: string;
}

export interface DocPageListItem {
  id: number;
  clientId: number;
  clientName?: string;
  siteId: number | null;
  title: string;
  updatedAt: string;
  updatedBy: string;
}

export interface DocPageDetail extends DocPageListItem {
  /** Markdown. */
  body: string;
}

export interface SaveDocPageRequest {
  clientId: number;
  siteId?: number;
  title: string;
  body: string;
}

// Cybereyes Care no agente, Health Check e autoatendimento (docs/api/fase7-agente.md)

export type CareParamType = 'string' | 'bool' | 'number' | 'select';
export type CareParamValue = string | number | boolean;

export interface CareParam {
  name: string;
  label: string;
  type: CareParamType;
  options?: string[];
  default?: CareParamValue;
  required: boolean;
}

export interface CareTask {
  key: string;
  label: string;
  group: string;
  description: string;
  default: boolean;
  platforms: AgentPlat[];
  selfService: boolean;
  reboot: boolean;
  dangerous: boolean;
  params: CareParam[];
}

export interface CareModule {
  key: string;
  label: string;
  description: string;
  platforms: AgentPlat[];
  tasks: CareTask[];
}

export interface CareCatalog {
  version: string;
  modules: CareModule[];
}

export type CareRunStatus = 'running' | 'ok' | 'warning' | 'error' | 'cancelled' | 'timeout';
export type CareTaskStatus = 'running' | 'ok' | 'warning' | 'error' | 'skipped';
export type CareLogLevel = 'INFO' | 'WARN' | 'ERROR' | 'SUCCESS';

interface CareEventBase {
  seq: number;
  time: string;
}

export interface CareLogEvent extends CareEventBase {
  type: 'log';
  level: CareLogLevel;
  message: string;
}

export interface CareProgressEvent extends CareEventBase {
  type: 'progress';
  value: number;
  message?: string;
}

export interface CareTaskEvent extends CareEventBase {
  type: 'task';
  key: string;
  status: CareTaskStatus;
  message?: string;
}

export interface CareResultEvent extends CareEventBase {
  type: 'result';
  data: unknown;
}

export interface CareDoneEvent extends CareEventBase {
  type: 'done';
  status: Exclude<CareRunStatus, 'running'>;
  durationMs: number;
  rebootRequired: boolean;
}

export type CareEvent = CareLogEvent | CareProgressEvent | CareTaskEvent | CareResultEvent | CareDoneEvent;

export interface CareRunDto {
  id: number;
  runId: string;
  agentId: number;
  hostname: string;
  module: string;
  tasks: string[];
  params: Record<string, CareParamValue>;
  status: CareRunStatus;
  progress: number;
  startedAt: string;
  finishedAt: string | null;
  requestedBy: string;
  source: 'console' | 'tray';
  rebootRequired: boolean;
  taskStatus: Record<string, CareTaskStatus>;
  /** Presente somente em GET /api/care/runs/{runId}, ordenados por seq. */
  events?: CareEvent[];
}

export interface StartCareRunRequest {
  module: string;
  tasks: string[];
  params?: Record<string, CareParamValue>;
}

export type HealthGrade = 'otimo' | 'bom' | 'atencao' | 'critico';
export type HealthItemStatus = 'ok' | 'warning' | 'critical' | 'unknown';

export interface HealthItem {
  key: string;
  label: string;
  category: string;
  status: HealthItemStatus;
  value: string;
  detail: string;
  weight: number;
  points: number;
}

export interface HealthReport {
  score: number;
  grade: HealthGrade;
  collectedAt: string;
  platform: string;
  items: HealthItem[];
}

export interface SelfServiceSettings {
  enabled: boolean;
  /** Formato "modulo.tarefa". */
  tasks: string[];
}

// Logs de sistema (docs/api/fase8-logs-snmp.md, secao 2)

export type LogLevel = 'critical' | 'error' | 'warning' | 'info';
/** Nivel minimo coletado pelo agente (sem "critical"). */
export type LogCollectLevel = Exclude<LogLevel, 'critical'>;

export interface LogEntryDto {
  id: number;
  time: string;
  receivedAt: string;
  agentId: number | null;
  hostname: string | null;
  deviceId: number | null;
  deviceName: string | null;
  clientName: string | null;
  level: LogLevel;
  source: string;
  log: string;
  eventId: number | null;
  message: string;
}

export interface LogPage {
  items: LogEntryDto[];
  /** Cursor da proxima pagina (mais antiga); nulo quando acabou. */
  nextBefore: string | null;
}

export interface ListLogsParams {
  agentId?: number;
  clientId?: number;
  deviceId?: number;
  level?: LogLevel;
  source?: string;
  search?: string;
  from?: string;
  to?: string;
  before?: string;
  limit?: number;
}

export interface LogSummaryParams {
  agentId?: number;
  clientId?: number;
  from?: string;
  to?: string;
}

export type LogLevelCounts = Record<LogLevel, number>;

export interface LogHourBucket extends LogLevelCounts {
  hour: string;
}

export interface LogSummaryDto {
  byLevel: LogLevelCounts;
  bySource: { source: string; count: number }[];
  perHour: LogHourBucket[];
}

export interface LogSettingsDto {
  enabled: boolean;
  minLevel: LogCollectLevel;
  windowsLogs: string[];
  maxPerCycle: number;
  retentionDays: number;
}

export interface LogAlertRuleDto {
  id: number;
  name: string;
  clientId: number | null;
  minLevel: LogLevel;
  sourceContains: string | null;
  messageContains: string | null;
  threshold: number;
  windowMinutes: number;
  severity: Severity;
  enabled: boolean;
}

export type SaveLogAlertRuleRequest = Omit<LogAlertRuleDto, 'id'>;

// SNMP (docs/api/fase8-logs-snmp.md, secao 3)

export type SnmpStatus = 'up' | 'down' | 'unknown';
export type SnmpVersion = 'v2c' | 'v3';
export type SnmpSecurityLevel = 'noAuthNoPriv' | 'authNoPriv' | 'authPriv';
export type SnmpAuthProtocol = 'SHA' | 'SHA256' | 'SHA512' | 'MD5';
export type SnmpPrivProtocol = 'AES' | 'AES256' | 'DES';
export type SnmpTrapSeverity = 'none' | Severity;

/** Parametros v3 sem senhas (somente leitura, quando o backend informar). */
export interface SnmpV3Info {
  username: string | null;
  securityLevel: SnmpSecurityLevel;
  authProtocol: SnmpAuthProtocol | null;
  privProtocol: SnmpPrivProtocol | null;
}

export interface SnmpDeviceDto {
  id: number;
  clientId: number;
  clientName: string;
  siteId: number | null;
  collectorAgentId: number;
  collectorHostname: string | null;
  assetId: number | null;
  name: string;
  host: string;
  port: number;
  version: SnmpVersion;
  /** Segundos. */
  interval: number;
  enabled: boolean;
  trapSeverity: SnmpTrapSeverity;
  status: SnmpStatus;
  lastPolledAt: string | null;
  lastError: string | null;
  sysName: string | null;
  sysDescr: string | null;
  sysLocation: string | null;
  sysContact: string | null;
  uptimeSeconds: number | null;
  hasCredentials: boolean;
  interfaceCount: number;
  interfacesDown: number;
  // Fora do SnmpDeviceDto do contrato; usados na edicao quando o backend enviar.
  timeout?: number;
  retries?: number;
  pollInterfaces?: boolean;
  v3?: SnmpV3Info | null;
}

export interface SnmpInterfaceDto {
  index: number;
  name: string | null;
  descr: string | null;
  alias: string | null;
  type: number | string | null;
  speedBps: number | null;
  adminStatus: string | null;
  operStatus: string | null;
  inBps: number | null;
  outBps: number | null;
  inErrors: number | null;
  outErrors: number | null;
  lastAt: string | null;
  monitored: boolean;
}

export interface SnmpSensorDto {
  id: number;
  deviceId?: number;
  name: string;
  oid: string;
  unit: string | null;
  warnAbove: number | null;
  critAbove: number | null;
  warnBelow: number | null;
  critBelow: number | null;
  lastValue: number | null;
  lastText: string | null;
  lastAt: string | null;
}

export interface SnmpDeviceDetail extends SnmpDeviceDto {
  interfaces: SnmpInterfaceDto[];
  sensors: SnmpSensorDto[];
}

export interface ListSnmpDevicesParams {
  clientId?: number;
  status?: SnmpStatus;
}

export interface SaveSnmpV3 {
  username?: string;
  securityLevel: SnmpSecurityLevel;
  authProtocol?: SnmpAuthProtocol;
  authPassword?: string;
  privProtocol?: SnmpPrivProtocol;
  privPassword?: string;
}

/** Credenciais so na escrita; ausentes no PUT mantem as atuais. */
export interface SaveSnmpDeviceRequest {
  clientId: number;
  siteId: number | null;
  collectorAgentId: number;
  assetId: number | null;
  name: string;
  host: string;
  port: number;
  version: SnmpVersion;
  community?: string;
  v3?: SaveSnmpV3;
  interval: number;
  timeout: number;
  retries: number;
  pollInterfaces: boolean;
  enabled: boolean;
  trapSeverity: SnmpTrapSeverity;
}

export interface SnmpSystemInfo {
  descr?: string | null;
  objectId?: string | null;
  uptimeTicks?: number | null;
  contact?: string | null;
  name?: string | null;
  location?: string | null;
}

export interface SnmpTestResult {
  reachable: boolean;
  error: string | null;
  rttMs: number | null;
  system: SnmpSystemInfo | null;
}

export interface SaveSnmpSensorRequest {
  name: string;
  oid: string;
  unit: string | null;
  warnAbove: number | null;
  critAbove: number | null;
  warnBelow: number | null;
  critBelow: number | null;
}

export interface SnmpMetricPoint {
  time: string;
  value: number;
}

export interface SnmpMetricDto {
  metric: string;
  points: SnmpMetricPoint[];
}

export interface SnmpCollectorDto {
  agentId: number;
  hostname: string;
  clientId: number;
  siteId: number;
  status: AgentStatus;
  version: string;
  deviceCount: number;
}

/** Evento snmpDeviceChanged do hub do console. */
export type SnmpDeviceChangedEvent = SnmpDeviceDto;

// Relatorios (docs/api/fase9-relatorios-sso.md, secao 1)

export type ReportType = 'agents' | 'inventory' | 'alerts' | 'tickets' | 'patches' | 'health' | 'snmp_availability';
export type ReportPeriod = 'last_24h' | 'last_7d' | 'last_30d' | 'previous_month' | 'current_month';
export type ReportFormat = 'pdf' | 'csv';
export type ReportColumnKind = 'text' | 'number' | 'date' | 'datetime' | 'percent' | 'duration';
export type ReportFilterKey = 'clientId' | 'siteId' | 'status' | 'severity' | 'assignedToId' | 'assetType' | 'onlyPending' | 'maxScore';

export interface ReportTypeDto {
  type: ReportType;
  label: string;
  description: string;
  usesPeriod: boolean;
  filters: string[];
}

export interface ReportParams {
  type: ReportType;
  clientId?: number;
  siteId?: number;
  from?: string;
  to?: string;
  period?: ReportPeriod;
  severity?: string;
  status?: string;
  assignedToId?: string;
  assetType?: string;
  onlyPending?: boolean;
  maxScore?: number;
}

export interface ReportSummaryItem {
  label: string;
  value: string | number | null;
}

export interface ReportColumn {
  key: string;
  label: string;
  kind: ReportColumnKind;
}

export type ReportRow = Record<string, unknown>;

export interface ReportData {
  type: ReportType;
  title: string;
  generatedAt: string;
  periodFrom?: string | null;
  periodTo?: string | null;
  filtersText: string[];
  summary: ReportSummaryItem[];
  columns: ReportColumn[];
  rows: ReportRow[];
  truncated: boolean;
}

export type GenerateReportRequest = ReportParams & { format: ReportFormat };

export interface ReportRunDto {
  id: number;
  type: ReportType;
  title: string;
  format: ReportFormat;
  status: 'ok' | 'error';
  error?: string | null;
  fileName: string;
  size: number;
  createdAt: string;
  requestedBy: string;
  scheduleId?: number | null;
  emailedTo: string[];
}

export interface ListReportRunsParams {
  page: number;
  pageSize: number;
  scheduleId?: number;
}

export type ReportFrequency = 'daily' | 'weekly' | 'monthly';

export interface SaveReportSchedule {
  name: string;
  /** period obrigatorio para tipos com periodo; from/to nao sao aceitos. */
  params: ReportParams;
  format: ReportFormat;
  frequency: ReportFrequency;
  /** HH:mm no fuso das configuracoes. */
  time: string;
  dayOfWeek?: number | null;
  dayOfMonth?: number | null;
  recipients: string[];
  enabled: boolean;
}

export interface ReportScheduleDto extends SaveReportSchedule {
  id: number;
  lastRunAt?: string | null;
  lastStatus?: 'ok' | 'error' | null;
  nextRunAt: string | null;
  createdBy: string;
}

// SSO via OIDC (docs/api/fase9-relatorios-sso.md, secao 2)

export interface SsoProviderOption {
  id: number;
  name: string;
}

export interface SsoLoginOptions {
  providers: SsoProviderOption[];
  passwordLoginEnabled: boolean;
}

export interface SaveOidcProvider {
  name: string;
  authority: string;
  clientId: string;
  /** Ausente no PUT mantem o segredo atual. */
  clientSecret?: string;
  scopes: string;
  usernameClaim: string;
  linkByEmail: boolean;
  autoProvision: boolean;
  defaultRoleId?: string | null;
  allowedDomains: string[];
  trustProviderMfa: boolean;
  enabled: boolean;
}

export interface OidcProviderDto extends Omit<SaveOidcProvider, 'clientSecret'> {
  id: number;
  hasClientSecret: boolean;
  redirectUri: string;
  userCount: number;
}

export interface OidcDiscoveryTestResult {
  ok: boolean;
  issuer?: string | null;
  authorizationEndpoint?: string | null;
  error?: string | null;
}

export interface SsoSettingsDto {
  disablePasswordLogin: boolean;
}

// Aplicacoes web e servidores SSH (docs/api/fase14-aplicacoes.md)

export type SshAuthMethod = 'password' | 'key';
export type WebAppStatus = 'pending' | 'up' | 'down' | 'paused';
export type WebAppCheckType = 'http' | 'tcp';
export type AppRunStatus = 'running' | 'success' | 'failed' | 'cancelled' | 'timeout';
export type AppRunKind = 'command' | 'deploy';

export interface AppServerDto {
  id: number;
  clientId: number;
  clientName: string;
  name: string;
  host: string;
  port: number;
  username: string;
  authMethod: SshAuthMethod;
  hasPassword: boolean;
  hasPrivateKey: boolean;
  hasPassphrase: boolean;
  /** SHA256 da chave do servidor, fixada no primeiro acesso. */
  hostKeyFingerprint: string | null;
  hostKeyAlgorithm: string | null;
  provider: string | null;
  notes: string | null;
  lastConnectedAt: string | null;
  createdAt: string;
  updatedAt: string;
}

export interface SaveAppServerRequest {
  clientId: number;
  name: string;
  host: string;
  port: number;
  username: string;
  authMethod: SshAuthMethod;
  /** Em branco na edicao mantem o segredo salvo. */
  password?: string;
  privateKey?: string;
  passphrase?: string;
  provider?: string;
  notes?: string;
  /** Chave vista no teste antes de salvar; fica fixada no cadastro. */
  hostKeyFingerprint?: string;
}

export interface AppServerTestResult {
  ok: boolean;
  error: string | null;
  code: ErrorCode | null;
  fingerprint: string | null;
  algorithm: string | null;
  system: string | null;
  pinned: boolean;
}

export interface RevealedServerSecret {
  password: string | null;
  privateKey: string | null;
  passphrase: string | null;
}

export interface WebAppDto {
  id: number;
  clientId: number;
  clientName: string;
  serverId: number | null;
  name: string;
  environment: string | null;
  stack: string | null;
  url: string | null;
  monitorEnabled: boolean;
  checkType: WebAppCheckType;
  checkTarget: string;
  intervalSeconds: number;
  status: WebAppStatus;
  statusChangedAt: string | null;
  lastCheckedAt: string | null;
  lastLatencyMs: number | null;
  lastStatusCode: number | null;
  lastError: string | null;
  sslExpiresAt: string | null;
  hasDeploy: boolean;
  /** Percentual de verificacoes com sucesso nas ultimas 24 h; nulo sem verificacoes. */
  uptime24h: number | null;
}

export interface WebAppsOverview {
  servers: AppServerDto[];
  apps: WebAppDto[];
}

export interface ListWebAppsParams {
  clientId?: number;
  search?: string;
}

export interface WebAppRunSummary {
  id: number;
  status: AppRunStatus;
  exitCode: number | null;
  startedAt: string;
  finishedAt: string | null;
  startedBy: string;
}

export interface WebAppDetail extends Omit<WebAppDto, 'uptime24h'> {
  server: { id: number; name: string; host: string; port: number; username: string } | null;
  notes: string | null;
  method: 'GET' | 'HEAD';
  expectedStatus: string;
  keyword: string | null;
  timeoutSeconds: number;
  failuresBeforeAlert: number;
  alertSeverity: Severity;
  ignoreTlsErrors: boolean;
  sslWarnDays: number;
  consecutiveFailures: number;
  deployPath: string | null;
  repoUrl: string | null;
  branch: string | null;
  deployScript: string | null;
  deployTimeoutMinutes: number;
  createdAt: string;
  updatedAt: string;
  lastDeploy: WebAppRunSummary | null;
}

export interface SaveWebAppRequest {
  clientId: number;
  serverId: number | null;
  name: string;
  environment?: string;
  stack?: string;
  url?: string;
  notes?: string;
  monitorEnabled: boolean;
  checkType: WebAppCheckType;
  checkTarget?: string;
  method: 'GET' | 'HEAD';
  expectedStatus: string;
  keyword?: string;
  intervalSeconds: number;
  timeoutSeconds: number;
  failuresBeforeAlert: number;
  alertSeverity: Severity;
  ignoreTlsErrors: boolean;
  sslWarnDays: number;
  deployPath?: string;
  repoUrl?: string;
  branch?: string;
  deployScript?: string;
  deployTimeoutMinutes: number;
}

export interface ProbeResultDto {
  up: boolean;
  latencyMs: number | null;
  statusCode: number | null;
  error: string | null;
  certificateExpiresAt: string | null;
}

export interface WebAppCheckPoint {
  time: string;
  up: boolean;
  latencyMs: number | null;
  failures: number;
  checks: number;
  error: string | null;
}

export interface WebAppOutage {
  id: number;
  start: string;
  end: string | null;
  resolved: boolean;
  message: string;
}

export interface WebAppChecksDto {
  hours: number;
  points: WebAppCheckPoint[];
  uptime: { h24: number | null; d7: number | null; d30: number | null };
  outages: WebAppOutage[];
}

export interface AppCommandDto {
  id: number;
  serverId: number | null;
  webAppId: number | null;
  name: string;
  script: string;
  description: string | null;
  confirm: boolean;
  timeoutMinutes: number;
  sortOrder: number;
  updatedAt: string;
  updatedBy: string;
}

export interface SaveAppCommandRequest {
  serverId: number | null;
  webAppId: number | null;
  name: string;
  script: string;
  description?: string;
  confirm: boolean;
  timeoutMinutes: number;
  sortOrder?: number;
}

export interface RunCommandRequest {
  script?: string;
  commandId?: number;
  webAppId?: number;
  timeoutMinutes?: number;
}

export interface AppRunDto {
  id: number;
  serverId: number;
  serverName: string;
  webAppId: number | null;
  webAppName: string | null;
  commandId: number | null;
  kind: AppRunKind;
  title: string;
  status: AppRunStatus;
  exitCode: number | null;
  error: string | null;
  startedBy: string;
  startedAt: string;
  finishedAt: string | null;
}

export interface AppRunDetail extends AppRunDto {
  script: string;
  output: string;
  outputTruncated: boolean;
  cancelRequested: boolean;
  updatedAt: string;
}

export interface ListAppRunsParams {
  serverId?: number;
  webAppId?: number;
  kind?: AppRunKind;
  page?: number;
  pageSize?: number;
}

/** Eventos do hub do console do modulo Aplicacoes. */
export interface WebAppChangedEvent {
  id: number;
  status: WebAppStatus;
  previous: WebAppStatus | null;
}

export interface AppRunsChangedEvent {
  runId: number;
  serverId: number;
  webAppId: number | null;
  status: AppRunStatus;
}

/** Painel: visao geral com filtro de cliente, tecnico (responsavel pelo chamado) e periodo. */
export type DashboardPeriod = 7 | 14 | 30;

export interface DashboardOverviewParams {
  clientId?: number;
  technicianId?: string;
  days?: DashboardPeriod;
}

export interface DashboardAgentsClient {
  clientId: number;
  clientName: string;
  total: number;
  online: number;
  overdue: number;
  offline: number;
}

export interface DashboardAgents {
  total: number;
  online: number;
  overdue: number;
  offline: number;
  byClient: DashboardAgentsClient[];
}

export interface DashboardTicketDay {
  /** Dia no fuso do console (AAAA-MM-DD). */
  date: string;
  opened: number;
  resolved: number;
}

export interface DashboardTickets {
  open: number;
  unassigned: number;
  breached: number;
  openedInPeriod: number;
  resolvedInPeriod: number;
  days: DashboardTicketDay[];
}

export interface DashboardCheckDay {
  date: string;
  passing: number;
  failing: number;
}

export interface DashboardChecks {
  total: number;
  passing: number;
  failing: number;
  /** Dias que o servidor guarda do historico de checks. */
  historyDays: number;
  days: DashboardCheckDay[];
}

export interface DashboardProcedureDay {
  date: string;
  count: number;
  seconds: number;
}

export interface DashboardProcedureKind {
  kind: ProcedureKind;
  count: number;
  seconds: number;
}

export interface DashboardProcedureUser {
  userId: string | null;
  userName: string;
  count: number;
  seconds: number;
}

export interface DashboardProcedures {
  total: number;
  seconds: number;
  inTickets: number;
  unlinked: number;
  days: DashboardProcedureDay[];
  byKind: DashboardProcedureKind[];
  byUser: DashboardProcedureUser[];
}

export interface DashboardOverview {
  from: string;
  to: string;
  /** Nulo quando o papel nao pode ver agentes. */
  agents: DashboardAgents | null;
  /** Nulo quando o papel nao pode ver chamados. */
  tickets: DashboardTickets | null;
  checks: DashboardChecks | null;
  /** Procedimentos feitos nos agentes no periodo; nulo sem agents.view. Ausente em servidores antigos. */
  procedures?: DashboardProcedures | null;
}

// Procedimentos nos agentes (registro de atendimento com duracao, incluivel em chamado).

export type ProcedureKind =
  | 'remote'
  | 'files'
  | 'care'
  | 'command'
  | 'script'
  | 'terminal'
  | 'rename'
  | 'reboot'
  | 'shutdown'
  | 'service'
  | 'process'
  | 'registry'
  | 'software'
  | 'updates'
  | 'task'
  | 'wake'
  | 'agent_update'
  | 'startup'
  | 'speedtest';

export type ProcedureStatus = 'running' | 'ok' | 'warning' | 'error' | 'cancelled' | 'timeout';

export interface ProcedureDto {
  id: number;
  agentId: number | null;
  hostname: string;
  clientId: number;
  clientName: string;
  kind: ProcedureKind;
  title: string;
  detail: string | null;
  status: ProcedureStatus;
  /** "console" ou "tray" (pedido pelo usuario da maquina no app de bandeja). */
  source: string;
  userId: string | null;
  userName: string;
  startedAt: string;
  finishedAt: string | null;
  durationSeconds: number | null;
  ticketId: number | null;
  ticketTitle: string | null;
  timeEntryId: number | null;
  /** Minutos apontados no chamado (tempo de servico). */
  serviceMinutes: number | null;
}

export interface ProcedureTotals {
  count: number;
  seconds: number;
  inTickets: number;
  serviceMinutes: number;
  unlinked: number;
}

export interface ProcedurePage extends Paged<ProcedureDto> {
  totals: ProcedureTotals;
}

export interface ListProceduresParams {
  agentId?: number;
  clientId?: number;
  userId?: string;
  kind?: ProcedureKind;
  status?: ProcedureStatus;
  ticketId?: number;
  /** true: so os incluidos em chamado; false: so os sem chamado. */
  linked?: boolean;
  /** Datas AAAA-MM-DD no fuso do console, inclusivas. */
  from?: string;
  to?: string;
  page?: number;
  pageSize?: number;
}

export interface IncludeProceduresRequest {
  items: { procedureId: number; minutes?: number | null }[];
}

export interface ProceduresTicketRequest {
  procedureIds: number[];
  title: string;
  description?: string;
  type?: TicketType;
  priority?: TicketPriority;
  resolve: boolean;
}

/** Notificacoes no aparelho (Web Push): o que avisar. */
export interface PushPreferences {
  /** Chamado novo (sem responsavel, ou ja atribuido a mim). */
  newTickets: boolean;
  /** Chamado atribuido a mim e mudancas de status ou prioridade nos meus chamados. */
  updates: boolean;
  /** Mensagens nos meus chamados (e nos sem responsavel, quando vem do solicitante). */
  messages: boolean;
  /** Analises de erros recorrentes nos logs feitas pelo assistente de IA. */
  insights: boolean;
  /** Projeto ou tarefa atribuidos a mim e o inicio dos ciclos agendados dos meus projetos. */
  projects: boolean;
}

export interface PushConfig {
  publicKey: string;
}

export interface PushSubscriptionRequest extends PushPreferences {
  endpoint: string;
  p256dh: string;
  auth: string;
  device: string | null;
}

export interface PushSubscriptionDto extends PushPreferences {
  endpoint: string;
  device: string | null;
  createdAt: string;
  lastSentAt: string | null;
}

export interface PushTestResult {
  delivered: boolean;
  error: string | null;
}

/** Onde o Windows guarda o programa da inicializacao: chave Run (64 ou 32 bits) ou pasta Inicializar. */
export type StartupLocation = 'Run' | 'Run32' | 'StartupFolder';

export interface StartupItemDto {
  /** "HKLM" (todos os usuarios) ou o SID do usuario. */
  scope: string;
  location: StartupLocation;
  /** Nome do valor (Run) ou do arquivo (pasta). */
  name: string;
  user: string | null;
  command: string | null;
  file: string | null;
  description: string | null;
  publisher: string | null;
  enabled: boolean;
  disabledAt: string | null;
}

export interface StartupListDto {
  items: StartupItemDto[];
  /** Usuarios com sessao aberta (os sem sessao nao aparecem). */
  users: string[];
}

export interface StartupChangeRequest {
  scope: string;
  location: StartupLocation;
  name: string;
  enabled: boolean;
}

/** Resultado de mudar o agente de site: onde ficou e o que foi junto. */
export interface MoveAgentResult {
  clientId: number;
  clientName: string;
  siteId: number;
  siteName: string;
  /** Chamados abertos da maquina que foram para o novo cliente / site (os encerrados ficam). */
  movedTickets: number;
  clientChanged: boolean;
}

// Assistente de IA (Claude): configuracao, FAQ e analises de logs

export type InsightLevel = 'warning' | 'error' | 'critical';

/** output_config.effort: do mais rapido ao mais profundo. */
export type EffortLevel = 'low' | 'medium' | 'high' | 'xhigh' | 'max';

/** Valor de model que usa o modelo do agente vinculado. */
export const MODEL_FROM_AGENT = 'agent';

/** Agente da conta da Anthropic (Managed Agents). */
export interface AssistantAgentDto {
  id: string;
  name: string;
  description: string | null;
  model: string;
  version: number;
}

export interface AssistantSettingsDto {
  keySet: boolean;
  /** Ultimos 4 caracteres da chave gravada. */
  keyHint: string | null;
  /** Modelo do Claude ou MODEL_FROM_AGENT. */
  model: string;
  name: string;
  agentId: string | null;
  /** O agente vinculado da Anthropic participa do atendimento. */
  agentEnabled: boolean;
  /** O agente nativo participa, com as instrucoes escritas no console. */
  nativeEnabled: boolean;
  /** Instrucoes do agente nativo. */
  instructions: string | null;
  /** O que cada agente pode fazer quando um técnico pede ações no menu Agente de IA. */
  nativePermissions: string[];
  agentPermissions: string[];
  permissionCatalog: PermissionDto[];
  chatEffort: EffortLevel;
  logEffort: EffortLevel;
  efforts: EffortLevel[];
  chatEnabled: boolean;
  /** Ao resolver um chamado, o assistente sugere uma entrada do FAQ. */
  faqLearn: boolean;
  logInsightsEnabled: boolean;
  logInsightsIntervalHours: number;
  logInsightsMinLevel: InsightLevel;
  logInsightsPush: boolean;
  logInsightsEmail: boolean;
  logInsightsLastRunAt: string | null;
  smtpConfigured: boolean;
  models: string[];
}

export interface SaveAssistantSettingsRequest {
  /** null mantem a chave gravada; '' apaga. */
  apiKey: string | null;
  model: string;
  name: string;
  agentId: string | null;
  agentEnabled: boolean;
  nativeEnabled: boolean;
  instructions: string | null;
  nativePermissions: string[];
  agentPermissions: string[];
  chatEffort: EffortLevel;
  logEffort: EffortLevel;
  chatEnabled: boolean;
  faqLearn: boolean;
  logInsightsEnabled: boolean;
  logInsightsIntervalHours: number;
  logInsightsMinLevel: InsightLevel;
  logInsightsPush: boolean;
  logInsightsEmail: boolean;
}

/** Agente que executa os pedidos do menu Agente de IA: o nativo ou o vinculado da Anthropic. */
export type ConsoleExecutorId = 'native' | 'anthropic';

export interface ConsoleExecutorDto {
  id: ConsoleExecutorId;
  name: string;
  /** O que ele pode fazer para quem pergunta: as permissões do agente que o técnico também tem. */
  permissions: string[];
}

export type ConsoleSessionStatus = 'running' | 'awaiting_approval' | 'idle' | 'failed';

export type ConsoleActionStatus = 'running' | 'pending' | 'done' | 'error' | 'rejected';

export interface ConsoleEntryDto {
  kind: 'request' | 'reply' | 'action';
  text: string | null;
  at: string | null;
  tool?: string | null;
  /** Argumentos da ferramenta em JSON. */
  input?: string | null;
  result?: string | null;
  status?: ConsoleActionStatus | null;
}

export interface ConsoleSessionDto {
  id: string;
  title: string;
  executor: ConsoleExecutorId;
  executorName: string;
  status: ConsoleSessionStatus;
  error: string | null;
  createdAt: string;
  updatedAt: string;
  entries?: ConsoleEntryDto[] | null;
}

/** Publicada vale para o assistente, os técnicos e o app EYES; sugestão aguarda revisão. */
export type FaqStatus = 'published' | 'proposed';

/** Quem criou: a equipe, o assistente (a partir de um chamado resolvido) ou um usuário pelo app EYES. */
export type FaqSource = 'team' | 'assistant' | 'requester';

export interface FaqEntryDto {
  id: number;
  clientId: number | null;
  clientName: string | null;
  question: string;
  answer: string;
  category: string | null;
  tags: string[];
  enabled: boolean;
  /** Tem a tag "orientar": o assistente envia o passo a passo ao cliente. */
  guides: boolean;
  status: FaqStatus;
  /** Aparece na ajuda do app EYES para os usuários. */
  public: boolean;
  source: FaqSource;
  sourceTicketId: number | null;
  suggestedBy: string | null;
  /** Aberturas na ajuda do app EYES. */
  views: number;
  helpfulCount: number;
  notHelpfulCount: number;
  /** Vezes que o assistente enviou ou um técnico inseriu a resposta num chamado. */
  usedCount: number;
  createdAt: string;
  updatedAt: string;
  updatedBy: string;
}

export interface SaveFaqRequest {
  clientId: number | null;
  question: string;
  answer: string;
  tags: string[];
  enabled: boolean;
  category: string | null;
  /** Sem permissão de editar, a entrada sempre vira sugestão. */
  status: FaqStatus;
  public: boolean;
  sourceTicketId?: number | null;
}

export interface ListFaqParams {
  clientId?: number;
  search?: string;
  tag?: string;
  category?: string;
  /** Só as entradas sem categoria. */
  uncategorized?: boolean;
  status?: FaqStatus;
  public?: boolean;
}

export interface FaqCategoryDto {
  name: string;
  count: number;
}

export interface FaqOverviewDto {
  published: number;
  proposed: number;
  uncategorized: number;
  categories: FaqCategoryDto[];
  /** Todas as categorias, para sugerir no formulário. */
  allCategories: string[];
  /** Há chave da Anthropic: o assistente pode escrever rascunhos. */
  assistant: boolean;
}

export interface FaqDraftRequest {
  question?: string | null;
  context?: string | null;
  ticketId?: number | null;
}

/** Rascunho escrito pelo assistente; nada é gravado até o técnico salvar. */
export interface FaqDraftDto {
  action: 'create' | 'skip';
  reason: string;
  duplicateOf: number | null;
  duplicateQuestion: string | null;
  question: string;
  answer: string;
  category: string | null;
  tags: string[];
  guides: boolean;
  public: boolean;
  clientSpecific: boolean;
}

export type InsightSeverity = 'baixa' | 'media' | 'alta' | 'critica';

export interface LogInsightSummaryDto {
  id: number;
  createdAt: string;
  windowStart: string;
  windowEnd: string;
  status: 'ok' | 'error';
  manual: boolean;
  model: string;
  summary: string;
  eventCount: number;
  groupCount: number;
  agentCount: number;
  error: string | null;
}

export interface LogInsightListDto {
  configured: boolean;
  enabled: boolean;
  intervalHours: number;
  running: boolean;
  reports: LogInsightSummaryDto[];
}

/** Maquina com o erro; agentId e null quando ela nao existe mais. Cliente e site sao os atuais. */
export interface LogInsightMachine {
  agentId: number | null;
  hostname: string;
  client: string | null;
  site: string | null;
}

export interface LogInsightItem {
  group: string;
  level: string;
  source: string;
  eventId: number | null;
  sample: string;
  count: number;
  previousCount: number;
  agents: number;
  /** Dias dos ultimos 7 com o erro. */
  days: number;
  firstSeen: string;
  lastSeen: string;
  hosts: string[];
  machines: LogInsightMachine[];
  title: string;
  severity: InsightSeverity;
  officialDescription: string;
  reference: string;
  probableCause: string;
  resolution: string[];
  platformActions: string[];
}

export interface LogInsightSuggestion {
  title: string;
  detail: string;
}

export interface LogInsightDetailDto extends LogInsightSummaryDto {
  inputTokens: number;
  outputTokens: number;
  items: LogInsightItem[];
  suggestions: LogInsightSuggestion[];
}

// Teste de velocidade (EYES 3.4.0+)

export type SpeedTestMode = 'full' | 'quick';
export type SpeedTestStatus = 'pending' | 'running' | 'completed' | 'failed';
export type SpeedTestPhase = 'network' | 'latency' | 'download' | 'upload' | 'finishing';

export interface SpeedTestSummary {
  id: number;
  mode: SpeedTestMode;
  status: SpeedTestStatus;
  phase: SpeedTestPhase | null;
  progress: number;
  liveMbps: number | null;
  requestedBy: string;
  createdAt: string;
  finishedAt: string | null;
  downloadMbps: number | null;
  uploadMbps: number | null;
  latencyMs: number | null;
  jitterMs: number | null;
  lossPct: number | null;
  planDownloadMbps: number | null;
  planUploadMbps: number | null;
  error: string | null;
}

export interface StartSpeedTestRequest {
  mode: SpeedTestMode;
  planDownloadMbps?: number | null;
  planUploadMbps?: number | null;
}

export interface SpeedTestStats {
  samples: number;
  minMs: number;
  medianMs: number;
  avgMs: number;
  p90Ms: number;
  maxMs: number;
  jitterMs: number;
}

export interface SpeedTestTarget {
  /** gateway (rede local), internet (DNS públicos) ou server (Cybereyes). */
  kind: string;
  name: string;
  host: string;
  /** icmp ou http. */
  method: string;
  sent: number;
  received: number;
  lossPct: number;
  stats: SpeedTestStats;
  error: string;
}

export interface SpeedTestStage {
  bytes: number;
  count: number;
  medianMbps: number;
  maxMbps: number;
  medianMs: number;
}

export interface SpeedTestDirection {
  mbps: number;
  singleMbps: number;
  multiMbps: number;
  streams: number;
  stages: SpeedTestStage[];
  timeline: number[];
  timelineStepMs: number;
  loaded: SpeedTestStats;
  retransPct: number;
  bytes: number;
  durationMs: number;
  error: string;
}

export interface SpeedTestWifi {
  ssid: string;
  bssid: string;
  signalPct: number;
  rssiDbm: number;
  noiseDbm: number;
  channel: number;
  band: string;
  radio: string;
  rxMbps: number;
  txMbps: number;
}

export interface SpeedTestReport {
  mode: string;
  startedAt: string | null;
  finishedAt: string | null;
  server: { provider: string; host: string; colo: string; dnsMs: number; connectMs: number; tlsMs: number; tcpRttMs: number };
  connection: { publicIp: string; asn: number; city: string; region: string; country: string; timezone: string; proxy: boolean };
  network: {
    interface: string;
    description: string;
    type: 'ethernet' | 'wifi' | 'other' | '';
    localIp: string;
    mac: string;
    mtu: number;
    linkMbps: number;
    gateway: string;
    dnsServers: string[];
    wifi: SpeedTestWifi | null;
  };
  latency: { idle: SpeedTestStats; targets: SpeedTestTarget[] };
  dns: { host: string; ms: number; addresses: string[]; error: string }[];
  download: SpeedTestDirection;
  upload: SpeedTestDirection;
  bytesUsed: number;
  warnings: string[];
}

export type SpeedTestSeverity = 'critical' | 'warning' | 'info' | 'ok';

export interface SpeedTestAnalysis {
  quality: 'excellent' | 'good' | 'fair' | 'poor';
  latencyMs: number | null;
  jitterMs: number | null;
  lossPct: number | null;
  serverLatencyMs: number | null;
  downloadBloat: { loadedMs: number; addedMs: number; grade: string } | null;
  uploadBloat: { loadedMs: number; addedMs: number; grade: string } | null;
  bloatGrade: string | null;
  planDownloadPct: number | null;
  planUploadPct: number | null;
  usage: { key: string; label: string; rating: 'great' | 'good' | 'poor'; detail: string }[];
  findings: { severity: SpeedTestSeverity; title: string; detail: string }[];
}

export interface SpeedTestDetail {
  test: SpeedTestSummary;
  agent: { id: number; hostname: string; clientName: string; siteName: string; plat: string; version: string };
  report: SpeedTestReport | null;
  analysis: SpeedTestAnalysis | null;
}

/** Seções do teste de periféricos feito no app de bandeja do EYES. */
export type PeripheralSection = 'keyboard' | 'pointer' | 'usb' | 'camera';

export type PeripheralTestStatus = 'pending' | 'active' | 'ended';

/** Periférico lido pelo app na sessão do usuário (SetupAPI no Windows, /sys no Linux). */
export interface PeripheralDevice {
  id: string;
  kind: 'keyboard' | 'pointer' | 'touchpad' | 'camera' | 'usb';
  name: string;
  model?: string;
  manufacturer?: string;
  bus?: string;
  ok: boolean;
  problem?: string;
}

/** Teclado ao vivo, como o app de bandeja manda (agent/tray/frontend/src/lib/diagnostics.ts). */
export interface PeripheralKeyboardState {
  layout: { id: string; name: string; installed?: string[]; error?: string } | null;
  reference: string;
  typed: string;
  /** Alinhamento: m igual, s trocado, i a mais, d faltou; e esperado, g escrito. */
  ops: { t: 'm' | 's' | 'i' | 'd'; e?: string; g?: string }[];
  verdict: 'pending' | 'ok' | 'mismatch' | 'unknown';
  message: string;
  model: string | null;
  differences: string[];
  pressed: string[];
  down: string[];
  layoutKeys: Record<string, string>;
  others: string[];
  tested: number;
  total: number;
}

export interface PeripheralState {
  section: PeripheralSection;
  hostname: string;
  devices: PeripheralDevice[];
  supported: boolean;
  keyboard: PeripheralKeyboardState | null;
  results: Record<PeripheralSection, string[] | null>;
}

export interface PeripheralTest {
  id: number;
  agentId: number;
  section: PeripheralSection;
  status: PeripheralTestStatus;
  requestedBy: string;
  /** Usuário da sessão em que o app respondeu. */
  username: string | null;
  createdAt: string;
  updatedAt: string;
  connectedAt: string | null;
  endedAt: string | null;
  endedBy: string | null;
  state: PeripheralState | null;
}

// Politicas de configuracao (como GPO), por cliente, com alvo em setores e maquinas

export type ConfigSettingType =
  | 'wallpaper'
  | 'lockscreen'
  | 'inactivitylock'
  | 'logonmessage'
  | 'usbstorage'
  | 'userrestrictions'
  | 'firewall'
  | 'defender'
  | 'autorun'
  | 'localpassword'
  | 'power'
  | 'timezone'
  | 'shortcut'
  | 'registry'
  | 'browser'
  | 'networkdrive'
  | 'printer'
  | 'browseritems'
  | 'regional'
  | 'windowsfeatures'
  | 'desktopicons'
  | 'supportaccount'
  | 'localadmins'
  | 'builtinaccounts'
  | 'microsoftaccount'
  | 'logonscreen'
  | 'uac'
  | 'screensaver'
  | 'defenderadvanced'
  | 'smartscreen'
  | 'officemacros'
  | 'blockedapps'
  | 'powershellv2';

export type ConfigPolicyTarget = 'all' | 'selection';
export type ConfigMachineType = 'all' | 'workstation' | 'server';
/** Aplicar ou so auditar (mostra quem esta fora do padrao sem mudar a maquina). */
export type ConfigPolicyMode = 'enforce' | 'audit';
export type ConfigOsFilter = 'all' | 'windows10' | 'windows11' | 'server';
export type ConfigChassis = 'all' | 'laptop' | 'desktop';
/** Situacao de uma configuracao numa maquina. */
export type ConfigItemStatus =
  | 'ok'
  | 'applied'
  | 'removed'
  | 'error'
  | 'unsupported'
  | 'pending'
  | 'overridden'
  | 'noncompliant'
  | 'notapplicable'
  | 'waiting';
/** Situacao geral da maquina. */
export type ConfigMachineStatus = 'ok' | 'partial' | 'error' | 'pending' | 'none' | 'unsupported' | 'noncompliant' | 'excepted';

export interface ConfigUserFilter {
  mode: 'all' | 'include' | 'exclude';
  accounts: string[];
  excludeAdmins: boolean;
}

/** Janela para aplicar mudancas: dias (domingo = 0) e horario HH:mm. */
export interface ConfigWindow {
  days: number[];
  start: string;
  end: string;
}

export interface ConfigExceptionDto {
  agentId: number;
  hostname: string;
  until: string | null;
  reason: string | null;
  active: boolean;
}

export interface ConfigSettingDto {
  id: string;
  type: ConfigSettingType;
  config: Record<string, unknown>;
}

export interface ConfigFileDto {
  id: number;
  fileName: string;
  contentType: string;
  size: number;
}

export interface ConfigMachineCounts {
  total: number;
  ok: number;
  pending: number;
  partial: number;
  error: number;
  offline: number;
  unsupported: number;
  noncompliant: number;
  excepted: number;
}

export interface ConfigPolicySummary {
  id: number;
  /** Nulo = politica global (todos os clientes). */
  clientId: number | null;
  clientName: string;
  name: string;
  description: string;
  enabled: boolean;
  mode: ConfigPolicyMode;
  priority: number;
  target: ConfigPolicyTarget;
  machineType: ConfigMachineType;
  osFilter: ConfigOsFilter;
  chassis: ConfigChassis;
  siteCount: number;
  agentCount: number;
  exceptionCount: number;
  hasWindow: boolean;
  hasUserFilter: boolean;
  alertOnFailure: boolean;
  settingTypes: ConfigSettingType[];
  machines: ConfigMachineCounts;
  updatedAt: string;
  updatedBy: string | null;
}

export interface ConfigPolicyDetail {
  id: number;
  clientId: number | null;
  clientName: string;
  name: string;
  description: string;
  enabled: boolean;
  mode: ConfigPolicyMode;
  priority: number;
  target: ConfigPolicyTarget;
  machineType: ConfigMachineType;
  osFilter: ConfigOsFilter;
  chassis: ConfigChassis;
  siteIds: number[];
  agentIds: number[];
  exceptions: ConfigExceptionDto[];
  userFilter: Partial<ConfigUserFilter>;
  window: ConfigWindow | null;
  alertOnFailure: boolean;
  settings: ConfigSettingDto[];
  files: ConfigFileDto[];
  revision: number;
  createdAt: string;
  updatedAt: string;
  updatedBy: string | null;
}

export interface SaveConfigPolicyRequest {
  clientId: number | null;
  name: string;
  description: string;
  enabled: boolean;
  mode: ConfigPolicyMode;
  priority: number;
  target: ConfigPolicyTarget;
  machineType: ConfigMachineType;
  osFilter: ConfigOsFilter;
  chassis: ConfigChassis;
  siteIds: number[];
  agentIds: number[];
  exceptions: { agentId: number; until: string | null; reason: string | null }[];
  userFilter: ConfigUserFilter;
  window: ConfigWindow | null;
  alertOnFailure: boolean;
  settings: { id?: string; type: ConfigSettingType; config: Record<string, unknown> }[];
}

export interface ConfigPolicyOptions {
  sites: { id: number; name: string }[];
  agents: { id: number; hostname: string; siteId: number; siteName: string; clientName: string; plat: string; monitoringType: string; online: boolean }[];
}

export interface ConfigMachineSetting {
  key: string;
  type: ConfigSettingType;
  status: ConfigItemStatus;
  message: string | null;
  policyId: number | null;
  policyName: string | null;
}

export interface ConfigMachine {
  agentId: number;
  hostname: string;
  clientId: number;
  clientName: string;
  siteId: number;
  siteName: string;
  monitoringType: string;
  plat: string;
  online: boolean;
  status: ConfigMachineStatus;
  lastAppliedAt: string | null;
  lastAttemptAt: string | null;
  error: string | null;
  /** Exceção vigente (maquina fora da politica ate a data), com o motivo. */
  exception: string | null;
  settings: ConfigMachineSetting[];
}

export interface ConfigClientCompliance {
  clientId: number;
  clientName: string;
  total: number;
  ok: number;
  noncompliant: number;
  partial: number;
  error: number;
  pending: number;
  offline: number;
}

export interface ConfigCompliance {
  clients: ConfigClientCompliance[];
  machines: ConfigMachine[];
}
