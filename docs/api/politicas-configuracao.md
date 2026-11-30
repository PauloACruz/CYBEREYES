# Politicas de configuracao (como GPO)

Decisoes: `docs/adrs/ADR-029-politicas-de-configuracao.md` e `docs/adrs/ADR-030-politicas-usuario-contas-ameacas.md`. Levantamento:
`docs/politicas-de-configuracao.md`.

| Metodo | Rota | Permissao | Corpo | Resposta |
|---|---|---|---|---|
| GET | `/api/config-policies?clientId=` | agents.view | | 200 `ConfigPolicySummary[]` |
| GET | `/api/config-policies/options?clientId=` | agents.view | | 200 `{ sites, agents }` do cliente (sem cliente: todas as maquinas, so para quem ve todos os clientes; senao 403) |
| GET | `/api/config-policies/compliance?clientId=` | agents.view | | 200 `{ clients: [resumo por cliente], machines: [ConfigMachine do cliente] }` |
| GET | `/api/config-policies/compliance.csv?clientId=` | agents.view | | CSV (UTF-8 com BOM, `;`), uma linha por configuracao |
| POST | `/api/config-policies/{id}/clone` | policies.manage | `{ clientId (nulo = global), name }` | 201 `ConfigPolicyDetail` (no modo auditar) |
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

`SaveConfigPolicyRequest`: `{ clientId (nulo = global), name, description, enabled, mode: "audit" | "enforce" (padrao audit), priority
(0-1000), target: "all" | "selection", machineType: "all" | "workstation" | "server", osFilter: "all" | "windows10" | "windows11" |
"server", chassis: "all" | "laptop" | "desktop", siteIds, agentIds, exceptions: [{ agentId, until (yyyy-MM-dd, opcional), reason }],
userFilter: { mode: "all" | "include" | "exclude", accounts, excludeAdmins }, window: { days (0 = domingo), start, end (HH:mm) } | null,
alertOnFailure, settings: [{ id?, type, config }] }`.
O cliente nao muda numa edicao (use clonar). Politica global so com `target = "all"` e so para quem ve todos os clientes. Com
`target = "selection"` e preciso ao menos um setor ou uma maquina; setores, maquinas, exceções e imagens tem de ser do cliente. Erros de
configuracao voltam como `settings[i].<campo>`.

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
| `networkdrive` (varios) | `{ letter (D-Z), path, label? }`, path no formato \\\\servidor\\pasta — sessao do usuario |
| `printer` (varios) | `{ kind: shared, path, isDefault }` ou `{ kind: ip, name, address, driver, isDefault }` |
| `regional` | `{ language?, keyboard? (ex.: 0416:00010416), format?, geoId? }` — sessao do usuario |
| `browseritems` | `{ browsers, folder, bookmarks: [{ name, url }], forcedExtensions: [id], blockedExtensions: [id ou *] }` |
| `windowsfeatures` | `{ widgets, copilot, gameBar, suggestions, webSearch }` |
| `desktopicons` | `{ computer, userFiles, network, controlPanel, recycleBin: show \| hide \| null }` |
| `supportaccount` (varios) | `{ name, fullName?, password (so ao criar ou trocar), admin, hidden, revoke: disable \| delete }`; a resposta traz `hasPassword` e `passwordChangedAt`, nunca a senha |
| `localadmins` | `{ mode: add \| enforce, members: [] }` |
| `builtinaccounts` | `{ disableGuest, renameAdministrator?, disableAdministrator }` |
| `microsoftaccount` | `{ mode: noadd \| block }` |
| `logonscreen` | `{ requireCtrlAltDel, hideLastUser }` |
| `uac` | `{ level: default \| always }` |
| `screensaver` | `{ minutes }` |
| `defenderadvanced` | `{ controlledFolders, networkProtection: off \| audit \| on, asrMode: off \| audit \| block, asrGroups: [standard, office, scripts, usb, ransomware], scanDay? (0 = todo dia, 1-7 = domingo a sabado), scanHour, scanType: quick \| full, exclusions: [] }` |
| `smartscreen` | `{ level: warn \| block, edge }` |
| `officemacros` | `{ blockInternet, level: default \| signed \| none }` |
| `blockedapps` | `{ names: [arquivo.exe] }` |
| `powershellv2` | `{}` |

Na mesma maquina, a mesma configuracao (o tipo; no atalho, o nome; no registro, raiz + chave + valor) vale da politica de maior
prioridade; empate: a mais nova.

## Situacao
- `ConfigMachine`: `{ agentId, hostname, siteId, siteName, monitoringType, plat, online, status, lastAppliedAt, lastAttemptAt, error,
  settings: [{ key, type, status, message, policyId, policyName }] }`.
- `status` da maquina: `ok`, `noncompliant` (modo auditar: algo fora do padrao), `partial` (alguma configuracao com erro ou nao
  suportada), `error` (o script nao relatou), `pending` (mudanca esperando a vez ou a maquina voltar), `none`, `unsupported` (nao e
  Windows), `excepted` (exceção vigente; `exception` traz o prazo e o motivo).
- `status` da configuracao: `ok` (ja estava certa), `applied`, `removed`, `error`, `unsupported`, `pending`, `overridden`,
  `noncompliant`, `notapplicable` (filtro de equipamento), `waiting` (janela de horario fechada).
- `ConfigPolicySummary.machines`: `{ total, ok, pending, partial, error, offline, unsupported, noncompliant, excepted }`.
- Alerta (`alertOnFailure`): tipo `config_policy` no agente, aberto com erro ou fora do padrao e resolvido quando volta.

## Aplicacao
Servico `ConfigPolicyReconciler` a cada 30 s (antecipado ao salvar e em "Aplicar agora"): maquinas Windows online com estado
desejado diferente do aplicado, pedido de aplicar ou 90 minutos desde a ultima aplicacao recebem `runscriptfull` (PowerShell, SYSTEM,
300 s) com o script `win-politicas.ps1` e o plano `{ apply, remove }` em base64. Resultado na linha `JSONB64:` do stdout. Falha:
nova tentativa depois de 5, 10, 20... ate 120 minutos. A senha da conta de suporte vai em `env_vars` (`CYBEREYES_SEGREDO_n`, base64),
fora do codigo. Auditoria: `config-policy.create`, `.update`, `.delete`, `.apply`, `.clone`.
