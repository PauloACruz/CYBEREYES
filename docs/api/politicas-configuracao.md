# Politicas de configuracao (como GPO)

Decisao: `docs/adrs/ADR-029-politicas-de-configuracao.md`. Levantamento: `docs/politicas-de-configuracao.md`.

| Metodo | Rota | Permissao | Corpo | Resposta |
|---|---|---|---|---|
| GET | `/api/config-policies?clientId=` | agents.view | | 200 `ConfigPolicySummary[]` |
| GET | `/api/config-policies/options?clientId=` | agents.view | | 200 `{ sites, agents }` do cliente |
| GET | `/api/config-policies/{id}` | agents.view | | 200 `ConfigPolicyDetail` |
| GET | `/api/config-policies/{id}/machines` | agents.view | | 200 `ConfigMachine[]` (maquinas no alvo) |
| POST | `/api/config-policies` | policies.manage | `SaveConfigPolicyRequest` | 201 `ConfigPolicyDetail` |
| PUT | `/api/config-policies/{id}` | policies.manage | `SaveConfigPolicyRequest` | 200 `ConfigPolicyDetail` |
| DELETE | `/api/config-policies/{id}` | policies.manage | | 204 (as configuracoes sao desfeitas nas maquinas) |
| POST | `/api/config-policies/{id}/apply` | policies.manage | | 200 `{ machines }` |
| POST | `/api/config-policies/files` | policies.manage | multipart `clientId`, `file` (PNG ou JPEG ate 10 MB) | 201 `{ id, fileName, contentType, size }` |
| GET | `/api/config-policies/files/{fileId}` | agents.view | | imagem (previa no console) |
| GET | `/api/agents/{id}/config-policies` | agents.view | | 200 `ConfigMachine` (tudo o que vale para o agente) |
| POST | `/api/agents/{id}/config-policies/apply` | policies.manage | | 202 (409 se nao for Windows) |
| GET | `/api/policy-files/{token}` | anonimo | | imagem (download pelo script na maquina) |

`SaveConfigPolicyRequest`: `{ clientId, name, description, enabled, priority (0-1000), target: "all" | "selection",
machineType: "all" | "workstation" | "server", siteIds, agentIds, excludedAgentIds, settings: [{ id?, type, config }] }`.
O cliente nao muda numa edicao. Com `target = "selection"` e preciso ao menos um setor ou uma maquina; setores, maquinas, exceções e
imagens tem de ser do cliente. Erros de configuracao voltam como `settings[i].<campo>`.

## Configuracoes (`type` e `config`)
| type | config |
|---|---|
| `wallpaper` | `{ fileId, style: fill \| fit \| stretch \| center \| tile \| span }` |
| `lockscreen` | `{ fileId }` |
| `inactivitylock` | `{ minutes: 1-999 }` |
| `logonmessage` | `{ title (1-100), text (1-2000) }` |
| `usbstorage` | `{ mode: block \| readonly }` |
| `userrestrictions` | `{ controlPanel, run, cmd, regedit, taskManager }` (ao menos um true) |
| `firewall`, `autorun` | `{}` |
| `defender` | `{ pua }` |
| `localpassword` | `{ minLength 0-14, maxAgeDays 0-999 (0 = nao expira), lockoutThreshold 0-999, lockoutMinutes 1-99999 }` |
| `power` | `{ monitorAcMinutes, monitorDcMinutes, sleepAcMinutes, sleepDcMinutes (0-999, 0 = nunca, null = nao mexe), disableHibernate }` |
| `timezone` | `{ id }` (id do Windows, ex.: `E. South America Standard Time`) |
| `shortcut` (varios) | `{ name, url (http/https) }` |
| `registry` (varios) | `{ hive: HKLM \| HKCU, path, name, kind: String \| ExpandString \| DWord \| QWord \| MultiString, value, removeOnRevoke }` |
| `browser` | `{ browsers: [edge, chrome], homepage?, blockedUrls: [], disablePasswordManager }` |

Na mesma maquina, a mesma configuracao (o tipo; no atalho, o nome; no registro, raiz + chave + valor) vale da politica de maior
prioridade; empate: a mais nova.

## Situacao
- `ConfigMachine`: `{ agentId, hostname, siteId, siteName, monitoringType, plat, online, status, lastAppliedAt, lastAttemptAt, error,
  settings: [{ key, type, status, message, policyId, policyName }] }`.
- `status` da maquina: `ok`, `partial` (alguma configuracao com erro ou nao suportada), `error` (o script nao relatou), `pending`
  (mudanca esperando a vez ou a maquina voltar), `none`, `unsupported` (nao e Windows).
- `status` da configuracao: `ok` (ja estava certa), `applied`, `removed`, `error`, `unsupported`, `pending`, `overridden`.
- `ConfigPolicySummary.machines`: `{ total, ok, pending, partial, error, offline, unsupported }`.

## Aplicacao
Servico `ConfigPolicyReconciler` a cada 30 s (antecipado ao salvar e em "Aplicar agora"): maquinas Windows online com estado
desejado diferente do aplicado, pedido de aplicar ou 90 minutos desde a ultima aplicacao recebem `runscriptfull` (PowerShell, SYSTEM,
300 s) com o script `win-politicas.ps1` e o plano `{ apply, remove }` em base64. Resultado na linha `JSONB64:` do stdout. Falha:
nova tentativa depois de 5, 10, 20... ate 120 minutos. Auditoria: `config-policy.create`, `.update`, `.delete`, `.apply`.
