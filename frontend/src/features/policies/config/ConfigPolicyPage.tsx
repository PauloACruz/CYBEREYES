import { useMemo, useState } from 'react';
import {
  ActionIcon,
  Alert,
  Anchor,
  Badge,
  Button,
  Center,
  Checkbox,
  Chip,
  Group,
  Loader,
  Menu,
  Modal,
  MultiSelect,
  NumberInput,
  Paper,
  SegmentedControl,
  Select,
  SimpleGrid,
  Stack,
  Switch,
  TagsInput,
  Tabs,
  Text,
  Textarea,
  TextInput,
  Title,
  Tooltip,
} from '@mantine/core';
import {
  IconArrowLeft,
  IconCopy,
  IconDeviceDesktopCog,
  IconPlayerPlay,
  IconPlus,
  IconSettings,
  IconTrash,
} from '@tabler/icons-react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Link, useNavigate, useParams } from 'react-router';
import { ApiError } from '../../../api/client';
import { clientsApi } from '../../../api/clients';
import { configPoliciesApi } from '../../../api/configPolicies';
import { queryKeys } from '../../../api/queryKeys';
import {
  PERMISSIONS,
  type ConfigChassis,
  type ConfigMachineType,
  type ConfigOsFilter,
  type ConfigPolicyDetail,
  type ConfigPolicyMode,
  type ConfigPolicyTarget,
  type ConfigSettingType,
  type ConfigUserFilter,
  type SaveConfigPolicyRequest,
} from '../../../api/types';
import { configPolicyPath, PATHS } from '../../../app/paths';
import { hasPermission } from '../../../auth/permissions';
import { useMe } from '../../../auth/useMe';
import { LoadError } from '../../../components/TableStates';
import { confirmAction, notifySuccess } from '../../../lib/feedback';
import { CONFIG_CATALOG, CONFIG_CATEGORIES, settingInfo, WEEK_DAYS } from './configCatalog';
import { ConfigMachinesTable } from './ConfigMachinesTable';
import { ModeBadge } from './ModeBadge';
import { SettingFields } from './SettingFields';

const GLOBAL = 'global';

interface DraftSetting {
  /** Chave local da lista (estável durante a edição). */
  local: string;
  id?: string;
  type: ConfigSettingType;
  config: Record<string, unknown>;
}

interface DraftException {
  local: string;
  agentId: string | null;
  until: string;
  reason: string;
}

interface Draft {
  /** Id do cliente, "global" (todos os clientes) ou nulo (ainda não escolhido). */
  clientId: string | null;
  name: string;
  description: string;
  enabled: boolean;
  mode: ConfigPolicyMode;
  priority: number;
  target: ConfigPolicyTarget;
  machineType: ConfigMachineType;
  osFilter: ConfigOsFilter;
  chassis: ConfigChassis;
  siteIds: string[];
  agentIds: string[];
  exceptions: DraftException[];
  userFilter: ConfigUserFilter;
  useWindow: boolean;
  windowDays: string[];
  windowStart: string;
  windowEnd: string;
  alertOnFailure: boolean;
  settings: DraftSetting[];
}

let localSeq = 0;
const nextLocal = () => `s${++localSeq}`;

function toDraft(p: ConfigPolicyDetail | null): Draft {
  return {
    clientId: p ? (p.clientId === null ? GLOBAL : String(p.clientId)) : null,
    name: p?.name ?? '',
    description: p?.description ?? '',
    enabled: p?.enabled ?? true,
    // Política nova nasce só auditando: nada muda nas máquinas até alguém passar para "Aplicar".
    mode: p?.mode ?? 'audit',
    priority: p?.priority ?? 0,
    target: p?.target ?? 'all',
    machineType: p?.machineType ?? 'all',
    osFilter: p?.osFilter ?? 'all',
    chassis: p?.chassis ?? 'all',
    siteIds: (p?.siteIds ?? []).map(String),
    agentIds: (p?.agentIds ?? []).map(String),
    exceptions: (p?.exceptions ?? []).map((e) => ({ local: nextLocal(), agentId: String(e.agentId), until: e.until ?? '', reason: e.reason ?? '' })),
    userFilter: {
      mode: p?.userFilter.mode ?? 'all',
      accounts: p?.userFilter.accounts ?? [],
      excludeAdmins: p?.userFilter.excludeAdmins ?? false,
    },
    useWindow: !!p?.window,
    windowDays: (p?.window?.days ?? [1, 2, 3, 4, 5]).map(String),
    windowStart: p?.window?.start ?? '19:00',
    windowEnd: p?.window?.end ?? '07:00',
    alertOnFailure: p?.alertOnFailure ?? false,
    settings: (p?.settings ?? []).map((s) => ({ local: nextLocal(), id: s.id, type: s.type, config: s.config })),
  };
}

/** Converte os campos do formulário para o corpo da API (listas e números normalizados). */
function toRequest(d: Draft): SaveConfigPolicyRequest {
  const global = d.clientId === GLOBAL;
  return {
    clientId: global ? null : Number(d.clientId),
    name: d.name.trim(),
    description: d.description.trim(),
    enabled: d.enabled,
    mode: d.mode,
    priority: d.priority,
    target: global ? 'all' : d.target,
    machineType: d.machineType,
    osFilter: d.osFilter,
    chassis: d.chassis,
    siteIds: global ? [] : d.siteIds.map(Number),
    agentIds: global ? [] : d.agentIds.map(Number),
    exceptions: d.exceptions
      .filter((e) => e.agentId)
      .map((e) => ({ agentId: Number(e.agentId), until: e.until || null, reason: e.reason.trim() || null })),
    userFilter: d.userFilter,
    window: d.useWindow ? { days: d.windowDays.map(Number), start: d.windowStart, end: d.windowEnd } : null,
    alertOnFailure: d.alertOnFailure,
    settings: d.settings.map((s) => {
      const config = { ...s.config };
      if (s.type === 'browser' && Array.isArray(config.blockedUrls)) {
        config.blockedUrls = (config.blockedUrls as string[]).map((u) => u.trim()).filter(Boolean);
      }
      return { id: s.id, type: s.type, config };
    }),
  };
}

export function ConfigPolicyPage() {
  const params = useParams();
  const isNew = params.id === 'nova';
  const id = isNew ? null : Number(params.id);
  const policy = useQuery({ queryKey: queryKeys.configPolicy(id ?? 0), queryFn: () => configPoliciesApi.get(id ?? 0), enabled: id !== null });

  if (!isNew && policy.isPending) {
    return (
      <Center py="xl">
        <Loader />
      </Center>
    );
  }
  if (!isNew && policy.isError) return <LoadError error={policy.error} onRetry={() => void policy.refetch()} />;
  return <ConfigPolicyEditor key={policy.data?.revision ?? 'nova'} policy={policy.data ?? null} />;
}

function ConfigPolicyEditor({ policy }: { policy: ConfigPolicyDetail | null }) {
  const { data: me } = useMe();
  const canManage = hasPermission(me, PERMISSIONS.policiesManage);
  const navigate = useNavigate();
  const queryClient = useQueryClient();
  const [draft, setDraft] = useState<Draft>(() => toDraft(policy));
  const [errors, setErrors] = useState<Record<string, string>>({});
  const [tab, setTab] = useState<string | null>('configuracoes');
  const [cloning, setCloning] = useState(false);
  const global = draft.clientId === GLOBAL;
  const clientId = draft.clientId && !global ? Number(draft.clientId) : null;

  const clients = useQuery({ queryKey: queryKeys.clients, queryFn: clientsApi.list });
  // Só quem vê todos os clientes cria política global: as opções globais respondem 403 para os demais.
  const globalOptions = useQuery({
    queryKey: queryKeys.configPolicyOptions(null),
    queryFn: () => configPoliciesApi.options(null, true),
    retry: false,
  });
  const canGlobal = globalOptions.isSuccess;
  const clientOptions = useQuery({
    queryKey: queryKeys.configPolicyOptions(clientId ?? 0),
    queryFn: () => configPoliciesApi.options(clientId ?? 0),
    enabled: clientId !== null,
  });
  const options = global ? globalOptions.data : clientOptions.data;
  const machines = useQuery({
    queryKey: queryKeys.configPolicyMachines(policy?.id ?? 0),
    queryFn: () => configPoliciesApi.machines(policy?.id ?? 0),
    enabled: policy !== null,
    refetchInterval: 15_000,
  });

  const update = (patch: Partial<Draft>) => setDraft((d) => ({ ...d, ...patch }));
  const scopeData = [
    ...(canGlobal ? [{ value: GLOBAL, label: 'Todos os clientes (política global)' }] : []),
    ...(clients.data ?? []).map((c) => ({ value: String(c.id), label: c.name })),
  ];
  const siteData = (options?.sites ?? []).map((s) => ({ value: String(s.id), label: s.name }));
  const agentData = (options?.agents ?? []).map((a) => ({
    value: String(a.id),
    label: `${a.hostname} (${global ? `${a.clientName} › ` : ''}${a.siteName})${a.plat !== 'windows' ? ' — não é Windows' : ''}`,
  }));
  const fileNames = useMemo(() => new Map((policy?.files ?? []).map((f) => [f.id, f.fileName])), [policy]);
  const present = new Set(draft.settings.map((s) => s.type));

  const save = useMutation({
    mutationFn: (d: Draft) => (policy ? configPoliciesApi.update(policy.id, toRequest(d)) : configPoliciesApi.create(toRequest(d))),
    onSuccess: async (saved) => {
      setErrors({});
      notifySuccess(
        saved.mode === 'audit'
          ? 'Política salva no modo só auditar: as máquinas são conferidas, sem mudanças.'
          : 'Política salva. As máquinas online recebem a mudança em instantes.',
      );
      await queryClient.invalidateQueries({ queryKey: queryKeys.configPolicies });
      if (!policy) await navigate(configPolicyPath(saved.id), { replace: true });
    },
    onError: (error) => {
      if (!(error instanceof ApiError) || error.status !== 400) return;
      const next: Record<string, string> = {};
      for (const [field, messages] of Object.entries(error.fieldErrors)) {
        if (messages[0]) next[field.charAt(0).toLowerCase() + field.slice(1)] = messages[0];
      }
      setErrors(next);
    },
  });

  const applyNow = useMutation({
    mutationFn: () => configPoliciesApi.applyNow(policy?.id ?? 0),
    onSuccess: (r) => {
      notifySuccess(`Aplicação pedida em ${r.machines} máquina(s); as online recebem em instantes.`);
      void queryClient.invalidateQueries({ queryKey: queryKeys.configPolicyMachines(policy?.id ?? 0) });
    },
  });

  const remove = useMutation({
    mutationFn: () => configPoliciesApi.remove(policy?.id ?? 0),
    onSuccess: async () => {
      notifySuccess('Política excluída. As configurações dela são desfeitas nas máquinas.');
      await queryClient.invalidateQueries({ queryKey: queryKeys.configPolicies });
      await navigate(PATHS.configPolicies);
    },
  });

  const addSetting = (type: ConfigSettingType) => {
    update({ settings: [...draft.settings, { local: nextLocal(), type, config: settingInfo(type).defaults() }] });
  };
  const settingErrors = (index: number) => {
    const prefix = `settings[${index}].`;
    return Object.fromEntries(Object.entries(errors).filter(([k]) => k.startsWith(prefix)).map(([k, v]) => [k.slice(prefix.length), v]));
  };
  const setException = (local: string, patch: Partial<DraftException>) =>
    update({ exceptions: draft.exceptions.map((e) => (e.local === local ? { ...e, ...patch } : e)) });

  const form = (
    <form
      onSubmit={(e) => {
        e.preventDefault();
        save.mutate(draft);
      }}
      noValidate
    >
      <Stack gap="lg">
        <Paper withBorder p="md">
          <Stack gap="sm">
            <Group justify="space-between" align="flex-start">
              <div>
                <Text fw={600}>Modo</Text>
                <Text size="sm" c="dimmed">
                  {draft.mode === 'audit'
                    ? 'Só auditar: confere as máquinas e mostra o que está fora do padrão, sem mudar nada.'
                    : 'Aplicar: muda as máquinas e mantém as configurações (reaplica a cada 90 minutos).'}
                </Text>
              </div>
              <SegmentedControl
                data={[
                  { value: 'audit', label: 'Só auditar' },
                  { value: 'enforce', label: 'Aplicar' },
                ]}
                value={draft.mode}
                onChange={(v) => update({ mode: v === 'enforce' ? 'enforce' : 'audit' })}
                color={draft.mode === 'enforce' ? 'teal' : 'orange'}
                aria-label="Modo da política"
              />
            </Group>
            <Group grow align="flex-start">
              {policy ? (
                <TextInput label="Cliente" value={policy.clientName} readOnly />
              ) : (
                <Select
                  label="Cliente"
                  required
                  searchable
                  data={scopeData}
                  value={draft.clientId}
                  onChange={(v) => update({ clientId: v, siteIds: [], agentIds: [], exceptions: [], target: 'all' })}
                  error={errors.clientId}
                />
              )}
              <TextInput label="Nome" required maxLength={200} value={draft.name} onChange={(e) => update({ name: e.currentTarget.value })} error={errors.name} />
            </Group>
            <Textarea label="Descrição" autosize minRows={2} value={draft.description} onChange={(e) => update({ description: e.currentTarget.value })} />
            <Group align="flex-end">
              <NumberInput
                label="Prioridade"
                description="Se duas políticas definem a mesma coisa, vale a de maior prioridade"
                min={0}
                max={1000}
                w={300}
                value={draft.priority}
                onChange={(v) => update({ priority: typeof v === 'number' ? v : 0 })}
              />
              <Switch label="Política ativa" checked={draft.enabled} onChange={(e) => update({ enabled: e.currentTarget.checked })} mb={8} />
              <Switch
                label="Abrir alerta no agente quando falhar ou estiver fora do padrão"
                checked={draft.alertOnFailure}
                onChange={(e) => update({ alertOnFailure: e.currentTarget.checked })}
                mb={8}
              />
            </Group>
          </Stack>
        </Paper>

        <Paper withBorder p="md">
          <Stack gap="sm">
            <Title order={4}>Onde aplicar</Title>
            {global ? (
              <Text size="sm" c="dimmed">
                Política global: vale para as máquinas de todos os clientes. Use os filtros e as exceções para tirar máquinas.
              </Text>
            ) : (
              <SegmentedControl
                data={[
                  { value: 'all', label: 'Todas as máquinas do cliente' },
                  { value: 'selection', label: 'Setores e máquinas escolhidos' },
                ]}
                value={draft.target}
                onChange={(v) => update({ target: v === 'selection' ? 'selection' : 'all' })}
                style={{ alignSelf: 'flex-start' }}
              />
            )}
            {!global && draft.target === 'selection' && (
              <Group grow align="flex-start">
                <MultiSelect
                  label="Setores"
                  placeholder={clientId ? 'Nenhum' : 'Escolha o cliente antes'}
                  searchable
                  clearable
                  data={siteData}
                  value={draft.siteIds}
                  onChange={(v) => update({ siteIds: v })}
                  error={errors.siteIds}
                />
                <MultiSelect
                  label="Máquinas"
                  description="Além das dos setores escolhidos"
                  placeholder={clientId ? 'Nenhuma' : 'Escolha o cliente antes'}
                  searchable
                  clearable
                  data={agentData}
                  value={draft.agentIds}
                  onChange={(v) => update({ agentIds: v })}
                  error={errors.agentIds}
                />
              </Group>
            )}
            <SimpleGrid cols={{ base: 1, sm: 3 }}>
              <Select
                label="Tipo de máquina"
                data={[
                  { value: 'all', label: 'Estações e servidores' },
                  { value: 'workstation', label: 'Só estações de trabalho' },
                  { value: 'server', label: 'Só servidores' },
                ]}
                value={draft.machineType}
                onChange={(v) => update({ machineType: v === 'workstation' || v === 'server' ? v : 'all' })}
                allowDeselect={false}
              />
              <Select
                label="Sistema"
                data={[
                  { value: 'all', label: 'Qualquer Windows' },
                  { value: 'windows10', label: 'Só Windows 10' },
                  { value: 'windows11', label: 'Só Windows 11' },
                  { value: 'server', label: 'Só Windows Server' },
                ]}
                value={draft.osFilter}
                onChange={(v) => update({ osFilter: v === 'windows10' || v === 'windows11' || v === 'server' ? v : 'all' })}
                allowDeselect={false}
                error={errors.osFilter}
              />
              <Select
                label="Equipamento"
                description="Conferido na máquina (gabinete e bateria)"
                data={[
                  { value: 'all', label: 'Notebooks e desktops' },
                  { value: 'laptop', label: 'Só notebooks' },
                  { value: 'desktop', label: 'Só desktops' },
                ]}
                value={draft.chassis}
                onChange={(v) => update({ chassis: v === 'laptop' || v === 'desktop' ? v : 'all' })}
                allowDeselect={false}
              />
            </SimpleGrid>

            <Stack gap={6}>
              <Text size="sm" fw={500}>
                Usuários (configurações que agem no perfil de cada usuário)
              </Text>
              <Group align="flex-start">
                <Select
                  aria-label="Filtro de usuários"
                  data={[
                    { value: 'all', label: 'Todos os usuários' },
                    { value: 'include', label: 'Só estas contas' },
                    { value: 'exclude', label: 'Todos, exceto estas contas' },
                  ]}
                  value={draft.userFilter.mode}
                  onChange={(v) =>
                    update({ userFilter: { ...draft.userFilter, mode: v === 'include' || v === 'exclude' ? v : 'all' } })
                  }
                  allowDeselect={false}
                  w={260}
                />
                {draft.userFilter.mode !== 'all' && (
                  <TagsInput
                    aria-label="Contas do filtro"
                    placeholder="maria, EMPRESA\joao (Enter a cada uma)"
                    value={draft.userFilter.accounts}
                    onChange={(v) => update({ userFilter: { ...draft.userFilter, accounts: v } })}
                    style={{ flex: 1 }}
                  />
                )}
              </Group>
              <Checkbox
                label="Não aplicar nos administradores locais"
                checked={draft.userFilter.excludeAdmins}
                onChange={(e) => update({ userFilter: { ...draft.userFilter, excludeAdmins: e.currentTarget.checked } })}
              />
              {errors.userFilter && (
                <Text size="xs" c="red">
                  {errors.userFilter}
                </Text>
              )}
            </Stack>

            <Stack gap={6}>
              <Text size="sm" fw={500}>
                Exceções
              </Text>
              {draft.exceptions.length === 0 && (
                <Text size="sm" c="dimmed">
                  Nenhuma máquina fora da política.
                </Text>
              )}
              {draft.exceptions.map((e, i) => (
                <Group key={e.local} gap="xs" align="flex-start" wrap="nowrap">
                  <Select
                    aria-label={`Máquina da exceção ${i + 1}`}
                    placeholder="Máquina"
                    searchable
                    data={agentData}
                    value={e.agentId}
                    onChange={(v) => setException(e.local, { agentId: v })}
                    style={{ flex: 2 }}
                    error={errors[`exceptions[${i}].agentId`]}
                  />
                  <TextInput
                    type="date"
                    aria-label={`Até quando vale a exceção ${i + 1}`}
                    description="Até (vazio = sem prazo)"
                    value={e.until}
                    onChange={(ev) => setException(e.local, { until: ev.currentTarget.value })}
                    w={170}
                    error={errors[`exceptions[${i}].until`]}
                  />
                  <TextInput
                    aria-label={`Motivo da exceção ${i + 1}`}
                    placeholder="Motivo"
                    maxLength={200}
                    value={e.reason}
                    onChange={(ev) => setException(e.local, { reason: ev.currentTarget.value })}
                    style={{ flex: 2 }}
                  />
                  <ActionIcon variant="subtle" color="red" mt={4} aria-label={`Tirar a exceção ${i + 1}`} onClick={() => update({ exceptions: draft.exceptions.filter((x) => x.local !== e.local) })}>
                    <IconTrash size={16} />
                  </ActionIcon>
                </Group>
              ))}
              {errors.agentIds && draft.target === 'all' && (
                <Text size="xs" c="red">
                  {errors.agentIds}
                </Text>
              )}
              <Button
                variant="subtle"
                size="xs"
                leftSection={<IconPlus size={14} />}
                style={{ alignSelf: 'flex-start' }}
                disabled={!draft.clientId}
                onClick={() => update({ exceptions: [...draft.exceptions, { local: nextLocal(), agentId: null, until: '', reason: '' }] })}
              >
                Adicionar exceção
              </Button>
            </Stack>

            <Stack gap={6}>
              <Switch label="Aplicar mudanças só numa janela de horário" checked={draft.useWindow} onChange={(e) => update({ useWindow: e.currentTarget.checked })} />
              {draft.useWindow && (
                <Group align="flex-end">
                  <Chip.Group multiple value={draft.windowDays} onChange={(v) => update({ windowDays: v })}>
                    <Group gap={4}>
                      {WEEK_DAYS.map((d, i) => (
                        <Chip key={d} value={String(i)} size="xs">
                          {d}
                        </Chip>
                      ))}
                    </Group>
                  </Chip.Group>
                  <TextInput type="time" label="Das" value={draft.windowStart} onChange={(e) => update({ windowStart: e.currentTarget.value })} w={120} />
                  <TextInput type="time" label="Às" value={draft.windowEnd} onChange={(e) => update({ windowEnd: e.currentTarget.value })} w={120} />
                </Group>
              )}
              {draft.useWindow && (
                <Text size="xs" c="dimmed">
                  Fora da janela nada muda nas máquinas: vale o que já estava aplicado. Horário do fuso configurado no console; fim antes do início atravessa a meia-noite.
                </Text>
              )}
              {errors.window && (
                <Text size="xs" c="red">
                  {errors.window}
                </Text>
              )}
            </Stack>
            <Text size="xs" c="dimmed">
              Por enquanto as políticas de configuração valem para Windows; máquinas Linux e macOS no alvo aparecem como “Só Windows”.
            </Text>
          </Stack>
        </Paper>

        <Stack gap="sm">
          <Group justify="space-between">
            <Title order={4}>Configurações</Title>
            {canManage && (
              <Menu position="bottom-end" width={320} shadow="md">
                <Menu.Target>
                  <Button variant="light" leftSection={<IconPlus size={16} />}>
                    Adicionar configuração
                  </Button>
                </Menu.Target>
                <Menu.Dropdown mah={480} style={{ overflowY: 'auto' }}>
                  {CONFIG_CATEGORIES.map((category) => (
                    <div key={category}>
                      <Menu.Label>{category}</Menu.Label>
                      {CONFIG_CATALOG.filter((c) => c.category === category).map((c) => (
                        <Menu.Item key={c.type} disabled={!c.multiple && present.has(c.type)} onClick={() => addSetting(c.type)}>
                          {c.label}
                        </Menu.Item>
                      ))}
                    </div>
                  ))}
                </Menu.Dropdown>
              </Menu>
            )}
          </Group>
          {errors.settings && (
            <Alert color="red" variant="light">
              {errors.settings}
            </Alert>
          )}
          {draft.settings.length === 0 && (
            <Paper withBorder p="lg">
              <Text size="sm" c="dimmed" ta="center">
                Nenhuma configuração ainda. Use “Adicionar configuração” para escolher o que a política aplica, como o papel de parede.
              </Text>
            </Paper>
          )}
          {draft.settings.map((s, index) => {
            const info = settingInfo(s.type);
            const errs = settingErrors(index);
            return (
              <Paper key={s.local} withBorder p="md">
                <Stack gap="sm">
                  <Group justify="space-between" align="flex-start" wrap="nowrap">
                    <div>
                      <Group gap="xs">
                        <Text fw={600}>{info.label}</Text>
                        <Badge variant="light" color="gray" size="sm">
                          {info.category}
                        </Badge>
                        <Badge variant="outline" color="gray" size="sm">
                          {info.scope}
                        </Badge>
                      </Group>
                      <Text size="sm" c="dimmed">
                        {info.description}
                      </Text>
                    </div>
                    {canManage && (
                      <Tooltip label="Tirar da política">
                        <ActionIcon
                          variant="subtle"
                          color="red"
                          aria-label={`Tirar ${info.label} da política`}
                          onClick={() => update({ settings: draft.settings.filter((x) => x.local !== s.local) })}
                        >
                          <IconTrash size={16} />
                        </ActionIcon>
                      </Tooltip>
                    )}
                  </Group>
                  <SettingFields
                    type={s.type}
                    config={s.config}
                    clientId={clientId}
                    global={global}
                    errors={errs}
                    fileName={typeof s.config.fileId === 'number' ? fileNames.get(s.config.fileId) : undefined}
                    onChange={(config) => update({ settings: draft.settings.map((x) => (x.local === s.local ? { ...x, config } : x)) })}
                  />
                  {errs.type && (
                    <Text size="xs" c="red">
                      {errs.type}
                    </Text>
                  )}
                  <Text size="xs" c="dimmed">
                    {info.note ? `${info.note} ` : ''}Ao sair da política: {info.revert.charAt(0).toLowerCase() + info.revert.slice(1)}
                  </Text>
                </Stack>
              </Paper>
            );
          })}
        </Stack>

        {canManage && (
          <Group justify="flex-end">
            <Button variant="default" component={Link} to={PATHS.configPolicies}>
              Cancelar
            </Button>
            <Button type="submit" loading={save.isPending} disabled={!draft.clientId}>
              {policy ? 'Salvar' : 'Criar política'}
            </Button>
          </Group>
        )}
      </Stack>
    </form>
  );

  return (
    <>
      <Group justify="space-between" align="flex-start" mb="lg" wrap="wrap" gap="sm">
        <div>
          <Anchor component={Link} to={PATHS.configPolicies} size="sm">
            <Group gap={4}>
              <IconArrowLeft size={14} />
              Políticas de configuração
            </Group>
          </Anchor>
          <Group gap="xs" mt={4}>
            <Title order={2}>{policy ? policy.name : 'Nova política de configuração'}</Title>
            {policy && <ModeBadge mode={policy.mode} />}
          </Group>
          {policy && (
            <Text size="sm" c="dimmed">
              {policy.clientName} · revisão {policy.revision}
              {policy.updatedBy ? ` · alterada por ${policy.updatedBy}` : ''}
            </Text>
          )}
        </div>
        {policy && canManage && (
          <Group gap="sm">
            <Button variant="light" leftSection={<IconPlayerPlay size={16} />} loading={applyNow.isPending} onClick={() => applyNow.mutate()}>
              {policy.mode === 'audit' ? 'Conferir agora' : 'Aplicar agora'}
            </Button>
            <Button variant="light" leftSection={<IconCopy size={16} />} onClick={() => setCloning(true)}>
              Clonar
            </Button>
            <Button
              variant="light"
              color="red"
              leftSection={<IconTrash size={16} />}
              onClick={() =>
                confirmAction({
                  title: 'Excluir política',
                  message: `Excluir a política ${policy.name}? As configurações dela são desfeitas nas máquinas (as que têm como desfazer).`,
                  confirmLabel: 'Excluir',
                  danger: true,
                  onConfirm: () => remove.mutate(),
                })
              }
            >
              Excluir
            </Button>
          </Group>
        )}
      </Group>
      {policy ? (
        <Tabs value={tab} onChange={setTab} keepMounted={false}>
          <Tabs.List mb="md">
            <Tabs.Tab value="configuracoes" leftSection={<IconSettings size={16} />}>
              Configurações
            </Tabs.Tab>
            <Tabs.Tab value="maquinas" leftSection={<IconDeviceDesktopCog size={16} />}>
              Máquinas{machines.data ? ` (${machines.data.length})` : ''}
            </Tabs.Tab>
          </Tabs.List>
          <Tabs.Panel value="configuracoes">{form}</Tabs.Panel>
          <Tabs.Panel value="maquinas">
            {machines.isError ? (
              <LoadError error={machines.error} onRetry={() => void machines.refetch()} />
            ) : (
              <ConfigMachinesTable machines={machines.data} loading={machines.isPending} showClient={policy.clientId === null} />
            )}
          </Tabs.Panel>
        </Tabs>
      ) : (
        form
      )}
      {policy && <CloneModal opened={cloning} policy={policy} scopeData={scopeData} onClose={() => setCloning(false)} />}
    </>
  );
}

function CloneModal({
  opened,
  policy,
  scopeData,
  onClose,
}: {
  opened: boolean;
  policy: ConfigPolicyDetail;
  scopeData: { value: string; label: string }[];
  onClose: () => void;
}) {
  const navigate = useNavigate();
  const queryClient = useQueryClient();
  const [target, setTarget] = useState<string | null>(null);
  const [name, setName] = useState(`${policy.name} (cópia)`);
  const clone = useMutation({
    mutationFn: () => configPoliciesApi.clone(policy.id, { clientId: target === GLOBAL ? null : Number(target), name: name.trim() }),
    onSuccess: async (created) => {
      notifySuccess('Política clonada no modo só auditar. Revise o alvo antes de passar a aplicar.');
      await queryClient.invalidateQueries({ queryKey: queryKeys.configPolicies });
      onClose();
      await navigate(configPolicyPath(created.id));
    },
  });
  return (
    <Modal opened={opened} onClose={onClose} title="Clonar política" centered>
      <Stack>
        <Select label="Para o cliente" searchable data={scopeData} value={target} onChange={setTarget} />
        <TextInput label="Nome" maxLength={200} value={name} onChange={(e) => setName(e.currentTarget.value)} />
        <Text size="xs" c="dimmed">
          A cópia leva as configurações e os filtros, vale para todas as máquinas do cliente escolhido e nasce no modo só auditar.
        </Text>
        <Group justify="flex-end">
          <Button variant="default" onClick={onClose}>
            Cancelar
          </Button>
          <Button loading={clone.isPending} disabled={!target || !name.trim()} onClick={() => clone.mutate()}>
            Clonar
          </Button>
        </Group>
      </Stack>
    </Modal>
  );
}
