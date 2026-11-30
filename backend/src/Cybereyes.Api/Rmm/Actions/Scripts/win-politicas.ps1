# Cybereyes - politicas de configuracao (como GPO), aplicadas pelo servidor via runscriptfull como SYSTEM.
# Entrada: $Entrada (base64 de JSON UTF-8) { apply: [{ key, type, config, audit?, users?, chassis?, wasApplied? }], remove: [{ key, type, config }] }.
# Saida: linha JSONB64: { results: [{ key, status, message }] }.
#   status = ok | applied | removed | error | unsupported | noncompliant (modo auditar) | notapplicable (filtro de equipamento).
# Cada configuracao e idempotente: so altera (e so reporta "applied") o que estiver diferente do pedido. No modo auditar nada e gravado.
# Configuracoes de sessao (unidades de rede, idioma, impressora padrao) vao para sessao.json e uma tarefa de logon as aplica em cada usuario.
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
$Entrada = '__ENTRADA__'
$Base = Join-Path $env:ProgramData 'Cybereyes\Politicas'
$Sessao = Join-Path $Base 'sessao'
$TarefaSessao = 'Cybereyes-Sessao'
$HKLM = 'Registry::HKEY_LOCAL_MACHINE'
$Estado = "$HKLM\SOFTWARE\Cybereyes\Politicas"
$PolSystem = "$HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System"
$PolExplorer = "$HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Explorer"
$Csp = "$HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\PersonalizationCSP"
$UsbKey = "$HKLM\SOFTWARE\Policies\Microsoft\Windows\RemovableStorageDevices"
$UsbWriteClasses = @('{53f5630d-b6bf-11d0-94f2-00a0c91efb8b}', '{6AC27878-A6FA-4155-BA85-F98F491D4F33}', '{F33FDC04-D1AC-4E8E-9A30-19BBD4B108AE}')
$BrowserKeys = @{ edge = "$HKLM\SOFTWARE\Policies\Microsoft\Edge"; chrome = "$HKLM\SOFTWARE\Policies\Google\Chrome" }
$ExtensionUpdate = @{ edge = 'https://edge.microsoft.com/extensionwebstorebase/v1/crx'; chrome = 'https://clients2.google.com/service/update2/crx' }
$AdminsSid = 'S-1-5-32-544'
$UsersSid = 'S-1-5-32-545'
# Tipos que gravam no perfil de cada usuario (recebem o filtro de usuarios por hive).
$TiposDeUsuario = @('wallpaper', 'userrestrictions', 'registry', 'windowsfeatures', 'desktopicons', 'screensaver', 'officemacros', 'blockedapps')

$script:Mudou = $false
$script:Aviso = ''
$script:Hives = $null
$script:Simular = $false
$script:Usuarios = $null
$script:Escopo = 'all'
$script:Admins = $null
$script:Chassis = $null
$script:SessaoAntes = @{}
$script:SessaoNova = [ordered]@{}
$script:ContasSuporte = @()

# Toda mudanca passa por aqui: marca que algo mudaria e, no modo auditar, impede a gravacao.
function Confirm-CeMudanca { $script:Mudou = $true; return (-not $script:Simular) }

# ---------- registro ----------
function ConvertTo-CeDword([string]$v) { [BitConverter]::ToInt32([BitConverter]::GetBytes([uint32]$v), 0) }
function ConvertTo-CeQword([string]$v) { [BitConverter]::ToInt64([BitConverter]::GetBytes([uint64]$v), 0) }

function Set-CeValue([string]$Path, [string]$Name, $Value, [string]$Kind = 'DWord') {
    if ($Kind -eq 'DWord') { $Value = ConvertTo-CeDword ([string]$Value) }
    elseif ($Kind -eq 'QWord') { $Value = ConvertTo-CeQword ([string]$Value) }
    elseif ($Kind -eq 'MultiString') { $Value = [string[]]@($Value) }
    else { $Value = [string]$Value }
    $existe = Test-Path -LiteralPath $Path
    if ($existe) {
        $key = Get-Item -LiteralPath $Path
        $atual = $key.GetValue($Name, $null, 'DoNotExpandEnvironmentNames')
        if ($null -ne $atual -and $key.GetValueKind($Name).ToString() -eq $Kind) {
            if ($Kind -eq 'MultiString') { $igual = ((@($atual) -join "`n") -ceq (@($Value) -join "`n")) }
            else { $igual = ([string]$atual -ceq [string]$Value) }
            if ($igual) { return }
        }
    }
    if (-not (Confirm-CeMudanca)) { return }
    if (-not $existe) { New-Item -Path $Path -Force | Out-Null }
    New-ItemProperty -LiteralPath $Path -Name $Name -Value $Value -PropertyType $Kind -Force | Out-Null
}

function Get-CeValue([string]$Path, [string]$Name) {
    if (-not (Test-Path -LiteralPath $Path)) { return $null }
    return (Get-Item -LiteralPath $Path).GetValue($Name, $null)
}

function Remove-CeValue([string]$Path, [string]$Name) {
    if (-not (Test-Path -LiteralPath $Path)) { return }
    $key = Get-Item -LiteralPath $Path
    if ($key.GetValueNames() -notcontains $Name) { return }
    if (Confirm-CeMudanca) { Remove-ItemProperty -LiteralPath $Path -Name $Name -Force }
}

function Remove-CeKey([string]$Path) {
    if (Test-Path -LiteralPath $Path) { if (Confirm-CeMudanca) { Remove-Item -LiteralPath $Path -Recurse -Force } }
}

# Lista numerada (1, 2, 3...) numa subchave, como as politicas dos navegadores e o DisallowRun.
function Set-CeList([string]$Path, [string[]]$itens) {
    $atual = @()
    if (Test-Path -LiteralPath $Path) {
        $k = Get-Item -LiteralPath $Path
        $atual = @($k.GetValueNames() | Sort-Object { $n = 0; [void][int]::TryParse($_, [ref]$n); $n } | ForEach-Object { [string]$k.GetValue($_) })
    }
    if ((@($atual) -join "`n") -ceq (@($itens) -join "`n")) { return }
    if (-not (Confirm-CeMudanca)) { return }
    if (Test-Path -LiteralPath $Path) { Remove-Item -LiteralPath $Path -Recurse -Force }
    if ($itens.Count -gt 0) {
        New-Item -Path $Path -Force | Out-Null
        for ($i = 0; $i -lt $itens.Count; $i++) { New-ItemProperty -LiteralPath $Path -Name ([string]($i + 1)) -Value $itens[$i] -PropertyType String -Force | Out-Null }
    }
}

# ---------- contas e perfis ----------
function Get-CeAdminSids {
    if ($null -ne $script:Admins) { return $script:Admins }
    $sids = New-Object System.Collections.Generic.List[string]
    try {
        $nome = ([Security.Principal.SecurityIdentifier]$AdminsSid).Translate([Security.Principal.NTAccount]).Value.Split('\')[-1]
        $grupo = [ADSI]"WinNT://./$nome,group"
        foreach ($m in @($grupo.Invoke('Members'))) {
            $bytes = $m.GetType().InvokeMember('objectSid', 'GetProperty', $null, $m, $null)
            $sids.Add((New-Object Security.Principal.SecurityIdentifier($bytes, 0)).Value)
        }
    } catch { }
    $script:Admins = $sids
    return $sids
}

function Get-CeMachineSidPrefix {
    $admin = Get-LocalUser | Where-Object { $_.SID.Value -like 'S-1-5-21-*-500' } | Select-Object -First 1
    if ($admin) { return $admin.SID.Value.Substring(0, $admin.SID.Value.Length - 4) }
    return $null
}

function Open-CeUserHives {
    $lista = New-Object System.Collections.Generic.List[object]
    $perfis = "$HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\ProfileList"
    $admins = Get-CeAdminSids
    foreach ($p in Get-ChildItem -LiteralPath $perfis) {
        $sid = $p.PSChildName
        if ($sid -notmatch '^S-1-5-21-[\d-]+$') { continue }
        $dir = [Environment]::ExpandEnvironmentVariables([string]$p.GetValue('ProfileImagePath'))
        $conta = try { ([Security.Principal.SecurityIdentifier]$sid).Translate([Security.Principal.NTAccount]).Value } catch { Split-Path -Leaf $dir }
        $info = @{ Sid = $sid; Conta = $conta; Admin = ($admins -contains $sid); Padrao = $false }
        if (Test-Path -LiteralPath "Registry::HKEY_USERS\$sid") {
            $lista.Add([pscustomobject]($info + @{ Root = "Registry::HKEY_USERS\$sid"; Unload = $null }))
            continue
        }
        $dat = Join-Path $dir 'NTUSER.DAT'
        if (-not (Test-Path -LiteralPath $dat)) { continue }
        $nome = 'CE_' + ($sid -replace '[^0-9]', '')
        & reg.exe load "HKU\$nome" "$dat" 2>&1 | Out-Null
        if ($LASTEXITCODE -eq 0) { $lista.Add([pscustomobject]($info + @{ Root = "Registry::HKEY_USERS\$nome"; Unload = $nome })) }
    }
    $padrao = [Environment]::ExpandEnvironmentVariables([string](Get-Item -LiteralPath $perfis).GetValue('Default'))
    $dat = Join-Path $padrao 'NTUSER.DAT'
    if ($padrao -and (Test-Path -LiteralPath $dat)) {
        & reg.exe load 'HKU\CE_Default' "$dat" 2>&1 | Out-Null
        if ($LASTEXITCODE -eq 0) {
            $lista.Add([pscustomobject]@{ Root = 'Registry::HKEY_USERS\CE_Default'; Unload = 'CE_Default'; Sid = ''; Conta = ''; Admin = $false; Padrao = $true })
        }
    }
    return , $lista
}

function Close-CeUserHives {
    if ($null -eq $script:Hives) { return }
    [GC]::Collect(); [GC]::WaitForPendingFinalizers()
    foreach ($h in $script:Hives) {
        if ($h.Unload) {
            & reg.exe unload "HKU\$($h.Unload)" 2>&1 | Out-Null
            if ($LASTEXITCODE -ne 0) { Start-Sleep -Seconds 1; [GC]::Collect(); & reg.exe unload "HKU\$($h.Unload)" 2>&1 | Out-Null }
        }
    }
}

function Get-CeHives {
    if ($null -eq $script:Hives) { $script:Hives = Open-CeUserHives }
    return $script:Hives
}

# O filtro da politica vale para este perfil? O perfil padrao (usuarios novos) entra em "todos" e em "exceto estas contas".
function Test-CeUsuario($h, $filtro) {
    if ($null -eq $filtro) { return $true }
    if ($filtro.excludeAdmins -and $h.Admin) { return $false }
    $modo = [string]$filtro.mode
    if ($modo -ne 'include' -and $modo -ne 'exclude') { return $true }
    if ($h.Padrao) { return ($modo -eq 'exclude') }
    $curto = ([string]$h.Conta -split '\\')[-1]
    $achou = @(@($filtro.accounts) | Where-Object { $_ -ieq $h.Conta -or $_ -ieq $curto }).Count -gt 0
    if ($modo -eq 'include') { return $achou }
    return (-not $achou)
}

# Perfis do escopo atual: todos, os do filtro (aplicar) ou os fora dele (desfazer o que ficou de antes).
function Get-CeScopedHives {
    $todas = @(Get-CeHives)
    if ($script:Escopo -eq 'target') { return @($todas | Where-Object { Test-CeUsuario $_ $script:Usuarios }) }
    if ($script:Escopo -eq 'excluded') { return @($todas | Where-Object { -not (Test-CeUsuario $_ $script:Usuarios) }) }
    return $todas
}

function Set-CeUserValue([string]$Sub, [string]$Name, $Value, [string]$Kind = 'DWord') {
    foreach ($h in (Get-CeScopedHives)) { Set-CeValue "$($h.Root)\$Sub" $Name $Value $Kind }
}
function Remove-CeUserValue([string]$Sub, [string]$Name) {
    foreach ($h in (Get-CeScopedHives)) { Remove-CeValue "$($h.Root)\$Sub" $Name }
}
function Remove-CeUserKey([string]$Sub) {
    foreach ($h in (Get-CeScopedHives)) { Remove-CeKey "$($h.Root)\$Sub" }
}
function Set-CeUserList([string]$Sub, [string[]]$itens) {
    foreach ($h in (Get-CeScopedHives)) { Set-CeList "$($h.Root)\$Sub" $itens }
}
function Test-CeTodosUsuarios { return ($null -eq $script:Usuarios) }

# ---------- maquina ----------
function Get-CeEdition { [string](Get-Item -LiteralPath "$HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion").GetValue('EditionID') }

function Get-CeChassis {
    if ($script:Chassis) { return $script:Chassis }
    $notebook = $false
    try { $notebook = @(@((Get-CimInstance Win32_SystemEnclosure).ChassisTypes) | Where-Object { $_ -in 8, 9, 10, 11, 12, 14, 18, 21, 30, 31, 32 }).Count -gt 0 } catch { }
    if (-not $notebook) { try { $notebook = @(Get-CimInstance Win32_Battery).Count -gt 0 } catch { } }
    $script:Chassis = $(if ($notebook) { 'laptop' } else { 'desktop' })
    return $script:Chassis
}

# Pasta das politicas: SYSTEM e administradores gravam; usuarios so leem (a tarefa de logon roda o script daqui).
function Protect-CeFolder([string]$dir) {
    New-Item -ItemType Directory -Path $dir -Force | Out-Null
    & icacls.exe $dir /inheritance:r /grant:r '*S-1-5-18:(OI)(CI)F' '*S-1-5-32-544:(OI)(CI)F' '*S-1-5-32-545:(OI)(CI)RX' 2>&1 | Out-Null
}

# ---------- arquivos (imagens) ----------
function Get-CeFile($cfg, [string]$prefixo) {
    if (-not $cfg.url) { throw 'O console não tem endereço público configurado (App:PublicUrl): a máquina não tem de onde baixar a imagem.' }
    $destino = Join-Path $Base ($prefixo + '-' + $cfg.sha256.Substring(0, 16).ToLowerInvariant() + $cfg.ext)
    if ((Test-Path -LiteralPath $destino) -and (Get-FileHash -LiteralPath $destino -Algorithm SHA256).Hash -eq $cfg.sha256) { return $destino }
    if (-not (Confirm-CeMudanca)) { return $destino }
    Protect-CeFolder $Base
    [Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12
    $tmp = "$destino.baixando"
    Invoke-WebRequest -Uri $cfg.url -OutFile $tmp -UseBasicParsing -TimeoutSec 120
    if ((Get-FileHash -LiteralPath $tmp -Algorithm SHA256).Hash -ne $cfg.sha256) {
        Remove-Item -LiteralPath $tmp -Force
        throw 'A imagem baixada não confere com a enviada ao console (hash diferente).'
    }
    Move-Item -LiteralPath $tmp -Destination $destino -Force
    Get-ChildItem -LiteralPath $Base -Filter "$prefixo-*" | Where-Object { $_.FullName -ne $destino } | Remove-Item -Force -ErrorAction SilentlyContinue
    return $destino
}

# Reaplica o papel de parede nas sessoes abertas: tarefa unica para o grupo Usuarios (roda na sessao de cada um) e apagada em seguida.
function Update-CeDesktop([string]$arquivo) {
    if ($script:Simular) { return }
    $codigo = "Add-Type -TypeDefinition 'using System.Runtime.InteropServices; public static class CeW { [DllImport(""user32.dll"", CharSet = CharSet.Unicode)] public static extern int SystemParametersInfo(int a, int b, string c, int d); }'; [CeW]::SystemParametersInfo(20, 0, '$arquivo', 3) | Out-Null"
    $cod = [Convert]::ToBase64String([Text.Encoding]::Unicode.GetBytes($codigo))
    $nome = 'Cybereyes-PapelDeParede'
    try {
        $acao = New-ScheduledTaskAction -Execute 'powershell.exe' -Argument "-NoProfile -NonInteractive -WindowStyle Hidden -EncodedCommand $cod"
        $quem = New-ScheduledTaskPrincipal -GroupId $UsersSid -RunLevel Limited
        Register-ScheduledTask -TaskName $nome -Action $acao -Principal $quem -Force | Out-Null
        Start-ScheduledTask -TaskName $nome
        Start-Sleep -Seconds 6
    } catch {
        $script:Aviso = 'Aplicado; as sessões abertas veem a imagem no próximo logon.'
    } finally {
        Unregister-ScheduledTask -TaskName $nome -Confirm:$false -ErrorAction SilentlyContinue
    }
}

# ---------- sessao (tarefa de logon) ----------
function Read-CeSessao {
    $arq = Join-Path $Sessao 'sessao.json'
    if (-not (Test-Path -LiteralPath $arq)) { return }
    try {
        foreach ($i in @((Get-Content -LiteralPath $arq -Raw -Encoding UTF8 | ConvertFrom-Json).items)) {
            if ($i) { $script:SessaoAntes[[string]$i.key] = ($i | ConvertTo-Json -Depth 6 -Compress) }
        }
    } catch { }
}

function Add-CeSessao($entrada) {
    $objeto = [pscustomobject]$entrada
    $json = $objeto | ConvertTo-Json -Depth 6 -Compress
    $chave = [string]$entrada.key
    if ($script:SessaoAntes[$chave] -cne $json) { [void](Confirm-CeMudanca) }
    if (-not $script:Simular) { $script:SessaoNova[$chave] = $objeto }
    elseif ($script:SessaoAntes.ContainsKey($chave)) { $script:SessaoNova[$chave] = ($script:SessaoAntes[$chave] | ConvertFrom-Json) }
}

function Remove-CeSessao([string]$chave) {
    if ($script:SessaoAntes.ContainsKey($chave)) { [void](Confirm-CeMudanca) }
}

$ScriptSessao = @'
# Cybereyes - configuracoes de sessao: roda no logon de cada usuario (tarefa Cybereyes-Sessao) com os direitos dele.
$ErrorActionPreference = 'Continue'
$base = Split-Path -Parent $MyInvocation.MyCommand.Path
$cfgArq = Join-Path $base 'sessao.json'
if (-not (Test-Path -LiteralPath $cfgArq)) { return }
$itens = @((Get-Content -LiteralPath $cfgArq -Raw -Encoding UTF8 | ConvertFrom-Json).items)
$dir = Join-Path $env:LOCALAPPDATA 'Cybereyes'
New-Item -ItemType Directory -Path $dir -Force | Out-Null
$estadoArq = Join-Path $dir 'politicas-sessao.json'
$logArq = Join-Path $dir 'politicas-sessao.log'
$antes = @()
if (Test-Path -LiteralPath $estadoArq) { try { $antes = @((Get-Content -LiteralPath $estadoArq -Raw | ConvertFrom-Json).drives) } catch { } }
$log = New-Object System.Collections.Generic.List[string]
function Write-Log([string]$m) { $log.Add("$(Get-Date -Format s) $m") }
$conta = "$env:USERDOMAIN\$env:USERNAME"
$admin = @((whoami /groups) -match 'S-1-5-32-544').Count -gt 0
function Test-Usuario($f) {
    if ($null -eq $f) { return $true }
    if ($f.excludeAdmins -and $admin) { return $false }
    if ($f.mode -ne 'include' -and $f.mode -ne 'exclude') { return $true }
    $achou = @(@($f.accounts) | Where-Object { $_ -ieq $conta -or $_ -ieq $env:USERNAME }).Count -gt 0
    if ($f.mode -eq 'include') { return $achou }
    return (-not $achou)
}
$rede = New-Object -ComObject WScript.Network
$mapeadas = @{}
$lista = $rede.EnumNetworkDrives()
for ($i = 0; $i -lt $lista.Count(); $i += 2) { if ($lista.Item($i)) { $mapeadas[$lista.Item($i).TrimEnd(':').ToUpper()] = $lista.Item($i + 1) } }
$feitas = @()
foreach ($d in @($itens | Where-Object { $_.kind -eq 'drive' })) {
    if (-not (Test-Usuario $d.users)) { continue }
    $letra = [string]$d.letter
    if ($mapeadas[$letra] -eq $d.path) { $feitas += $letra; continue }
    if ($mapeadas.ContainsKey($letra)) { try { $rede.RemoveNetworkDrive("${letra}:", $true, $true) } catch { } }
    elseif (Test-Path "${letra}:\") { Write-Log "unidade ${letra}: ocupada por um disco local"; continue }
    $ok = $false
    for ($t = 0; $t -lt 6 -and -not $ok; $t++) {
        try { $rede.MapNetworkDrive("${letra}:", [string]$d.path, $false); $ok = $true } catch { Start-Sleep -Seconds 5 }
    }
    if ($ok) {
        $feitas += $letra
        if ($d.label) { try { (New-Object -ComObject Shell.Application).NameSpace("${letra}:\").Self.Name = [string]$d.label } catch { } }
        Write-Log "unidade ${letra}: mapeada em $($d.path)"
    } else { Write-Log "unidade ${letra}: falhou ao mapear $($d.path)" }
}
foreach ($l in $antes) {
    if ($feitas -notcontains $l -and $mapeadas.ContainsKey([string]$l)) {
        try { $rede.RemoveNetworkDrive("${l}:", $true, $true); Write-Log "unidade ${l}: removida (saiu da politica)" } catch { }
    }
}
$r = @($itens | Where-Object { $_.kind -eq 'regional' }) | Select-Object -First 1
if ($r -and (Test-Usuario $r.users)) {
    try {
        if ($r.language) {
            $atual = Get-WinUserLanguageList
            $tips = (@($atual[0].InputMethodTips) -join ',')
            if ($atual[0].LanguageTag -ne $r.language -or ($r.keyboard -and $tips -ne $r.keyboard)) {
                $nova = New-WinUserLanguageList ([string]$r.language)
                if ($r.keyboard) { $nova[0].InputMethodTips.Clear(); $nova[0].InputMethodTips.Add([string]$r.keyboard) }
                Set-WinUserLanguageList $nova -Force
                Write-Log "idioma: $($r.language)"
            }
        } elseif ($r.keyboard) {
            $atual = Get-WinUserLanguageList
            if ((@($atual[0].InputMethodTips) -join ',') -ne $r.keyboard) {
                $atual[0].InputMethodTips.Clear(); $atual[0].InputMethodTips.Add([string]$r.keyboard)
                Set-WinUserLanguageList $atual -Force
                Write-Log "teclado: $($r.keyboard)"
            }
        }
        if ($r.format -and (Get-Culture).Name -ne $r.format) { Set-Culture ([string]$r.format); Write-Log "formato: $($r.format)" }
        if ($r.geoId -and (Get-WinHomeLocation).GeoId -ne [int]$r.geoId) { Set-WinHomeLocation -GeoId ([int]$r.geoId) }
    } catch { Write-Log "idioma e formato: $($_.Exception.Message)" }
}
$p = @($itens | Where-Object { $_.kind -eq 'defaultPrinter' -and (Test-Usuario $_.users) }) | Select-Object -First 1
if ($p) {
    try { New-ItemProperty -Path 'HKCU:\Software\Microsoft\Windows NT\CurrentVersion\Windows' -Name LegacyDefaultPrinterMode -Value 1 -PropertyType DWord -Force | Out-Null } catch { }
    $ok = $false
    for ($t = 0; $t -lt 12 -and -not $ok; $t++) { try { $rede.SetDefaultPrinter([string]$p.name); $ok = $true } catch { Start-Sleep -Seconds 5 } }
    if ($ok) { Write-Log "impressora padrao: $($p.name)" } else { Write-Log "impressora padrao: $($p.name) nao apareceu" }
}
[pscustomobject]@{ drives = @($feitas); at = (Get-Date -Format s) } | ConvertTo-Json -Compress | Set-Content -LiteralPath $estadoArq -Encoding UTF8
$anterior = @()
if (Test-Path -LiteralPath $logArq) { $anterior = @(Get-Content -LiteralPath $logArq -Tail 200) }
($anterior + $log) | Set-Content -LiteralPath $logArq -Encoding UTF8
'@

# Grava sessao.json e garante a tarefa de logon; sem configuracoes de sessao, tira a tarefa e os arquivos.
function Complete-CeSessao {
    $arq = Join-Path $Sessao 'sessao.json'
    if ($script:SessaoNova.Count -eq 0) {
        if (Get-ScheduledTask -TaskName $TarefaSessao -ErrorAction SilentlyContinue) { Unregister-ScheduledTask -TaskName $TarefaSessao -Confirm:$false }
        if (Test-Path -LiteralPath $Sessao) { Remove-Item -LiteralPath $Sessao -Recurse -Force }
        return
    }
    Protect-CeFolder $Sessao
    $json = [pscustomobject]@{ items = @($script:SessaoNova.Values) } | ConvertTo-Json -Depth 8
    $atual = if (Test-Path -LiteralPath $arq) { [IO.File]::ReadAllText($arq) } else { '' }
    if ($atual -cne $json) { [IO.File]::WriteAllText($arq, $json, (New-Object Text.UTF8Encoding($false))) }
    $ps = Join-Path $Sessao 'sessao.ps1'
    $atualPs = if (Test-Path -LiteralPath $ps) { [IO.File]::ReadAllText($ps) } else { '' }
    if ($atualPs.TrimStart([char]0xFEFF) -cne $ScriptSessao) { [IO.File]::WriteAllText($ps, $ScriptSessao, (New-Object Text.UTF8Encoding($true))) }
    if (-not (Get-ScheduledTask -TaskName $TarefaSessao -ErrorAction SilentlyContinue)) {
        $acao = New-ScheduledTaskAction -Execute 'powershell.exe' -Argument "-NoProfile -NonInteractive -WindowStyle Hidden -ExecutionPolicy Bypass -File `"$ps`""
        $gatilho = New-ScheduledTaskTrigger -AtLogOn
        $gatilho.Delay = 'PT20S'
        $quem = New-ScheduledTaskPrincipal -GroupId $UsersSid -RunLevel Limited
        $opcoes = New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -ExecutionTimeLimit (New-TimeSpan -Minutes 10)
        Register-ScheduledTask -TaskName $TarefaSessao -Action $acao -Trigger $gatilho -Principal $quem -Settings $opcoes -Force | Out-Null
    }
}

# ---------- configuracoes: Set-<tipo> aplica, Undo-<tipo> desfaz quando a configuracao sai das politicas ----------
$WallStyle = @{ fill = '10'; fit = '6'; stretch = '2'; center = '0'; tile = '0'; span = '22' }
$WallPolicyStyle = @{ center = '0'; tile = '1'; stretch = '2'; fit = '3'; fill = '4'; span = '5' }

function Set-wallpaper($c) {
    $arquivo = Get-CeFile $c 'papel-de-parede'
    $style = [string]$c.style
    Set-CeUserValue 'Software\Microsoft\Windows\CurrentVersion\Policies\System' 'Wallpaper' $arquivo 'String'
    Set-CeUserValue 'Software\Microsoft\Windows\CurrentVersion\Policies\System' 'WallpaperStyle' $WallPolicyStyle[$style] 'String'
    Set-CeUserValue 'Control Panel\Desktop' 'Wallpaper' $arquivo 'String'
    Set-CeUserValue 'Control Panel\Desktop' 'WallpaperStyle' $WallStyle[$style] 'String'
    Set-CeUserValue 'Control Panel\Desktop' 'TileWallpaper' $(if ($style -eq 'tile') { '1' } else { '0' }) 'String'
    # A chave da maquina (PersonalizationCSP) vale para todos: so com a politica sem filtro de usuarios.
    if (Test-CeTodosUsuarios) {
        Set-CeValue $Csp 'DesktopImagePath' $arquivo 'String'
        Set-CeValue $Csp 'DesktopImageUrl' $arquivo 'String'
        Set-CeValue $Csp 'DesktopImageStatus' 1
    } else {
        foreach ($n in 'DesktopImagePath', 'DesktopImageUrl', 'DesktopImageStatus') { Remove-CeValue $Csp $n }
    }
    if ($script:Mudou) { Update-CeDesktop $arquivo }
}
function Undo-wallpaper($c) {
    Remove-CeUserValue 'Software\Microsoft\Windows\CurrentVersion\Policies\System' 'Wallpaper'
    Remove-CeUserValue 'Software\Microsoft\Windows\CurrentVersion\Policies\System' 'WallpaperStyle'
    if ($script:Escopo -eq 'all') { foreach ($n in 'DesktopImagePath', 'DesktopImageUrl', 'DesktopImageStatus') { Remove-CeValue $Csp $n } }
}

function Set-lockscreen($c) {
    if ((Get-CeEdition) -like 'Core*') { throw [System.NotSupportedException]::new('O Windows Home não aceita imagem da tela de bloqueio por política.') }
    $arquivo = Get-CeFile $c 'tela-de-bloqueio'
    Set-CeValue $Csp 'LockScreenImagePath' $arquivo 'String'
    Set-CeValue $Csp 'LockScreenImageUrl' $arquivo 'String'
    Set-CeValue $Csp 'LockScreenImageStatus' 1
    Set-CeValue "$HKLM\SOFTWARE\Policies\Microsoft\Windows\Personalization" 'LockScreenImage' $arquivo 'String'
    Set-CeValue "$HKLM\SOFTWARE\Policies\Microsoft\Windows\Personalization" 'NoChangingLockScreen' 1
}
function Undo-lockscreen($c) {
    foreach ($n in 'LockScreenImagePath', 'LockScreenImageUrl', 'LockScreenImageStatus') { Remove-CeValue $Csp $n }
    Remove-CeValue "$HKLM\SOFTWARE\Policies\Microsoft\Windows\Personalization" 'LockScreenImage'
    Remove-CeValue "$HKLM\SOFTWARE\Policies\Microsoft\Windows\Personalization" 'NoChangingLockScreen'
}

function Set-inactivitylock($c) { Set-CeValue $PolSystem 'InactivityTimeoutSecs' ([int]$c.minutes * 60) }
function Undo-inactivitylock($c) { Remove-CeValue $PolSystem 'InactivityTimeoutSecs' }

function Set-logonmessage($c) {
    Set-CeValue $PolSystem 'legalnoticecaption' ([string]$c.title) 'String'
    Set-CeValue $PolSystem 'legalnoticetext' ([string]$c.text) 'String'
}
function Undo-logonmessage($c) {
    Set-CeValue $PolSystem 'legalnoticecaption' '' 'String'
    Set-CeValue $PolSystem 'legalnoticetext' '' 'String'
}

function Set-usbstorage($c) {
    if ($c.mode -eq 'block') {
        Set-CeValue $UsbKey 'Deny_All' 1
        foreach ($g in $UsbWriteClasses) { Remove-CeValue "$UsbKey\$g" 'Deny_Write' }
    } else {
        Remove-CeValue $UsbKey 'Deny_All'
        foreach ($g in $UsbWriteClasses) { Set-CeValue "$UsbKey\$g" 'Deny_Write' 1 }
    }
    if ($script:Mudou) { $script:Aviso = 'Vale para os dispositivos conectados a partir de agora; os já conectados mudam ao reconectar ou reiniciar.' }
}
function Undo-usbstorage($c) {
    Remove-CeValue $UsbKey 'Deny_All'
    foreach ($g in $UsbWriteClasses) { Remove-CeValue "$UsbKey\$g" 'Deny_Write' }
}

$Restricoes = @(
    @{ flag = 'controlPanel'; sub = 'Software\Microsoft\Windows\CurrentVersion\Policies\Explorer'; name = 'NoControlPanel'; value = 1 },
    @{ flag = 'run'; sub = 'Software\Microsoft\Windows\CurrentVersion\Policies\Explorer'; name = 'NoRun'; value = 1 },
    @{ flag = 'cmd'; sub = 'Software\Policies\Microsoft\Windows\System'; name = 'DisableCMD'; value = 2 },
    @{ flag = 'regedit'; sub = 'Software\Microsoft\Windows\CurrentVersion\Policies\System'; name = 'DisableRegistryTools'; value = 1 },
    @{ flag = 'taskManager'; sub = 'Software\Microsoft\Windows\CurrentVersion\Policies\System'; name = 'DisableTaskMgr'; value = 1 }
)
function Set-userrestrictions($c) {
    foreach ($r in $Restricoes) {
        if ($c.($r.flag)) { Set-CeUserValue $r.sub $r.name $r.value } else { Remove-CeUserValue $r.sub $r.name }
    }
    if ($script:Mudou) { $script:Aviso = 'Vale para os usuários a partir do próximo logon.' }
}
function Undo-userrestrictions($c) { foreach ($r in $Restricoes) { Remove-CeUserValue $r.sub $r.name } }

function Set-firewall($c) {
    $desligados = @(Get-NetFirewallProfile | Where-Object { [string]$_.Enabled -ne 'True' })
    if ($desligados.Count -gt 0) { if (Confirm-CeMudanca) { Set-NetFirewallProfile -Profile Domain, Private, Public -Enabled True } }
}
function Undo-firewall($c) { }

function Assert-CeDefender {
    try { $s = Get-MpComputerStatus } catch { throw [System.NotSupportedException]::new('Microsoft Defender indisponível nesta máquina.') }
    if (-not $s.AMServiceEnabled -or [string]$s.AMRunningMode -match 'Passive|EDR') {
        throw [System.NotSupportedException]::new('Microsoft Defender em modo passivo ou desligado (outro antivírus ativo).')
    }
}
function Set-defender($c) {
    Assert-CeDefender
    $p = Get-MpPreference
    if ($p.DisableRealtimeMonitoring) { if (Confirm-CeMudanca) { Set-MpPreference -DisableRealtimeMonitoring $false } }
    if ($c.pua -and $p.PUAProtection -ne 1) { if (Confirm-CeMudanca) { Set-MpPreference -PUAProtection Enabled } }
}
function Undo-defender($c) { }

function Set-autorun($c) {
    Set-CeValue $PolExplorer 'NoDriveTypeAutoRun' 255
    Set-CeValue $PolExplorer 'NoAutorun' 1
}
function Undo-autorun($c) {
    Remove-CeValue $PolExplorer 'NoDriveTypeAutoRun'
    Remove-CeValue $PolExplorer 'NoAutorun'
}

function Set-localpassword($c) {
    $cfg = Join-Path $env:TEMP ('ce-secedit-' + [guid]::NewGuid().ToString('N') + '.inf')
    & secedit.exe /export /cfg $cfg /areas SECURITYPOLICY /quiet | Out-Null
    $ini = @{}
    if (Test-Path -LiteralPath $cfg) {
        foreach ($l in Get-Content -LiteralPath $cfg) { if ($l -match '^\s*(\w+)\s*=\s*(-?\d+)\s*$') { $ini[$matches[1]] = [int]$matches[2] } }
        Remove-Item -LiteralPath $cfg -Force -ErrorAction SilentlyContinue
    }
    $idade = if ([int]$c.maxAgeDays -eq 0) { -1 } else { [int]$c.maxAgeDays }
    $igual = $ini['MinimumPasswordLength'] -eq [int]$c.minLength -and $ini['MaximumPasswordAge'] -eq $idade -and $ini['LockoutBadCount'] -eq [int]$c.lockoutThreshold
    if ([int]$c.lockoutThreshold -gt 0) { $igual = $igual -and $ini['LockoutDuration'] -eq [int]$c.lockoutMinutes }
    if ($igual) { return }
    if (-not (Confirm-CeMudanca)) { return }
    $maxpw = if ([int]$c.maxAgeDays -eq 0) { 'UNLIMITED' } else { [string]$c.maxAgeDays }
    & net.exe accounts "/minpwlen:$($c.minLength)" "/maxpwage:$maxpw" "/lockoutthreshold:$($c.lockoutThreshold)" 2>&1 | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "net accounts terminou com o código $LASTEXITCODE" }
    if ([int]$c.lockoutThreshold -gt 0) {
        # A janela de contagem nao pode passar da duracao do bloqueio: janela, duracao e janela de novo servem para subir e para descer.
        & net.exe accounts "/lockoutwindow:$($c.lockoutMinutes)" 2>&1 | Out-Null
        & net.exe accounts "/lockoutduration:$($c.lockoutMinutes)" 2>&1 | Out-Null
        if ($LASTEXITCODE -ne 0) { throw "net accounts (duração do bloqueio) terminou com o código $LASTEXITCODE" }
        & net.exe accounts "/lockoutwindow:$($c.lockoutMinutes)" 2>&1 | Out-Null
        if ($LASTEXITCODE -ne 0) { throw "net accounts (janela do bloqueio) terminou com o código $LASTEXITCODE" }
    }
    if ((Get-CimInstance Win32_ComputerSystem).PartOfDomain) { $script:Aviso = 'Máquina no domínio: a política de senha do domínio prevalece para as contas do domínio.' }
}
function Undo-localpassword($c) { }

function Get-CePowerIndex([string]$sub, [string]$setting) {
    $saida = (& powercfg.exe /q SCHEME_CURRENT $sub $setting) -join "`n"
    $hex = [regex]::Matches($saida, '0x[0-9a-fA-F]{8}') | ForEach-Object { $_.Value }
    if ($hex.Count -lt 2) { return $null }
    return @([Convert]::ToInt64($hex[-2], 16), [Convert]::ToInt64($hex[-1], 16))
}
function Set-CePower([string]$sub, [string]$setting, $ac, $dc) {
    $atual = Get-CePowerIndex $sub $setting
    if ($null -ne $ac -and ($null -eq $atual -or $atual[0] -ne [int]$ac * 60)) { if (Confirm-CeMudanca) { & powercfg.exe /setacvalueindex SCHEME_CURRENT $sub $setting ([int]$ac * 60) | Out-Null } }
    if ($null -ne $dc -and ($null -eq $atual -or $atual[1] -ne [int]$dc * 60)) { if (Confirm-CeMudanca) { & powercfg.exe /setdcvalueindex SCHEME_CURRENT $sub $setting ([int]$dc * 60) | Out-Null } }
}
function Set-power($c) {
    Set-CePower 'SUB_VIDEO' 'VIDEOIDLE' $c.monitorAcMinutes $c.monitorDcMinutes
    Set-CePower 'SUB_SLEEP' 'STANDBYIDLE' $c.sleepAcMinutes $c.sleepDcMinutes
    if ($script:Mudou -and -not $script:Simular) { & powercfg.exe /setactive SCHEME_CURRENT | Out-Null }
    if ($c.disableHibernate) {
        $h = (Get-Item -LiteralPath "$HKLM\SYSTEM\CurrentControlSet\Control\Power").GetValue('HibernateEnabled', 0)
        if ($h -ne 0) { if (Confirm-CeMudanca) { & powercfg.exe /hibernate off | Out-Null } }
    }
}
function Undo-power($c) { }

function Set-timezone($c) {
    if ((Get-TimeZone).Id -ne $c.id) { if (Confirm-CeMudanca) { Set-TimeZone -Id ([string]$c.id) } }
}
function Undo-timezone($c) { }

function Get-CeShortcutPath($c) { Join-Path (Join-Path $env:PUBLIC 'Desktop') ([string]$c.name + '.url') }
function Set-shortcut($c) {
    $arquivo = Get-CeShortcutPath $c
    $conteudo = "[InternetShortcut]`r`nURL=$($c.url)`r`n"
    if ((Test-Path -LiteralPath $arquivo) -and ([IO.File]::ReadAllText($arquivo) -ceq $conteudo)) { return }
    if (Confirm-CeMudanca) { [IO.File]::WriteAllText($arquivo, $conteudo, [Text.Encoding]::ASCII) }
}
function Undo-shortcut($c) {
    $arquivo = Get-CeShortcutPath $c
    if (Test-Path -LiteralPath $arquivo) { if (Confirm-CeMudanca) { Remove-Item -LiteralPath $arquivo -Force } }
}

function Get-CeRegistryValue($c) {
    if ($c.kind -eq 'MultiString') { return , ([string]$c.value -split "`n") }
    return [string]$c.value
}
function Set-registry($c) {
    $valor = Get-CeRegistryValue $c
    if ($c.hive -eq 'HKLM') { Set-CeValue "$HKLM\$($c.path)" ([string]$c.name) $valor ([string]$c.kind) }
    else { Set-CeUserValue ([string]$c.path) ([string]$c.name) $valor ([string]$c.kind) }
}
function Undo-registry($c) {
    if (-not $c.removeOnRevoke) { return }
    if ($c.hive -eq 'HKLM') { if ($script:Escopo -eq 'all') { Remove-CeValue "$HKLM\$($c.path)" ([string]$c.name) } }
    else { Remove-CeUserValue ([string]$c.path) ([string]$c.name) }
}

function Set-browser($c) {
    foreach ($b in 'edge', 'chrome') {
        $k = $BrowserKeys[$b]
        if (@($c.browsers) -notcontains $b) { Undo-CeBrowser $k; continue }
        if ($c.homepage) {
            Set-CeValue $k 'HomepageLocation' ([string]$c.homepage) 'String'
            Set-CeValue $k 'HomepageIsNewTabPage' 0
            Set-CeValue $k 'ShowHomeButton' 1
            Set-CeValue $k 'RestoreOnStartup' 4
            Set-CeList "$k\RestoreOnStartupURLs" @([string]$c.homepage)
        } else {
            foreach ($n in 'HomepageLocation', 'HomepageIsNewTabPage', 'ShowHomeButton', 'RestoreOnStartup') { Remove-CeValue $k $n }
            Remove-CeKey "$k\RestoreOnStartupURLs"
        }
        Set-CeList "$k\URLBlocklist" ([string[]]@(@($c.blockedUrls) | Where-Object { $_ }))
        if ($c.disablePasswordManager) { Set-CeValue $k 'PasswordManagerEnabled' 0 } else { Remove-CeValue $k 'PasswordManagerEnabled' }
    }
    if ($c.homepage -and -not (Get-CimInstance Win32_ComputerSystem).PartOfDomain) {
        $script:Aviso = 'Página inicial: o Edge e o Chrome só a aceitam em máquinas no domínio, no Entra ID ou gerenciadas na nuvem do navegador.'
    }
}
function Undo-CeBrowser([string]$k) {
    foreach ($n in 'HomepageLocation', 'HomepageIsNewTabPage', 'ShowHomeButton', 'RestoreOnStartup', 'PasswordManagerEnabled') { Remove-CeValue $k $n }
    Remove-CeKey "$k\RestoreOnStartupURLs"
    Remove-CeKey "$k\URLBlocklist"
}
function Undo-browser($c) { foreach ($b in 'edge', 'chrome') { Undo-CeBrowser $BrowserKeys[$b] } }

# ----- usuario -----
function Set-networkdrive($c) {
    Add-CeSessao ([ordered]@{ key = "networkdrive:$($c.letter)"; kind = 'drive'; letter = [string]$c.letter; path = [string]$c.path; label = $c.label; users = $script:Usuarios })
    if ($script:Mudou) { $script:Aviso = 'Mapeada no próximo logon de cada usuário.' }
}
function Undo-networkdrive($c) { Remove-CeSessao "networkdrive:$($c.letter)" }

function Get-CePrinterConnectionKey($c) {
    $partes = ([string]$c.path).TrimStart('\').Split('\')
    return "$HKLM\SYSTEM\CurrentControlSet\Control\Print\Connections\,,$($partes[0]),$($partes[1])"
}
function Set-printer($c) {
    if ($c.kind -eq 'shared') {
        $chave = Get-CePrinterConnectionKey $c
        if (-not (Test-Path -LiteralPath $chave)) {
            if (Confirm-CeMudanca) {
                & rundll32.exe printui.dll, PrintUIEntry /ga /n"$($c.path)" /q | Out-Null
                Start-Sleep -Seconds 3
                if (-not (Test-Path -LiteralPath $chave)) { throw "Não foi possível adicionar a impressora $($c.path) para todos os usuários (confira o caminho e o compartilhamento)." }
                $script:Aviso = 'Aparece para os usuários no próximo logon.'
            }
        }
    } else {
        $porta = "IP_$($c.address)"
        if (-not (Get-PrinterDriver -Name ([string]$c.driver) -ErrorAction SilentlyContinue)) {
            throw "O driver '$($c.driver)' não está instalado nesta máquina; instale o driver antes (o nome tem de ser igual ao do Windows)."
        }
        if (-not (Get-PrinterPort -Name $porta -ErrorAction SilentlyContinue)) { if (Confirm-CeMudanca) { Add-PrinterPort -Name $porta -PrinterHostAddress ([string]$c.address) } }
        $impressora = Get-Printer -Name ([string]$c.name) -ErrorAction SilentlyContinue
        if (-not $impressora) {
            if (Confirm-CeMudanca) { Add-Printer -Name ([string]$c.name) -DriverName ([string]$c.driver) -PortName $porta }
        } elseif ($impressora.PortName -ne $porta -or $impressora.DriverName -ne $c.driver) {
            if (Confirm-CeMudanca) { Set-Printer -Name ([string]$c.name) -DriverName ([string]$c.driver) -PortName $porta }
        }
    }
    $chaveSessao = "printer:$(([string]$c.name).ToLowerInvariant())"
    if ($c.isDefault) { Add-CeSessao ([ordered]@{ key = $chaveSessao; kind = 'defaultPrinter'; name = [string]$c.name; users = $script:Usuarios }) }
    else { Remove-CeSessao $chaveSessao }
}
function Undo-printer($c) {
    Remove-CeSessao "printer:$(([string]$c.name).ToLowerInvariant())"
    if ($c.kind -eq 'shared') {
        if (Test-Path -LiteralPath (Get-CePrinterConnectionKey $c)) { if (Confirm-CeMudanca) { & rundll32.exe printui.dll, PrintUIEntry /gd /n"$($c.path)" /q | Out-Null } }
    } else {
        if (Get-Printer -Name ([string]$c.name) -ErrorAction SilentlyContinue) { if (Confirm-CeMudanca) { Remove-Printer -Name ([string]$c.name) } }
        $porta = "IP_$($c.address)"
        if ((Get-PrinterPort -Name $porta -ErrorAction SilentlyContinue) -and -not (Get-Printer | Where-Object { $_.PortName -eq $porta })) {
            if (Confirm-CeMudanca) { Remove-PrinterPort -Name $porta -ErrorAction SilentlyContinue }
        }
    }
}

function Set-regional($c) {
    Add-CeSessao ([ordered]@{ key = 'regional'; kind = 'regional'; language = $c.language; keyboard = $c.keyboard; format = $c.format; geoId = $c.geoId; users = $script:Usuarios })
    if ($script:Mudou) { $script:Aviso = 'Vale a partir do próximo logon de cada usuário.' }
}
function Undo-regional($c) { Remove-CeSessao 'regional' }

function Set-CeJsonValue([string]$k, [string]$nome, $objeto) {
    Set-CeValue $k $nome (ConvertTo-Json -InputObject $objeto -Depth 5 -Compress) 'String'
}
function Set-browseritems($c) {
    foreach ($b in 'edge', 'chrome') {
        $k = $BrowserKeys[$b]
        $valor = if ($b -eq 'edge') { 'ManagedFavorites' } else { 'ManagedBookmarks' }
        if (@($c.browsers) -notcontains $b) { Undo-CeBrowserItems $b; continue }
        $favoritos = @(@($c.bookmarks) | Where-Object { $_ })
        if ($favoritos.Count -gt 0) {
            $lista = @([pscustomobject]@{ toplevel_name = [string]$c.folder }) + @($favoritos | ForEach-Object { [pscustomobject]@{ name = [string]$_.name; url = [string]$_.url } })
            Set-CeJsonValue $k $valor $lista
        } else { Remove-CeValue $k $valor }
        Set-CeList "$k\ExtensionInstallForcelist" ([string[]]@(@($c.forcedExtensions) | Where-Object { $_ } | ForEach-Object { "$_;$($ExtensionUpdate[$b])" }))
        Set-CeList "$k\ExtensionInstallBlocklist" ([string[]]@(@($c.blockedExtensions) | Where-Object { $_ }))
    }
}
function Undo-CeBrowserItems([string]$b) {
    $k = $BrowserKeys[$b]
    Remove-CeValue $k $(if ($b -eq 'edge') { 'ManagedFavorites' } else { 'ManagedBookmarks' })
    Remove-CeKey "$k\ExtensionInstallForcelist"
    Remove-CeKey "$k\ExtensionInstallBlocklist"
}
function Undo-browseritems($c) { foreach ($b in 'edge', 'chrome') { Undo-CeBrowserItems $b } }

$Recursos = @{
    widgets     = @(@{ m = "$HKLM\SOFTWARE\Policies\Microsoft\Dsh"; n = 'AllowNewsAndInterests'; v = 0 }, @{ m = "$HKLM\SOFTWARE\Policies\Microsoft\Windows\Windows Feeds"; n = 'EnableFeeds'; v = 0 })
    copilot     = @(@{ m = "$HKLM\SOFTWARE\Policies\Microsoft\Windows\WindowsCopilot"; n = 'TurnOffWindowsCopilot'; v = 1 }, @{ u = 'Software\Policies\Microsoft\Windows\WindowsCopilot'; n = 'TurnOffWindowsCopilot'; v = 1 })
    gameBar     = @(@{ m = "$HKLM\SOFTWARE\Policies\Microsoft\Windows\GameDVR"; n = 'AllowGameDVR'; v = 0 })
    suggestions = @(
        @{ m = "$HKLM\SOFTWARE\Policies\Microsoft\Windows\CloudContent"; n = 'DisableWindowsConsumerFeatures'; v = 1 },
        @{ m = "$HKLM\SOFTWARE\Policies\Microsoft\Windows\CloudContent"; n = 'DisableSoftLanding'; v = 1 },
        @{ u = 'Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager'; n = 'SubscribedContent-338388Enabled'; v = 0 },
        @{ u = 'Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager'; n = 'SubscribedContent-338389Enabled'; v = 0 },
        @{ u = 'Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager'; n = 'SystemPaneSuggestionsEnabled'; v = 0 },
        @{ u = 'Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager'; n = 'SilentInstalledAppsEnabled'; v = 0 })
    webSearch   = @(
        @{ m = "$HKLM\SOFTWARE\Policies\Microsoft\Windows\Windows Search"; n = 'DisableWebSearch'; v = 1 },
        @{ m = "$HKLM\SOFTWARE\Policies\Microsoft\Windows\Windows Search"; n = 'ConnectedSearchUseWeb'; v = 0 },
        @{ u = 'Software\Policies\Microsoft\Windows\Explorer'; n = 'DisableSearchBoxSuggestions'; v = 1 })
}
function Set-CeRecurso($r, [bool]$ligar) {
    if ($r.m) {
        if ($script:Escopo -eq 'excluded') { return }
        if ($ligar) { Set-CeValue $r.m $r.n $r.v } else { Remove-CeValue $r.m $r.n }
    } else {
        if ($ligar) { Set-CeUserValue $r.u $r.n $r.v } else { Remove-CeUserValue $r.u $r.n }
    }
}
function Set-windowsfeatures($c) {
    foreach ($nome in @($Recursos.Keys)) { foreach ($r in $Recursos[$nome]) { Set-CeRecurso $r ([bool]$c.$nome) } }
    if ($script:Mudou) { $script:Aviso = 'Alguns itens só somem depois do próximo logon.' }
}
function Undo-windowsfeatures($c) { foreach ($nome in @($Recursos.Keys)) { foreach ($r in $Recursos[$nome]) { Set-CeRecurso $r $false } } }

$Icones = @{
    computer = '{20D04FE0-3AEA-1069-A2D8-08002B30309D}'; userFiles = '{59031a47-3f72-44a7-89c5-5595fe6b30ee}'; network = '{F02C1A0D-BE21-4350-88B0-7367FC96EF3C}'
    controlPanel = '{5399E694-6CE5-4D6C-8FCE-1D8870FDCBA0}'; recycleBin = '{645FF040-5081-101B-9F08-00AA002F954E}'
}
$IconesChave = 'Software\Microsoft\Windows\CurrentVersion\Explorer\HideDesktopIcons\NewStartPanel'
function Set-desktopicons($c) {
    foreach ($nome in @($Icones.Keys)) {
        if ($c.$nome -eq 'show') { Set-CeUserValue $IconesChave $Icones[$nome] 0 }
        elseif ($c.$nome -eq 'hide') { Set-CeUserValue $IconesChave $Icones[$nome] 1 }
    }
    if ($script:Mudou) { $script:Aviso = 'Aparece depois do próximo logon (ou de atualizar a área de trabalho).' }
}
function Undo-desktopicons($c) { foreach ($nome in @($Icones.Keys)) { if ($c.$nome) { Remove-CeUserValue $IconesChave $Icones[$nome] } } }

# ----- contas e acesso -----
function Set-supportaccount($c) {
    $nome = [string]$c.name
    $versoes = "$Estado\ContaSuporte"
    $versao = Get-CeValue $versoes $nome
    $senha = $null
    if ($c.passwordEnv) {
        $b64 = [Environment]::GetEnvironmentVariable([string]$c.passwordEnv)
        if ($b64) { $senha = ConvertTo-SecureString ([Text.Encoding]::UTF8.GetString([Convert]::FromBase64String($b64))) -AsPlainText -Force }
    }
    $usuario = Get-LocalUser -Name $nome -ErrorAction SilentlyContinue
    $nomeCompleto = if ($c.fullName) { [string]$c.fullName } else { '' }
    if (-not $usuario) {
        if (Confirm-CeMudanca) {
            if (-not $senha) { throw 'A senha não chegou ao script; aplique de novo pela política.' }
            New-LocalUser -Name $nome -Password $senha -FullName $nomeCompleto -Description 'Conta de suporte (Cybereyes)' -PasswordNeverExpires -AccountNeverExpires | Out-Null
            Set-CeValue $versoes $nome ([string]$c.passwordVersion) 'String'
            $usuario = Get-LocalUser -Name $nome
        }
    } else {
        if (-not $usuario.Enabled) { if (Confirm-CeMudanca) { Enable-LocalUser -Name $nome } }
        if ($versao -ne $c.passwordVersion) {
            if (Confirm-CeMudanca) {
                if (-not $senha) { throw 'A senha não chegou ao script; aplique de novo pela política.' }
                Set-LocalUser -Name $nome -Password $senha
                Set-CeValue $versoes $nome ([string]$c.passwordVersion) 'String'
                $script:Aviso = 'Senha alterada.'
            }
        }
        if ($null -ne $usuario.PasswordExpires) { if (Confirm-CeMudanca) { Set-LocalUser -Name $nome -PasswordNeverExpires $true } }
        if ([string]$usuario.FullName -ne $nomeCompleto) { if (Confirm-CeMudanca) { Set-LocalUser -Name $nome -FullName $nomeCompleto } }
    }
    if ($usuario) {
        $sid = $usuario.SID.Value
        $ehAdmin = (Get-CeAdminSids) -contains $sid
        if ($c.admin -and -not $ehAdmin) { if (Confirm-CeMudanca) { Add-LocalGroupMember -SID $AdminsSid -Member $sid; $script:Admins = $null } }
        if (-not $c.admin -and $ehAdmin) { if (Confirm-CeMudanca) { Remove-LocalGroupMember -SID $AdminsSid -Member $sid; $script:Admins = $null } }
    }
    $lista = "$HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Winlogon\SpecialAccounts\UserList"
    if ($c.hidden) { Set-CeValue $lista $nome 0 } else { Remove-CeValue $lista $nome }
}
function Undo-supportaccount($c) {
    $nome = [string]$c.name
    $usuario = Get-LocalUser -Name $nome -ErrorAction SilentlyContinue
    if ($usuario) {
        if ($c.revoke -eq 'delete') { if (Confirm-CeMudanca) { Remove-LocalUser -Name $nome } }
        elseif ($usuario.Enabled) { if (Confirm-CeMudanca) { Disable-LocalUser -Name $nome } }
    }
    Remove-CeValue "$Estado\ContaSuporte" $nome
    if ($c.revoke -eq 'delete') { Remove-CeValue "$HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Winlogon\SpecialAccounts\UserList" $nome }
}

function Set-localadmins($c) {
    $faltando = @()
    $permitidos = New-Object System.Collections.Generic.List[string]
    foreach ($m in @($c.members)) {
        $sid = try { (New-Object Security.Principal.NTAccount([string]$m)).Translate([Security.Principal.SecurityIdentifier]).Value } catch { $null }
        if (-not $sid) { $faltando += [string]$m; continue }
        $permitidos.Add($sid)
        if ((Get-CeAdminSids) -notcontains $sid) { if (Confirm-CeMudanca) { Add-LocalGroupMember -SID $AdminsSid -Member $sid; $script:Admins = $null } }
    }
    if ($c.mode -eq 'enforce') {
        # Remove so contas locais fora da lista; mantem o Administrador interno, as contas de suporte das politicas e contas de dominio.
        $prefixo = Get-CeMachineSidPrefix
        foreach ($nome in $script:ContasSuporte) {
            $u = Get-LocalUser -Name $nome -ErrorAction SilentlyContinue
            if ($u) { $permitidos.Add($u.SID.Value) }
        }
        foreach ($sid in @(Get-CeAdminSids)) {
            if (-not $prefixo -or -not $sid.StartsWith("$prefixo-") -or $sid.EndsWith('-500') -or $permitidos.Contains($sid)) { continue }
            if (Confirm-CeMudanca) { Remove-LocalGroupMember -SID $AdminsSid -Member $sid }
        }
        $script:Admins = $null
    }
    if ($faltando.Count -gt 0) { throw "Contas não encontradas nesta máquina: $($faltando -join ', ')" }
}
function Undo-localadmins($c) { }

function Set-builtinaccounts($c) {
    $convidado = Get-LocalUser | Where-Object { $_.SID.Value -like 'S-1-5-21-*-501' } | Select-Object -First 1
    if ($c.disableGuest -and $convidado -and $convidado.Enabled) { if (Confirm-CeMudanca) { Disable-LocalUser -SID $convidado.SID } }
    $admin = Get-LocalUser | Where-Object { $_.SID.Value -like 'S-1-5-21-*-500' } | Select-Object -First 1
    if (-not $admin) { return }
    if ($c.renameAdministrator -and $admin.Name -ne $c.renameAdministrator) { if (Confirm-CeMudanca) { Rename-LocalUser -SID $admin.SID -NewName ([string]$c.renameAdministrator) } }
    if ($c.disableAdministrator -and $admin.Enabled) {
        $outros = @(Get-LocalUser | Where-Object { $_.Enabled -and $_.SID.Value -ne $admin.SID.Value -and (Get-CeAdminSids) -contains $_.SID.Value })
        if ($outros.Count -eq 0) { throw 'Não há outro administrador local ativo: crie a conta de suporte antes de desativar o Administrador.' }
        if (Confirm-CeMudanca) { Disable-LocalUser -SID $admin.SID }
    }
}
function Undo-builtinaccounts($c) { }

function Set-microsoftaccount($c) {
    Set-CeValue $PolSystem 'NoConnectedUser' $(if ($c.mode -eq 'block') { 3 } else { 1 })
}
function Undo-microsoftaccount($c) { Remove-CeValue $PolSystem 'NoConnectedUser' }

function Set-logonscreen($c) {
    if ($c.requireCtrlAltDel) { Set-CeValue $PolSystem 'DisableCAD' 0 } else { Remove-CeValue $PolSystem 'DisableCAD' }
    if ($c.hideLastUser) { Set-CeValue $PolSystem 'DontDisplayLastUserName' 1 } else { Remove-CeValue $PolSystem 'DontDisplayLastUserName' }
}
function Undo-logonscreen($c) {
    Remove-CeValue $PolSystem 'DisableCAD'
    Remove-CeValue $PolSystem 'DontDisplayLastUserName'
}

function Set-uac($c) {
    $antes = Get-CeValue $PolSystem 'EnableLUA'
    Set-CeValue $PolSystem 'EnableLUA' 1
    Set-CeValue $PolSystem 'PromptOnSecureDesktop' 1
    Set-CeValue $PolSystem 'ConsentPromptBehaviorAdmin' $(if ($c.level -eq 'always') { 2 } else { 5 })
    if ($antes -ne 1 -and $script:Mudou) { $script:Aviso = 'O UAC estava desligado: reinicie a máquina para valer.' }
}
function Undo-uac($c) { }

$ProtecaoTela = 'Software\Policies\Microsoft\Windows\Control Panel\Desktop'
function Set-screensaver($c) {
    Set-CeUserValue $ProtecaoTela 'ScreenSaveActive' '1' 'String'
    Set-CeUserValue $ProtecaoTela 'ScreenSaverIsSecure' '1' 'String'
    Set-CeUserValue $ProtecaoTela 'ScreenSaveTimeOut' ([string]([int]$c.minutes * 60)) 'String'
    Set-CeUserValue $ProtecaoTela 'SCRNSAVE.EXE' 'scrnsave.scr' 'String'
}
function Undo-screensaver($c) { foreach ($n in 'ScreenSaveActive', 'ScreenSaverIsSecure', 'ScreenSaveTimeOut', 'SCRNSAVE.EXE') { Remove-CeUserValue $ProtecaoTela $n } }

# ----- protecao contra ameacas -----
$RegrasAsr = @{
    standard   = @('56a863a9-875e-4185-98a7-b882c64b5ce5', '9e6c4e1f-7d60-472f-ba1a-a39ef669e4b2', 'e6db77e5-3df2-4cf1-b95a-636979351e5b')
    office     = @('d4f940ab-401b-4efc-aadc-ad5f3c50688a', '3b576869-a4ec-4529-8536-b80a7769e899', '75668c1f-73b5-4cf0-bb93-3ecf5cb7cc84',
        '92e97fa1-2edf-4476-bdd6-9dd0b4dddc7b', '26190899-1602-49e8-8b27-eb1d0a1ce869', 'be9ba2d9-53ea-4cdc-84e5-9b1eeee46550', '7674ba52-37eb-4a4f-a9a1-f0f9a1619a2c')
    scripts    = @('d3e037e1-3eb8-44c8-a917-57927947596d', '5beb7efe-fd9a-4556-801d-275e5ffc04cc')
    usb        = @('b2b3f03d-6a65-4f7b-a9c7-1c7ef74a9ba4')
    ransomware = @('c1db55ab-c21a-4637-bb3f-a12568109d35')
}
$ModoDefender = @{ off = 'Disabled'; on = 'Enabled'; audit = 'AuditMode' }
$ModoDefenderNum = @{ off = 0; on = 1; audit = 2 }

function Set-CeManagedList([string]$nome, [string[]]$itens) {
    if ($itens.Count -eq 0) { Remove-CeValue $Estado $nome } else { Set-CeValue $Estado $nome ([string[]]@($itens)) 'MultiString' }
}
function Get-CeManagedList([string]$nome) { $v = Get-CeValue $Estado $nome; if ($v) { return @($v) } else { return @() } }

function Set-defenderadvanced($c) {
    Assert-CeDefender
    $p = Get-MpPreference
    if ([int]$p.EnableControlledFolderAccess -ne $ModoDefenderNum[[string]$c.controlledFolders]) {
        if (Confirm-CeMudanca) { Set-MpPreference -EnableControlledFolderAccess $ModoDefender[[string]$c.controlledFolders] }
    }
    if ([int]$p.EnableNetworkProtection -ne $ModoDefenderNum[[string]$c.networkProtection]) {
        if (Confirm-CeMudanca) { Set-MpPreference -EnableNetworkProtection $ModoDefender[[string]$c.networkProtection] }
    }
    # Regras de reducao de ataque: so mexe nas que esta politica controla (lista guardada no registro).
    $atuais = @{}
    $ids = @($p.AttackSurfaceReductionRules_Ids)
    $acoes = @($p.AttackSurfaceReductionRules_Actions)
    for ($i = 0; $i -lt $ids.Count; $i++) { if ($ids[$i]) { $atuais[([string]$ids[$i]).ToLowerInvariant()] = [int]$acoes[$i] } }
    $desejadas = @{}
    if ($c.asrMode -ne 'off') { foreach ($g in @($c.asrGroups)) { foreach ($id in $RegrasAsr[[string]$g]) { $desejadas[$id] = $(if ($c.asrMode -eq 'block') { 1 } else { 2 }) } } }
    foreach ($id in @($desejadas.Keys)) {
        if ($atuais[$id] -ne $desejadas[$id]) {
            if (Confirm-CeMudanca) {
                if ($atuais.ContainsKey($id)) { Remove-MpPreference -AttackSurfaceReductionRules_Ids $id }
                Add-MpPreference -AttackSurfaceReductionRules_Ids $id -AttackSurfaceReductionRules_Actions $(if ($desejadas[$id] -eq 1) { 'Enabled' } else { 'AuditMode' })
            }
        }
    }
    foreach ($id in (Get-CeManagedList 'DefenderAsr')) {
        if (-not $desejadas.ContainsKey($id) -and $atuais.ContainsKey($id)) { if (Confirm-CeMudanca) { Remove-MpPreference -AttackSurfaceReductionRules_Ids $id } }
    }
    if (-not $script:Simular) { Set-CeManagedList 'DefenderAsr' ([string[]]@($desejadas.Keys)) }
    # Verificacao agendada.
    if ($null -ne $c.scanDay) {
        $t = $p.ScanScheduleTime
        $hora = if ($t -is [TimeSpan]) { $t.Hours } elseif ($t -is [DateTime]) { $t.Hour } else { -1 }
        $tipo = if ($c.scanType -eq 'full') { 2 } else { 1 }
        if ([int]$p.ScanScheduleDay -ne [int]$c.scanDay -or $hora -ne [int]$c.scanHour -or [int]$p.ScanParameters -ne $tipo) {
            if (Confirm-CeMudanca) {
                Set-MpPreference -ScanScheduleDay ([int]$c.scanDay) -ScanScheduleTime (Get-Date -Hour ([int]$c.scanHour) -Minute 0 -Second 0) -ScanParameters $tipo
            }
        }
    }
    # Exclusoes: so as desta politica (as de outras origens ficam).
    $excluidas = @($p.ExclusionPath | Where-Object { $_ })
    $querer = @(@($c.exclusions) | ForEach-Object { [Environment]::ExpandEnvironmentVariables([string]$_) })
    foreach ($x in $querer) { if ($excluidas -notcontains $x) { if (Confirm-CeMudanca) { Add-MpPreference -ExclusionPath $x } } }
    foreach ($x in (Get-CeManagedList 'DefenderExclusoes')) { if ($querer -notcontains $x -and $excluidas -contains $x) { if (Confirm-CeMudanca) { Remove-MpPreference -ExclusionPath $x } } }
    if (-not $script:Simular) { Set-CeManagedList 'DefenderExclusoes' ([string[]]$querer) }
}
function Undo-defenderadvanced($c) {
    try { $p = Get-MpPreference } catch { return }
    if ([int]$p.EnableControlledFolderAccess -ne 0) { if (Confirm-CeMudanca) { Set-MpPreference -EnableControlledFolderAccess Disabled } }
    if ([int]$p.EnableNetworkProtection -ne 0) { if (Confirm-CeMudanca) { Set-MpPreference -EnableNetworkProtection Disabled } }
    $ids = @($p.AttackSurfaceReductionRules_Ids | ForEach-Object { ([string]$_).ToLowerInvariant() })
    foreach ($id in (Get-CeManagedList 'DefenderAsr')) { if ($ids -contains $id) { if (Confirm-CeMudanca) { Remove-MpPreference -AttackSurfaceReductionRules_Ids $id } } }
    $excluidas = @($p.ExclusionPath | Where-Object { $_ })
    foreach ($x in (Get-CeManagedList 'DefenderExclusoes')) { if ($excluidas -contains $x) { if (Confirm-CeMudanca) { Remove-MpPreference -ExclusionPath $x } } }
    Remove-CeValue $Estado 'DefenderAsr'
    Remove-CeValue $Estado 'DefenderExclusoes'
}

function Set-smartscreen($c) {
    $sistema = "$HKLM\SOFTWARE\Policies\Microsoft\Windows\System"
    Set-CeValue $sistema 'EnableSmartScreen' 1
    Set-CeValue $sistema 'ShellSmartScreenLevel' $(if ($c.level -eq 'block') { 'Block' } else { 'Warn' }) 'String'
    $edge = $BrowserKeys['edge']
    if ($c.edge) {
        Set-CeValue $edge 'SmartScreenEnabled' 1
        if ($c.level -eq 'block') { Set-CeValue $edge 'PreventSmartScreenPromptOverride' 1 } else { Remove-CeValue $edge 'PreventSmartScreenPromptOverride' }
    } else {
        Remove-CeValue $edge 'SmartScreenEnabled'
        Remove-CeValue $edge 'PreventSmartScreenPromptOverride'
    }
}
function Undo-smartscreen($c) {
    Remove-CeValue "$HKLM\SOFTWARE\Policies\Microsoft\Windows\System" 'EnableSmartScreen'
    Remove-CeValue "$HKLM\SOFTWARE\Policies\Microsoft\Windows\System" 'ShellSmartScreenLevel'
    Remove-CeValue $BrowserKeys['edge'] 'SmartScreenEnabled'
    Remove-CeValue $BrowserKeys['edge'] 'PreventSmartScreenPromptOverride'
}

$AppsOffice = @('word', 'excel', 'powerpoint', 'access', 'visio', 'publisher')
function Set-officemacros($c) {
    foreach ($app in $AppsOffice) {
        $sub = "Software\Policies\Microsoft\Office\16.0\$app\Security"
        if ($c.blockInternet) { Set-CeUserValue $sub 'blockcontentexecutionfrominternet' 1 } else { Remove-CeUserValue $sub 'blockcontentexecutionfrominternet' }
        if ($c.level -eq 'signed') { Set-CeUserValue $sub 'VBAWarnings' 3 }
        elseif ($c.level -eq 'none') { Set-CeUserValue $sub 'VBAWarnings' 4 }
        else { Remove-CeUserValue $sub 'VBAWarnings' }
    }
    if ($script:Mudou) { $script:Aviso = 'Vale ao abrir o Office de novo.' }
}
function Undo-officemacros($c) {
    foreach ($app in $AppsOffice) {
        $sub = "Software\Policies\Microsoft\Office\16.0\$app\Security"
        Remove-CeUserValue $sub 'blockcontentexecutionfrominternet'
        Remove-CeUserValue $sub 'VBAWarnings'
    }
}

$Proibidos = 'Software\Microsoft\Windows\CurrentVersion\Policies\Explorer'
function Set-blockedapps($c) {
    Set-CeUserValue $Proibidos 'DisallowRun' 1
    Set-CeUserList "$Proibidos\DisallowRun" ([string[]]@(@($c.names) | Where-Object { $_ }))
    if ($script:Mudou) { $script:Aviso = 'Vale a partir do próximo logon; bloqueia a abertura pelo Explorer e pelo Menu Iniciar.' }
}
function Undo-blockedapps($c) {
    Remove-CeUserValue $Proibidos 'DisallowRun'
    Remove-CeUserKey "$Proibidos\DisallowRun"
}

function Set-powershellv2($c) {
    $ligados = @(foreach ($nome in 'MicrosoftWindowsPowerShellV2Root', 'MicrosoftWindowsPowerShellV2') {
            Get-WindowsOptionalFeature -Online -FeatureName $nome -ErrorAction SilentlyContinue | Where-Object { $_.State -eq 'Enabled' }
        })
    foreach ($f in $ligados) { if (Confirm-CeMudanca) { Disable-WindowsOptionalFeature -Online -FeatureName $f.FeatureName -NoRestart -ErrorAction Stop | Out-Null } }
}
function Undo-powershellv2($c) { }

# ---------- execucao ----------
$resultados = New-Object System.Collections.Generic.List[object]
$falhou = $false
function Add-CeResultado([string]$key, [string]$status, [string]$mensagem) {
    $resultados.Add([pscustomobject]@{ key = $key; status = $status; message = $mensagem })
}

function Invoke-CeItem($item, [string]$verbo, [string]$ok) {
    $script:Mudou = $false
    $script:Aviso = ''
    $script:Simular = ($verbo -eq 'Set' -and $item.audit -eq $true)
    $script:Usuarios = $item.users
    $script:Escopo = 'all'
    try {
        $funcao = Get-Command "$verbo-$($item.type)" -CommandType Function -ErrorAction SilentlyContinue
        if (-not $funcao) { throw [System.NotSupportedException]::new("Configuração '$($item.type)' desconhecida por este script.") }
        if ($verbo -eq 'Set' -and $item.chassis -and $item.chassis -ne (Get-CeChassis)) {
            # Filtro de equipamento: nao se aplica; o que tinha sido aplicado antes e desfeito.
            if ($item.wasApplied -and -not $script:Simular) { & (Get-Command "Undo-$($item.type)") $item.config }
            Add-CeResultado $item.key 'notapplicable' 'Não se aplica a este equipamento (filtro de notebook ou desktop).'
            return
        }
        if ($null -ne $script:Usuarios -and $TiposDeUsuario -contains [string]$item.type) {
            if ($verbo -eq 'Set' -and -not $script:Simular) {
                # Perfis que ficaram fora do filtro perdem o que tinham recebido.
                $script:Escopo = 'excluded'
                & (Get-Command "Undo-$($item.type)") $item.config
            }
            $script:Escopo = 'target'
        }
        & $funcao $item.config
        if ($script:Simular) { $status = $(if ($script:Mudou) { 'noncompliant' } else { 'ok' }) }
        else { $status = $(if ($script:Mudou) { $ok } else { 'ok' }) }
        Add-CeResultado $item.key $status $script:Aviso
    } catch [System.NotSupportedException] {
        Add-CeResultado $item.key 'unsupported' $_.Exception.Message
    } catch {
        $script:falhou = $true
        Add-CeResultado $item.key 'error' $_.Exception.Message
    } finally {
        $script:Simular = $false
        $script:Usuarios = $null
        $script:Escopo = 'all'
    }
}

try {
    $plano = [Text.Encoding]::UTF8.GetString([Convert]::FromBase64String($Entrada)) | ConvertFrom-Json
    $script:ContasSuporte = @(@($plano.apply) | Where-Object { $_ -and $_.type -eq 'supportaccount' -and $_.config.admin } | ForEach-Object { [string]$_.config.name })
    Read-CeSessao
    foreach ($item in @($plano.remove)) { if ($item) { Invoke-CeItem $item 'Undo' 'removed' } }
    # Contas de suporte primeiro: "Administradores locais" pode citar a conta criada agora.
    $aplicar = @(@($plano.apply) | Where-Object { $_ -and $_.type -eq 'supportaccount' }) + @(@($plano.apply) | Where-Object { $_ -and $_.type -ne 'supportaccount' })
    foreach ($item in $aplicar) { if ($item) { Invoke-CeItem $item 'Set' 'applied' } }
    try { Complete-CeSessao } catch {
        # A tarefa de logon falhou: as configuracoes de sessao nao valem; marca cada uma com o erro.
        $falhou = $true
        $erro = "Tarefa de logon: $($_.Exception.Message)"
        foreach ($r in $resultados) { if ($r.key -match '^(networkdrive:|regional$|printer:)') { $r.status = 'error'; $r.message = $erro } }
    }
} finally {
    Close-CeUserHives
}

$json = ConvertTo-Json -InputObject @{ results = [object[]]$resultados.ToArray() } -Depth 4 -Compress
Write-Output ('JSONB64:' + [Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes($json)))
if ($falhou) { exit 1 }
exit 0
