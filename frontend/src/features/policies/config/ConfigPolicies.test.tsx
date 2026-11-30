import { screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it } from 'vitest';
import type { ConfigMachine, ConfigPolicyDetail, ConfigPolicySummary, SaveConfigPolicyRequest } from '../../../api/types';
import { json, makeMe, mockFetch, renderApp } from '../../../test/utils';

const me = () => json(makeMe({ permissions: ['agents.view', 'policies.manage'] }));
const clients = () =>
  json([
    { id: 3, name: 'Clínica Central', agentCount: 2, sites: [{ id: 30, clientId: 3, name: 'Recepção', agentCount: 1 }] },
    { id: 4, name: 'Escritório Norte', agentCount: 0, sites: [] },
  ]);
const options = () =>
  json({
    sites: [
      { id: 30, name: 'Recepção' },
      { id: 31, name: 'Financeiro' },
    ],
    agents: [
      { id: 7, hostname: 'PC-RECEPCAO', siteId: 30, siteName: 'Recepção', plat: 'windows', monitoringType: 'workstation', online: true },
      { id: 8, hostname: 'PC-FINANCEIRO', siteId: 31, siteName: 'Financeiro', plat: 'windows', monitoringType: 'workstation', online: false },
    ],
  });

function body(init?: RequestInit): unknown {
  return JSON.parse(init?.body as string);
}

function detail(overrides: Partial<ConfigPolicyDetail> = {}): ConfigPolicyDetail {
  return {
    id: 12,
    clientId: 3,
    clientName: 'Clínica Central',
    name: 'Padrão da clínica',
    description: '',
    enabled: true,
    mode: 'enforce',
    priority: 0,
    target: 'selection',
    machineType: 'all',
    osFilter: 'all',
    chassis: 'all',
    siteIds: [30],
    agentIds: [],
    exceptions: [],
    userFilter: { mode: 'all', accounts: [], excludeAdmins: false },
    window: null,
    alertOnFailure: false,
    settings: [{ id: 'a1', type: 'wallpaper', config: { fileId: 5, style: 'fill' } }],
    files: [{ id: 5, fileName: 'logo.png', contentType: 'image/png', size: 68 }],
    revision: 1,
    createdAt: '2026-11-30T12:00:00Z',
    updatedAt: '2026-11-30T12:00:00Z',
    updatedBy: 'Maria Silva',
    ...overrides,
  };
}

describe('políticas de configuração', () => {
  it('lista as políticas com o alvo, as configurações e a situação das máquinas', async () => {
    const summary: ConfigPolicySummary = {
      id: 12,
      clientId: 3,
      clientName: 'Clínica Central',
      name: 'Padrão da clínica',
      description: 'Papel de parede e USB',
      enabled: true,
      mode: 'audit',
      priority: 5,
      target: 'selection',
      machineType: 'workstation',
      osFilter: 'all',
      chassis: 'all',
      siteCount: 1,
      agentCount: 2,
      exceptionCount: 1,
      hasWindow: false,
      hasUserFilter: false,
      alertOnFailure: false,
      settingTypes: ['wallpaper', 'usbstorage'],
      machines: { total: 4, ok: 1, pending: 1, partial: 0, error: 1, offline: 1, unsupported: 0, noncompliant: 1, excepted: 0 },
      updatedAt: '2026-11-30T12:00:00Z',
      updatedBy: 'Maria Silva',
    };
    mockFetch({ 'GET /api/auth/me': me, 'GET /api/clients': clients, 'GET /api/config-policies': () => json([summary]) });
    renderApp('/politicas/configuracao');

    expect(await screen.findByRole('link', { name: 'Padrão da clínica' })).toHaveAttribute('href', '/politicas/configuracao/12');
    expect(screen.getByText('1 setor(es) e 2 máquina(s) (estações), 1 exceção(ões)')).toBeInTheDocument();
    expect(screen.getByText('Só auditar')).toBeInTheDocument();
    expect(screen.getByText('1 fora do padrão')).toBeInTheDocument();
    expect(screen.getByText('Papel de parede')).toBeInTheDocument();
    expect(screen.getByText('Armazenamento USB')).toBeInTheDocument();
    expect(screen.getByText('1 em dia')).toBeInTheDocument();
    expect(screen.getByText('1 com erro')).toBeInTheDocument();
    expect(screen.getByRole('tab', { name: 'Configuração (GPO)' })).toHaveAttribute('aria-selected', 'true');
    expect(screen.getByRole('link', { name: 'Nova política de configuração' })).toHaveAttribute('href', '/politicas/configuracao/nova');
  });

  it('cria a política com o papel de parede enviado e o alvo em um setor', async () => {
    let saved: SaveConfigPolicyRequest | undefined;
    let uploaded: FormData | undefined;
    mockFetch({
      'GET /api/auth/me': me,
      'GET /api/clients': clients,
      'GET /api/config-policies/options': options,
      'POST /api/config-policies/files': (init) => {
        uploaded = init?.body as FormData;
        return json({ id: 5, fileName: 'logo.png', contentType: 'image/png', size: 68 }, 201);
      },
      'GET /api/config-policies/files/5': () => new Response(new Blob([new Uint8Array([137, 80, 78, 71])]), { headers: { 'Content-Type': 'image/png' } }),
      'POST /api/config-policies': (init) => {
        saved = body(init) as SaveConfigPolicyRequest;
        return json(detail({ name: saved.name }), 201);
      },
      'GET /api/config-policies/12': () => json(detail()),
      'GET /api/config-policies/12/machines': () => json([]),
    });
    const { router } = renderApp('/politicas/configuracao/nova');
    const user = userEvent.setup();

    await user.click(await screen.findByRole('combobox', { name: 'Cliente' }));
    await user.click(await screen.findByRole('option', { name: 'Clínica Central', hidden: true }));
    await user.click(screen.getByRole('textbox', { name: 'Nome' }));
    await user.paste('Padrão da clínica');
    await user.click(screen.getByRole('radio', { name: 'Setores e máquinas escolhidos' }));
    await user.click(screen.getByRole('combobox', { name: 'Setores' }));
    await user.click(await screen.findByRole('option', { name: 'Recepção', hidden: true }));

    await user.click(screen.getByRole('button', { name: 'Adicionar configuração' }));
    await user.click(await screen.findByRole('menuitem', { name: 'Papel de parede', hidden: true }));
    const input = document.querySelector('input[type="file"]') as HTMLInputElement;
    await user.upload(input, new File([new Uint8Array([137, 80, 78, 71])], 'logo.png', { type: 'image/png' }));
    expect(await screen.findByText('logo.png')).toBeInTheDocument();
    expect(uploaded?.get('clientId')).toBe('3');

    await user.click(screen.getByRole('button', { name: 'Criar política' }));
    await waitFor(() => expect(router.state.location.pathname).toBe('/politicas/configuracao/12'));
    expect(saved).toMatchObject({
      clientId: 3,
      mode: 'audit',
      name: 'Padrão da clínica',
      target: 'selection',
      siteIds: [30],
      agentIds: [],
      settings: [{ type: 'wallpaper', config: { fileId: 5, style: 'fill' } }],
    });
  });

  it('mostra o erro do servidor no campo da configuração e a situação de cada máquina', async () => {
    const machines: ConfigMachine[] = [
      {
        agentId: 7,
        hostname: 'PC-RECEPCAO',
        clientId: 3,
        clientName: 'Clínica Central',
        siteId: 30,
        siteName: 'Recepção',
        monitoringType: 'workstation',
        plat: 'windows',
        online: true,
        status: 'partial',
        lastAppliedAt: '2026-11-30T12:05:00Z',
        lastAttemptAt: '2026-11-30T12:05:00Z',
        error: null,
        exception: null,
        settings: [
          { key: 'wallpaper', type: 'wallpaper', status: 'applied', message: null, policyId: 12, policyName: 'Padrão da clínica' },
          { key: 'lockscreen', type: 'lockscreen', status: 'unsupported', message: 'O Windows Home não aceita.', policyId: 12, policyName: 'Padrão da clínica' },
        ],
      },
    ];
    mockFetch({
      'GET /api/auth/me': me,
      'GET /api/config-policies/options': options,
      'GET /api/config-policies/12': () =>
        json(detail({ settings: [{ id: 'a1', type: 'shortcut', config: { name: 'Portal', url: 'https://portal.exemplo.com' } }], files: [] })),
      'GET /api/config-policies/12/machines': () => json(machines),
      'PUT /api/config-policies/12': () =>
        new Response(
          JSON.stringify({ status: 400, code: 'VALIDATION', title: 'Dados inválidos', errors: { 'settings[0].url': ['Endereco invalido: use http:// ou https://'] } }),
          { status: 400, headers: { 'Content-Type': 'application/problem+json' } },
        ),
      'POST /api/config-policies/12/apply': () => json({ machines: 1 }),
    });
    renderApp('/politicas/configuracao/12');
    const user = userEvent.setup();

    const url = await screen.findByRole('textbox', { name: 'Endereço' });
    await user.clear(url);
    await user.type(url, 'portal.exemplo.com');
    await user.click(screen.getByRole('button', { name: 'Salvar' }));
    expect(await screen.findByText('Endereco invalido: use http:// ou https://')).toBeInTheDocument();

    await user.click(screen.getByRole('button', { name: 'Aplicar agora' }));
    expect(await screen.findByText('Aplicação pedida em 1 máquina(s); as online recebem em instantes.')).toBeInTheDocument();

    await user.click(screen.getByRole('tab', { name: /Máquinas/ }));
    const row = (await screen.findByRole('link', { name: 'PC-RECEPCAO' })).closest('tr')!;
    expect(within(row).getByText('Parcial')).toBeInTheDocument();
    expect(within(row).getByText('Papel de parede')).toBeInTheDocument();
    expect(within(row).getByText('Tela de bloqueio')).toBeInTheDocument();
  });

  it('nova política nasce em só auditar, e a conta de suporte não mostra a senha guardada', async () => {
    mockFetch({
      'GET /api/auth/me': me,
      'GET /api/clients': clients,
      'GET /api/config-policies/options': options,
      'GET /api/config-policies/12': () =>
        json(
          detail({
            mode: 'audit',
            settings: [
              {
                id: 'a1',
                type: 'supportaccount',
                config: { name: 'suporte', fullName: 'Suporte TI', admin: true, hidden: true, revoke: 'disable', hasPassword: true, passwordChangedAt: '2026-11-30T12:00:00Z' },
              },
            ],
            files: [],
          }),
        ),
      'GET /api/config-policies/12/machines': () => json([]),
    });
    renderApp('/politicas/configuracao/12');

    expect(await screen.findByRole('radio', { name: 'Só auditar' })).toBeChecked();
    expect(screen.getByRole('button', { name: 'Conferir agora' })).toBeInTheDocument();
    expect(screen.getByLabelText('Nova senha')).toHaveValue('');
    expect(screen.getByText(/em branco mantém/)).toBeInTheDocument();
  });

  it('mostra a conformidade por cliente e as máquinas do cliente escolhido', async () => {
    mockFetch({
      'GET /api/auth/me': me,
      'GET /api/clients': clients,
      'GET /api/config-policies/compliance': (_init, url) =>
        json({
          clients: [{ clientId: 3, clientName: 'Clínica Central', total: 4, ok: 3, noncompliant: 1, partial: 0, error: 0, pending: 0, offline: 1 }],
          machines:
            url.searchParams.get('clientId') === '3'
              ? [
                  {
                    agentId: 7,
                    hostname: 'PC-RECEPCAO',
                    clientId: 3,
                    clientName: 'Clínica Central',
                    siteId: 30,
                    siteName: 'Recepção',
                    monitoringType: 'workstation',
                    plat: 'windows',
                    online: true,
                    status: 'noncompliant',
                    lastAppliedAt: null,
                    lastAttemptAt: '2026-11-30T12:05:00Z',
                    error: null,
                    exception: null,
                    settings: [{ key: 'usbstorage', type: 'usbstorage', status: 'noncompliant', message: null, policyId: 12, policyName: 'Base' }],
                  },
                ]
              : [],
        }),
    });
    renderApp('/politicas/conformidade');
    const user = userEvent.setup();

    expect(await screen.findByText('75%')).toBeInTheDocument();
    expect(screen.getByText('1 fora do padrão')).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Exportar CSV' })).toHaveAttribute('href', '/api/config-policies/compliance.csv');
    await user.click(screen.getByRole('button', { name: 'Clínica Central' }));
    const row = (await screen.findByRole('link', { name: 'PC-RECEPCAO' })).closest('tr')!;
    expect(within(row).getByText('Fora do padrão')).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Exportar CSV' })).toHaveAttribute('href', '/api/config-policies/compliance.csv?clientId=3');
  });
});
