# ADR-030: Políticas de configuração — usuário, contas e acesso, ameaças e recursos da política

- Status: aceito
- Data: 2026-11-30
- Complementa: ADR-029 (políticas de configuração por cliente)

## Contexto
- Pedido: criar as configurações de **usuário** (rodando na sessão de quem entra, por uma tarefa de logon), **contas e acesso** (com uma
  conta de suporte de senha fixa que, ao ser alterada, é aplicada sozinha), **proteção contra ameaças** e os **recursos da própria
  política** (modo só auditar, política global e cópia, filtros, exceção com data, janela de horário, alerta e relatório de
  conformidade). Também foi pedido para **não aplicar nada de imediato**.

## Decisão
1. **18 tipos novos** no catálogo (mesmo mecanismo do ADR-029: `Set-`/`Undo-` no `win-politicas.ps1`):
   - Usuário: unidade de rede, impressora (compartilhada para todos ou por IP com driver já instalado, e padrão), idioma, teclado e
     formato, favoritos e extensões do Edge e do Chrome, recursos do Windows desligados (widgets, Copilot, Game Bar, sugestões,
     pesquisa na web) e ícones da área de trabalho.
   - Contas e acesso: conta de suporte, administradores locais (garantir ou "só a lista"), contas internas (Convidado, renomear ou
     desativar o Administrador), contas Microsoft, tela de logon, UAC e proteção de tela com senha.
   - Ameaças: Defender avançado (pastas protegidas, proteção de rede, regras ASR por grupo, verificação agendada e exclusões), SmartScreen,
     macros do Office, programas proibidos e remoção do PowerShell 2.0.
2. **Sessão do usuário por tarefa de logon**: o script, como SYSTEM, grava `C:\ProgramData\Cybereyes\Politicas\sessao\sessao.json` e o
   `sessao.ps1` (pasta só gravável por SYSTEM e administradores) e registra a tarefa `Cybereyes-Sessao` (no logon, grupo Usuários, sem
   elevação). No logon, o script mapeia as unidades, aplica idioma, teclado e formato e define a impressora padrão com os direitos do
   usuário, desfaz as unidades que saíram e registra em `%LOCALAPPDATA%\Cybereyes\politicas-sessao.log`. Sem configuração de sessão,
   a tarefa e os arquivos saem.
3. **Conta de suporte com senha fixa**: a senha vai para o cofre do console (`Vault`, AES-GCM) e nunca volta para a tela. Cada troca
   gera uma versão nova, o que muda o estado desejado: as máquinas recebem a senha nova sozinhas. A senha chega ao script por **variável
   de ambiente** (`env_vars` do `runscriptfull`), fora do arquivo do script; a máquina guarda só a versão aplicada
   (`HKLM\SOFTWARE\Cybereyes\Politicas\ContaSuporte`). Sem a chave do cofre, a conta não pode ser salva. Ao sair da política, a conta
   é desativada ou apagada, como escolhido.
4. **Modo só auditar** por política: o script roda as mesmas funções sem gravar nada e relata `noncompliant` onde a máquina está
   diferente. **Política nova (e cópia) nasce em só auditar**; aplicar é uma escolha explícita. O que já estava aplicado continua
   valendo (e pode ser desfeito depois) quando a política passa a só auditar.
5. **Política global** (sem cliente): vale para as máquinas de todos os clientes; só quem vê todos os clientes a vê e cria. **Clonar**
   copia as configurações para outro cliente (ou para global), com as imagens, no modo só auditar e sem alvo específico.
6. **Filtros**: sistema (Windows 10, 11 ou Server, pelo texto do agente), equipamento (notebook ou desktop, conferido na máquina pelo
   gabinete e pela bateria; quando não bate, o que tinha sido aplicado é desfeito) e **usuários** (todos, só estas contas, todos exceto
   estas, sem administradores locais). O filtro de usuários vale para as configurações de perfil; os perfis que saem do filtro perdem o
   que tinham recebido.
7. **Exceção com data e motivo** (substitui a lista simples): vale até o fim do dia escolhido, no fuso do console; vencida, a máquina
   volta a receber a política sozinha.
8. **Janela de horário** por política (dias e início/fim, atravessando a meia-noite): fora dela nada muda — vale o que já estava aplicado
   e as configurações novas ficam "aguardando a janela".
9. **Alerta** opcional no agente (tipo `config_policy`) quando uma configuração falha ou fica fora do padrão; resolvido quando volta.
10. **Relatório de conformidade** (Políticas › Conformidade): resumo por cliente, máquinas do cliente escolhido e CSV com uma linha por
    configuração.

## Consequências
- Migração `Fase32PoliticasRecursos`: colunas novas em `config_policies`, cliente opcional (global) e exceções convertidas para o
  formato novo; políticas que já existiam continuam aplicando.
- A senha da conta de suporte passa pelo NATS dentro da mensagem do `runscriptfull` (como qualquer script) e fica no ambiente do
  processo do PowerShell enquanto ele roda.
- "Programas proibidos" bloqueia a abertura pelo Explorer e pelo Menu Iniciar, não por outros programas; o bloqueio completo exige
  AppLocker/WDAC (Enterprise).
- Impressora por IP exige o driver já instalado na máquina; impressora compartilhada usa a conexão global do Windows (aparece no
  próximo logon).
- Configurações de sessão no modo só auditar mostram se estão instaladas na máquina, não se valem para cada usuário.
