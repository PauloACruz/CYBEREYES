import { Menu, Text } from '@mantine/core';
import { IconShieldLock } from '@tabler/icons-react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { authApi, REMEMBERED_DEVICE_KEY } from '../../api/auth';
import { notifySuccess } from '../../lib/feedback';
import { formatDate } from '../../lib/format';

/**
 * Item do menu do usuario no console: este computador esta dispensado do codigo do autenticador (7 dias) e pode voltar a
 * pedi-lo. Fica dentro do Menu.Dropdown, entao so consulta o servidor com o menu aberto e nao re-renderiza o layout.
 */
export function RememberedComputerMenuItem() {
  const queryClient = useQueryClient();
  const device = useQuery({ queryKey: REMEMBERED_DEVICE_KEY, queryFn: authApi.rememberedDevice });
  const forget = useMutation({
    mutationFn: authApi.forgetDevice,
    onSuccess: async () => {
      await queryClient.invalidateQueries({ queryKey: REMEMBERED_DEVICE_KEY });
      notifySuccess('O próximo login neste computador vai pedir o código do autenticador.');
    },
  });

  if (!device.data?.remembered) return null;
  return (
    <Menu.Item leftSection={<IconShieldLock size={16} />} disabled={forget.isPending} onClick={() => forget.mutate()}>
      Pedir o código de novo
      <Text size="xs" c="dimmed">
        Dispensado neste computador até {formatDate(device.data.expiresAt)}
      </Text>
    </Menu.Item>
  );
}
