import { Alert, Anchor, Badge, Button, Group, Paper, Stack, Table, Text } from '@mantine/core';
import { IconPlayerPlay } from '@tabler/icons-react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Link } from 'react-router';
import { configPoliciesApi } from '../../../api/configPolicies';
import { queryKeys } from '../../../api/queryKeys';
import { PERMISSIONS } from '../../../api/types';
import { configPolicyPath, PATHS } from '../../../app/paths';
import { hasPermission } from '../../../auth/permissions';
import { useMe } from '../../../auth/useMe';
import { EmptyRow, LoadError, LoadingRows } from '../../../components/TableStates';
import { notifySuccess } from '../../../lib/feedback';
import { formatDateTime } from '../../../lib/format';
import { ITEM_STATUS, settingInfo } from './configCatalog';
import { MachineStatusBadge } from './ConfigMachinesTable';

/** Políticas de configuração que valem para este agente, de onde veio cada configuração e como está na máquina. */
export function AgentConfigPoliciesTab({ agentId }: { agentId: number }) {
  const { data: me } = useMe();
  const canManage = hasPermission(me, PERMISSIONS.policiesManage);
  const queryClient = useQueryClient();
  const state = useQuery({ queryKey: queryKeys.agentConfigPolicies(agentId), queryFn: () => configPoliciesApi.agent(agentId), refetchInterval: 15_000 });
  const apply = useMutation({
    mutationFn: () => configPoliciesApi.applyAgent(agentId),
    onSuccess: () => {
      notifySuccess('Aplicação pedida; se a máquina estiver online, recebe em instantes.');
      void queryClient.invalidateQueries({ queryKey: queryKeys.agentConfigPolicies(agentId) });
    },
  });

  if (state.isError) return <LoadError error={state.error} onRetry={() => void state.refetch()} />;
  const m = state.data;
  return (
    <Stack gap="md">
      <Group justify="space-between">
        {m ? (
          <Group gap="md">
            <MachineStatusBadge machine={m} />
            <Text size="sm" c="dimmed">
              Última aplicação: {formatDateTime(m.lastAppliedAt)}
            </Text>
          </Group>
        ) : (
          <span />
        )}
        {canManage && m && m.settings.length > 0 && (
          <Button variant="light" leftSection={<IconPlayerPlay size={16} />} loading={apply.isPending} onClick={() => apply.mutate()}>
            Aplicar agora
          </Button>
        )}
      </Group>
      {m?.error && (
        <Alert color="red" variant="light" title="A última aplicação falhou">
          {m.error}
        </Alert>
      )}
      <Paper withBorder>
        <Table.ScrollContainer minWidth={640}>
          <Table verticalSpacing="sm">
            <Table.Thead>
              <Table.Tr>
                <Table.Th>Configuração</Table.Th>
                <Table.Th>Política</Table.Th>
                <Table.Th w={140}>Situação</Table.Th>
                <Table.Th>Detalhe</Table.Th>
              </Table.Tr>
            </Table.Thead>
            <Table.Tbody>
              {state.isPending && <LoadingRows columns={4} />}
              {m && m.settings.length === 0 && (
                <EmptyRow columns={4} message="Nenhuma política de configuração vale para esta máquina." />
              )}
              {m?.settings.map((s) => (
                <Table.Tr key={`${s.key}-${s.status}-${s.policyId ?? 0}`}>
                  <Table.Td>
                    <Text size="sm">{settingInfo(s.type).label}</Text>
                  </Table.Td>
                  <Table.Td>
                    {s.policyId ? (
                      <Anchor component={Link} to={configPolicyPath(s.policyId)} size="sm">
                        {s.policyName}
                      </Anchor>
                    ) : (
                      <Text size="sm">{s.policyName}</Text>
                    )}
                  </Table.Td>
                  <Table.Td>
                    <Badge color={ITEM_STATUS[s.status].color} variant="light">
                      {ITEM_STATUS[s.status].label}
                    </Badge>
                  </Table.Td>
                  <Table.Td>
                    <Text size="sm" c="dimmed">
                      {s.message}
                    </Text>
                  </Table.Td>
                </Table.Tr>
              ))}
            </Table.Tbody>
          </Table>
        </Table.ScrollContainer>
      </Paper>
      <Text size="xs" c="dimmed">
        As políticas são criadas em{' '}
        <Anchor component={Link} to={PATHS.configPolicies} size="xs">
          Políticas › Configuração (GPO)
        </Anchor>
        . O Cybereyes reaplica a cada 90 minutos e desfaz o que sair das políticas.
      </Text>
    </Stack>
  );
}
