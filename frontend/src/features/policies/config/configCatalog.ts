import type { ConfigItemStatus, ConfigMachineStatus, ConfigSettingType } from '../../../api/types';

export type ConfigCategory = 'Aparência' | 'Usuário' | 'Contas e acesso' | 'Segurança' | 'Proteção contra ameaças' | 'Sistema' | 'Navegadores';

export interface ConfigSettingInfo {
  type: ConfigSettingType;
  label: string;
  category: ConfigCategory;
  description: string;
  /** Onde a configuração age: na máquina, no perfil de cada usuário ou na sessão de quem entra (tarefa de logon). */
  scope: 'Máquina' | 'Usuários' | 'Máquina e usuários' | 'Sessão do usuário';
  /** Pode aparecer mais de uma vez na política (atalhos, valores de registro). */
  multiple?: boolean;
  /** O que acontece quando a configuração sai das políticas. */
  revert: string;
  note?: string;
  defaults: () => Record<string, unknown>;
}

export const CONFIG_CATALOG: ConfigSettingInfo[] = [
  {
    type: 'wallpaper',
    label: 'Papel de parede',
    category: 'Aparência',
    description: 'Força uma imagem como papel de parede de todos os usuários; o usuário não consegue trocar.',
    scope: 'Máquina e usuários',
    revert: 'O usuário volta a poder trocar o papel de parede.',
    note: 'Sessões abertas recebem na hora; perfis novos já começam com a imagem.',
    defaults: () => ({ fileId: null, style: 'fill' }),
  },
  {
    type: 'lockscreen',
    label: 'Tela de bloqueio',
    category: 'Aparência',
    description: 'Imagem fixa da tela de bloqueio e do logon.',
    scope: 'Máquina',
    revert: 'A tela de bloqueio volta ao padrão do Windows.',
    note: 'Windows Pro, Enterprise e Education; o Home não aceita.',
    defaults: () => ({ fileId: null }),
  },
  {
    type: 'inactivitylock',
    label: 'Bloqueio por inatividade',
    category: 'Segurança',
    description: 'Bloqueia a sessão depois de alguns minutos sem uso (pede a senha para voltar).',
    scope: 'Máquina',
    revert: 'O limite de inatividade deixa de existir.',
    defaults: () => ({ minutes: 10 }),
  },
  {
    type: 'logonmessage',
    label: 'Aviso antes do logon',
    category: 'Segurança',
    description: 'Mensagem que o usuário precisa confirmar antes de entrar (termo de uso, aviso legal).',
    scope: 'Máquina',
    revert: 'O aviso some.',
    defaults: () => ({ title: '', text: '' }),
  },
  {
    type: 'usbstorage',
    label: 'Armazenamento USB',
    category: 'Segurança',
    description: 'Bloqueia pendrives, HDs externos e celulares como disco, ou deixa só leitura. Teclado e mouse continuam funcionando.',
    scope: 'Máquina',
    revert: 'O armazenamento USB volta a ser liberado.',
    note: 'Vale para dispositivos conectados depois da aplicação.',
    defaults: () => ({ mode: 'block' }),
  },
  {
    type: 'userrestrictions',
    label: 'Restrições do usuário',
    category: 'Segurança',
    description: 'Tira do usuário o Painel de Controle e as Configurações, o Executar, o Prompt de Comando, o Editor do Registro ou o Gerenciador de Tarefas.',
    scope: 'Usuários',
    revert: 'As ferramentas voltam a ser liberadas.',
    note: 'Vale para todos os perfis da máquina, inclusive administradores locais; o EYES continua funcionando.',
    defaults: () => ({ controlPanel: true, run: false, cmd: false, regedit: false, taskManager: false }),
  },
  {
    type: 'firewall',
    label: 'Firewall do Windows ligado',
    category: 'Segurança',
    description: 'Mantém o firewall ligado nos perfis de domínio, privado e público.',
    scope: 'Máquina',
    revert: 'Nada é desligado; só deixa de ser conferido.',
    defaults: () => ({}),
  },
  {
    type: 'defender',
    label: 'Microsoft Defender ativo',
    category: 'Segurança',
    description: 'Mantém a proteção em tempo real ligada e, se quiser, o bloqueio de aplicativos potencialmente indesejados.',
    scope: 'Máquina',
    revert: 'Nada é desligado; só deixa de ser conferido.',
    note: 'Com outro antivírus ativo o Defender fica passivo e a configuração aparece como não suportada.',
    defaults: () => ({ pua: true }),
  },
  {
    type: 'autorun',
    label: 'Execução automática desligada',
    category: 'Segurança',
    description: 'Desliga a execução automática (AutoRun e AutoPlay) de pendrives, CDs e unidades de rede.',
    scope: 'Máquina',
    revert: 'O Windows volta ao padrão.',
    defaults: () => ({}),
  },
  {
    type: 'localpassword',
    label: 'Senha das contas locais',
    category: 'Segurança',
    description: 'Tamanho mínimo, validade da senha e bloqueio da conta depois de tentativas erradas.',
    scope: 'Máquina',
    revert: 'Os valores ficam como estão.',
    note: 'Em máquina no domínio, as contas do domínio seguem a política do domínio.',
    defaults: () => ({ minLength: 8, maxAgeDays: 0, lockoutThreshold: 10, lockoutMinutes: 15 }),
  },
  {
    type: 'power',
    label: 'Energia',
    category: 'Sistema',
    description: 'Tempo para desligar o monitor e para suspender, na tomada e na bateria, e desliga a hibernação.',
    scope: 'Máquina',
    revert: 'Os valores ficam como estão.',
    defaults: () => ({ monitorAcMinutes: 15, monitorDcMinutes: null, sleepAcMinutes: 0, sleepDcMinutes: null, disableHibernate: false }),
  },
  {
    type: 'timezone',
    label: 'Fuso horário',
    category: 'Sistema',
    description: 'Ajusta o fuso horário do Windows.',
    scope: 'Máquina',
    revert: 'O fuso fica como está.',
    defaults: () => ({ id: 'E. South America Standard Time' }),
  },
  {
    type: 'shortcut',
    label: 'Atalho na área de trabalho',
    category: 'Sistema',
    description: 'Cria um atalho de site na área de trabalho de todos os usuários (sistema, portal, chamados).',
    scope: 'Máquina',
    multiple: true,
    revert: 'O atalho é apagado.',
    defaults: () => ({ name: '', url: '' }),
  },
  {
    type: 'registry',
    label: 'Valor do registro',
    category: 'Sistema',
    description: 'Grava um valor no registro da máquina (HKLM) ou de todos os usuários (HKCU), como as preferências da GPO.',
    scope: 'Máquina e usuários',
    multiple: true,
    revert: 'O valor é apagado, se marcado.',
    note: 'Roda como SYSTEM: confira o caminho e o valor antes de salvar.',
    defaults: () => ({ hive: 'HKLM', path: '', name: '', kind: 'String', value: '', removeOnRevoke: true }),
  },
  {
    type: 'browser',
    label: 'Edge e Chrome',
    category: 'Navegadores',
    description: 'Página inicial, sites bloqueados e o gerenciador de senhas do navegador.',
    scope: 'Máquina',
    revert: 'As políticas do navegador são retiradas.',
    note: 'A página inicial só é aceita em máquinas no domínio ou no Entra ID; o bloqueio de sites e o gerenciador de senhas valem sempre.',
    defaults: () => ({ browsers: ['edge', 'chrome'], homepage: '', blockedUrls: [], disablePasswordManager: false }),
  },
  {
    type: 'networkdrive',
    label: 'Unidade de rede',
    category: 'Usuário',
    description: 'Mapeia uma pasta compartilhada numa letra (ex.: S: → \\\\servidor\\setor) quando o usuário entra, com as credenciais dele.',
    scope: 'Sessão do usuário',
    multiple: true,
    revert: 'A unidade é desconectada no próximo logon.',
    note: 'Roda pela tarefa de logon do Cybereyes; vale a partir do próximo logon de cada usuário.',
    defaults: () => ({ letter: 'S', path: '', label: '' }),
  },
  {
    type: 'printer',
    label: 'Impressora',
    category: 'Usuário',
    description: 'Instala uma impressora compartilhada (\\\\servidor\\fila) para todos os usuários, ou uma impressora de rede por IP com o driver já instalado, e pode deixá-la como padrão.',
    scope: 'Máquina e usuários',
    multiple: true,
    revert: 'A impressora é removida.',
    note: 'A impressora padrão é definida no logon de cada usuário.',
    defaults: () => ({ kind: 'shared', path: '', name: '', address: '', driver: '', isDefault: false }),
  },
  {
    type: 'regional',
    label: 'Idioma, teclado e formato',
    category: 'Usuário',
    description: 'Idioma de exibição, layout de teclado (ex.: ABNT2), formato de data e número e país de cada usuário.',
    scope: 'Sessão do usuário',
    revert: 'Os valores ficam como estão.',
    note: 'Vale a partir do próximo logon; o idioma precisa estar instalado no Windows.',
    defaults: () => ({ language: 'pt-BR', keyboard: '0416:00010416', format: 'pt-BR', geoId: 32 }),
  },
  {
    type: 'browseritems',
    label: 'Favoritos e extensões do navegador',
    category: 'Usuário',
    description: 'Favoritos gerenciados numa pasta (ex.: Empresa) e extensões obrigatórias ou bloqueadas no Edge e no Chrome.',
    scope: 'Máquina',
    revert: 'Os favoritos e as regras de extensões são retirados.',
    note: 'O id da extensão é o da loja de cada navegador; use * para bloquear todas.',
    defaults: () => ({ browsers: ['edge', 'chrome'], folder: 'Empresa', bookmarks: [{ name: '', url: '' }], forcedExtensions: [], blockedExtensions: [] }),
  },
  {
    type: 'windowsfeatures',
    label: 'Recursos do Windows desligados',
    category: 'Usuário',
    description: 'Desliga widgets e notícias, Copilot, Game Bar, sugestões e propagandas do Windows e a pesquisa na web pelo Menu Iniciar.',
    scope: 'Máquina e usuários',
    revert: 'Os recursos voltam ao padrão.',
    note: 'Parte das sugestões só é bloqueada no Windows Enterprise e Education.',
    defaults: () => ({ widgets: true, copilot: true, gameBar: false, suggestions: true, webSearch: true }),
  },
  {
    type: 'desktopicons',
    label: 'Ícones da área de trabalho',
    category: 'Usuário',
    description: 'Mostra ou esconde Este Computador, a pasta do usuário, Rede, Painel de Controle e Lixeira.',
    scope: 'Usuários',
    revert: 'Cada usuário volta a escolher.',
    defaults: () => ({ computer: 'show', userFiles: null, network: null, controlPanel: null, recycleBin: 'show' }),
  },
  {
    type: 'supportaccount',
    label: 'Conta de suporte',
    category: 'Contas e acesso',
    description: 'Cria e mantém uma conta local com senha fixa (guardada criptografada no cofre do console). Ao trocar a senha aqui, as máquinas recebem a nova sozinhas.',
    scope: 'Máquina',
    multiple: true,
    revert: 'A conta é desativada ou apagada, como escolhido.',
    note: 'A senha nunca volta para a tela e vai para a máquina por variável de ambiente, fora do arquivo do script.',
    defaults: () => ({ name: 'suporte', fullName: 'Suporte TI', password: '', admin: true, hidden: true, revoke: 'disable' }),
  },
  {
    type: 'localadmins',
    label: 'Administradores locais',
    category: 'Contas e acesso',
    description: 'Garante as contas da lista no grupo Administradores e, se quiser, tira as contas locais que não estão nela.',
    scope: 'Máquina',
    revert: 'O grupo fica como está.',
    note: 'O Administrador interno, as contas de suporte das políticas e as contas de domínio nunca são removidos.',
    defaults: () => ({ mode: 'add', members: [] }),
  },
  {
    type: 'builtinaccounts',
    label: 'Contas internas do Windows',
    category: 'Contas e acesso',
    description: 'Desativa a conta Convidado e renomeia ou desativa a conta Administrador interna.',
    scope: 'Máquina',
    revert: 'As contas ficam como estão.',
    note: 'O Administrador só é desativado se houver outro administrador local ativo (crie a conta de suporte antes).',
    defaults: () => ({ disableGuest: true, renameAdministrator: '', disableAdministrator: false }),
  },
  {
    type: 'microsoftaccount',
    label: 'Contas Microsoft',
    category: 'Contas e acesso',
    description: 'Impede adicionar contas Microsoft (pessoais) ou bloqueia também o logon com elas.',
    scope: 'Máquina',
    revert: 'As contas Microsoft voltam a ser aceitas.',
    note: 'Cuidado com “bloquear”: quem hoje entra com conta Microsoft deixa de conseguir entrar.',
    defaults: () => ({ mode: 'noadd' }),
  },
  {
    type: 'logonscreen',
    label: 'Tela de logon',
    category: 'Contas e acesso',
    description: 'Exige Ctrl+Alt+Del para entrar e esconde o último usuário que entrou.',
    scope: 'Máquina',
    revert: 'A tela de logon volta ao padrão.',
    defaults: () => ({ requireCtrlAltDel: true, hideLastUser: true }),
  },
  {
    type: 'uac',
    label: 'Controle de Conta de Usuário (UAC)',
    category: 'Contas e acesso',
    description: 'Mantém o UAC ligado, no nível padrão ou sempre notificando.',
    scope: 'Máquina',
    revert: 'O UAC fica como está.',
    note: 'Se o UAC estava desligado, vale depois de reiniciar.',
    defaults: () => ({ level: 'default' }),
  },
  {
    type: 'screensaver',
    label: 'Proteção de tela com senha',
    category: 'Contas e acesso',
    description: 'Liga a proteção de tela depois de alguns minutos e pede a senha para voltar.',
    scope: 'Usuários',
    revert: 'Cada usuário volta a escolher.',
    defaults: () => ({ minutes: 10 }),
  },
  {
    type: 'defenderadvanced',
    label: 'Defender avançado',
    category: 'Proteção contra ameaças',
    description: 'Proteção contra ransomware nas pastas protegidas, proteção de rede, regras de redução de ataque (ASR), verificação agendada e exclusões.',
    scope: 'Máquina',
    revert: 'As proteções e regras desta política são desligadas e as exclusões dela, retiradas.',
    note: 'Comece as regras no modo “só registrar” para ver o que seria bloqueado. Com outro antivírus ativo, aparece como não suportada.',
    defaults: () => ({
      controlledFolders: 'audit',
      networkProtection: 'audit',
      asrMode: 'audit',
      asrGroups: ['standard', 'office', 'scripts'],
      scanDay: null,
      scanHour: 12,
      scanType: 'quick',
      exclusions: [],
    }),
  },
  {
    type: 'smartscreen',
    label: 'SmartScreen',
    category: 'Proteção contra ameaças',
    description: 'Liga o SmartScreen do Windows (e do Edge) para avisar ou bloquear programas e sites perigosos.',
    scope: 'Máquina',
    revert: 'O SmartScreen volta ao padrão.',
    defaults: () => ({ level: 'warn', edge: true }),
  },
  {
    type: 'officemacros',
    label: 'Macros do Office',
    category: 'Proteção contra ameaças',
    description: 'Bloqueia macros em arquivos vindos da internet e define o nível de macros (só assinadas ou nenhuma) no Word, Excel, PowerPoint, Access, Visio e Publisher.',
    scope: 'Usuários',
    revert: 'Os níveis de macro voltam ao padrão.',
    note: 'Office 2016 em diante (inclusive Microsoft 365).',
    defaults: () => ({ blockInternet: true, level: 'default' }),
  },
  {
    type: 'blockedapps',
    label: 'Programas proibidos',
    category: 'Proteção contra ameaças',
    description: 'Impede abrir programas pelo nome do arquivo (ex.: jogo.exe) pelo Explorer e pelo Menu Iniciar.',
    scope: 'Usuários',
    revert: 'Os programas voltam a abrir.',
    note: 'Não bloqueia quem chama o programa pelo Prompt ou por outro programa; combine com “Restrições do usuário”.',
    defaults: () => ({ names: [] }),
  },
  {
    type: 'powershellv2',
    label: 'PowerShell 2.0 removido',
    category: 'Proteção contra ameaças',
    description: 'Remove o PowerShell 2.0, usado por ataques para fugir do registro de comandos.',
    scope: 'Máquina',
    revert: 'Nada é reinstalado.',
    defaults: () => ({}),
  },
];

export const CONFIG_CATEGORIES: ConfigCategory[] = ['Aparência', 'Usuário', 'Contas e acesso', 'Segurança', 'Proteção contra ameaças', 'Sistema', 'Navegadores'];

export function settingInfo(type: ConfigSettingType): ConfigSettingInfo {
  return CONFIG_CATALOG.find((s) => s.type === type) as ConfigSettingInfo;
}

/** Texto de um campo da configuração (os valores chegam como unknown do JSON). */
function text(v: unknown): string {
  return typeof v === 'string' ? v : typeof v === 'number' ? String(v) : '';
}

const WALLPAPER_STYLES: Record<string, string> = {
  fill: 'Preencher',
  fit: 'Ajustar',
  stretch: 'Estender',
  center: 'Centralizar',
  tile: 'Lado a lado',
  span: 'Abranger (vários monitores)',
};

export const WALLPAPER_STYLE_OPTIONS = Object.entries(WALLPAPER_STYLES).map(([value, label]) => ({ value, label }));

const RESTRICTIONS: Record<string, string> = {
  controlPanel: 'Painel de Controle e Configurações',
  run: 'Executar (Win+R)',
  cmd: 'Prompt de Comando',
  regedit: 'Editor do Registro',
  taskManager: 'Gerenciador de Tarefas',
};

export const RESTRICTION_OPTIONS = Object.entries(RESTRICTIONS).map(([value, label]) => ({ value, label }));

/** Fusos do Windows mais usados (o campo aceita qualquer id do Windows). */
export const TIME_ZONES = [
  { value: 'E. South America Standard Time', label: 'Brasília (UTC-03:00)' },
  { value: 'SA Eastern Standard Time', label: 'Fortaleza, Recife, Belém (UTC-03:00)' },
  { value: 'Bahia Standard Time', label: 'Salvador (UTC-03:00)' },
  { value: 'Tocantins Standard Time', label: 'Araguaína (UTC-03:00)' },
  { value: 'Central Brazilian Standard Time', label: 'Cuiabá (UTC-04:00)' },
  { value: 'SA Western Standard Time', label: 'Manaus, Porto Velho (UTC-04:00)' },
  { value: 'SA Pacific Standard Time', label: 'Rio Branco (UTC-05:00)' },
  { value: 'UTC-02', label: 'Fernando de Noronha (UTC-02:00)' },
  { value: 'Argentina Standard Time', label: 'Buenos Aires (UTC-03:00)' },
  { value: 'GMT Standard Time', label: 'Lisboa, Londres (UTC+00:00)' },
  { value: 'Eastern Standard Time', label: 'Nova York (UTC-05:00)' },
  { value: 'UTC', label: 'UTC' },
];

function minutes(value: unknown): string {
  if (value === null || value === undefined || value === '') return 'sem mudar';
  return Number(value) === 0 ? 'nunca' : `${Number(value)} min`;
}

/** Resumo de uma linha da configuração, para listas e cartões fechados. */
export function settingSummary(type: ConfigSettingType, c: Record<string, unknown>): string {
  switch (type) {
    case 'wallpaper':
      return WALLPAPER_STYLES[text(c.style)] ?? '';
    case 'inactivitylock':
      return `${Number(c.minutes)} min sem uso`;
    case 'logonmessage':
      return text(c.title);
    case 'usbstorage':
      return c.mode === 'readonly' ? 'Somente leitura' : 'Bloqueado';
    case 'userrestrictions':
      return RESTRICTION_OPTIONS.filter((o) => c[o.value] === true)
        .map((o) => o.label)
        .join(', ');
    case 'defender':
      return c.pua ? 'Tempo real e aplicativos indesejados' : 'Tempo real';
    case 'localpassword':
      return `Mínimo ${Number(c.minLength)} caracteres${Number(c.lockoutThreshold) > 0 ? `, bloqueio após ${Number(c.lockoutThreshold)} tentativas` : ''}`;
    case 'power':
      return `Monitor ${minutes(c.monitorAcMinutes)}, suspender ${minutes(c.sleepAcMinutes)} na tomada${c.disableHibernate ? ', sem hibernação' : ''}`;
    case 'timezone':
      return TIME_ZONES.find((z) => z.value === c.id)?.label ?? text(c.id);
    case 'shortcut':
      return `${text(c.name)} → ${text(c.url)}`;
    case 'registry':
      return `${text(c.hive)}\\${text(c.path)}\\${text(c.name)} = ${text(c.value)}`;
    case 'browser': {
      const parts: string[] = [];
      if (c.homepage) parts.push(`início ${text(c.homepage)}`);
      const blocked = Array.isArray(c.blockedUrls) ? c.blockedUrls.length : 0;
      if (blocked) parts.push(`${blocked} site(s) bloqueado(s)`);
      if (c.disablePasswordManager) parts.push('sem gerenciador de senhas');
      return parts.join(', ');
    }
    case 'networkdrive':
      return `${text(c.letter)}: → ${text(c.path)}`;
    case 'printer':
      return c.kind === 'ip' ? `${text(c.name)} (${text(c.address)})` : text(c.path);
    case 'regional':
      return [text(c.language), text(c.format)].filter(Boolean).join(', ');
    case 'supportaccount':
      return `${text(c.name)}${c.admin ? ' (administrador)' : ''}`;
    case 'localadmins':
      return c.mode === 'enforce' ? 'Só as contas da lista' : 'Garante as contas da lista';
    case 'screensaver':
      return `${Number(c.minutes)} min`;
    case 'blockedapps':
      return Array.isArray(c.names) ? (c.names as string[]).join(', ') : '';
    default:
      return '';
  }
}

export const ITEM_STATUS: Record<ConfigItemStatus, { label: string; color: string }> = {
  ok: { label: 'Conforme', color: 'teal' },
  applied: { label: 'Aplicada', color: 'teal' },
  removed: { label: 'Desfeita', color: 'gray' },
  pending: { label: 'Pendente', color: 'yellow' },
  error: { label: 'Erro', color: 'red' },
  unsupported: { label: 'Não suportada', color: 'gray' },
  overridden: { label: 'Sobreposta', color: 'violet' },
  noncompliant: { label: 'Fora do padrão', color: 'orange' },
  notapplicable: { label: 'Não se aplica', color: 'gray' },
  waiting: { label: 'Aguardando a janela', color: 'blue' },
};

export const MACHINE_STATUS: Record<ConfigMachineStatus, { label: string; color: string }> = {
  ok: { label: 'Em dia', color: 'teal' },
  partial: { label: 'Parcial', color: 'orange' },
  error: { label: 'Erro', color: 'red' },
  pending: { label: 'Pendente', color: 'yellow' },
  none: { label: 'Sem configurações', color: 'gray' },
  unsupported: { label: 'Só Windows', color: 'gray' },
  noncompliant: { label: 'Fora do padrão', color: 'orange' },
  excepted: { label: 'Exceção', color: 'gray' },
};

export const ASR_GROUPS = [
  { value: 'standard', label: 'Proteção padrão (credenciais do LSASS, drivers vulneráveis, persistência por WMI)' },
  { value: 'office', label: 'Office e leitor de PDF (processos filhos, código injetado, macros com chamadas do Windows)' },
  { value: 'scripts', label: 'Scripts ofuscados ou que baixam executáveis' },
  { value: 'usb', label: 'Programas sem assinatura vindos de USB' },
  { value: 'ransomware', label: 'Proteção avançada contra ransomware' },
];

export const FEATURE_OPTIONS = [
  { value: 'widgets', label: 'Widgets e notícias' },
  { value: 'copilot', label: 'Copilot' },
  { value: 'gameBar', label: 'Game Bar e gravação de jogos' },
  { value: 'suggestions', label: 'Sugestões, dicas e apps instalados sozinhos' },
  { value: 'webSearch', label: 'Pesquisa na web pelo Menu Iniciar' },
];

export const DESKTOP_ICONS = [
  { value: 'computer', label: 'Este Computador' },
  { value: 'userFiles', label: 'Pasta do usuário' },
  { value: 'network', label: 'Rede' },
  { value: 'controlPanel', label: 'Painel de Controle' },
  { value: 'recycleBin', label: 'Lixeira' },
];

export const KEYBOARDS = [
  { value: '0416:00010416', label: 'Português (Brasil ABNT2)' },
  { value: '0416:00000416', label: 'Português (Brasil ABNT)' },
  { value: '0409:00000409', label: 'Estados Unidos' },
  { value: '0409:00020409', label: 'Estados Unidos (internacional)' },
  { value: '0816:00000816', label: 'Português (Portugal)' },
];

export const WEEK_DAYS = ['Dom', 'Seg', 'Ter', 'Qua', 'Qui', 'Sex', 'Sáb'];
