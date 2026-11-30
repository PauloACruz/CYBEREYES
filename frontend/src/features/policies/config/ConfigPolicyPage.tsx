import { useMemo, useState } from 'react';
import {
  ActionIcon,
  Alert,
  Anchor,
  Badge,
  Button,
  Center,
  Group,
  Loader,
  Menu,
  MultiSelect,
  NumberInput,
  Paper,
  SegmentedControl,
  Select,
  Stack,
  Switch,
  Tabs,
  Text,
  Textarea,
  TextInput,
  Title,
  Tooltip,
} from '@mantine/core';
import { IconArrowLeft, IconDeviceDesktopCog, IconPlayerPlay, IconPlus, IconSettings, IconTrash } from '@tabler/icons-react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Link, useNavigate, useParams } from 'react-router';
import { ApiError } from '../../../api/client';
import { clientsApi } from '../../../api/clients';
import { configPoliciesApi } from '../../../api/configPolicies';
import { queryKeys } from '../../../api/queryKeys';
import {
  PERMISSIONS,
  type ConfigMachineType,
  type ConfigPolicyDetail,
  type ConfigPolicyTarget,
  type ConfigSettingType,
  type SaveConfigPolicyRequest,
} from '../../../api/types';
import { configPolicyPath, PATHS } from '../../../app/paths';
import { hasPermission } from '../../../auth/permissions';
import { useMe } from '../../../auth/useMe';
import { LoadError } from '../../../components/TableStates';
import { confirmAction, notifySuccess } from '../../../lib/feedback';
import { CONFIG_CATALOG, CONFIG_CATEGORIES, settingInfo } from './configCatalog';
import { ConfigMachinesTable } from './ConfigMachinesTable';
import { SettingFields } from './SettingFields';

interface DraftSetting {
  /** Chave local da lista (estável durante a edição). */
  local: string;
  id?: string;
  type: ConfigSettingType;
  config: Record<string, unknown>;
}

interface Draft {
  clientId: string | null;
  name: string;
  description: string;
  enabled: boolean;
  priority: number;
  target: ConfigPolicyTarget;
  machineType: ConfigMachineType;
  siteIds: string[];
  agentIds: string[];
  excludedAgentIds: string[];
  settings: DraftSetting[];
}

let localSeq = 0;
const nextLocal = () => `s${++localSeq}`;

function toDraft(p: ConfigPolicyDetail | null): Draft {
  return {
    clientId: p ? String(p.clientId) : null,
    name: p?.name ?? '',
    description: p?.description ?? '',
    enabled: p?.enabled ?? true,
    priority: p?.priority ?? 0,
    target: p?.target ?? 'all',
    machineType: p?.machineType ?? 'all',
    siteIds: (p?.siteIds ?? []).map(String),
    agentIds: (p?.agentIds ?? []).map(String),
    excludedAgentIds: (p?.excludedAgentIds ?? []).map(String),
    settings: (p?.settings ?? []).map((s) => ({ local: nextLocal(), id: s.id, type: s.type, config: s.config })),
  };
}

/** Converte os campos do formulário para o corpo da API (listas e números normalizados). */
function toRequest(d: Draft): SaveConfigPolicyRequest {
  return {
    clientId: Number(d.clientId),
    name: d.name.trim(),
    description: d.description.trim(),
    enabled: d.enabled,
    priority: d.priority,
    target: d.target,
    machineType: d.machineType,
    siteIds: d.siteIds.map(Number),
    agentIds: d.agentIds.map(Number),
    excludedAgentIds: d.excludedAgentIds.map(Number),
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
  const clientId = draft.clientId ? Number(draft.clientId) : null;

  const clients = useQuery({ queryKey: queryKeys.clients, queryFn: clientsApi.list, enabled: policy === null });
  const options = useQuery({
    queryKey: queryKeys.configPolicyOptions(clientId ?? 0),
    queryFn: () => configPoliciesApi.options(clientId ?? 0),
    enabled: clientId !== null,
  });
  const machines = useQuery({
    queryKey: queryKeys.configPolicyMachines(policy?.id ?? 0),
    queryFn: () => configPoliciesApi.machines(policy?.id ?? 0),
    enabled: policy !== null,
    refetchInterval: 15_000,
  });

  const update = (patch: Partial<Draft>) => setDraft((d) => ({ ...d, ...patch }));
  const siteData = (options.data?.sites ?? []).map((s) => ({ value: String(s.id), label: s.name }));
  const agentData = (options.data?.agents ?? []).map((a) => ({
    value: String(a.id),
    label: `${a.hostname} (${a.siteName})${a.plat !== 'windows' ? ' — não é Windows' : ''}`,
  }));
  const fileNames = useMemo(() => new Map((policy?.files ?? []).map((f) => [f.id, f.fileName])), [policy]);
  const present = new Set(draft.settings.map((s) => s.type));

  const save = useMutation({
    mutationFn: (d: Draft) => (policy ? configPoliciesApi.update(policy.id, toRequest(d)) : configPoliciesApi.create(toRequest(d))),
    onSuccess: async (saved) => {
      setErrors({});
      notifySuccess(policy ? 'Política salva. As máquinas recebem a mudança em instantes.' : 'Política criada. As máquinas online recebem em instantes.');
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
            <Group grow align="flex-start">
              {policy ? (
                <TextInput label="Cliente" value={policy.clientName} readOnly />
              ) : (
                <Select
                  label="Cliente"
                  required
                  searchable
                  data={(clients.data ?? []).map((c) => ({ value: String(c.id), label: c.name }))}
                  value={draft.clientId}
                  onChange={(v) => update({ clientId: v, siteIds: [], agentIds: [], excludedAgentIds: [] })}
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
            </Group>
          </Stack>
        </Paper>

        <Paper withBorder p="md">
          <Stack gap="sm">
            <Title order={4}>Onde aplicar</Title>
            <SegmentedControl
              data={[
                { value: 'all', label: 'Todas as máquinas do cliente' },
                { value: 'selection', label: 'Setores e máquinas escolhidos' },
              ]}
              value={draft.target}
              onChange={(v) => update({ target: v === 'selection' ? 'selection' : 'all' })}
              style={{ alignSelf: 'flex-start' }}
            />
            {draft.target === 'selection' && (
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
            <Group grow align="flex-start">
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
              <MultiSelect
                label="Exceções"
                description="Estas máquinas nunca recebem a política"
                placeholder="Nenhuma"
                searchable
                clearable
                data={agentData}
                value={draft.excludedAgentIds}
                onChange={(v) => update({ excludedAgentIds: v })}
              />
            </Group>
            <Text size="xs" c="dimmed">
              Por enquanto as políticas de configuração valem para Windows; máquinas Linux e macOS no alvo aparecem como “Só Windows”.
            </Text>
          </Stack>
        </Paper>

        <Stack gap="sm">
          <Group justify="space-between">
            <Title order={4}>Configurações</Title>
            {canManage && (
              <Menu position="bottom-end" width={300} shadow="md">
                <Menu.Target>
                  <Button variant="light" leftSection={<IconPlus size={16} />}>
                    Adicionar configuração
                  </Button>
                </Menu.Target>
                <Menu.Dropdown>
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
          <Title order={2} mt={4}>
            {policy ? policy.name : 'Nova política de configuração'}
          </Title>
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
              Aplicar agora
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
            {machines.isError ? <LoadError error={machines.error} onRetry={() => void machines.refetch()} /> : <ConfigMachinesTable machines={machines.data} loading={machines.isPending} />}
          </Tabs.Panel>
        </Tabs>
      ) : (
        form
      )}
    </>
  );
}
