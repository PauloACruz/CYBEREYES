import {
  ActionIcon,
  Autocomplete,
  Button,
  Checkbox,
  Group,
  NumberInput,
  PasswordInput,
  SegmentedControl,
  Select,
  SimpleGrid,
  Stack,
  Switch,
  TagsInput,
  Text,
  TextInput,
} from '@mantine/core';
import { IconPlus, IconTrash } from '@tabler/icons-react';
import type { ConfigSettingType } from '../../../api/types';
import { formatDateTime } from '../../../lib/format';
import { ASR_GROUPS, DESKTOP_ICONS, FEATURE_OPTIONS, KEYBOARDS } from './configCatalog';

type Config = Record<string, unknown>;

interface Props {
  type: ConfigSettingType;
  config: Config;
  errors: Record<string, string>;
  onChange: (config: Config) => void;
}

const str = (v: unknown): string => (typeof v === 'string' ? v : typeof v === 'number' ? String(v) : '');
const num = (v: unknown): number | string => (typeof v === 'number' ? v : '');
const list = (v: unknown): string[] => (Array.isArray(v) ? v.filter((x): x is string => typeof x === 'string') : []);

const OFF_AUDIT_ON = [
  { value: 'off', label: 'Desligada' },
  { value: 'audit', label: 'Só registrar' },
  { value: 'on', label: 'Ligada' },
];

/** Campos dos tipos de usuário, contas e acesso e proteção contra ameaças. */
export function SettingFieldsMore({ type, config, errors, onChange }: Props) {
  const set = (field: string, value: unknown) => onChange({ ...config, [field]: value });
  const err = (field: string) => errors[field];

  switch (type) {
    case 'networkdrive':
      return (
        <SimpleGrid cols={{ base: 1, sm: 3 }}>
          <Select
            label="Letra"
            data={'DEFGHIJKLMNOPQRSTUVWXYZ'.split('').map((l) => ({ value: l, label: `${l}:` }))}
            value={str(config.letter) || null}
            onChange={(v) => set('letter', v)}
            allowDeselect={false}
            error={err('letter')}
          />
          <TextInput label="Pasta de rede" placeholder="\\servidor\pasta" value={str(config.path)} onChange={(e) => set('path', e.currentTarget.value)} error={err('path')} />
          <TextInput label="Nome que aparece (opcional)" maxLength={60} value={str(config.label)} onChange={(e) => set('label', e.currentTarget.value)} error={err('label')} />
        </SimpleGrid>
      );
    case 'printer':
      return (
        <Stack gap="sm">
          <SegmentedControl
            data={[
              { value: 'shared', label: 'Compartilhada no servidor' },
              { value: 'ip', label: 'Por IP' },
            ]}
            value={str(config.kind) || 'shared'}
            onChange={(v) => set('kind', v)}
            style={{ alignSelf: 'flex-start' }}
          />
          {config.kind === 'ip' ? (
            <SimpleGrid cols={{ base: 1, sm: 3 }}>
              <TextInput label="Nome da impressora" value={str(config.name)} onChange={(e) => set('name', e.currentTarget.value)} error={err('name')} />
              <TextInput label="IP ou nome na rede" value={str(config.address)} onChange={(e) => set('address', e.currentTarget.value)} error={err('address')} />
              <TextInput
                label="Driver (nome exato no Windows)"
                placeholder="HP Universal Printing PCL 6"
                value={str(config.driver)}
                onChange={(e) => set('driver', e.currentTarget.value)}
                error={err('driver')}
              />
            </SimpleGrid>
          ) : (
            <TextInput label="Fila compartilhada" placeholder="\\servidor\impressora" value={str(config.path)} onChange={(e) => set('path', e.currentTarget.value)} error={err('path')} />
          )}
          <Switch label="Deixar como impressora padrão dos usuários" checked={config.isDefault === true} onChange={(e) => set('isDefault', e.currentTarget.checked)} />
        </Stack>
      );
    case 'regional':
      return (
        <SimpleGrid cols={{ base: 1, sm: 2 }}>
          <TextInput label="Idioma de exibição" placeholder="pt-BR (vazio = não mexe)" value={str(config.language)} onChange={(e) => set('language', e.currentTarget.value || null)} error={err('language')} />
          <Autocomplete
            label="Teclado"
            placeholder="vazio = não mexe"
            data={KEYBOARDS.map((k) => ({ value: k.value, label: `${k.label} — ${k.value}` }))}
            value={str(config.keyboard)}
            onChange={(v) => set('keyboard', v || null)}
            error={err('keyboard')}
          />
          <TextInput label="Formato de data e número" placeholder="pt-BR (vazio = não mexe)" value={str(config.format)} onChange={(e) => set('format', e.currentTarget.value || null)} error={err('format')} />
          <NumberInput
            label="País (GeoId do Windows)"
            description="32 = Brasil"
            min={1}
            value={num(config.geoId)}
            onChange={(v) => set('geoId', typeof v === 'number' ? v : null)}
            error={err('geoId')}
          />
        </SimpleGrid>
      );
    case 'browseritems': {
      const bookmarks = Array.isArray(config.bookmarks) ? (config.bookmarks as { name?: string; url?: string }[]) : [];
      const setBookmark = (i: number, field: 'name' | 'url', value: string) =>
        set(
          'bookmarks',
          bookmarks.map((b, j) => (j === i ? { ...b, [field]: value } : b)),
        );
      return (
        <Stack gap="sm">
          <Checkbox.Group label="Navegadores" value={list(config.browsers)} onChange={(v) => set('browsers', v)} error={err('browsers')}>
            <Group mt={4}>
              <Checkbox value="edge" label="Microsoft Edge" />
              <Checkbox value="chrome" label="Google Chrome" />
            </Group>
          </Checkbox.Group>
          <TextInput label="Pasta dos favoritos" maxLength={60} value={str(config.folder)} onChange={(e) => set('folder', e.currentTarget.value)} w={260} />
          <Stack gap={6}>
            <Text size="sm" fw={500}>
              Favoritos
            </Text>
            {bookmarks.map((b, i) => (
              <Group key={i} gap="xs" wrap="nowrap" align="flex-start">
                <TextInput placeholder="Nome" aria-label={`Nome do favorito ${i + 1}`} value={b.name ?? ''} onChange={(e) => setBookmark(i, 'name', e.currentTarget.value)} w={200} />
                <TextInput placeholder="https://" aria-label={`Endereço do favorito ${i + 1}`} value={b.url ?? ''} onChange={(e) => setBookmark(i, 'url', e.currentTarget.value)} style={{ flex: 1 }} />
                <ActionIcon variant="subtle" color="red" mt={4} aria-label={`Tirar o favorito ${i + 1}`} onClick={() => set('bookmarks', bookmarks.filter((_, j) => j !== i))}>
                  <IconTrash size={16} />
                </ActionIcon>
              </Group>
            ))}
            {err('bookmarks') && (
              <Text size="xs" c="red">
                {err('bookmarks')}
              </Text>
            )}
            <Button variant="subtle" size="xs" leftSection={<IconPlus size={14} />} onClick={() => set('bookmarks', [...bookmarks, { name: '', url: '' }])} style={{ alignSelf: 'flex-start' }}>
              Adicionar favorito
            </Button>
          </Stack>
          <TagsInput
            label="Extensões obrigatórias (id da loja)"
            placeholder="Cole o id e tecle Enter"
            value={list(config.forcedExtensions)}
            onChange={(v) => set('forcedExtensions', v)}
            error={err('forcedExtensions')}
          />
          <TagsInput
            label="Extensões bloqueadas (id ou * para todas)"
            placeholder="Cole o id e tecle Enter"
            value={list(config.blockedExtensions)}
            onChange={(v) => set('blockedExtensions', v)}
            error={err('blockedExtensions')}
          />
        </Stack>
      );
    }
    case 'windowsfeatures':
      return (
        <Stack gap={6}>
          {FEATURE_OPTIONS.map((o) => (
            <Checkbox key={o.value} label={`Desligar ${o.label}`} checked={config[o.value] === true} onChange={(e) => set(o.value, e.currentTarget.checked)} />
          ))}
          {err('widgets') && (
            <Text size="xs" c="red">
              {err('widgets')}
            </Text>
          )}
        </Stack>
      );
    case 'desktopicons':
      return (
        <SimpleGrid cols={{ base: 1, sm: 2 }}>
          {DESKTOP_ICONS.map((icon) => (
            <Select
              key={icon.value}
              label={icon.label}
              data={[
                { value: 'keep', label: 'Não mexer' },
                { value: 'show', label: 'Mostrar' },
                { value: 'hide', label: 'Esconder' },
              ]}
              value={str(config[icon.value]) || 'keep'}
              onChange={(v) => set(icon.value, v === 'keep' ? null : v)}
              allowDeselect={false}
              error={err(icon.value)}
            />
          ))}
        </SimpleGrid>
      );
    case 'supportaccount':
      return (
        <Stack gap="sm">
          <SimpleGrid cols={{ base: 1, sm: 3 }}>
            <TextInput label="Nome da conta" maxLength={20} value={str(config.name)} onChange={(e) => set('name', e.currentTarget.value)} error={err('name')} />
            <TextInput label="Nome completo" maxLength={100} value={str(config.fullName)} onChange={(e) => set('fullName', e.currentTarget.value)} error={err('fullName')} />
            <PasswordInput
              label={config.hasPassword ? 'Nova senha' : 'Senha'}
              description={
                config.hasPassword
                  ? `Guardada${typeof config.passwordChangedAt === 'string' ? ` em ${formatDateTime(config.passwordChangedAt)}` : ''}; em branco mantém`
                  : 'De 8 a 127 caracteres'
              }
              autoComplete="new-password"
              value={str(config.password)}
              onChange={(e) => set('password', e.currentTarget.value)}
              error={err('password')}
            />
          </SimpleGrid>
          <Group>
            <Switch label="Administrador da máquina" checked={config.admin !== false} onChange={(e) => set('admin', e.currentTarget.checked)} />
            <Switch label="Esconder da tela de logon" checked={config.hidden !== false} onChange={(e) => set('hidden', e.currentTarget.checked)} />
          </Group>
          <Select
            label="Ao sair da política"
            data={[
              { value: 'disable', label: 'Desativar a conta' },
              { value: 'delete', label: 'Apagar a conta' },
            ]}
            value={str(config.revoke) || 'disable'}
            onChange={(v) => set('revoke', v ?? 'disable')}
            allowDeselect={false}
            w={260}
          />
        </Stack>
      );
    case 'localadmins':
      return (
        <Stack gap="sm">
          <SegmentedControl
            data={[
              { value: 'add', label: 'Garantir as contas da lista' },
              { value: 'enforce', label: 'Só as contas da lista' },
            ]}
            value={str(config.mode) || 'add'}
            onChange={(v) => set('mode', v)}
            style={{ alignSelf: 'flex-start' }}
          />
          <TagsInput
            label="Contas"
            description="Conta local (suporte) ou de domínio (EMPRESA\ti); tecle Enter a cada uma"
            value={list(config.members)}
            onChange={(v) => set('members', v)}
            error={err('members')}
          />
          {config.mode === 'enforce' && (
            <Text size="xs" c="orange">
              Contas locais fora da lista saem do grupo Administradores. O Administrador interno, as contas de suporte das políticas e as contas de domínio ficam.
            </Text>
          )}
        </Stack>
      );
    case 'builtinaccounts':
      return (
        <Stack gap="sm">
          <Switch label="Desativar a conta Convidado" checked={config.disableGuest === true} onChange={(e) => set('disableGuest', e.currentTarget.checked)} />
          <Switch label="Desativar a conta Administrador interna" checked={config.disableAdministrator === true} onChange={(e) => set('disableAdministrator', e.currentTarget.checked)} />
          <TextInput
            label="Renomear a conta Administrador para"
            placeholder="vazio = não renomeia"
            maxLength={20}
            value={str(config.renameAdministrator)}
            onChange={(e) => set('renameAdministrator', e.currentTarget.value)}
            error={err('renameAdministrator')}
            w={320}
          />
          {err('disableGuest') && (
            <Text size="xs" c="red">
              {err('disableGuest')}
            </Text>
          )}
        </Stack>
      );
    case 'microsoftaccount':
      return (
        <SegmentedControl
          data={[
            { value: 'noadd', label: 'Não deixar adicionar' },
            { value: 'block', label: 'Bloquear também o logon' },
          ]}
          value={str(config.mode) || 'noadd'}
          onChange={(v) => set('mode', v)}
        />
      );
    case 'logonscreen':
      return (
        <Stack gap={6}>
          <Checkbox label="Exigir Ctrl+Alt+Del para entrar" checked={config.requireCtrlAltDel === true} onChange={(e) => set('requireCtrlAltDel', e.currentTarget.checked)} />
          <Checkbox label="Esconder o último usuário que entrou" checked={config.hideLastUser === true} onChange={(e) => set('hideLastUser', e.currentTarget.checked)} />
          {err('requireCtrlAltDel') && (
            <Text size="xs" c="red">
              {err('requireCtrlAltDel')}
            </Text>
          )}
        </Stack>
      );
    case 'uac':
      return (
        <SegmentedControl
          data={[
            { value: 'default', label: 'Padrão' },
            { value: 'always', label: 'Sempre notificar' },
          ]}
          value={str(config.level) || 'default'}
          onChange={(v) => set('level', v)}
        />
      );
    case 'screensaver':
      return (
        <NumberInput label="Minutos sem uso até a proteção de tela" min={1} max={999} value={num(config.minutes)} onChange={(v) => set('minutes', typeof v === 'number' ? v : null)} error={err('minutes')} w={300} />
      );
    case 'defenderadvanced':
      return (
        <Stack gap="sm">
          <SimpleGrid cols={{ base: 1, sm: 2 }}>
            <Select label="Pastas protegidas contra ransomware" data={OFF_AUDIT_ON} value={str(config.controlledFolders) || 'off'} onChange={(v) => set('controlledFolders', v ?? 'off')} allowDeselect={false} />
            <Select label="Proteção de rede" data={OFF_AUDIT_ON} value={str(config.networkProtection) || 'off'} onChange={(v) => set('networkProtection', v ?? 'off')} allowDeselect={false} />
          </SimpleGrid>
          <Select
            label="Regras de redução de ataque (ASR)"
            data={[
              { value: 'off', label: 'Desligadas' },
              { value: 'audit', label: 'Só registrar' },
              { value: 'block', label: 'Bloquear' },
            ]}
            value={str(config.asrMode) || 'off'}
            onChange={(v) => set('asrMode', v ?? 'off')}
            allowDeselect={false}
            w={300}
          />
          {config.asrMode !== 'off' && (
            <Checkbox.Group value={list(config.asrGroups)} onChange={(v) => set('asrGroups', v)} error={err('asrGroups')}>
              <Stack gap={6}>
                {ASR_GROUPS.map((g) => (
                  <Checkbox key={g.value} value={g.value} label={g.label} />
                ))}
              </Stack>
            </Checkbox.Group>
          )}
          <Group align="flex-end">
            <Select
              label="Verificação agendada"
              data={[
                { value: 'none', label: 'Não mexer' },
                { value: '0', label: 'Todo dia' },
                { value: '1', label: 'Domingo' },
                { value: '2', label: 'Segunda' },
                { value: '3', label: 'Terça' },
                { value: '4', label: 'Quarta' },
                { value: '5', label: 'Quinta' },
                { value: '6', label: 'Sexta' },
                { value: '7', label: 'Sábado' },
              ]}
              value={typeof config.scanDay === 'number' ? String(config.scanDay) : 'none'}
              onChange={(v) => set('scanDay', v === 'none' || v === null ? null : Number(v))}
              allowDeselect={false}
              w={180}
            />
            {typeof config.scanDay === 'number' && (
              <>
                <NumberInput label="Hora" min={0} max={23} value={num(config.scanHour)} onChange={(v) => set('scanHour', typeof v === 'number' ? v : 12)} w={90} />
                <Select
                  label="Tipo"
                  data={[
                    { value: 'quick', label: 'Rápida' },
                    { value: 'full', label: 'Completa' },
                  ]}
                  value={str(config.scanType) || 'quick'}
                  onChange={(v) => set('scanType', v ?? 'quick')}
                  allowDeselect={false}
                  w={140}
                />
              </>
            )}
          </Group>
          <TagsInput
            label="Exclusões (pastas)"
            description="Caminho completo, ex.: C:\Sistemas\Erp; tecle Enter a cada um"
            value={list(config.exclusions)}
            onChange={(v) => set('exclusions', v)}
            error={err('exclusions')}
          />
          {err('controlledFolders') && (
            <Text size="xs" c="red">
              {err('controlledFolders')}
            </Text>
          )}
        </Stack>
      );
    case 'smartscreen':
      return (
        <Stack gap="sm">
          <SegmentedControl
            data={[
              { value: 'warn', label: 'Avisar' },
              { value: 'block', label: 'Bloquear' },
            ]}
            value={str(config.level) || 'warn'}
            onChange={(v) => set('level', v)}
            style={{ alignSelf: 'flex-start' }}
          />
          <Switch label="Também no Microsoft Edge" checked={config.edge !== false} onChange={(e) => set('edge', e.currentTarget.checked)} />
        </Stack>
      );
    case 'officemacros':
      return (
        <Stack gap="sm">
          <Switch label="Bloquear macros em arquivos vindos da internet" checked={config.blockInternet !== false} onChange={(e) => set('blockInternet', e.currentTarget.checked)} />
          <Select
            label="Nível de macros"
            data={[
              { value: 'default', label: 'Não mexer' },
              { value: 'signed', label: 'Só macros assinadas' },
              { value: 'none', label: 'Nenhuma macro' },
            ]}
            value={str(config.level) || 'default'}
            onChange={(v) => set('level', v ?? 'default')}
            allowDeselect={false}
            w={260}
            error={err('blockInternet')}
          />
        </Stack>
      );
    case 'blockedapps':
      return (
        <TagsInput
          label="Programas"
          description="Nome do arquivo, ex.: jogo.exe; tecle Enter a cada um"
          value={list(config.names)}
          onChange={(v) => set('names', v)}
          error={err('names')}
        />
      );
    case 'powershellv2':
      return (
        <Text size="sm" c="dimmed">
          Sem parâmetros.
        </Text>
      );
    default:
      return null;
  }
}
