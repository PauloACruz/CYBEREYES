#Requires -Version 5.1
<#
    Teste do win-politicas.ps1 (configuracoes de usuario, contas e acesso, protecao contra ameacas, modo auditar e filtros) num Windows de
    verdade (CI windows-latest, como administrador). Roda tambem o script de sessao como o usuario do runner (unidade de rede e formato).
    Sai com 1 na primeira diferenca. Limpa o que criou no fim.
#>
$ErrorActionPreference = 'Stop'
$script = Join-Path $PSScriptRoot '..\..\src\Cybereyes.Api\Rmm\Actions\Scripts\win-politicas.ps1'
$eu = [Security.Principal.WindowsIdentity]::GetCurrent()
$sid = $eu.User.Value
$conta = $eu.Name
$hkcu = "Registry::HKEY_USERS\$sid"
$hklm = 'Registry::HKEY_LOCAL_MACHINE'
$sessao = Join-Path $env:ProgramData 'Cybereyes\Politicas\sessao'
$compartilhada = Join-Path $env:TEMP 'ce-compartilhada'
$culturaOriginal = (Get-Culture).Name

function Assert-Igual($esperado, $obtido, [string]$descricao) {
    if ($esperado -ne $obtido) { throw "$descricao`: esperado '$esperado', obtido '$obtido'" }
    Write-Output "ok - $descricao"
}

function Get-Valor([string]$caminho, [string]$nome) {
    if (-not (Test-Path -LiteralPath $caminho)) { return $null }
    return (Get-Item -LiteralPath $caminho).GetValue($nome, $null)
}

function Invoke-Politicas($plano) {
    $json = $plano | ConvertTo-Json -Depth 10 -Compress
    $b64 = [Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes($json))
    $corpo = (Get-Content -LiteralPath $script -Raw -Encoding UTF8).Replace('__ENTRADA__', $b64)
    $arquivo = Join-Path $env:TEMP ('ce-politicas-' + [guid]::NewGuid().ToString('N') + '.ps1')
    [IO.File]::WriteAllText($arquivo, $corpo, (New-Object Text.UTF8Encoding($true)))
    try {
        $saida = & powershell.exe -NoProfile -NonInteractive -ExecutionPolicy Bypass -File $arquivo
        $codigo = $LASTEXITCODE
    } finally {
        Remove-Item -LiteralPath $arquivo -Force
    }
    $linha = $saida | Where-Object { $_ -like 'JSONB64:*' } | Select-Object -Last 1
    if (-not $linha) { throw "sem a linha JSONB64 (codigo $codigo):`n$($saida -join "`n")" }
    $r = [Text.Encoding]::UTF8.GetString([Convert]::FromBase64String($linha.Substring(8))) | ConvertFrom-Json
    $mapa = @{}
    foreach ($x in @($r.results)) { $mapa[$x.key] = $x }
    [pscustomobject]@{ Codigo = $codigo; Resultados = $mapa; Saida = ($saida -join "`n") }
}

function Assert-Status($execucao, [string]$chave, [string[]]$esperados) {
    $r = $execucao.Resultados[$chave]
    if (-not $r) { throw "sem resultado para $chave`n$($execucao.Saida)" }
    if ($esperados -notcontains $r.status) { throw "$chave`: esperado '$($esperados -join ' ou ')', obtido '$($r.status)' ($($r.message))" }
    Write-Output "ok - $chave = $($r.status)"
}

function Item([string]$tipo, $config, [string]$chave = $tipo, [hashtable]$extra = @{}) {
    $i = @{ key = $chave; type = $tipo; config = $config }
    foreach ($k in $extra.Keys) { $i[$k] = $extra[$k] }
    return $i
}

New-Item -ItemType Directory -Path $compartilhada -Force | Out-Null
New-SmbShare -Name 'CeTeste' -Path $compartilhada -FullAccess 'Everyone' -ErrorAction SilentlyContinue | Out-Null
$env:CYBEREYES_SEGREDO_1 = [Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes('Senha-Forte-123!'))

$aplicar = @(
    (Item 'supportaccount' @{ name = 'cesuporte'; fullName = 'Suporte CI'; admin = $true; hidden = $true; revoke = 'delete'; passwordVersion = 'v1'; passwordEnv = 'CYBEREYES_SEGREDO_1' } 'supportaccount:cesuporte'),
    (Item 'localadmins' @{ mode = 'add'; members = @('cesuporte') }),
    (Item 'builtinaccounts' @{ disableGuest = $true; disableAdministrator = $false; renameAdministrator = $null }),
    (Item 'microsoftaccount' @{ mode = 'noadd' }),
    (Item 'logonscreen' @{ requireCtrlAltDel = $true; hideLastUser = $true }),
    (Item 'screensaver' @{ minutes = 10 }),
    (Item 'smartscreen' @{ level = 'warn'; edge = $true }),
    (Item 'officemacros' @{ blockInternet = $true; level = 'signed' }),
    (Item 'blockedapps' @{ names = @('jogo.exe', 'torrent.exe') }),
    (Item 'windowsfeatures' @{ widgets = $true; copilot = $true; gameBar = $false; suggestions = $true; webSearch = $true }),
    (Item 'desktopicons' @{ computer = 'show'; userFiles = $null; network = $null; controlPanel = $null; recycleBin = 'show' }),
    (Item 'browseritems' @{ browsers = @('chrome', 'edge'); folder = 'Empresa'; bookmarks = @(@{ name = 'Portal'; url = 'https://exemplo.com.br/' }); forcedExtensions = @(); blockedExtensions = @('*') }),
    (Item 'defenderadvanced' @{ controlledFolders = 'off'; networkProtection = 'off'; asrMode = 'off'; asrGroups = @(); scanDay = 1; scanHour = 3; scanType = 'quick'; exclusions = @('C:\CeTesteExclusao') }),
    (Item 'networkdrive' @{ letter = 'Q'; path = '\\localhost\CeTeste'; label = 'Arquivos CI' } 'networkdrive:Q'),
    (Item 'regional' @{ language = $null; keyboard = $null; format = 'pt-BR'; geoId = $null }),
    (Item 'uac' @{ level = 'default' }),
    (Item 'powershellv2' @{}),
    (Item 'autorun' @{} 'autorun' @{ chassis = 'laptop' }),
    (Item 'inactivitylock' @{ minutes = 15 } 'inactivitylock' @{ audit = $true })
)

try {
    $r1 = Invoke-Politicas @{ apply = $aplicar; remove = @() }
    foreach ($k in 'supportaccount:cesuporte', 'microsoftaccount', 'logonscreen', 'screensaver', 'smartscreen', 'officemacros', 'blockedapps', 'windowsfeatures',
        'desktopicons', 'browseritems', 'networkdrive:Q', 'regional') {
        Assert-Status $r1 $k @('applied')
    }
    Assert-Status $r1 'localadmins' @('ok', 'applied')
    Assert-Status $r1 'builtinaccounts' @('ok', 'applied')
    Assert-Status $r1 'defenderadvanced' @('applied', 'ok', 'unsupported')
    Assert-Status $r1 'uac' @('applied', 'ok')
    Assert-Status $r1 'powershellv2' @('applied', 'ok')
    Assert-Status $r1 'autorun' @('notapplicable')
    Assert-Status $r1 'inactivitylock' @('noncompliant')
    Assert-Igual $null (Get-Valor "$hklm\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System" 'InactivityTimeoutSecs') 'modo auditar nao grava'
    Assert-Igual $null (Get-Valor "$hklm\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Explorer" 'NoAutorun') 'filtro de notebook nao aplica no desktop'

    $u = Get-LocalUser -Name 'cesuporte'
    Assert-Igual $true $u.Enabled 'conta de suporte ativa'
    Assert-Igual $null $u.PasswordExpires 'senha da conta de suporte nao expira'
    Assert-Igual 'Suporte CI' $u.FullName 'nome completo da conta de suporte'
    $grupo = ([Security.Principal.SecurityIdentifier]'S-1-5-32-544').Translate([Security.Principal.NTAccount]).Value.Split('\')[-1]
    Assert-Igual $true ((& net.exe localgroup $grupo) -contains 'cesuporte') 'conta de suporte no grupo Administradores'
    Assert-Igual 0 (Get-Valor "$hklm\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Winlogon\SpecialAccounts\UserList" 'cesuporte') 'conta de suporte escondida do logon'
    Assert-Igual 'v1' (Get-Valor "$hklm\SOFTWARE\Cybereyes\Politicas\ContaSuporte" 'cesuporte') 'versao da senha guardada'
    Assert-Igual 1 (Get-Valor "$hklm\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System" 'NoConnectedUser') 'contas Microsoft sem inclusao'
    Assert-Igual 0 (Get-Valor "$hklm\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System" 'DisableCAD') 'Ctrl+Alt+Del exigido'
    Assert-Igual '600' (Get-Valor "$hkcu\Software\Policies\Microsoft\Windows\Control Panel\Desktop" 'ScreenSaveTimeOut') 'protecao de tela em 10 min'
    Assert-Igual 'Warn' (Get-Valor "$hklm\SOFTWARE\Policies\Microsoft\Windows\System" 'ShellSmartScreenLevel') 'SmartScreen avisa'
    Assert-Igual 3 (Get-Valor "$hkcu\Software\Policies\Microsoft\Office\16.0\excel\Security" 'VBAWarnings') 'macros so assinadas no Excel'
    Assert-Igual 'torrent.exe' (Get-Valor "$hkcu\Software\Microsoft\Windows\CurrentVersion\Policies\Explorer\DisallowRun" '2') 'programa proibido'
    Assert-Igual 1 (Get-Valor "$hkcu\Software\Policies\Microsoft\Windows\WindowsCopilot" 'TurnOffWindowsCopilot') 'Copilot desligado no usuario'
    Assert-Igual $null (Get-Valor "$hklm\SOFTWARE\Policies\Microsoft\Windows\GameDVR" 'AllowGameDVR') 'Game Bar nao marcado continua'
    Assert-Igual 0 (Get-Valor "$hkcu\Software\Microsoft\Windows\CurrentVersion\Explorer\HideDesktopIcons\NewStartPanel" '{20D04FE0-3AEA-1069-A2D8-08002B30309D}') 'icone Este Computador'
    $favoritos = (Get-Valor "$hklm\SOFTWARE\Policies\Google\Chrome" 'ManagedBookmarks') | ConvertFrom-Json
    Assert-Igual 'Empresa' $favoritos[0].toplevel_name 'pasta dos favoritos do Chrome'
    Assert-Igual 'https://exemplo.com.br/' $favoritos[1].url 'favorito do Chrome'
    Assert-Igual '*' (Get-Valor "$hklm\SOFTWARE\Policies\Microsoft\Edge\ExtensionInstallBlocklist" '1') 'extensoes bloqueadas no Edge'
    Assert-Igual $true (Test-Path -LiteralPath (Join-Path $sessao 'sessao.json')) 'sessao.json gravado'
    Assert-Igual $true ($null -ne (Get-ScheduledTask -TaskName 'Cybereyes-Sessao' -ErrorAction SilentlyContinue)) 'tarefa de logon registrada'

    # O script de sessao roda como o usuario: mapeia a unidade e muda o formato regional.
    & powershell.exe -NoProfile -NonInteractive -ExecutionPolicy Bypass -File (Join-Path $sessao 'sessao.ps1')
    $rede = New-Object -ComObject WScript.Network
    $unidades = @{}
    $lista = $rede.EnumNetworkDrives()
    for ($i = 0; $i -lt $lista.Count(); $i += 2) { $unidades[$lista.Item($i)] = $lista.Item($i + 1) }
    Assert-Igual '\\localhost\CeTeste' $unidades['Q:'] 'unidade Q: mapeada pela sessao'
    Assert-Igual 'pt-BR' (& powershell.exe -NoProfile -Command '(Get-Culture).Name') 'formato regional pela sessao'

    # Reaplicar: nada muda.
    $r2 = Invoke-Politicas @{ apply = $aplicar; remove = @() }
    foreach ($k in 'supportaccount:cesuporte', 'localadmins', 'microsoftaccount', 'logonscreen', 'screensaver', 'smartscreen', 'officemacros', 'blockedapps',
        'windowsfeatures', 'desktopicons', 'browseritems', 'networkdrive:Q', 'regional', 'uac') {
        Assert-Status $r2 $k @('ok')
    }

    # Senha nova (versao nova): troca sozinha.
    $env:CYBEREYES_SEGREDO_1 = [Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes('Outra-Senha-456!'))
    $nova = @($aplicar | ForEach-Object { $_ })
    $nova[0] = Item 'supportaccount' @{ name = 'cesuporte'; fullName = 'Suporte CI'; admin = $true; hidden = $true; revoke = 'delete'; passwordVersion = 'v2'; passwordEnv = 'CYBEREYES_SEGREDO_1' } 'supportaccount:cesuporte'
    $r3 = Invoke-Politicas @{ apply = $nova; remove = @() }
    Assert-Status $r3 'supportaccount:cesuporte' @('applied')
    Assert-Igual 'v2' (Get-Valor "$hklm\SOFTWARE\Cybereyes\Politicas\ContaSuporte" 'cesuporte') 'versao nova da senha'

    # Filtro de usuarios: excluindo a conta do runner, o que ela tinha recebido sai; o perfil padrao continua.
    $filtro = @{ mode = 'exclude'; accounts = @($conta); excludeAdmins = $false }
    $filtrado = @($nova | ForEach-Object { if ($_.type -eq 'screensaver') { Item 'screensaver' @{ minutes = 10 } 'screensaver' @{ users = $filtro } } else { $_ } })
    $r4 = Invoke-Politicas @{ apply = $filtrado; remove = @() }
    Assert-Status $r4 'screensaver' @('applied')
    Assert-Igual $null (Get-Valor "$hkcu\Software\Policies\Microsoft\Windows\Control Panel\Desktop" 'ScreenSaveTimeOut') 'conta excluida pelo filtro perde a protecao de tela'

    # Desfazer tudo.
    $remover = @($nova | Where-Object { $_.type -notin 'autorun', 'inactivitylock' })
    $r5 = Invoke-Politicas @{ apply = @(); remove = $remover }
    foreach ($k in 'supportaccount:cesuporte', 'microsoftaccount', 'logonscreen', 'smartscreen', 'officemacros', 'blockedapps', 'windowsfeatures', 'desktopicons',
        'browseritems', 'networkdrive:Q', 'regional') {
        Assert-Status $r5 $k @('removed')
    }
    Assert-Igual $null (Get-LocalUser -Name 'cesuporte' -ErrorAction SilentlyContinue) 'conta de suporte apagada (revoke = delete)'
    Assert-Igual $null (Get-Valor "$hklm\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System" 'NoConnectedUser') 'contas Microsoft liberadas'
    Assert-Igual $null (Get-Valor "$hkcu\Software\Microsoft\Windows\CurrentVersion\Policies\Explorer\DisallowRun" '1') 'lista de programas proibidos removida'
    Assert-Igual $null (Get-Valor "$hklm\SOFTWARE\Policies\Google\Chrome" 'ManagedBookmarks') 'favoritos do Chrome removidos'
    Assert-Igual $false (Test-Path -LiteralPath $sessao) 'pasta da sessao removida'
    Assert-Igual $null (Get-ScheduledTask -TaskName 'Cybereyes-Sessao' -ErrorAction SilentlyContinue) 'tarefa de logon removida'
    Assert-Igual $false (Test-Path -LiteralPath 'Registry::HKEY_USERS\CE_Default') 'perfil padrao descarregado'
} finally {
    Remove-LocalUser -Name 'cesuporte' -ErrorAction SilentlyContinue
    Remove-SmbShare -Name 'CeTeste' -Force -ErrorAction SilentlyContinue
    try { (New-Object -ComObject WScript.Network).RemoveNetworkDrive('Q:', $true, $true) } catch { }
    Set-Culture $culturaOriginal
    Remove-Item Env:\CYBEREYES_SEGREDO_1 -ErrorAction SilentlyContinue
}
Write-Output 'win-politicas (lote 2): tudo certo'
exit 0
