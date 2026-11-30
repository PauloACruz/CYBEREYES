import { Anchor, Badge, Group, Paper, Table, Text, Tooltip } from '@mantine/core';
import { Link } from 'react-router';
import type { ConfigMachine, ConfigMachineSetting } from '../../../api/types';
import { agentPath } from '../../../app/paths';
import { EmptyRow, LoadingRows } from '../../../components/TableStates';
import { formatDateTime } from '../../../lib/format';
import { ITEM_STATUS, MACHINE_STATUS, settingInfo } from './configCatalog';

export function MachineStatusBadge({ machine }: { machine: Pick<ConfigMachine, 'status' | 'online'> }) {
  const status = MACHINE_STATUS[machine.status];
  return (
    <Group gap={6} wrap="nowrap">
      <Badge color={status.color} variant="light">
        {status.label}
      </Badge>
      {!machine.online && (
        <Text size="xs" c="dimmed">
          offline
        </Text>
      )}
    </Group>
  );
}

export function SettingStatusBadge({ setting, showPolicy = false }: { setting: ConfigMachineSetting; showPolicy?: boolean }) {
  const status = ITEM_STATUS[setting.status];
  const label = settingInfo(setting.type).label;
  const detail = [status.label, setting.message, showPolicy && setting.policyName ? `Política: ${setting.policyName}` : null].filter(Boolean).join(' — ');
  return (
    <Tooltip label={detail} multiline maw={360} withArrow>
      <Badge color={status.color} variant="light" style={{ cursor: 'default' }}>
        {label}
      </Badge>
    </Tooltip>
  );
}

interface Props {
  machines: ConfigMachine[] | undefined;
  loading: boolean;
  /** Mostra o cliente de cada máquina (política global e relatório de todos os clientes). */
  showClient?: boolean;
}

/** Máquinas no alvo da política, a situação geral e a de cada configuração. */
export function ConfigMachinesTable({ machines, loading, showClient = false }: Props) {
  const columns = showClient ? 6 : 5;
  return (
    <Paper withBorder>
      <Table.ScrollContainer minWidth={760}>
        <Table verticalSpacing="sm">
          <Table.Thead>
            <Table.Tr>
              <Table.Th>Máquina</Table.Th>
              {showClient && <Table.Th>Cliente</Table.Th>}
              <Table.Th>Setor</Table.Th>
              <Table.Th w={170}>Situação</Table.Th>
              <Table.Th w={150}>Última aplicação</Table.Th>
              <Table.Th>Configurações</Table.Th>
            </Table.Tr>
          </Table.Thead>
          <Table.Tbody>
            {loading && <LoadingRows columns={columns} />}
            {!loading && machines?.length === 0 && <EmptyRow columns={columns} message="Nenhuma máquina no alvo." />}
            {machines?.map((m) => (
              <Table.Tr key={m.agentId}>
                <Table.Td>
                  <Anchor component={Link} to={agentPath(m.agentId)} size="sm" fw={500}>
                    {m.hostname}
                  </Anchor>
                  {m.error && (
                    <Text size="xs" c="red" lineClamp={2}>
                      {m.error}
                    </Text>
                  )}
                  {m.exception && (
                    <Text size="xs" c="dimmed">
                      {m.exception}
                    </Text>
                  )}
                </Table.Td>
                {showClient && (
                  <Table.Td>
                    <Text size="sm">{m.clientName}</Text>
                  </Table.Td>
                )}
                <Table.Td>
                  <Text size="sm">{m.siteName}</Text>
                </Table.Td>
                <Table.Td>
                  <MachineStatusBadge machine={m} />
                </Table.Td>
                <Table.Td>
                  <Text size="sm">{formatDateTime(m.lastAppliedAt)}</Text>
                </Table.Td>
                <Table.Td>
                  <Group gap={4}>
                    {m.settings.map((s) => (
                      <SettingStatusBadge key={`${s.key}-${s.status}`} setting={s} />
                    ))}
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
