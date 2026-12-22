# Windows x64, PowerShell 7, Inno Setup 7.1.1 x64. No installation or certificate changes.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Compiler,
    [Parameter(Mandatory)][string]$Exe,
    [Parameter(Mandatory)][string]$SourceRoot,
    [Parameter(Mandatory)][string]$BuildDirectory
)
$ErrorActionPreference='Stop'
$tool=(Resolve-Path -LiteralPath $Compiler).Path
if ((Get-FileHash -LiteralPath $tool).Hash -ne 'E0F9F1DC32032650C6629F6DEE41EB6D20BA140E4E3C07C25D8A24F9BA781644') {throw 'Expected Inno Setup 7.1.1 x64 compiler'}
if ((Get-AuthenticodeSignature -LiteralPath $tool).Status -ne 'Valid') {throw 'Invalid compiler signature'}
if ((Get-FileHash -LiteralPath $Exe).Hash -ne 'D10D10056C334F1774A2C453BC8CCE61E8700DFE23A5B70CDACBA841284FD8D0') {throw 'Wrong Test 2 EXE'}
$icon=Join-Path $SourceRoot 'assets\LumiZoom.ico'
$license=Join-Path $SourceRoot 'LICENSE'
if ((Get-FileHash -LiteralPath $icon).Hash -ne '5BA6717DAB117AF72D2BFF8367E945769CD524F56937D3377331AE1CBBF689C7') {throw 'Wrong icon'}
if ((Get-FileHash -LiteralPath $license).Hash -ne '5988B5C1A33B5D5FB7EBA31C5C51EBC486F891B8C7D63CB8F16BD992EB849511') { throw 'Unexpected license file' }
if (Test-Path -LiteralPath $BuildDirectory) {throw 'Specify a new build folder'}
$stage=(New-Item -ItemType Directory -Path $BuildDirectory).FullName
$payload=New-Item -ItemType Directory -Path "$stage\input"
Copy-Item -LiteralPath $Exe -Destination "$payload\LumiZoom.exe"
Copy-Item -LiteralPath $icon,$license -Destination $payload.FullName
$script=Join-Path $stage 'LumiZoom-Test2.iss'
$spec=[IO.File]::ReadAllText((Join-Path $PSScriptRoot 'LumiZoom-Test2.iss')).ReplaceLineEndings([Environment]::NewLine)
[IO.File]::WriteAllText($script,$spec,[Text.UTF8Encoding]::new($true))
foreach($file in Get-ChildItem -LiteralPath $payload.FullName -File){$file.LastWriteTimeUtc=[datetime]::new(2026,12,21,23,45,0,[DateTimeKind]::Utc)}
& $tool --no-ide-signtools --no-signing $script
if ($LASTEXITCODE) {throw 'ISCC failed'}
$result=Get-Item -LiteralPath "$stage\out\LumiZoom-RC6-Test2-Setup-x64.exe"
Write-Host "Compiler $(& $tool --version)"
Write-Host "Setup SHA256 $((Get-FileHash -LiteralPath $result.FullName).Hash) bytes=$($result.Length)"
