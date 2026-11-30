# ADR-029: Políticas de configuração por cliente (como GPO)

- Status: aceito
- Data: 2026-11-30

## Contexto
- Pedido: em Políticas, criar políticas por cliente como uma GPO do Windows Server, podendo forçar um papel de parede, e escolher
  as máquinas ou os setores que recebem cada política; fazer o levantamento das possibilidades de gestão.
- As "Políticas" existentes são as de monitoramento herdadas do Tactical (checks, tarefas e regras de atualização) e são atribuídas
  por cliente, site e agente com herança global → cliente → site → agente. Elas não configuram a máquina.
- Boa parte dos clientes não tem domínio do AD: a GPO de verdade não está disponível, e o Intune pede licença e enrolamento.
- O EYES já executa scripts como SYSTEM (`runscriptfull`) em qualquer versão, e o servidor já usa scripts embutidos pelo mesmo caminho
  (programas da inicialização, renomear computador).

## Decisão
1. **Tipo novo de política, separado das de monitoramento**: tabela `config_policies`, aba "Configuração (GPO)" em Políticas. Cada
   política **pertence a um cliente** (escopo por cliente do usuário vale para ela) e tem alvo **todas as máquinas do cliente** ou
   **setores e máquinas escolhidos**, mais **exceções** (máquinas que nunca recebem) e **tipo de máquina** (estações, servidores ou
   ambos). Setores e máquinas têm de ser do cliente da política.
2. **Catálogo declarativo de configurações** (JSON em `config_policies.Settings`, validado e normalizado no servidor). Primeira versão,
   só Windows: papel de parede, tela de bloqueio, bloqueio por inatividade, aviso antes do logon, armazenamento USB (bloquear ou
   somente leitura), restrições do usuário (Painel de Controle, Executar, Prompt, Regedit, Gerenciador de Tarefas), firewall ligado,
   Defender ativo, execução automática desligada, senha das contas locais, energia, fuso horário, atalho de site na área de trabalho
   pública, valor de registro (HKLM ou HKCU de todos os usuários) e Edge/Chrome (página inicial, sites bloqueados, gerenciador de
   senhas).
3. **Conflito por prioridade**: cada configuração tem uma chave do que controla na máquina (o tipo; no atalho, o nome; no registro,
   raiz + chave + valor). Quando duas políticas definem a mesma chave na mesma máquina vale a de **maior prioridade** (empate: a mais
   nova); a outra aparece como "sobreposta" na situação da máquina.
4. **Aplicação pelo servidor** (`ConfigPolicyReconciler`): a cada 30 s calcula o plano de cada máquina Windows (o que aplicar, com o
   arquivo resolvido, e o que desfazer) e, para as **online**, envia o script embutido `win-politicas.ps1` por `runscriptfull` como
   SYSTEM. Envia quando o estado desejado muda, quando pedem "Aplicar agora" e **a cada 90 minutos** (desfaz mudanças feitas à mão,
   como o intervalo da GPO). Falhas esperam 5, 10, 20... até 120 minutos. Máquina offline recebe quando volta. Cada máquina é
   **reservada no banco** antes do envio (`agent_config_states.LeaseUntil`): as duas réplicas da API não repetem o trabalho.
5. **Script idempotente e reversível**: cada tipo tem `Set-<tipo>` e `Undo-<tipo>`; só altera o que está diferente e relata por
   configuração `ok`, `applied`, `removed`, `error` ou `unsupported`. O servidor guarda o que foi aplicado (`Applied`) e, quando a
   configuração sai das políticas (política excluída, desativada, máquina fora do alvo ou que mudou de cliente), manda desfazer.
   Configurações de verificação (firewall, Defender, energia, fuso, senha) não são desfeitas: deixam de ser conferidas.
6. **Configurações de usuário em todos os perfis**: o script grava no HKCU de cada perfil da máquina (carregado ou não, com
   `reg load`) e no perfil padrão, para que usuários novos já nasçam com a configuração. Usa as chaves de política (`...\Policies\...`)
   que o Windows trata como GPO, para que o usuário não consiga trocar.
7. **Papel de parede e tela de bloqueio por arquivo enviado ao console** (`config_policy_files`, PNG ou JPEG até 10 MB, guardado no
   banco). A máquina baixa por `GET /api/policy-files/{token}` (sem login, token aleatório de 48 caracteres) a partir de
   `App:PublicUrl`, confere o SHA-256 e só baixa de novo quando a imagem muda. Sessões abertas recebem o papel de parede na hora por
   uma tarefa agendada de uso único para o grupo Usuários.
8. **Situação por máquina e por configuração** na política (aba Máquinas), na lista (em dia, pendentes, parciais, com erro) e na aba
   "Políticas (GPO)" do agente, com "Aplicar agora" nos dois lugares.

## Consequências
- Sem versão nova do EYES: funciona em todos os agentes Windows. O script roda a cada 90 minutos em cada máquina com política (leve:
  só lê o registro quando nada mudou).
- Restrições do usuário valem também para os administradores locais (como a GPO sem filtro de segurança). Filtro por usuário ou
  grupo fica para depois.
- A página inicial do Edge e do Chrome só é aceita em máquina no domínio, no Entra ID ou gerenciada na nuvem do navegador; o script
  avisa nesses casos. Tela de bloqueio não funciona no Windows Home (aparece como não suportada).
- "Valor do registro" grava como SYSTEM o que o técnico pedir: exige `policies.manage`, como os scripts.
- As regras de atualização do Windows continuam nas políticas de monitoramento; não há configuração de Windows Update aqui para
  não haver duas fontes.
- Linux e macOS no alvo aparecem como "Só Windows". O levantamento das próximas configurações e dos equivalentes em macOS e Linux está
  em `docs/politicas-de-configuracao.md`.
