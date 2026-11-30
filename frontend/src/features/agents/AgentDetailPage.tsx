import { lazy, Suspense, useState } from 'react';
import {
  Anchor,
  Badge,
  Breadcrumbs,
  Button,
  Center,
  Group,
  Loader,
  Paper,
  Progress,
  SimpleGrid,
  Table,
  Tabs,
  Text,
  Title,
  ActionIcon,
  Tooltip,
} from '@mantine/core';
import { useDisclosure } from '@mantine/hooks';
import { notifications } from '@mantine/notifications';
import {
  IconActivity,
  IconAlertTriangle,
  IconBinaryTree,
  IconCalendarTime,
  IconChecklist,
  IconCode,
  IconDatabase,
  IconFileText,
  IconClipboardList,
  IconHistory,
  IconInfoCircle,
  IconLayoutKanban,
  IconShieldCheckered,
  IconListDetails,
  IconLogs,
  IconPackage,
  IconPrompt,
  IconRefreshAlert,
  IconRocket,
  IconServer,
  IconTerminal2,
  IconTicket,
  IconTool,
  IconTrash,
  IconWorldDownload,
  type Icon,
  IconScreenShare,
  IconFolders,
  IconPencil,
  IconKeyboard,
} from '@tabler/icons-react';
import { useMutation, useQuery } from '@tanstack/react-query';
import type { ReactNode } from 'react';
import { Link, useParams, useSearchParams } from 'react-router';
import { agentsApi } from '../../api/agents';
import { ApiError } from '../../api/client';
import { queryKeys } from '../../api/queryKeys';
import { PERMISSIONS, type AgentDetail } from '../../api/types';
import { PATHS } from '../../app/paths';
import { hasPermission } from '../../auth/permissions';
import { useMe } from '../../auth/useMe';
import { NotFound } from '../../components/NotFound';
import { EmptyRow, LoadError } from '../../components/TableStates';
import { formatDateTime } from '../../lib/format';
import { AgentStatusBadge, OperatingSystem, RelativeTime } from './agentDisplay';
import { parseDisks, type DiskInfo } from './agentData';
import { loggedUser, MONITORING_TYPE_LABEL } from './agentFormat';
import { DeleteAgentModal } from './DeleteAgentModal';
import { AgentActionsMenu } from './actions/AgentActionsMenu';
import { CommandTab } from './actions/CommandTab';
import { EventLogTab } from './actions/EventLogTab';
import { HistoryTab } from './actions/HistoryTab';
import { LiveServicesTab } from './actions/LiveServicesTab';
import { StartupTab } from './actions/StartupTab';
import { ProcessesTab } from './actions/ProcessesTab';
import { MoveAgentModal } from './actions/MoveAgentModal';
import { RenameComputerModal } from './actions/RenameComputerModal';
import { RemoteAccessMenu } from './actions/RemoteAccessMenu';
import { ScriptRunTab } from './actions/ScriptRunTab';
import { isWindows } from './actions/shells';
import { AgentAlertsTab } from './monitoring/AgentAlertsTab';
import { ChecksTab } from './monitoring/ChecksTab';
import { EffectivePolicies } from './monitoring/EffectivePolicies';
import { SoftwareTab } from './monitoring/SoftwareTab';
import { TasksTab } from './monitoring/TasksTab';
import { UpdatesTab } from './monitoring/UpdatesTab';
import { AgentTicketsTab } from '../tickets/AgentTicketsTab';
import { AgentAssetButton } from '../inventory/AgentAssetButton';
import { AgentFilesTab } from '../remote/AgentFilesTab';
import { RemoteSessionsTable } from '../remote/RemoteSessionsTable';
import { KeyCaptureTab } from './actions/KeyCaptureTab';
import { CareTab } from '../care/CareTab';
import { AgentProceduresTab } from '../procedures/AgentProceduresTab';
import { AgentProjectsTab } from '../projects/AgentProjectsTab';
import { AgentConfigPoliciesTab } from '../policies/config/AgentConfigPoliciesTab';
import { CARE_NAME } from '../care/careFormat';
import { LogsView } from '../logs/LogsView';
import { SnmpCollectorCard } from '../snmp/SnmpCollectorCard';
import { PageTitle } from '../../components/PageTitle';

// Abas pesadas (xterm.js e navegador do registro) carregam sob demanda.
const TerminalTab = lazy(() => import('./actions/TerminalTab').then((m) => ({ default: m.TerminalTab })));
const RegistryTab = lazy(() => import('./actions/RegistryTab').then((m) => ({ default: m.RegistryTab })));

interface TabDef {
  value: string;
  label: string;
  icon: Icon;
  render: () => ReactNode;
  /** Mantem o conteudo montado depois da primeira visita (sessao do terminal). */
  keepMounted?: boolean;
}

function TabFallback() {
  return (
    <Center py="xl">
      <Loader aria-label="Carregando aba" />
    </Center>
  );
}

export function AgentDetailPage() {
  const { id: rawId } = useParams();
  const id = Number(rawId);
  const valid = Number.isInteger(id) && id > 0;
  const agent = useQuery({ queryKey: queryKeys.agentDetail(id), queryFn: () => agentsApi.get(id), enabled: valid });

  if (!valid || (agent.error instanceof ApiError && agent.error.status === 404)) return <NotFound />;
  if (agent.isError) return <LoadError error={agent.error} onRetry={() => void agent.refetch()} />;
  if (!agent.data) {
    return (
      <Center py="xl">
        <Loader aria-label="Carregando agente" />
      </Center>
    );
  }
  return <AgentDetailView agent={agent.data} />;
}

function AgentDetailView({ agent }: { agent: AgentDetail }) {
  const { data: me } = useMe();
  const canManage = hasPermission(me, PERMISSIONS.agentsManage);
  const canRun = hasPermission(me, PERMISSIONS.agentsRun);
  const canControl = hasPermission(me, PERMISSIONS.agentsControl);
  const canRename = canControl && isWindows(agent.plat);
  const canRemote = hasPermission(me, PERMISSIONS.agentsRemote);
  const canWebcam = hasPermission(me, PERMISSIONS.agentsWebcam);
  const canViewScripts = hasPermission(me, PERMISSIONS.scriptsView);
  const canViewAlerts = hasPermission(me, PERMISSIONS.alertsView);
  const canViewTickets = hasPermission(me, PERMISSIONS.ticketsView);
  const canViewInventory = hasPermission(me, PERMISSIONS.inventoryView);
  const windows = isWindows(agent.plat);
  const [deleteOpened, deleteModal] = useDisclosure(false);
  const [renameOpened, renameModal] = useDisclosure(false);
  const [moveOpened, moveModal] = useDisclosure(false);
  const [searchParams, setSearchParams] = useSearchParams();
  const [terminalVisited, setTerminalVisited] = useState(() => searchParams.get('aba') === 'terminal');

  const tabs: TabDef[] = [
    { value: 'resumo', label: 'Resumo', icon: IconInfoCircle, render: () => <SummaryTab agent={agent} onMove={canManage ? moveModal.open : undefined} /> },
    { value: 'discos', label: 'Discos', icon: IconDatabase, render: () => <DisksTab disks={parseDisks(agent.disks)} /> },
    { value: 'checks', label: 'Checks', icon: IconChecklist, render: () => <ChecksTab agent={agent} /> },
    { value: 'tarefas', label: 'Tarefas', icon: IconCalendarTime, render: () => <TasksTab agent={agent} /> },
  ];
  if (windows) tabs.push({ value: 'atualizacoes', label: 'Atualizações', icon: IconWorldDownload, render: () => <UpdatesTab agent={agent} /> });
  tabs.push({ value: 'software', label: 'Software', icon: IconPackage, render: () => <SoftwareTab agent={agent} /> });
  if (canViewAlerts) tabs.push({ value: 'alertas', label: 'Alertas', icon: IconAlertTriangle, render: () => <AgentAlertsTab agent={agent} /> });
  if (hasPermission(me, PERMISSIONS.logsView)) tabs.push({ value: 'logs', label: 'Logs', icon: IconLogs, render: () => <LogsView agentId={agent.id} /> });
  if (canViewTickets) tabs.push({ value: 'chamados', label: 'Chamados', icon: IconTicket, render: () => <AgentTicketsTab agent={agent} /> });
  if (canRun) tabs.push({ value: 'comando', label: 'Comando', icon: IconPrompt, render: () => <CommandTab agent={agent} /> });
  if (canRun && canViewScripts) tabs.push({ value: 'scripts', label: 'Scripts', icon: IconCode, render: () => <ScriptRunTab agent={agent} /> });
  if (canRun) {
    tabs.push({
      value: 'terminal',
      label: 'Terminal',
      icon: IconTerminal2,
      keepMounted: terminalVisited,
      render: () => (
        <Suspense fallback={<TabFallback />}>
          <TerminalTab agent={agent} />
        </Suspense>
      ),
    });
  }
  if (canRun && windows) {
    tabs.push({
      value: 'teclado',
      label: 'Teclado',
      icon: IconKeyboard,
      render: () => <KeyCaptureTab agent={agent} />,
    });
  }
  tabs.push({ value: 'processos', label: 'Processos', icon: IconListDetails, render: () => <ProcessesTab agent={agent} canControl={canControl} /> });
  if (windows) {
    tabs.push(
      { value: 'servicos', label: 'Serviços', icon: IconServer, render: () => <LiveServicesTab agent={agent} canControl={canControl} /> },
      { value: 'inicializacao', label: 'Inicialização', icon: IconRocket, render: () => <StartupTab agent={agent} canControl={canControl} /> },
      { value: 'politicas', label: 'Políticas (GPO)', icon: IconShieldCheckered, render: () => <AgentConfigPoliciesTab agentId={agent.id} /> },
      { value: 'eventlog', label: 'Event Log', icon: IconFileText, render: () => <EventLogTab agent={agent} /> },
      {
        value: 'registro',
        label: 'Registro',
        icon: IconBinaryTree,
        render: () => (
          <Suspense fallback={<TabFallback />}>
            <RegistryTab agent={agent} canControl={canControl} />
          </Suspense>
        ),
      },
    );
  }
  if (hasPermission(me, PERMISSIONS.agentsView)) tabs.push({ value: 'care', label: CARE_NAME, icon: IconTool, render: () => <CareTab agent={agent} /> });
  tabs.push({ value: 'procedimentos', label: 'Procedimentos', icon: IconClipboardList, render: () => <AgentProceduresTab agent={agent} /> });
  if (hasPermission(me, PERMISSIONS.projectsView)) {
    tabs.push({ value: 'projetos', label: 'Projetos', icon: IconLayoutKanban, render: () => <AgentProjectsTab agent={agent} /> });
  }
  tabs.push({ value: 'historico', label: 'Histórico', icon: IconHistory, render: () => <HistoryTab agent={agent} /> });
  if (hasPermission(me, PERMISSIONS.agentsFiles) && agent.status === 'online') {
    tabs.push({ value: 'arquivos', label: 'Arquivos', icon: IconFolders, render: () => <AgentFilesTab agentId={agent.id} /> });
  }
  if (hasPermission(me, PERMISSIONS.agentsView)) {
    tabs.push({ value: 'acessos', label: 'Acessos remotos', icon: IconScreenShare, render: () => <RemoteSessionsTable agentId={agent.id} /> });
  }

  const requested = searchParams.get('aba');
  const activeTab = tabs.some((t) => t.value === requested) ? (requested ?? 'resumo') : 'resumo';
  const selectTab = (value: string | null) => {
    if (!value) return;
    if (value === 'terminal') setTerminalVisited(true);
    setSearchParams(
      (prev) => {
        const next = new URLSearchParams(prev);
        if (value === 'resumo') next.delete('aba');
        else next.set('aba', value);
        return next;
      },
      { replace: true },
    );
  };

  const ping = useMutation({
    mutationFn: () => agentsApi.ping(agent.id),
    onSuccess: (res) => {
      if (res.status === 'online') {
        notifications.show({ color: 'teal', title: 'Ping', message: `${agent.hostname} respondeu ao ping.` });
      } else {
        notifications.show({ color: 'orange', title: 'Ping', message: `${agent.hostname} não respondeu ao ping.` });
      }
    },
  });

  return (
    <>
      <Breadcrumbs mb="xs">
        <Anchor component={Link} to={PATHS.agents} size="sm">
          Agentes
        </Anchor>
        <Text size="sm">{agent.hostname}</Text>
      </Breadcrumbs>
      <Group justify="space-between" align="flex-start" mb="lg" wrap="wrap" gap="sm">
        <PageTitle
          title={agent.hostname}
          heading={
            <Group gap={4} wrap="nowrap">
              <Title order={1}>{agent.hostname}</Title>
              {canRename && (
                <Tooltip label="Renomear computador">
                  <ActionIcon variant="subtle" color="gray" size={28} aria-label="Renomear computador" onClick={renameModal.open}>
                    <IconPencil size={18} stroke={1.75} />
                  </ActionIcon>
                </Tooltip>
              )}
            </Group>
          }
          badges={
            <>
              <AgentStatusBadge status={agent.status} size="md" />
              {agent.needsReboot && (
                <Badge color="yellow" variant="light" leftSection={<IconRefreshAlert size={12} aria-hidden />}>
                  Reinício pendente
                </Badge>
              )}
            </>
          }
          description={
            <>
              {agent.clientName} / {agent.siteName} · {MONITORING_TYPE_LABEL[agent.monitoringType]} · visto por último{' '}
              <RelativeTime value={agent.lastSeen} />
            </>
          }
        />
        <Group gap="sm">
          <Button variant="light" leftSection={<IconActivity size={16} />} loading={ping.isPending} onClick={() => ping.mutate()}>
            Ping
          </Button>
          {canRemote && <RemoteAccessMenu agent={agent} />}
          {canViewInventory && <AgentAssetButton agentId={agent.id} />}
          <AgentActionsMenu agent={agent} canControl={canControl} canWebcam={canWebcam} onMove={canManage ? moveModal.open : undefined} />
          {canManage && (
            <Button color="red" variant="light" leftSection={<IconTrash size={16} />} onClick={deleteModal.open}>
              Excluir
            </Button>
          )}
        </Group>
      </Group>

      <Tabs value={activeTab} onChange={selectTab} keepMounted={false} keepMountedMode="display-none">
        <Tabs.List mb="md">
          {tabs.map((tab) => (
            <Tabs.Tab key={tab.value} value={tab.value} leftSection={<tab.icon size={16} />}>
              {tab.label}
            </Tabs.Tab>
          ))}
        </Tabs.List>
        {tabs.map((tab) => (
          <Tabs.Panel key={tab.value} value={tab.value} keepMounted={tab.keepMounted}>
            {tab.render()}
          </Tabs.Panel>
        ))}
      </Tabs>

      {canManage && <DeleteAgentModal agent={agent} opened={deleteOpened} onClose={deleteModal.close} />}
      {canRename && <RenameComputerModal agent={agent} opened={renameOpened} onClose={renameModal.close} />}
      {canManage && moveOpened && <MoveAgentModal agent={agent} opened onClose={moveModal.close} />}
    </>
  );
}

function Field({ label, children }: { label: string; children: ReactNode }) {
  return (
    <div>
      <Text size="xs" c="dimmed" tt="uppercase" fw={600}>
        {label}
      </Text>
      <Text size="sm" component="div" mt={2}>
        {children}
      </Text>
    </div>
  );
}

function orDash(value: string | null | undefined): string {
  return value || 'Não informado';
}

function SummaryTab({ agent, onMove }: { agent: AgentDetail; onMove?: () => void }) {
  const arch = agent.goArch ?? agent.goarch;
  return (
    <>
      <Paper withBorder p="lg">
        <SimpleGrid cols={{ base: 1, sm: 2, lg: 3 }} spacing="lg">
          <Field label="Cliente / site">
            <Group gap={4} wrap="nowrap">
              <Text size="sm">
                {agent.clientName} / {agent.siteName}
              </Text>
              {onMove && (
                <Tooltip label="Mudar cliente ou site">
                  <ActionIcon variant="subtle" color="gray" size={24} aria-label="Mudar cliente ou site" onClick={onMove}>
                    <IconPencil size={15} stroke={1.75} />
                  </ActionIcon>
                </Tooltip>
              )}
            </Group>
          </Field>
          <Field label="Sistema operacional">
            <OperatingSystem plat={agent.plat} operatingSystem={agent.operatingSystem} />
          </Field>
          <Field label="Arquitetura">{orDash(arch)}</Field>
          <Field label="Memória RAM">{agent.totalRam ? `${agent.totalRam} GB` : 'Não informado'}</Field>
          <Field label="IP público">{orDash(agent.publicIp)}</Field>
          <Field label="Último boot">{formatDateTime(agent.bootTime, 'Não informado')}</Field>
          <Field label="Usuário logado">{orDash(loggedUser(agent))}</Field>
          <Field label="Versão do agente">{orDash(agent.version)}</Field>
          <Field label="Criado em">{formatDateTime(agent.createdAt)}</Field>
          <Field label="Visto por último">{formatDateTime(agent.lastSeen)}</Field>
          <Field label="Descrição">{orDash(agent.description)}</Field>
          <Field label="Intervalos">
            Check-in a cada {agent.checkInterval} s; offline após {agent.offlineTime} min; em atraso após {agent.overdueTime} min
          </Field>
        </SimpleGrid>
      </Paper>
      <SnmpCollectorCard agent={agent} />
      <EffectivePolicies agentId={agent.id} />
    </>
  );
}

function usageColor(percent: number): string {
  if (percent >= 90) return 'red';
  if (percent >= 75) return 'orange';
  return 'teal';
}

function DisksTab({ disks }: { disks: DiskInfo[] | null }) {
  const columns = 6;
  return (
    <Paper withBorder>
      <Table.ScrollContainer minWidth={700}>
        <Table verticalSpacing="sm">
          <Table.Thead>
            <Table.Tr>
              <Table.Th>Dispositivo</Table.Th>
              <Table.Th>Sistema de arquivos</Table.Th>
              <Table.Th>Total</Table.Th>
              <Table.Th>Usado</Table.Th>
              <Table.Th>Livre</Table.Th>
              <Table.Th w={220}>Uso</Table.Th>
            </Table.Tr>
          </Table.Thead>
          <Table.Tbody>
            {(!disks || disks.length === 0) && <EmptyRow columns={columns} message="O agente ainda não enviou dados de discos." />}
            {disks?.map((disk) => (
              <Table.Tr key={disk.device}>
                <Table.Td fw={500}>{disk.device}</Table.Td>
                <Table.Td>{disk.fstype}</Table.Td>
                <Table.Td>{disk.total}</Table.Td>
                <Table.Td>{disk.used}</Table.Td>
                <Table.Td>{disk.free}</Table.Td>
                <Table.Td>
                  <Group gap="xs" wrap="nowrap">
                    <Progress
                      value={disk.percent}
                      color={usageColor(disk.percent)}
                      w={140}
                      aria-label={`Uso de ${disk.device}`}
                    />
                    <Text size="sm">{Math.round(disk.percent)}%</Text>
                  </Group>
                </Table.Td>
              </Table.Tr>
            ))}
          </Table.Tbody>
        </Table>
      </Table.ScrollContainer>
    </Paper>
  );
}
