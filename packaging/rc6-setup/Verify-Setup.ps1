# Windows integration test. Only use the disposable GitHub-hosted desktop.
[CmdletBinding()]
param([Parameter(Mandatory)][string]$Setup,[Parameter(Mandatory)][string]$SourceExe)
$ErrorActionPreference='Stop'
if ($env:GITHUB_ACTIONS -ne 'true' -or $env:RUNNER_ENVIRONMENT -ne 'github-hosted') {
    throw 'Only run this integration test in the disposable GitHub job.'
}
$Setup=(Resolve-Path -LiteralPath $Setup).Path
$hash=(Get-FileHash -LiteralPath $Setup).Hash
Write-Host "Installer SHA256 $hash"
$folder=Join-Path $env:LOCALAPPDATA 'Programs\LumiZoom RC6'
$exe=Join-Path $folder 'LumiZoom.exe'
$start=Join-Path ([Environment]::GetFolderPath('Programs')) 'LumiZoom RC6.lnk'
$desktop=Join-Path ([Environment]::GetFolderPath('DesktopDirectory')) 'LumiZoom RC6.lnk'
$uninstall='Software\Microsoft\Windows\CurrentVersion\Uninstall\{A5FB6844-5990-4427-97BF-82DFD685DE6C}_is1'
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
if ($actual -ne (Get-FileHash -LiteralPath $SourceExe).Hash) {throw 'Wrong installed program'}
if (!(Test-Path -LiteralPath "$folder\LICENSE.txt") -or (Test-Path -LiteralPath "$folder\Prepare-LumiZoom.ps1")) {throw 'Unexpected payload'}
$registration=Get-ItemProperty -LiteralPath "HKCU:\$uninstall"
if ($registration.DisplayName -ne 'LumiZoom RC6' -or $registration.DisplayVersion -ne '1.0.0.16' -or (Test-Path -LiteralPath "HKLM:\$uninstall")) {throw 'Incorrect uninstall registration'}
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
& (Join-Path $PSScriptRoot '..\Test-Desktop.ps1') -App $running -ExpectedExe $exe -LogFolder "$env:LOCALAPPDATA\LumiZoom\RC6"
function Assert-StartupEnabled {
    $command=Get-ItemPropertyValue -LiteralPath $runPath -Name 'LumiZoom RC6'
    if ($command -ne ('"'+$exe+'"')) { throw 'Incorrect sign-in command' }
}
function Test-StartupSwitch([bool]$Save) {
    $request=Start-Process -FilePath $exe -PassThru
    if (!$request.WaitForExit(6000)) {throw 'Failed to open settings in the existing instance'}
    [RC6Desktop]::ToggleStartup($tray.Id,$Save)
}
Assert-NoStartup
$tray=Start-Process -FilePath $exe -PassThru
Start-Sleep -Seconds 4
[RC6Desktop]::RequireTray($tray.Id)
Test-StartupSwitch $false
Assert-NoStartup
Test-StartupSwitch $true
Assert-StartupEnabled
Test-StartupSwitch $true
Assert-NoStartup
Test-StartupSwitch $true
Assert-StartupEnabled
[RC6Desktop]::Stop($tray.Id)
if (!$tray.WaitForExit(7000) -or $tray.ExitCode -ne 0) {throw 'Failed to exit tray'}
Write-Host 'PASS installed Controls switch, Cancel, Save on, Save off and re-enable'
Invoke-Wizard $Setup '/TASKS="desktopicon"' 'reinstall.log'
Assert-StartupEnabled
Write-Host 'PASS reinstall retained the opt-in sign-in command'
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
Write-Host 'PASS uninstall removed binaries, shortcuts, registration and sign-in command'
