import { Tabs } from '@mantine/core';
import { IconActivityHeartbeat, IconDeviceDesktopCog, IconReportAnalytics } from '@tabler/icons-react';
import { useNavigate } from 'react-router';
import { PATHS } from '../../app/paths';

/** Alterna entre as políticas de monitoramento (checks e tarefas) e as de configuração (como GPO). */
export function PoliciesNav({ active }: { active: 'monitoring' | 'config' | 'compliance' }) {
  const navigate = useNavigate();
  return (
    <Tabs
      value={active}
      onChange={(v) => void navigate(v === 'config' ? PATHS.configPolicies : v === 'compliance' ? PATHS.configCompliance : PATHS.policies)}
      mb="md"
    >
      <Tabs.List>
        <Tabs.Tab value="monitoring" leftSection={<IconActivityHeartbeat size={16} />}>
          Monitoramento
        </Tabs.Tab>
        <Tabs.Tab value="config" leftSection={<IconDeviceDesktopCog size={16} />}>
          Configuração (GPO)
        </Tabs.Tab>
        <Tabs.Tab value="compliance" leftSection={<IconReportAnalytics size={16} />}>
          Conformidade
        </Tabs.Tab>
      </Tabs.List>
    </Tabs>
  );
}
