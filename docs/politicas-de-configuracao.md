# Políticas de configuração (GPO do Cybereyes): levantamento

Decisões em `docs/adrs/ADR-029-politicas-de-configuracao.md` e `docs/adrs/ADR-030-politicas-usuario-contas-ameacas.md`; contrato em
`docs/api/politicas-configuracao.md`.

## Como a política é aplicada
- **Por cliente**: a política pertence a um cliente e vale para todas as máquinas dele, ou só para os **setores** e as **máquinas**
  escolhidos. **Exceções** tiram máquinas do alvo; o **tipo de máquina** limita a estações ou servidores.
- **Conflito**: na mesma configuração vale a política de maior prioridade; a outra aparece como "sobreposta".
- **Aplicação contínua**: assim que a política é salva (máquinas online), a cada 90 minutos (corrige mudanças manuais) e em
  "Aplicar agora". Máquina offline recebe quando volta. Saiu da política (excluída, desativada, fora do alvo): o que dá para desfazer
  é desfeito.
- **Usuários**: o que é de usuário vale para todos os perfis da máquina e para os perfis criados depois.
- **Situação**: por máquina e por configuração (em dia, aplicada, pendente, parcial, erro, não suportada, sobreposta).

## Disponível nesta versão (Windows)
| Área | Configuração | Como o Windows aplica |
|---|---|---|
| Aparência | Papel de parede forçado (preencher, ajustar, estender, centralizar, lado a lado, abranger) | Política `Wallpaper` em cada HKCU + PersonalizationCSP |
| Aparência | Tela de bloqueio fixa | PersonalizationCSP + `LockScreenImage` (Pro, Enterprise, Education) |
| Segurança | Bloqueio por inatividade | `InactivityTimeoutSecs` |
| Segurança | Aviso antes do logon | `legalnoticecaption` / `legalnoticetext` |
| Segurança | Armazenamento USB bloqueado ou somente leitura | `RemovableStorageDevices` (Deny_All / Deny_Write) |
| Segurança | Restrições do usuário: Painel de Controle e Configurações, Executar, Prompt, Regedit, Gerenciador de Tarefas | Políticas do Explorer e do System em cada HKCU |
| Segurança | Firewall ligado nos três perfis | `Set-NetFirewallProfile` |
| Segurança | Defender em tempo real e bloqueio de PUA | `Set-MpPreference` |
| Segurança | Execução automática desligada | `NoDriveTypeAutoRun` / `NoAutorun` |
| Segurança | Senha das contas locais (tamanho, validade, bloqueio) | `net accounts` |
| Sistema | Energia (monitor, suspensão na tomada e na bateria, hibernação) | `powercfg` |
| Sistema | Fuso horário | `Set-TimeZone` |
| Sistema | Atalho de site na área de trabalho de todos | `.url` em `C:\Users\Public\Desktop` |
| Sistema | Valor do registro (HKLM ou HKCU de todos), String, ExpandString, DWORD, QWORD, MultiString | Registro, com opção de apagar ao sair |
| Navegadores | Edge e Chrome: página inicial, sites bloqueados, gerenciador de senhas | `HKLM\SOFTWARE\Policies\Microsoft\Edge` e `...\Google\Chrome` |

## Lote 2 (ADR-030)
- **Usuário** (sessão de quem entra, por tarefa de logon): unidades de rede, impressoras e impressora padrão, idioma, teclado e formato,
  favoritos e extensões do Edge e do Chrome, recursos do Windows desligados (widgets, Copilot, Game Bar, sugestões, pesquisa na web),
  ícones da área de trabalho.
- **Contas e acesso**: conta de suporte com senha fixa (no cofre; troca aplicada sozinha), administradores locais, Convidado e
  Administrador interno, contas Microsoft, Ctrl+Alt+Del e último usuário escondido, UAC, proteção de tela com senha.
- **Proteção contra ameaças**: Defender avançado (pastas protegidas, proteção de rede, regras ASR, verificação agendada, exclusões),
  SmartScreen, macros do Office, programas proibidos, PowerShell 2.0 removido.
- **Recursos da política**: modo só auditar (padrão de política nova), política global e clonar para outro cliente, filtros de sistema,
  equipamento e usuários, exceção com data e motivo, janela de horário, alerta e relatório de conformidade com CSV.

## Possibilidades de gestão levantadas (próximas fases)
Todas cabem no mesmo mecanismo (tipo novo no catálogo + `Set-`/`Undo-` no script), salvo onde indicado.

### Aparência e experiência
- Proteção de tela com senha e tempo (políticas de `Control Panel\Desktop` no HKCU).
- Tema claro ou escuro, cor de destaque; bloquear troca de tema.
- Desligar widgets, notícias, Copilot, dicas e sugestões do Windows; esconder a pesquisa na barra de tarefas.
- Layout do Menu Iniciar e da barra de tarefas (XML de layout; completo só no Enterprise e Education).

### Segurança e conformidade
- UAC no nível padrão ou "sempre notificar" (`ConsentPromptBehaviorAdmin`, `EnableLUA`).
- **BitLocker obrigatório** com a chave de recuperação guardada no Cybereyes (cmdlets do BitLocker; Pro em diante).
- **Senha do administrador local rotativa** (estilo LAPS) com cofre no console.
- Membros do grupo Administradores: garantir contas, remover as não autorizadas.
- Desativar a conta Convidado, renomear a conta Administrador, esconder o último usuário no logon.
- Endurecimento: SMBv1, LLMNR, NetBIOS e NTLMv1 desligados; NLA obrigatório no RDP; RDP permitido ou bloqueado.
- Bloquear programas por nome (`DisallowRun`, qualquer edição) ou por regra (AppLocker/WDAC, Enterprise).
- Bloquear a Microsoft Store e o login com conta Microsoft.
- Defender avançado: exclusões, verificação agendada, Acesso Controlado a Pastas (anti-ransomware), regras ASR.
- Firewall com regras específicas (abrir porta, bloquear programa).
- Auditoria de logon e de uso de privilégio (`auditpol`).

### Software e atualizações
- Software obrigatório (winget/Chocolatey, que o EYES já usa) e proibido (desinstalar ao detectar).
- Versão mínima de um programa (alerta ou atualização).
- Windows Update: hoje fica nas regras de atualização das políticas de monitoramento. Trazer para cá exige escolher uma fonte só.
- Atualização automática do Office, do Edge e do Chrome; canal do Office.

### Rede e periféricos (precisam rodar na sessão do usuário: tarefa de logon)
- Unidades de rede mapeadas por usuário.
- Impressoras (driver e fila) por máquina ou por usuário.
- Perfis de Wi-Fi com a senha no cofre do console.
- Proxy (WinHTTP e do usuário), DNS, conexão VPN (`Add-VpnConnection`).
- Entradas no arquivo hosts.

### Sistema
- Scripts de inicialização e de logon da biblioteca de scripts (como os scripts da GPO).
- Serviços: tipo de inicialização e estado (ex.: Spooler desligado em servidores).
- Tarefas agendadas, variáveis de ambiente.
- Copiar arquivos para a máquina (configuração, modelo, certificado) e instalar certificados raiz ou intermediários.
- Idioma, região e teclado; servidor de hora (NTP).
- Office: bloquear macros da internet, OneDrive com mover pastas conhecidas (precisa do id do tenant).

### Navegadores
- Extensões obrigatórias e bloqueadas, buscador padrão, navegação anônima desligada, tipos de download bloqueados.

### macOS e Linux
- macOS: `defaults write` e `osascript` (papel de parede, protetor de tela), `profiles` para perfis `.mobileconfig` (limitado sem
  MDM nas versões novas), firewall de aplicativos (`socketfilterfw`).
- Linux (GNOME): `gsettings`/`dconf` com bloqueio de chave (papel de parede, bloqueio de tela, USB), `ufw`, `sudoers`.

### Gestão das políticas
- Política global (para todos os clientes) e clonar política para outro cliente.
- Modo **auditar sem aplicar**: só mostra quem está fora de conformidade.
- Filtro de alvo por usuário ou grupo (o "filtro de segurança" da GPO), por versão do Windows, por notebook ou desktop, por tag.
- Exceção temporária (até uma data) e janela de aplicação (fora do expediente).
- Histórico de versões da política com o que mudou (a revisão já é contada).
- Alerta quando uma máquina fica fora de conformidade e relatório de conformidade por cliente.
- Ferramentas no MCP e no assistente de IA para consultar e aplicar políticas.
