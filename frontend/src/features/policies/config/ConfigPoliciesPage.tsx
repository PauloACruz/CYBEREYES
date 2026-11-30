import { useState } from 'react';
import { Anchor, Badge, Button, Group, Paper, Select, Stack, Table, Text, Tooltip } from '@mantine/core';
import { IconPlus } from '@tabler/icons-react';
import { useQuery } from '@tanstack/react-query';
import { Link } from 'react-router';
import { clientsApi } from '../../../api/clients';
import { configPoliciesApi } from '../../../api/configPolicies';
import { queryKeys } from '../../../api/queryKeys';
import { PERMISSIONS, type ConfigPolicySummary } from '../../../api/types';
import { configPolicyPath, PATHS } from '../../../app/paths';
import { hasPermission } from '../../../auth/permissions';
import { useMe } from '../../../auth/useMe';
import { PageHeader } from '../../../components/PageHeader';
import { EmptyRow, LoadError, LoadingRows } from '../../../components/TableStates';
import { PolicyEnabledBadge } from '../PoliciesPage';
import { PoliciesNav } from '../PoliciesNav';
import { settingInfo } from './configCatalog';
import { ModeBadge } from './ModeBadge';

const COLUMNS = 6;

function targetText(p: ConfigPolicySummary): string {
  const kind = p.machineType === 'workstation' ? ' (estações)' : p.machineType === 'server' ? ' (servidores)' : '';
  const parts =
    p.clientId === null
      ? ['Todos os clientes']
      : p.target === 'all'
      ? ['Todas as máquinas']
      : [p.siteCount ? `${p.siteCount} setor(es)` : null, p.agentCount ? `${p.agentCount} máquina(s)` : null].filter(Boolean);
  const except = p.exceptionCount ? `, ${p.exceptionCount} exceção(ões)` : '';
  return `${parts.join(' e ')}${kind}${except}`;
}

function MachinesCell({ p }: { p: ConfigPolicySummary }) {
  const m = p.machines;
  if (m.total === 0) {
    return (
      <Text size="sm" c="dimmed">
        Nenhuma
      </Text>
    );
  }
  return (
    <Group gap={4}>
      <Text size="sm" style={{ fontVariantNumeric: 'tabular-nums' }}>
        {m.total}
      </Text>
      {m.ok > 0 && (
        <Badge color="teal" variant="light">
          {m.ok} em dia
        </Badge>
      )}
      {m.pending > 0 && (
        <Tooltip label={m.offline ? `${m.offline} offline` : 'Aguardando a vez ou a próxima rodada'}>
          <Badge color="yellow" variant="light">
            {m.pending} pendente(s)
          </Badge>
        </Tooltip>
      )}
      {m.partial > 0 && (
        <Badge color="orange" variant="light">
          {m.partial} parcial(is)
        </Badge>
      )}
      {m.error > 0 && (
        <Badge color="red" variant="light">
          {m.error} com erro
        </Badge>
      )}
      {m.noncompliant > 0 && (
        <Badge color="orange" variant="light">
          {m.noncompliant} fora do padrão
        </Badge>
      )}
      {m.excepted > 0 && (
        <Badge color="gray" variant="light">
          {m.excepted} em exceção
        </Badge>
      )}
      {m.unsupported > 0 && (
        <Badge color="gray" variant="light">
          {m.unsupported} sem Windows
        </Badge>
      )}
    </Group>
  );
}

export function ConfigPoliciesPage() {
  const { data: me } = useMe();
  const canManage = hasPermission(me, PERMISSIONS.policiesManage);
  const [clientId, setClientId] = useState<string | null>(null);
  const clients = useQuery({ queryKey: queryKeys.clients, queryFn: clientsApi.list });
  const policies = useQuery({
    queryKey: queryKeys.configPolicyList(clientId ? Number(clientId) : null),
    queryFn: () => configPoliciesApi.list(clientId ? Number(clientId) : null),
    refetchInterval: 30_000,
  });

  return (
    <>
      <PageHeader
        title="Políticas"
        description="Configurações do Windows aplicadas e mantidas pelo Cybereyes, como uma GPO: por cliente, em todas as máquinas ou nos setores e máquinas escolhidos."
        actions={
          canManage && (
            <Button component={Link} to={PATHS.newConfigPolicy} leftSection={<IconPlus size={16} />}>
              Nova política de configuração
            </Button>
          )
        }
      />
      <PoliciesNav active="config" />
      <Group mb="md">
        <Select
          placeholder="Todos os clientes"
          aria-label="Cliente"
          clearable
          searchable
          data={(clients.data ?? []).map((c) => ({ value: String(c.id), label: c.name }))}
          value={clientId}
          onChange={setClientId}
          w={280}
        />
      </Group>
      {policies.isError && <LoadError error={policies.error} onRetry={() => void policies.refetch()} />}
      <Paper withBorder>
        <Table.ScrollContainer minWidth={900}>
          <Table verticalSpacing="sm" highlightOnHover>
            <Table.Thead>
              <Table.Tr>
                <Table.Th>Política</Table.Th>
                <Table.Th>Cliente</Table.Th>
                <Table.Th w={130}>Situação</Table.Th>
                <Table.Th>Onde</Table.Th>
                <Table.Th>Configurações</Table.Th>
                <Table.Th>Máquinas</Table.Th>
              </Table.Tr>
            </Table.Thead>
            <Table.Tbody>
              {policies.isPending && <LoadingRows columns={COLUMNS} />}
              {policies.isSuccess && policies.data.length === 0 && (
                <EmptyRow columns={COLUMNS} message="Nenhuma política de configuração. Crie uma para forçar o papel de parede, bloquear USB e mais." />
              )}
              {policies.data?.map((p) => (
                <Table.Tr key={p.id}>
                  <Table.Td>
                    <Anchor component={Link} to={configPolicyPath(p.id)} fw={500} size="sm">
                      {p.name}
                    </Anchor>
                    <Text size="xs" c="dimmed">
                      Prioridade {p.priority}
                      {p.description ? ` · ${p.description}` : ''}
                    </Text>
                  </Table.Td>
                  <Table.Td>
                    <Text size="sm">{p.clientName}</Text>
                  </Table.Td>
                  <Table.Td>
                    <Stack gap={4} align="flex-start">
                      <PolicyEnabledBadge enabled={p.enabled} />
                      <ModeBadge mode={p.mode} />
                    </Stack>
                  </Table.Td>
                  <Table.Td>
                    <Text size="sm">{targetText(p)}</Text>
                  </Table.Td>
                  <Table.Td>
                    <Group gap={4}>
                      {p.settingTypes.map((t) => (
                        <Badge key={t} variant="light" color="gray">
                          {settingInfo(t).label}
                        </Badge>
                      ))}
                    </Group>
                  </Table.Td>
                  <Table.Td>
                    <MachinesCell p={p} />
                  </Table.Td>
                </Table.Tr>
              ))}
            </Table.Tbody>
          </Table>
        </Table.ScrollContainer>
      </Paper>
    </>
  );
}
