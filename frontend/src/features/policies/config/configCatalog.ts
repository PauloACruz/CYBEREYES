import type { ConfigItemStatus, ConfigMachineStatus, ConfigSettingType } from '../../../api/types';

export type ConfigCategory = 'Aparência' | 'Segurança' | 'Sistema' | 'Navegadores';

export interface ConfigSettingInfo {
  type: ConfigSettingType;
  label: string;
  category: ConfigCategory;
  description: string;
  /** Onde a configuração age: na máquina ou no perfil de cada usuário. */
  scope: 'Máquina' | 'Usuários' | 'Máquina e usuários';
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
];

export const CONFIG_CATEGORIES: ConfigCategory[] = ['Aparência', 'Segurança', 'Sistema', 'Navegadores'];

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
};

export const MACHINE_STATUS: Record<ConfigMachineStatus, { label: string; color: string }> = {
  ok: { label: 'Em dia', color: 'teal' },
  partial: { label: 'Parcial', color: 'orange' },
  error: { label: 'Erro', color: 'red' },
  pending: { label: 'Pendente', color: 'yellow' },
  none: { label: 'Sem configurações', color: 'gray' },
  unsupported: { label: 'Só Windows', color: 'gray' },
};
