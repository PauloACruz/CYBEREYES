import { useState } from 'react';
import { Anchor, Badge, Button, Group, Paper, Select, Stack, Table, Text, Title } from '@mantine/core';
import { IconDownload } from '@tabler/icons-react';
import { useQuery } from '@tanstack/react-query';
import { clientsApi } from '../../../api/clients';
import { configPoliciesApi } from '../../../api/configPolicies';
import { queryKeys } from '../../../api/queryKeys';
import { PageHeader } from '../../../components/PageHeader';
import { EmptyRow, LoadError, LoadingRows } from '../../../components/TableStates';
import { PoliciesNav } from '../PoliciesNav';
import { ConfigMachinesTable } from './ConfigMachinesTable';

function percent(ok: number, total: number): string {
  return total === 0 ? '—' : `${Math.round((ok * 100) / total)}%`;
}

/** Relatório de conformidade das políticas de configuração: resumo por cliente e as máquinas do cliente escolhido. */
export function ConfigCompliancePage() {
  const [clientId, setClientId] = useState<string | null>(null);
  const selected = clientId ? Number(clientId) : null;
  const clients = useQuery({ queryKey: queryKeys.clients, queryFn: clientsApi.list });
  const report = useQuery({ queryKey: queryKeys.configCompliance(selected), queryFn: () => configPoliciesApi.compliance(selected), refetchInterval: 30_000 });
  const rows = report.data?.clients ?? [];

  return (
    <>
      <PageHeader
        title="Políticas"
        description="Conformidade das máquinas com as políticas de configuração: quem está em dia, fora do padrão (modo só auditar), com erro ou esperando."
        actions={
          <Button component="a" href={configPoliciesApi.complianceCsvUrl(selected)} variant="light" leftSection={<IconDownload size={16} />}>
            Exportar CSV
          </Button>
        }
      />
      <PoliciesNav active="compliance" />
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
      {report.isError && <LoadError error={report.error} onRetry={() => void report.refetch()} />}
      <Stack gap="lg">
        <Paper withBorder>
          <Table.ScrollContainer minWidth={760}>
            <Table verticalSpacing="sm" highlightOnHover>
              <Table.Thead>
                <Table.Tr>
                  <Table.Th>Cliente</Table.Th>
                  <Table.Th w={110}>Máquinas</Table.Th>
                  <Table.Th w={110}>Em dia</Table.Th>
                  <Table.Th>Situação</Table.Th>
                </Table.Tr>
              </Table.Thead>
              <Table.Tbody>
                {report.isPending && <LoadingRows columns={4} />}
                {report.isSuccess && rows.length === 0 && <EmptyRow columns={4} message="Nenhuma máquina com política de configuração." />}
                {rows.map((c) => (
                  <Table.Tr key={c.clientId}>
                    <Table.Td>
                      <Anchor component="button" type="button" size="sm" fw={500} onClick={() => setClientId(String(c.clientId))}>
                        {c.clientName}
                      </Anchor>
                    </Table.Td>
                    <Table.Td style={{ fontVariantNumeric: 'tabular-nums' }}>{c.total}</Table.Td>
                    <Table.Td style={{ fontVariantNumeric: 'tabular-nums' }}>{percent(c.ok, c.total)}</Table.Td>
                    <Table.Td>
                      <Group gap={4}>
                        {c.ok > 0 && (
                          <Badge color="teal" variant="light">
                            {c.ok} em dia
                          </Badge>
                        )}
                        {c.noncompliant > 0 && (
                          <Badge color="orange" variant="light">
                            {c.noncompliant} fora do padrão
                          </Badge>
                        )}
                        {c.partial > 0 && (
                          <Badge color="orange" variant="light">
                            {c.partial} parcial(is)
                          </Badge>
                        )}
                        {c.error > 0 && (
                          <Badge color="red" variant="light">
                            {c.error} com erro
                          </Badge>
                        )}
                        {c.pending > 0 && (
                          <Badge color="yellow" variant="light">
                            {c.pending} pendente(s)
                          </Badge>
                        )}
                        {c.offline > 0 && (
                          <Text size="xs" c="dimmed">
                            {c.offline} offline
                          </Text>
                        )}
                      </Group>
                    </Table.Td>
                  </Table.Tr>
                ))}
              </Table.Tbody>
            </Table>
          </Table.ScrollContainer>
        </Paper>
        {selected !== null && (
          <Stack gap="sm">
            <Title order={4}>Máquinas de {rows.find((r) => r.clientId === selected)?.clientName ?? 'cliente'}</Title>
            <ConfigMachinesTable machines={report.data?.machines} loading={report.isPending} />
          </Stack>
        )}
      </Stack>
    </>
  );
}
