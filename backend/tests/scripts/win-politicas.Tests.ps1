#Requires -Version 5.1
<#
    Teste do win-politicas.ps1 num Windows de verdade (CI windows-latest, como administrador): aplica um plano com as
    configuracoes que nao mexem na rede do runner, confere o registro, aplica de novo (tudo "ok", nada alterado), desfaz e
    confere que os valores sairam e que os perfis carregados pelo script foram descarregados. Sai com 1 na primeira diferenca.
#>
$ErrorActionPreference = 'Stop'
$script = Join-Path $PSScriptRoot '..\..\src\Cybereyes.Api\Rmm\Actions\Scripts\win-politicas.ps1'
$sid = [Security.Principal.WindowsIdentity]::GetCurrent().User.Value
$hkcu = "Registry::HKEY_USERS\$sid"
$hklm = 'Registry::HKEY_LOCAL_MACHINE'
$base = Join-Path $env:ProgramData 'Cybereyes\Politicas'
$atalho = Join-Path (Join-Path $env:PUBLIC 'Desktop') 'Portal Cybereyes Teste.url'

function Assert-Igual($esperado, $obtido, [string]$descricao) {
    if ($esperado -ne $obtido) { throw "$descricao`: esperado '$esperado', obtido '$obtido'" }
    Write-Output "ok - $descricao"
}

function Get-Valor([string]$caminho, [string]$nome) {
    if (-not (Test-Path -LiteralPath $caminho)) { return $null }
    return (Get-Item -LiteralPath $caminho).GetValue($nome, $null)
}

function Invoke-Politicas($plano) {
    $json = $plano | ConvertTo-Json -Depth 8 -Compress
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

function Assert-Status($execucao, [string]$chave, [string]$esperado) {
    $r = $execucao.Resultados[$chave]
    if (-not $r) { throw "sem resultado para $chave`n$($execucao.Saida)" }
    if ($r.status -ne $esperado) { throw "$chave`: esperado '$esperado', obtido '$($r.status)' ($($r.message))" }
    Write-Output "ok - $chave = $esperado"
}

# Imagem ja no lugar (o download e conferido pelo hash; aqui nao ha servidor): 1x1 PNG.
$png = [Convert]::FromBase64String('iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==')
$sha = [BitConverter]::ToString([Security.Cryptography.SHA256]::Create().ComputeHash($png)).Replace('-', '')
New-Item -ItemType Directory -Path $base -Force | Out-Null
$imagem = Join-Path $base ('papel-de-parede-' + $sha.Substring(0, 16).ToLowerInvariant() + '.png')
[IO.File]::WriteAllBytes($imagem, $png)

$fuso = (Get-TimeZone).Id
$aplicar = @(
    @{ key = 'wallpaper'; type = 'wallpaper'; config = @{ fileId = 1; style = 'fill'; url = 'http://127.0.0.1:9/nao-usado'; sha256 = $sha; ext = '.png' } },
    @{ key = 'inactivitylock'; type = 'inactivitylock'; config = @{ minutes = 10 } },
    @{ key = 'logonmessage'; type = 'logonmessage'; config = @{ title = 'Aviso Cybereyes'; text = 'Uso restrito à empresa.' } },
    @{ key = 'usbstorage'; type = 'usbstorage'; config = @{ mode = 'readonly' } },
    @{ key = 'userrestrictions'; type = 'userrestrictions'; config = @{ controlPanel = $true; run = $true; cmd = $false; regedit = $false; taskManager = $false } },
    @{ key = 'autorun'; type = 'autorun'; config = @{} },
    @{ key = 'timezone'; type = 'timezone'; config = @{ id = $fuso } },
    @{ key = 'shortcut:portal cybereyes teste'; type = 'shortcut'; config = @{ name = 'Portal Cybereyes Teste'; url = 'https://exemplo.com.br/portal' } },
    @{ key = 'registry:HKLM\software\cybereyesteste\valor'; type = 'registry'; config = @{ hive = 'HKLM'; path = 'SOFTWARE\CybereyesTeste'; name = 'Valor'; kind = 'DWord'; value = '4294967295'; removeOnRevoke = $true } },
    @{ key = 'registry:HKCU\software\cybereyesteste\lista'; type = 'registry'; config = @{ hive = 'HKCU'; path = 'Software\CybereyesTeste'; name = 'Lista'; kind = 'MultiString'; value = "um`ndois"; removeOnRevoke = $true } },
    @{ key = 'browser'; type = 'browser'; config = @{ browsers = @('edge', 'chrome'); homepage = $null; blockedUrls = @('exemplo.org', 'jogos.com'); disablePasswordManager = $true } },
    @{ key = 'power'; type = 'power'; config = @{ monitorAcMinutes = 15; monitorDcMinutes = $null; sleepAcMinutes = $null; sleepDcMinutes = $null; disableHibernate = $false } },
    @{ key = 'desconhecido'; type = 'naoexiste'; config = @{} }
)

try {
    $r1 = Invoke-Politicas @{ apply = $aplicar; remove = @() }
    Assert-Igual 0 $r1.Codigo 'primeira aplicacao sem erro'
    foreach ($k in 'wallpaper', 'inactivitylock', 'logonmessage', 'usbstorage', 'userrestrictions', 'autorun', 'shortcut:portal cybereyes teste',
        'registry:HKLM\software\cybereyesteste\valor', 'registry:HKCU\software\cybereyesteste\lista', 'browser') {
        Assert-Status $r1 $k 'applied'
    }
    Assert-Status $r1 'timezone' 'ok'
    Assert-Status $r1 'desconhecido' 'unsupported'
    if ($r1.Resultados['power'].status -notin 'applied', 'ok') { throw "power: $($r1.Resultados['power'].status) $($r1.Resultados['power'].message)" }

    Assert-Igual $imagem (Get-Valor "$hkcu\Software\Microsoft\Windows\CurrentVersion\Policies\System" 'Wallpaper') 'papel de parede na politica do usuario'
    Assert-Igual '4' (Get-Valor "$hkcu\Software\Microsoft\Windows\CurrentVersion\Policies\System" 'WallpaperStyle') 'estilo preencher'
    Assert-Igual 600 (Get-Valor "$hklm\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System" 'InactivityTimeoutSecs') 'bloqueio por inatividade'
    Assert-Igual 'Uso restrito à empresa.' (Get-Valor "$hklm\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System" 'legalnoticetext') 'aviso de logon com acento'
    Assert-Igual 1 (Get-Valor "$hklm\SOFTWARE\Policies\Microsoft\Windows\RemovableStorageDevices\{53f5630d-b6bf-11d0-94f2-00a0c91efb8b}" 'Deny_Write') 'USB somente leitura'
    Assert-Igual 1 (Get-Valor "$hkcu\Software\Microsoft\Windows\CurrentVersion\Policies\Explorer" 'NoControlPanel') 'sem Painel de Controle'
    Assert-Igual $null (Get-Valor "$hkcu\Software\Policies\Microsoft\Windows\System" 'DisableCMD') 'prompt liberado'
    Assert-Igual 255 (Get-Valor "$hklm\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Explorer" 'NoDriveTypeAutoRun') 'autorun desligado'
    Assert-Igual -1 (Get-Valor "$hklm\SOFTWARE\CybereyesTeste" 'Valor') 'DWORD 4294967295'
    Assert-Igual "um`ndois" ((Get-Valor "$hkcu\Software\CybereyesTeste" 'Lista') -join "`n") 'MULTI_SZ no usuario'
    Assert-Igual 'jogos.com' (Get-Valor "$hklm\SOFTWARE\Policies\Google\Chrome\URLBlocklist" '2') 'bloqueio de enderecos no Chrome'
    Assert-Igual 0 (Get-Valor "$hklm\SOFTWARE\Policies\Microsoft\Edge" 'PasswordManagerEnabled') 'gerenciador de senhas do Edge desligado'
    Assert-Igual $true (Test-Path -LiteralPath $atalho) 'atalho na area de trabalho publica'
    Assert-Igual $false (Test-Path -LiteralPath 'Registry::HKEY_USERS\CE_Default') 'perfil padrao descarregado'

    $r2 = Invoke-Politicas @{ apply = $aplicar; remove = @() }
    Assert-Igual 0 $r2.Codigo 'segunda aplicacao sem erro'
    foreach ($k in 'wallpaper', 'inactivitylock', 'logonmessage', 'usbstorage', 'userrestrictions', 'autorun', 'timezone', 'shortcut:portal cybereyes teste',
        'registry:HKLM\software\cybereyesteste\valor', 'registry:HKCU\software\cybereyesteste\lista', 'browser', 'power') {
        Assert-Status $r2 $k 'ok'
    }

    $remover = @($aplicar | Where-Object { $_.type -ne 'naoexiste' })
    $r3 = Invoke-Politicas @{ apply = @(); remove = $remover }
    Assert-Igual 0 $r3.Codigo 'remocao sem erro'
    foreach ($k in 'wallpaper', 'inactivitylock', 'logonmessage', 'usbstorage', 'userrestrictions', 'autorun', 'shortcut:portal cybereyes teste',
        'registry:HKLM\software\cybereyesteste\valor', 'registry:HKCU\software\cybereyesteste\lista', 'browser') {
        Assert-Status $r3 $k 'removed'
    }
    Assert-Status $r3 'timezone' 'ok'
    Assert-Igual $null (Get-Valor "$hkcu\Software\Microsoft\Windows\CurrentVersion\Policies\System" 'Wallpaper') 'politica do papel de parede removida'
    Assert-Igual $null (Get-Valor "$hklm\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System" 'InactivityTimeoutSecs') 'inatividade removida'
    Assert-Igual '' (Get-Valor "$hklm\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System" 'legalnoticetext') 'aviso de logon vazio'
    Assert-Igual $null (Get-Valor "$hklm\SOFTWARE\Policies\Microsoft\Windows\RemovableStorageDevices\{53f5630d-b6bf-11d0-94f2-00a0c91efb8b}" 'Deny_Write') 'USB liberado'
    Assert-Igual $null (Get-Valor "$hkcu\Software\Microsoft\Windows\CurrentVersion\Policies\Explorer" 'NoControlPanel') 'Painel de Controle liberado'
    Assert-Igual $null (Get-Valor "$hklm\SOFTWARE\CybereyesTeste" 'Valor') 'valor HKLM removido'
    Assert-Igual $null (Get-Valor "$hkcu\Software\CybereyesTeste" 'Lista') 'valor do usuario removido'
    Assert-Igual $false (Test-Path -LiteralPath "$hklm\SOFTWARE\Policies\Google\Chrome\URLBlocklist") 'lista de bloqueio do Chrome removida'
    Assert-Igual $false (Test-Path -LiteralPath $atalho) 'atalho removido'
    Assert-Igual $false (Test-Path -LiteralPath 'Registry::HKEY_USERS\CE_Default') 'perfil padrao descarregado no fim'
} finally {
    Remove-Item -LiteralPath "$hklm\SOFTWARE\CybereyesTeste" -Recurse -Force -ErrorAction SilentlyContinue
    Remove-Item -LiteralPath "$hkcu\Software\CybereyesTeste" -Recurse -Force -ErrorAction SilentlyContinue
    Remove-Item -LiteralPath $atalho -Force -ErrorAction SilentlyContinue
}
Write-Output 'win-politicas: tudo certo'
exit 0
