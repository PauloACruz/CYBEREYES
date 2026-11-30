# Cybereyes - politicas de configuracao (como GPO), aplicadas pelo servidor via runscriptfull como SYSTEM.
# Entrada: $Entrada (base64 de JSON UTF-8) { apply: [{ key, type, config }], remove: [{ key, type, config }] }.
# Saida: linha JSONB64: { results: [{ key, status, message }] }, status = ok | applied | removed | error | unsupported.
# Cada configuracao e idempotente: so altera (e so reporta "applied") o que estiver diferente do pedido.
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
$Entrada = '__ENTRADA__'
$Base = Join-Path $env:ProgramData 'Cybereyes\Politicas'
$HKLM = 'Registry::HKEY_LOCAL_MACHINE'
$PolSystem = "$HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System"
$PolExplorer = "$HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Explorer"
$Csp = "$HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\PersonalizationCSP"
$UsbKey = "$HKLM\SOFTWARE\Policies\Microsoft\Windows\RemovableStorageDevices"
$UsbWriteClasses = @('{53f5630d-b6bf-11d0-94f2-00a0c91efb8b}', '{6AC27878-A6FA-4155-BA85-F98F491D4F33}', '{F33FDC04-D1AC-4E8E-9A30-19BBD4B108AE}')
$BrowserKeys = @{ edge = "$HKLM\SOFTWARE\Policies\Microsoft\Edge"; chrome = "$HKLM\SOFTWARE\Policies\Google\Chrome" }

$script:Mudou = $false
$script:Aviso = ''
$script:Hives = $null

# ---------- registro ----------
function ConvertTo-CeDword([string]$v) { [BitConverter]::ToInt32([BitConverter]::GetBytes([uint32]$v), 0) }
function ConvertTo-CeQword([string]$v) { [BitConverter]::ToInt64([BitConverter]::GetBytes([uint64]$v), 0) }

function Set-CeValue([string]$Path, [string]$Name, $Value, [string]$Kind = 'DWord') {
    if ($Kind -eq 'DWord') { $Value = ConvertTo-CeDword ([string]$Value) }
    elseif ($Kind -eq 'QWord') { $Value = ConvertTo-CeQword ([string]$Value) }
    elseif ($Kind -eq 'MultiString') { $Value = [string[]]@($Value) }
    else { $Value = [string]$Value }
    if (-not (Test-Path -LiteralPath $Path)) { New-Item -Path $Path -Force | Out-Null }
    $key = Get-Item -LiteralPath $Path
    $atual = $key.GetValue($Name, $null, 'DoNotExpandEnvironmentNames')
    if ($null -ne $atual -and $key.GetValueKind($Name).ToString() -eq $Kind) {
        if ($Kind -eq 'MultiString') { $igual = ((@($atual) -join "`n") -ceq (@($Value) -join "`n")) }
        else { $igual = ([string]$atual -ceq [string]$Value) }
        if ($igual) { return }
    }
    New-ItemProperty -LiteralPath $Path -Name $Name -Value $Value -PropertyType $Kind -Force | Out-Null
    $script:Mudou = $true
}

function Remove-CeValue([string]$Path, [string]$Name) {
    if (-not (Test-Path -LiteralPath $Path)) { return }
    $key = Get-Item -LiteralPath $Path
    if ($key.GetValueNames() -notcontains $Name) { return }
    Remove-ItemProperty -LiteralPath $Path -Name $Name -Force
    $script:Mudou = $true
}

function Remove-CeKey([string]$Path) {
    if (Test-Path -LiteralPath $Path) { Remove-Item -LiteralPath $Path -Recurse -Force; $script:Mudou = $true }
}

# ---------- perfis de usuario (HKCU de todos, inclusive os sem sessao e o perfil padrao dos novos) ----------
function Open-CeUserHives {
    $lista = New-Object System.Collections.Generic.List[object]
    $perfis = "$HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\ProfileList"
    foreach ($p in Get-ChildItem -LiteralPath $perfis) {
        $sid = $p.PSChildName
        if ($sid -notmatch '^S-1-5-21-[\d-]+$') { continue }
        if (Test-Path -LiteralPath "Registry::HKEY_USERS\$sid") {
            $lista.Add([pscustomobject]@{ Root = "Registry::HKEY_USERS\$sid"; Unload = $null })
            continue
        }
        $dat = Join-Path ([Environment]::ExpandEnvironmentVariables([string]$p.GetValue('ProfileImagePath'))) 'NTUSER.DAT'
        if (-not (Test-Path -LiteralPath $dat)) { continue }
        $nome = 'CE_' + ($sid -replace '[^0-9]', '')
        & reg.exe load "HKU\$nome" "$dat" 2>&1 | Out-Null
        if ($LASTEXITCODE -eq 0) { $lista.Add([pscustomobject]@{ Root = "Registry::HKEY_USERS\$nome"; Unload = $nome }) }
    }
    $padrao = [Environment]::ExpandEnvironmentVariables([string](Get-Item -LiteralPath $perfis).GetValue('Default'))
    $dat = Join-Path $padrao 'NTUSER.DAT'
    if ($padrao -and (Test-Path -LiteralPath $dat)) {
        & reg.exe load 'HKU\CE_Default' "$dat" 2>&1 | Out-Null
        if ($LASTEXITCODE -eq 0) { $lista.Add([pscustomobject]@{ Root = 'Registry::HKEY_USERS\CE_Default'; Unload = 'CE_Default' }) }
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

function Set-CeUserValue([string]$Sub, [string]$Name, $Value, [string]$Kind = 'DWord') {
    foreach ($h in (Get-CeHives)) { Set-CeValue "$($h.Root)\$Sub" $Name $Value $Kind }
}

function Remove-CeUserValue([string]$Sub, [string]$Name) {
    foreach ($h in (Get-CeHives)) { Remove-CeValue "$($h.Root)\$Sub" $Name }
}

# ---------- arquivos (imagens) ----------
function Get-CeFile($cfg, [string]$prefixo) {
    if (-not $cfg.url) { throw 'O console não tem endereço público configurado (App:PublicUrl): a máquina não tem de onde baixar a imagem.' }
    New-Item -ItemType Directory -Path $Base -Force | Out-Null
    $destino = Join-Path $Base ($prefixo + '-' + $cfg.sha256.Substring(0, 16).ToLowerInvariant() + $cfg.ext)
    if ((Test-Path -LiteralPath $destino) -and (Get-FileHash -LiteralPath $destino -Algorithm SHA256).Hash -eq $cfg.sha256) { return $destino }
    [Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12
    $tmp = "$destino.baixando"
    Invoke-WebRequest -Uri $cfg.url -OutFile $tmp -UseBasicParsing -TimeoutSec 120
    if ((Get-FileHash -LiteralPath $tmp -Algorithm SHA256).Hash -ne $cfg.sha256) {
        Remove-Item -LiteralPath $tmp -Force
        throw 'A imagem baixada não confere com a enviada ao console (hash diferente).'
    }
    Move-Item -LiteralPath $tmp -Destination $destino -Force
    Get-ChildItem -LiteralPath $Base -Filter "$prefixo-*" | Where-Object { $_.FullName -ne $destino } | Remove-Item -Force -ErrorAction SilentlyContinue
    $script:Mudou = $true
    return $destino
}

function Get-CeEdition { [string](Get-Item -LiteralPath "$HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion").GetValue('EditionID') }

# Reaplica o papel de parede nas sessoes abertas: tarefa unica para o grupo Usuarios (roda na sessao de cada um) e apagada em seguida.
function Update-CeDesktop([string]$arquivo) {
    $codigo = "Add-Type -TypeDefinition 'using System.Runtime.InteropServices; public static class CeW { [DllImport(""user32.dll"", CharSet = CharSet.Unicode)] public static extern int SystemParametersInfo(int a, int b, string c, int d); }'; [CeW]::SystemParametersInfo(20, 0, '$arquivo', 3) | Out-Null"
    $cod = [Convert]::ToBase64String([Text.Encoding]::Unicode.GetBytes($codigo))
    $nome = 'Cybereyes-PapelDeParede'
    try {
        $acao = New-ScheduledTaskAction -Execute 'powershell.exe' -Argument "-NoProfile -NonInteractive -WindowStyle Hidden -EncodedCommand $cod"
        $quem = New-ScheduledTaskPrincipal -GroupId 'S-1-5-32-545' -RunLevel Limited
        Register-ScheduledTask -TaskName $nome -Action $acao -Principal $quem -Force | Out-Null
        Start-ScheduledTask -TaskName $nome
        Start-Sleep -Seconds 6
    } catch {
        $script:Aviso = 'Aplicado; as sessões abertas veem a imagem no próximo logon.'
    } finally {
        Unregister-ScheduledTask -TaskName $nome -Confirm:$false -ErrorAction SilentlyContinue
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
    Set-CeValue $Csp 'DesktopImagePath' $arquivo 'String'
    Set-CeValue $Csp 'DesktopImageUrl' $arquivo 'String'
    Set-CeValue $Csp 'DesktopImageStatus' 1
    if ($script:Mudou) { Update-CeDesktop $arquivo }
}
function Undo-wallpaper($c) {
    Remove-CeUserValue 'Software\Microsoft\Windows\CurrentVersion\Policies\System' 'Wallpaper'
    Remove-CeUserValue 'Software\Microsoft\Windows\CurrentVersion\Policies\System' 'WallpaperStyle'
    foreach ($n in 'DesktopImagePath', 'DesktopImageUrl', 'DesktopImageStatus') { Remove-CeValue $Csp $n }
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
    if ($desligados.Count -gt 0) {
        Set-NetFirewallProfile -Profile Domain, Private, Public -Enabled True
        $script:Mudou = $true
    }
}
function Undo-firewall($c) { }

function Set-defender($c) {
    try { $s = Get-MpComputerStatus } catch { throw [System.NotSupportedException]::new('Microsoft Defender indisponível nesta máquina.') }
    if (-not $s.AMServiceEnabled -or [string]$s.AMRunningMode -match 'Passive|EDR') {
        throw [System.NotSupportedException]::new('Microsoft Defender em modo passivo ou desligado (outro antivírus ativo).')
    }
    $p = Get-MpPreference
    if ($p.DisableRealtimeMonitoring) { Set-MpPreference -DisableRealtimeMonitoring $false; $script:Mudou = $true }
    if ($c.pua -and $p.PUAProtection -ne 1) { Set-MpPreference -PUAProtection Enabled; $script:Mudou = $true }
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
    $script:Mudou = $true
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
    if ($null -ne $ac -and ($null -eq $atual -or $atual[0] -ne [int]$ac * 60)) { & powercfg.exe /setacvalueindex SCHEME_CURRENT $sub $setting ([int]$ac * 60) | Out-Null; $script:Mudou = $true }
    if ($null -ne $dc -and ($null -eq $atual -or $atual[1] -ne [int]$dc * 60)) { & powercfg.exe /setdcvalueindex SCHEME_CURRENT $sub $setting ([int]$dc * 60) | Out-Null; $script:Mudou = $true }
}
function Set-power($c) {
    Set-CePower 'SUB_VIDEO' 'VIDEOIDLE' $c.monitorAcMinutes $c.monitorDcMinutes
    Set-CePower 'SUB_SLEEP' 'STANDBYIDLE' $c.sleepAcMinutes $c.sleepDcMinutes
    if ($script:Mudou) { & powercfg.exe /setactive SCHEME_CURRENT | Out-Null }
    if ($c.disableHibernate) {
        $h = (Get-Item -LiteralPath "$HKLM\SYSTEM\CurrentControlSet\Control\Power").GetValue('HibernateEnabled', 0)
        if ($h -ne 0) { & powercfg.exe /hibernate off | Out-Null; $script:Mudou = $true }
    }
}
function Undo-power($c) { }

function Set-timezone($c) {
    if ((Get-TimeZone).Id -ne $c.id) { Set-TimeZone -Id ([string]$c.id); $script:Mudou = $true }
}
function Undo-timezone($c) { }

function Get-CeShortcutPath($c) { Join-Path (Join-Path $env:PUBLIC 'Desktop') ([string]$c.name + '.url') }
function Set-shortcut($c) {
    $arquivo = Get-CeShortcutPath $c
    $conteudo = "[InternetShortcut]`r`nURL=$($c.url)`r`n"
    if ((Test-Path -LiteralPath $arquivo) -and ([IO.File]::ReadAllText($arquivo) -ceq $conteudo)) { return }
    [IO.File]::WriteAllText($arquivo, $conteudo, [Text.Encoding]::ASCII)
    $script:Mudou = $true
}
function Undo-shortcut($c) {
    $arquivo = Get-CeShortcutPath $c
    if (Test-Path -LiteralPath $arquivo) { Remove-Item -LiteralPath $arquivo -Force; $script:Mudou = $true }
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
    if ($c.hive -eq 'HKLM') { Remove-CeValue "$HKLM\$($c.path)" ([string]$c.name) }
    else { Remove-CeUserValue ([string]$c.path) ([string]$c.name) }
}

function Set-CeList([string]$Path, [string[]]$itens) {
    $atual = @()
    if (Test-Path -LiteralPath $Path) {
        $k = Get-Item -LiteralPath $Path
        $atual = @($k.GetValueNames() | Sort-Object { $n = 0; [void][int]::TryParse($_, [ref]$n); $n } | ForEach-Object { [string]$k.GetValue($_) })
    }
    if ((@($atual) -join "`n") -ceq (@($itens) -join "`n")) { return }
    Remove-CeKey $Path
    if ($itens.Count -gt 0) {
        New-Item -Path $Path -Force | Out-Null
        for ($i = 0; $i -lt $itens.Count; $i++) { New-ItemProperty -LiteralPath $Path -Name ([string]($i + 1)) -Value $itens[$i] -PropertyType String -Force | Out-Null }
    }
    $script:Mudou = $true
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
        Set-CeList "$k\URLBlocklist" ([string[]]@($c.blockedUrls))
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

# ---------- execucao ----------
$resultados = New-Object System.Collections.Generic.List[object]
$falhou = $false
function Invoke-CeItem($item, [string]$verbo, [string]$ok) {
    $script:Mudou = $false
    $script:Aviso = ''
    try {
        $funcao = Get-Command "$verbo-$($item.type)" -CommandType Function -ErrorAction SilentlyContinue
        if (-not $funcao) { throw [System.NotSupportedException]::new("Configuração '$($item.type)' desconhecida por este script.") }
        & $funcao $item.config
        $status = if ($script:Mudou) { $ok } else { 'ok' }
        $resultados.Add([pscustomobject]@{ key = $item.key; status = $status; message = $script:Aviso })
    } catch [System.NotSupportedException] {
        $resultados.Add([pscustomobject]@{ key = $item.key; status = 'unsupported'; message = $_.Exception.Message })
    } catch {
        $script:falhou = $true
        $resultados.Add([pscustomobject]@{ key = $item.key; status = 'error'; message = $_.Exception.Message })
    }
}

try {
    $plano = [Text.Encoding]::UTF8.GetString([Convert]::FromBase64String($Entrada)) | ConvertFrom-Json
    foreach ($item in @($plano.remove)) { if ($item) { Invoke-CeItem $item 'Undo' 'removed' } }
    foreach ($item in @($plano.apply)) { if ($item) { Invoke-CeItem $item 'Set' 'applied' } }
} finally {
    Close-CeUserHives
}

$json = ConvertTo-Json -InputObject @{ results = [object[]]$resultados.ToArray() } -Depth 4 -Compress
Write-Output ('JSONB64:' + [Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes($json)))
if ($falhou) { exit 1 }
exit 0
