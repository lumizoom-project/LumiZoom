# Windows integration test. Only use the disposable GitHub-hosted desktop.
[CmdletBinding()]
param([Parameter(Mandatory)][string]$Setup)
$ErrorActionPreference='Stop'
if ($env:GITHUB_ACTIONS -ne 'true' -or $env:RUNNER_ENVIRONMENT -ne 'github-hosted') {
    throw 'Only run this integration test in the disposable GitHub job.'
}
$Setup=(Resolve-Path -LiteralPath $Setup).Path
$hash=(Get-FileHash -LiteralPath $Setup).Hash
Write-Host "Installer SHA256 $hash"
$folder=Join-Path $env:LOCALAPPDATA 'Programs\LumiZoom RC6 Test 2'
$exe=Join-Path $folder 'LumiZoom.exe'
$start=Join-Path ([Environment]::GetFolderPath('Programs')) 'LumiZoom RC6 Test 2.lnk'
$desktop=Join-Path ([Environment]::GetFolderPath('DesktopDirectory')) 'LumiZoom RC6 Test 2.lnk'
$uninstall='Software\Microsoft\Windows\CurrentVersion\Uninstall\{2EB71A65-59C3-4BA0-9AB5-CDC8525D89E2}_is1'
$runPath='HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'
$os=Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion'
Write-Host "HOST $($os.ProductName) $($os.CurrentBuild).$($os.UBR)"
foreach ($path in $folder,$start,$desktop,"HKCU:\$uninstall","HKLM:\$uninstall") {
    if (Test-Path -LiteralPath $path) {throw "Test target already exists: $path"}
}
if(Get-Process LumiZoom -ErrorAction SilentlyContinue){throw 'Existing app instance'}
function Invoke-Wizard([string]$Path,[string]$Extra,[string]$LogName) {
    $log=Join-Path $env:RUNNER_TEMP $LogName
    $argsText='/SP- /VERYSILENT /SUPPRESSMSGBOXES /NORESTART /LANG=polish /LOG="'+$log+'" '+$Extra
    $p=Start-Process -FilePath $Path -ArgumentList $argsText -WindowStyle Hidden -PassThru -Wait
    Write-Host "Wizard $LogName exit code $($p.ExitCode)"
    if ($p.ExitCode -ne 0) {
        Get-Content -LiteralPath $log -Tail 18
        throw "Failed: $LogName"
    }
}
function Assert-TestLink([string]$Link) {
    if (!(Test-Path -LiteralPath $Link -PathType Leaf)) { throw "Missing $Link" }
    $shell=New-Object -ComObject WScript.Shell
    $shortcut=$shell.CreateShortcut($Link)
    if ($shortcut.TargetPath -ne $exe -or $shortcut.WorkingDirectory -ne $folder) {throw 'Bad shortcut path'}
    Write-Host "PASS shortcut $([IO.Path]::GetFileName($Link)) points to installed EXE"
}
function Assert-NoStartup {
    $key=Get-Item -LiteralPath $runPath -ErrorAction SilentlyContinue
    if ($key) {
        foreach ($name in $key.GetValueNames()) {
            if (($name+' '+$key.GetValue($name)) -match 'LumiZoom|TrayLiveZoom') { throw 'Unexpected Run value' }
        }
    }
    if (Get-ChildItem -LiteralPath ([Environment]::GetFolderPath('Startup')) -ErrorAction SilentlyContinue | Where-Object Name -like '*LumiZoom*') { throw 'Unexpected Startup shortcut' }
}
function Get-TestCerts {
    foreach ($s in 'Cert:\CurrentUser\Root','Cert:\CurrentUser\TrustedPeople','Cert:\LocalMachine\Root','Cert:\LocalMachine\TrustedPeople') {
        Get-ChildItem -LiteralPath $s | Where-Object Subject -match 'LumiZoom' | ForEach-Object {$_.Thumbprint}
    }
}
$before=@(Get-TestCerts) -join ','
Assert-NoStartup
Invoke-Wizard $Setup '' 'install.log'
$actual=(Get-FileHash -LiteralPath $exe).Hash
Write-Host "Installed SHA256 $actual"
if ($actual -ne 'D10D10056C334F1774A2C453BC8CCE61E8700DFE23A5B70CDACBA841284FD8D0') {throw 'Wrong installed program'}
if (!(Test-Path -LiteralPath "$folder\LICENSE.txt") -or (Test-Path -LiteralPath "$folder\Prepare-LumiZoom.ps1")) {throw 'Unexpected payload'}
$registration=Get-ItemProperty -LiteralPath "HKCU:\$uninstall"
if ($registration.DisplayName -ne 'LumiZoom RC6 Test 2' -or $registration.DisplayVersion -ne '1.0.0.12' -or (Test-Path -LiteralPath "HKLM:\$uninstall")) {throw 'Incorrect uninstall registration'}
Write-Host 'PASS per-user installation, uninstall registration and license'
Assert-TestLink $start
if (Test-Path -LiteralPath $desktop) {throw 'Unexpected desktop icon'}
if ((@(Get-TestCerts) -join ',') -ne $before) {throw 'Unexpected LumiZoom trust changes'}
Assert-NoStartup
Write-Host 'PASS no desktop shortcut by default, no autostart or LumiZoom trust changes'
Start-Process -FilePath explorer.exe -ArgumentList ('"'+$start+'"') -WindowStyle Hidden
Start-Sleep -Seconds 6
$running=Get-Process LumiZoom | Where-Object Path -eq $exe | Select-Object -First 1
if (!$running) { throw 'Launch from the installed Start shortcut failed' }
& (Join-Path $PSScriptRoot '..\Test-Desktop.ps1') -App $running -ExpectedExe $exe -LogFolder "$env:LOCALAPPDATA\LumiZoom\RC6-Test2"
Invoke-Wizard $Setup '/TASKS="desktopicon"' 'reinstall.log'
Assert-TestLink $desktop
Assert-TestLink $start
if ((Get-FileHash -LiteralPath $exe).Hash -ne $actual) {throw 'Reinstall changed app'}
Write-Host 'PASS reinstall and optional desktop icon'
$remover=Join-Path $folder 'unins000.exe'
Invoke-Wizard $remover '' 'uninstall.log'
Start-Sleep -Seconds 3
foreach ($path in $exe,$remover,$start,$desktop,"HKCU:\$uninstall") {
    if (Test-Path -LiteralPath $path) {throw "Remaining file or registration: $path"}
}
Assert-NoStartup
if ((@(Get-TestCerts) -join ',') -ne $before) {throw 'Unexpected LumiZoom trust changes'}
Write-Host 'PASS uninstall removed binaries, shortcuts and registration'
