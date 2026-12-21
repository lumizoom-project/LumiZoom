# Run on a disposable copy of the complete Store payload after dotnet publish.
# Either supply a code-signing certificate or stage an externally signed EXE.
# The resulting MSIX is for Store ingestion. Signing a lab MSIX is a separate step.
[CmdletBinding()]
param(
    [Parameter(Mandatory)] [string] $Stage,
    [Parameter(Mandatory)] [string] $OutputPath,
    [Parameter(Mandatory)] [string] $MakeAppxPath,
    [System.Security.Cryptography.X509Certificates.X509Certificate2] $SigningCertificate
)
$ErrorActionPreference = 'Stop'
$exe = Join-Path $Stage 'LumiZoom.exe'
[xml]$manifest = Get-Content -LiteralPath (Join-Path $Stage 'AppxManifest.xml') -Raw -Encoding UTF8
if ($manifest.Package.Applications.Application.Executable -ne 'LumiZoom.exe' -or
    'uiAccess' -cnotin $manifest.Package.Capabilities.Capability.Name) {
    throw 'Expected the LumiZoom UIAccess package manifest.'
}
if (Test-Path -LiteralPath $OutputPath) { throw 'Choose a new MSIX output path.' }

$signature = Get-AuthenticodeSignature -LiteralPath $exe
if ($SigningCertificate) {
    if ($signature.Status -ne 'NotSigned') { throw 'Refusing to overwrite an existing EXE signature.' }
    Set-AuthenticodeSignature -LiteralPath $exe -Certificate $SigningCertificate -HashAlgorithm SHA256 | Out-Null
    $signature = Get-AuthenticodeSignature -LiteralPath $exe
    if ($signature.SignerCertificate.Thumbprint -ne $SigningCertificate.Thumbprint) { throw 'Unexpected EXE signer.' }
}
if ($signature.Status -ne 'Valid' -or $signature.SignatureType -ne 'Authenticode') {
    throw "LumiZoom.exe requires a valid embedded Authenticode signature before packaging. Status = $($signature.Status)"
}
$expected = (Get-FileHash -LiteralPath $exe -Algorithm SHA256).Hash
& $MakeAppxPath pack /d $Stage /p $OutputPath /no
if ($LASTEXITCODE -ne 0) { throw "MakeAppx failed with exit code $LASTEXITCODE" }

Add-Type -AssemblyName System.IO.Compression.FileSystem
$package = [IO.Compression.ZipFile]::OpenRead((Get-Item -LiteralPath $OutputPath).FullName)
try {
    $stream = $package.GetEntry('LumiZoom.exe').Open()
    try { $actual = (Get-FileHash -InputStream $stream -Algorithm SHA256).Hash }
    finally { $stream.Dispose() }
    if ($actual -ne $expected) { throw 'Reject this MSIX. Its EXE differs from the verified signed payload.' }
    Write-Host "Verified packaged LumiZoom.exe (Authenticode, SHA256 $actual)"
} finally { $package.Dispose() }
