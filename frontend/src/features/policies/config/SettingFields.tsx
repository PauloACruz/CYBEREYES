import { useState } from 'react';
import {
  Autocomplete,
  Button,
  Checkbox,
  FileButton,
  Group,
  Image,
  NumberInput,
  SegmentedControl,
  Select,
  SimpleGrid,
  Stack,
  Switch,
  Text,
  Textarea,
  TextInput,
} from '@mantine/core';
import { IconPhotoUp } from '@tabler/icons-react';
import { useMutation } from '@tanstack/react-query';
import { configPoliciesApi } from '../../../api/configPolicies';
import type { ConfigSettingType } from '../../../api/types';
import { RESTRICTION_OPTIONS, TIME_ZONES, WALLPAPER_STYLE_OPTIONS } from './configCatalog';
import { SettingFieldsMore } from './SettingFieldsMore';

type Config = Record<string, unknown>;

interface Props {
  type: ConfigSettingType;
  config: Config;
  /** Cliente da política (nulo = global). */
  clientId: number | null;
  /** Política global: a imagem vai para o cliente nulo (todos). */
  global?: boolean;
  /** Erros do servidor por campo da configuração (ex.: value, path). */
  errors: Record<string, string>;
  /** Nome do arquivo já enviado (para a imagem escolhida antes). */
  fileName?: string;
  onChange: (config: Config) => void;
}

const str = (v: unknown): string => (typeof v === 'string' ? v : typeof v === 'number' ? String(v) : '');
const num = (v: unknown): number | string => (typeof v === 'number' ? v : '');

/** Campos de uma configuração da política, conforme o tipo. */
export function SettingFields({ type, config, clientId, global = false, errors, fileName, onChange }: Props) {
  const set = (field: string, value: unknown) => onChange({ ...config, [field]: value });
  const err = (field: string) => errors[field];

  switch (type) {
    case 'wallpaper':
      return (
        <Stack gap="sm">
          <ImageField clientId={clientId} global={global} fileId={config.fileId as number | null} fileName={fileName} error={err('fileId')} onChange={(id) => set('fileId', id)} />
          <Select
            label="Ajuste da imagem"
            data={WALLPAPER_STYLE_OPTIONS}
            value={str(config.style) || 'fill'}
            onChange={(v) => set('style', v ?? 'fill')}
            allowDeselect={false}
            error={err('style')}
          />
        </Stack>
      );
    case 'lockscreen':
      return <ImageField clientId={clientId} global={global} fileId={config.fileId as number | null} fileName={fileName} error={err('fileId')} onChange={(id) => set('fileId', id)} />;
    case 'inactivitylock':
      return (
        <NumberInput
          label="Minutos sem uso até bloquear"
          min={1}
          max={999}
          value={num(config.minutes)}
          onChange={(v) => set('minutes', typeof v === 'number' ? v : null)}
          error={err('minutes')}
          w={260}
        />
      );
    case 'logonmessage':
      return (
        <Stack gap="sm">
          <TextInput label="Título" maxLength={100} value={str(config.title)} onChange={(e) => set('title', e.currentTarget.value)} error={err('title')} />
          <Textarea
            label="Texto"
            autosize
            minRows={3}
            maxLength={2000}
            value={str(config.text)}
            onChange={(e) => set('text', e.currentTarget.value)}
            error={err('text')}
          />
        </Stack>
      );
    case 'usbstorage':
      return (
        <SegmentedControl
          data={[
            { value: 'block', label: 'Bloquear' },
            { value: 'readonly', label: 'Somente leitura' },
          ]}
          value={str(config.mode) || 'block'}
          onChange={(v) => set('mode', v)}
        />
      );
    case 'userrestrictions':
      return (
        <Stack gap={6}>
          {RESTRICTION_OPTIONS.map((o) => (
            <Checkbox key={o.value} label={`Bloquear ${o.label}`} checked={config[o.value] === true} onChange={(e) => set(o.value, e.currentTarget.checked)} />
          ))}
          {err('controlPanel') && (
            <Text size="xs" c="red">
              {err('controlPanel')}
            </Text>
          )}
        </Stack>
      );
    case 'firewall':
    case 'autorun':
      return (
        <Text size="sm" c="dimmed">
          Sem parâmetros.
        </Text>
      );
    case 'defender':
      return (
        <Switch label="Bloquear aplicativos potencialmente indesejados (PUA)" checked={config.pua === true} onChange={(e) => set('pua', e.currentTarget.checked)} />
      );
    case 'localpassword':
      return (
        <SimpleGrid cols={{ base: 1, sm: 2 }}>
          <NumberInput label="Tamanho mínimo da senha" min={0} max={14} value={num(config.minLength)} onChange={(v) => set('minLength', typeof v === 'number' ? v : null)} error={err('minLength')} />
          <NumberInput
            label="Validade da senha (dias)"
            description="0 = não expira"
            min={0}
            max={999}
            value={num(config.maxAgeDays)}
            onChange={(v) => set('maxAgeDays', typeof v === 'number' ? v : null)}
            error={err('maxAgeDays')}
          />
          <NumberInput
            label="Tentativas erradas até bloquear"
            description="0 = nunca bloqueia"
            min={0}
            max={999}
            value={num(config.lockoutThreshold)}
            onChange={(v) => set('lockoutThreshold', typeof v === 'number' ? v : null)}
            error={err('lockoutThreshold')}
          />
          <NumberInput
            label="Minutos de bloqueio"
            min={1}
            max={99999}
            value={num(config.lockoutMinutes)}
            onChange={(v) => set('lockoutMinutes', typeof v === 'number' ? v : null)}
            error={err('lockoutMinutes')}
            disabled={Number(config.lockoutThreshold) === 0}
          />
        </SimpleGrid>
      );
    case 'power':
      return (
        <Stack gap="sm">
          <Text size="xs" c="dimmed">
            Em minutos; 0 = nunca. Deixe vazio para não mexer.
          </Text>
          <SimpleGrid cols={{ base: 1, sm: 2 }}>
            {(
              [
                ['monitorAcMinutes', 'Desligar o monitor (na tomada)'],
                ['monitorDcMinutes', 'Desligar o monitor (na bateria)'],
                ['sleepAcMinutes', 'Suspender (na tomada)'],
                ['sleepDcMinutes', 'Suspender (na bateria)'],
              ] as const
            ).map(([field, label]) => (
              <NumberInput key={field} label={label} min={0} max={999} value={num(config[field])} onChange={(v) => set(field, typeof v === 'number' ? v : null)} error={err(field)} />
            ))}
          </SimpleGrid>
          <Switch label="Desligar a hibernação" checked={config.disableHibernate === true} onChange={(e) => set('disableHibernate', e.currentTarget.checked)} />
        </Stack>
      );
    case 'timezone':
      return (
        <Autocomplete
          label="Fuso do Windows"
          description="Escolha da lista ou digite o id do Windows"
          data={TIME_ZONES.map((z) => ({ value: z.value, label: `${z.label} — ${z.value}` }))}
          value={str(config.id)}
          onChange={(v) => set('id', v)}
          error={err('id')}
        />
      );
    case 'shortcut':
      return (
        <SimpleGrid cols={{ base: 1, sm: 2 }}>
          <TextInput label="Nome do atalho" maxLength={100} value={str(config.name)} onChange={(e) => set('name', e.currentTarget.value)} error={err('name')} />
          <TextInput label="Endereço" placeholder="https://" value={str(config.url)} onChange={(e) => set('url', e.currentTarget.value)} error={err('url')} />
        </SimpleGrid>
      );
    case 'registry':
      return (
        <Stack gap="sm">
          <Group grow align="flex-start">
            <Select
              label="Onde"
              data={[
                { value: 'HKLM', label: 'Máquina (HKLM)' },
                { value: 'HKCU', label: 'Todos os usuários (HKCU)' },
              ]}
              value={str(config.hive) || 'HKLM'}
              onChange={(v) => set('hive', v ?? 'HKLM')}
              allowDeselect={false}
              error={err('hive')}
            />
            <Select
              label="Tipo"
              data={['String', 'ExpandString', 'DWord', 'QWord', 'MultiString'].map((k) => ({ value: k, label: k === 'MultiString' ? 'MultiString (uma linha por item)' : k }))}
              value={str(config.kind) || 'String'}
              onChange={(v) => set('kind', v ?? 'String')}
              allowDeselect={false}
              error={err('kind')}
            />
          </Group>
          <TextInput label="Chave" placeholder="SOFTWARE\Empresa\Aplicativo" value={str(config.path)} onChange={(e) => set('path', e.currentTarget.value)} error={err('path')} />
          <TextInput label="Nome do valor" value={str(config.name)} onChange={(e) => set('name', e.currentTarget.value)} error={err('name')} />
          {config.kind === 'MultiString' ? (
            <Textarea label="Valor" autosize minRows={2} value={str(config.value)} onChange={(e) => set('value', e.currentTarget.value)} error={err('value')} />
          ) : (
            <TextInput label="Valor" value={str(config.value)} onChange={(e) => set('value', e.currentTarget.value)} error={err('value')} />
          )}
          <Switch
            label="Apagar o valor quando a configuração sair das políticas"
            checked={config.removeOnRevoke !== false}
            onChange={(e) => set('removeOnRevoke', e.currentTarget.checked)}
          />
        </Stack>
      );
    case 'browser':
      return (
        <Stack gap="sm">
          <Checkbox.Group label="Navegadores" value={Array.isArray(config.browsers) ? (config.browsers as string[]) : []} onChange={(v) => set('browsers', v)} error={err('browsers')}>
            <Group mt={4}>
              <Checkbox value="edge" label="Microsoft Edge" />
              <Checkbox value="chrome" label="Google Chrome" />
            </Group>
          </Checkbox.Group>
          <TextInput label="Página inicial" placeholder="https:// (opcional)" value={str(config.homepage)} onChange={(e) => set('homepage', e.currentTarget.value)} error={err('homepage')} />
          <Textarea
            label="Sites bloqueados"
            description="Um por linha, no formato de filtro do navegador (ex.: facebook.com, *.jogos.com)"
            autosize
            minRows={2}
            value={Array.isArray(config.blockedUrls) ? (config.blockedUrls as string[]).join('\n') : ''}
            onChange={(e) => set('blockedUrls', e.currentTarget.value.split('\n'))}
            error={err('blockedUrls')}
          />
          <Switch
            label="Desligar o gerenciador de senhas do navegador"
            checked={config.disablePasswordManager === true}
            onChange={(e) => set('disablePasswordManager', e.currentTarget.checked)}
          />
        </Stack>
      );
    default:
      return <SettingFieldsMore type={type} config={config} errors={errors} onChange={onChange} />;
  }
}

interface ImageFieldProps {
  clientId: number | null;
  global: boolean;
  fileId: number | null;
  fileName?: string;
  error?: string;
  onChange: (fileId: number) => void;
}

/** Envia a imagem (PNG ou JPEG, até 10 MB) para o cliente da política e mostra a prévia. */
function ImageField({ clientId, global, fileId, fileName, error, onChange }: ImageFieldProps) {
  const ready = clientId !== null || global;
  const [name, setName] = useState(fileName);
  const upload = useMutation({
    mutationFn: (file: File) => {
      if (!ready) throw new Error('Escolha o cliente antes de enviar a imagem');
      return configPoliciesApi.upload(global ? null : clientId, file);
    },
    onSuccess: (f) => {
      setName(f.fileName);
      onChange(f.id);
    },
  });
  return (
    <Stack gap={6}>
      <Group gap="sm" align="center">
        <FileButton onChange={(f) => f && upload.mutate(f)} accept="image/png,image/jpeg">
          {(props) => (
            <Button {...props} variant="light" leftSection={<IconPhotoUp size={16} />} loading={upload.isPending} disabled={!ready}>
              {fileId ? 'Trocar imagem' : 'Enviar imagem'}
            </Button>
          )}
        </FileButton>
        <Text size="sm" c={fileId ? undefined : 'dimmed'}>
          {fileId ? (name ?? 'Imagem enviada') : ready ? 'PNG ou JPEG, até 10 MB' : 'Escolha o cliente antes'}
        </Text>
      </Group>
      {fileId && <Image src={configPoliciesApi.fileUrl(fileId)} alt="Prévia da imagem" h={120} w="auto" fit="contain" radius="sm" />}
      {error && (
        <Text size="xs" c="red">
          {error}
        </Text>
      )}
    </Stack>
  );
}
