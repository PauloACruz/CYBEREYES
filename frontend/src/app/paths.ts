export const PATHS = {
  login: '/login',
  loginTwoFactor: '/login/2fa',
  twoFactorSetup: '/2fa/setup',
  forgotPassword: '/esqueci-senha',
  resetPassword: '/redefinir-senha',
  acceptInvite: '/convite',
  dashboard: '/',
  agents: '/agentes',
  clients: '/clientes',
  deployments: '/implantacoes',
  users: '/usuarios',
  roles: '/papeis',
  apiKeys: '/chaves-api',
  audit: '/auditoria',
  scripts: '/scripts',
  settings: '/configuracoes',
  alerts: '/alertas',
  alertTemplates: '/alertas/templates',
  policies: '/politicas',
  policyAssignments: '/politicas/atribuicoes',
  configPolicies: '/politicas/configuracao',
  newConfigPolicy: '/politicas/configuracao/nova',
  configCompliance: '/politicas/conformidade',
  tickets: '/chamados',
  inventory: '/inventario',
  people: '/inventario/pessoas',
  docs: '/documentacao',
  faq: '/faq',
  aiAgent: '/agente-ia',
  newDocPage: '/documentacao/paginas/nova',
  logs: '/logs',
  snmp: '/snmp',
  reports: '/relatorios',
  remote: '/acesso-remoto',
  webApps: '/aplicacoes',
  procedures: '/procedimentos',
  projects: '/projetos',
} as const;

/** App do tecnico para celular (PWA), com rotas proprias e sem o menu lateral do console. */
export const MOBILE_PATHS = {
  root: '/app',
  tickets: '/app/chamados',
  newTicket: '/app/chamados/novo',
  agents: '/app/agentes',
  webApps: '/app/aplicacoes',
  projects: '/app/projetos',
  more: '/app/mais',
} as const;

export function mobileTicketPath(id: number): string {
  return `${MOBILE_PATHS.tickets}/${id}`;
}

export function mobileAgentPath(id: number): string {
  return `${MOBILE_PATHS.agents}/${id}`;
}

export function mobileCommandPath(agentId: number): string {
  return `${mobileAgentPath(agentId)}/comando`;
}

export type MobileCareTab = 'saude' | 'manutencao' | 'historico';

export function mobileCarePath(agentId: number, tab: MobileCareTab = 'saude'): string {
  return `${mobileAgentPath(agentId)}/care${tab === 'saude' ? '' : `?aba=${tab}`}`;
}

export function mobileCareRunPath(agentId: number, runId: string): string {
  return `${mobileAgentPath(agentId)}/care/execucoes/${encodeURIComponent(runId)}`;
}

export function mobileProjectPath(id: number): string {
  return `${MOBILE_PATHS.projects}/${id}`;
}

export function mobileWebAppPath(id: number): string {
  return `${MOBILE_PATHS.webApps}/${id}`;
}

/** Janela do visualizador de acesso remoto (RFC-001). */
export function remotePath(agentId: number, options: { viewOnly?: boolean; ticketId?: number } = {}): string {
  const query = new URLSearchParams();
  if (options.viewOnly) query.set('visualizar', '1');
  if (options.ticketId) query.set('chamado', String(options.ticketId));
  const qs = query.toString();
  return `${PATHS.remote}/${agentId}${qs ? `?${qs}` : ''}`;
}

export function agentPath(id: number): string {
  return `${PATHS.agents}/${id}`;
}

export function projectPath(id: number): string {
  return `${PATHS.projects}/${id}`;
}

export function policyPath(id: number): string {
  return `${PATHS.policies}/${id}`;
}

export function configPolicyPath(id: number): string {
  return `${PATHS.configPolicies}/${id}`;
}

export function ticketPath(id: number): string {
  return `${PATHS.tickets}/${id}`;
}

export function assetPath(id: number): string {
  return `${PATHS.inventory}/${id}`;
}

export function personPath(id: number): string {
  return `${PATHS.people}/${id}`;
}

export function networkPath(id: number): string {
  return `${PATHS.docs}/redes/${id}`;
}

export function diagramPath(id: number): string {
  return `${PATHS.docs}/diagramas/${id}`;
}

export function docPagePath(id: number): string {
  return `${PATHS.docs}/paginas/${id}`;
}

/** Aba da tela de documentacao (?aba=). */
export function docsTabPath(tab: 'redes' | 'diagramas' | 'credenciais' | 'paginas'): string {
  return tab === 'redes' ? PATHS.docs : `${PATHS.docs}?aba=${tab}`;
}

/** Aba de sugestões do FAQ, aguardando revisão. */
export function faqSuggestionsPath(): string {
  return `${PATHS.faq}?aba=sugestoes`;
}

export function webAppPath(id: number): string {
  return `${PATHS.webApps}/${id}`;
}

export function appServerPath(id: number): string {
  return `${PATHS.webApps}/servidores/${id}`;
}

export function snmpDevicePath(id: number): string {
  return `${PATHS.snmp}/${id}`;
}
