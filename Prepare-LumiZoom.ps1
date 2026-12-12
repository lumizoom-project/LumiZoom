param([switch]$Remove)
$ErrorActionPreference = 'Stop'
$root = 'Cert:\LocalMachine\Root'
$my = 'Cert:\LocalMachine\My'
$exe = Join-Path $PSScriptRoot 'LumiZoom.exe'
$marker = Join-Path $PSScriptRoot 'LumiZoom-uiaccess-thumbprint.txt'
$log = Join-Path $PSScriptRoot 'LumiZoom-UIAccess.log'

function Read-OwnedThumbprint {
    if (-not (Test-Path -LiteralPath $marker)) { return }
    $value = (Get-Content -LiteralPath $marker -Raw).Trim()
    if ($value -notmatch '\A[0-9A-Fa-f]{40}\z') { throw 'Invalid LumiZoom certificate marker.' }
    return $value
}

function Remove-OwnedRoot([string]$Thumbprint) {
    if (-not $Thumbprint) { return }
    $path = Join-Path $root $Thumbprint
    if (Test-Path -LiteralPath $path) {
        $entry = Get-Item -LiteralPath $path
        if ($entry.Subject -notmatch '\ACN=LumiZoom Consent Test [0-9a-f]{32}\z') {
            throw 'Certificate does not belong to this installer; left unchanged.'
        }
        Remove-Item -LiteralPath $path
    }
}

$previous = $null
$newThumb = $null
$cert = $null
$committed = $false
try {
    $previous = Read-OwnedThumbprint
    if ($Remove) {
        Remove-OwnedRoot $previous
        if (Test-Path -LiteralPath $marker) { Remove-Item -LiteralPath $marker }
        exit 0
    }

    if ((Get-AuthenticodeSignature -LiteralPath $exe).Status -ne 'NotSigned') {
        throw 'Expected an unsigned release binary; refused to replace its existing signature.'
    }

    $opts = @{
        Type = 'CodeSigningCert'
        Subject = ('CN=LumiZoom Consent Test ' + [Guid]::NewGuid().ToString('N'))
        CertStoreLocation = $my
        KeyExportPolicy = 'NonExportable'
        HashAlgorithm = 'SHA256'
        NotAfter = (Get-Date).AddYears(2)
    }
    $cert = New-SelfSignedCertificate @opts
    $newThumb = $cert.Thumbprint
    $public = [System.Security.Cryptography.X509Certificates.X509Certificate2]::new($cert.RawData)
    $store = [System.Security.Cryptography.X509Certificates.X509Store]::new('Root', 'LocalMachine')
    try {
        $store.Open([System.Security.Cryptography.X509Certificates.OpenFlags]::ReadWrite)
        $store.Add($public)
    } finally { $store.Close(); $public.Dispose() }

    $signed = Set-AuthenticodeSignature -FilePath $exe -Certificate $cert -HashAlgorithm SHA256
    if ($signed.Status -ne 'Valid' -or $signed.SignerCertificate.Thumbprint -ne $newThumb) {
        throw ('LumiZoom Authenticode validation failed: ' + $signed.StatusMessage)
    }
    $cert.Dispose()
    Remove-Item -LiteralPath (Join-Path $my $newThumb) -DeleteKey
    $finalSignature = Get-AuthenticodeSignature -LiteralPath $exe
    if ($finalSignature.Status -ne 'Valid' -or $finalSignature.SignerCertificate.Thumbprint -ne $newThumb) {
        throw 'LumiZoom signature failed verification after deletion of the private key.'
    }

    Set-Content -LiteralPath $marker -Value $newThumb -Encoding ASCII
    $committed = $true
    if ($previous -and $previous -ne $newThumb) {
        try { Remove-OwnedRoot $previous } catch { Add-Content -LiteralPath $log -Value ("Old local root cleanup: " + $_.Exception.Message) }
    }
    Add-Content -LiteralPath $log -Value 'LumiZoom.exe signature verified; temporary signing key deleted.'
    exit 0
} catch {
    $message = $_.Exception.Message
    try { Add-Content -LiteralPath $log -Value $message } catch {}
    if ($newThumb -and -not $committed) {
        try { if ($cert) { $cert.Dispose() } } catch {}
        try {
            $keyPath = Join-Path $my $newThumb
            if (Test-Path -LiteralPath $keyPath) { Remove-Item -LiteralPath $keyPath -DeleteKey }
        } catch { try { Add-Content -LiteralPath $log -Value ("Key cleanup failed: " + $_.Exception.Message) } catch {} }
        try { Remove-OwnedRoot $newThumb } catch { try { Add-Content -LiteralPath $log -Value ("Root cleanup failed: " + $_.Exception.Message) } catch {} }
    }
    [Console]::Error.WriteLine($message)
    exit 1
}

