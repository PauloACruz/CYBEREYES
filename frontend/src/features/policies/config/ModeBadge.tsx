import { Badge } from '@mantine/core';
import { IconEye, IconPlayerPlay } from '@tabler/icons-react';
import type { ConfigPolicyMode } from '../../../api/types';

export function ModeBadge({ mode }: { mode: ConfigPolicyMode }) {
  return mode === 'audit' ? (
    <Badge color="orange" variant="light" leftSection={<IconEye size={12} aria-hidden />}>
      Só auditar
    </Badge>
  ) : (
    <Badge color="teal" variant="light" leftSection={<IconPlayerPlay size={12} aria-hidden />}>
      Aplicando
    </Badge>
  );
}
