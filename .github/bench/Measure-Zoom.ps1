# Run only on an ephemeral GitHub-hosted desktop. Do not send clicks or open any media.
param([Parameter(Mandatory)] [string]$Sdk, [Parameter(Mandatory)] [string]$Work)
$ErrorActionPreference = 'Stop'
if ($env:GITHUB_ACTIONS -ne 'true' -or $env:RUNNER_ENVIRONMENT -ne 'github-hosted') {
    throw 'Only for a disposable GitHub-hosted runner.'
}
if (Get-Process LumiZoom -ErrorAction SilentlyContinue) { throw 'LumiZoom is already running' }
Add-Type -TypeDefinition @'
using System;
using System.Diagnostics;
using System.Threading;
using System.Runtime.InteropServices;
using System.Globalization;
public static class ZoomPerf {
    [DllImport("advapi32.dll",SetLastError=true)] static extern bool OpenProcessToken(IntPtr h,uint access,out IntPtr token);
    [DllImport("advapi32.dll",SetLastError=true)] static extern bool GetTokenInformation(IntPtr t,int kind,out int value,int len,out int bytes);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
    [DllImport("kernel32.dll")] static extern bool QueryProcessCycleTime(IntPtr p,out ulong cycles);
    [DllImport("Magnification.dll")] static extern bool MagInitialize();
    [DllImport("Magnification.dll")] static extern bool MagUninitialize();
    [DllImport("Magnification.dll")] static extern bool MagGetFullscreenTransform(out float z,out int x,out int y);
    [DllImport("user32.dll")] static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")] static extern int GetSystemMetrics(int i);
    [DllImport("user32.dll")] static extern void keybd_event(byte k,byte scan,uint flags,UIntPtr info);
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr w,int command);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr w);

    static int ReadUI(Process p) {
        if (!OpenProcessToken(p.Handle,8,out var t)) throw new Exception("OpenProcessToken failed");
        try {
            if (!GetTokenInformation(t,26,out int ui,4,out _)) throw new Exception("GetTokenInformation failed");
            return ui;
        } finally { CloseHandle(t); }
    }
    static ulong Cycles(Process p) {
        if (!QueryProcessCycleTime(p.Handle,out var count)) throw new Exception("QueryProcessCycleTime failed");
        return count;
    }
    static void Check(int scale,out int x,out int y) {
        if(!MagGetFullscreenTransform(out var z,out x,out y) || Math.Abs(z-scale)>0.001)
            throw new Exception($"Scale {z} instead of {scale}");
    }
    static void Toggle(int scale) {
        // Both applications register Ctrl+Alt+Shift+9 by default.
        byte[] keys = {0x11,0x12,0x10,0x39};
        foreach (byte k in keys) keybd_event(k,0,0,UIntPtr.Zero);
        Thread.Sleep(45);
        for (int i=keys.Length-1; i>=0; i--) keybd_event(keys[i],0,2,UIntPtr.Zero);
        Thread.Sleep(950);
        Check(scale,out _,out _);
    }
    static void Move(int w,int h,double t) {
        // Inner 40% of the screen keeps the RC5 viewport off the edges.
        double phase=Math.PI*t;
        if(!SetCursorPos((int)Math.Round(w*(0.5+0.20*Math.Sin(phase))),
                         (int)Math.Round(h*(0.5+0.15*Math.Sin(phase*2)))))
            throw new Exception("Cannot move cursor");
    }
    static void Measure(string build,int round,Process app,Process dwm,string mode,int scale,int seconds) {
        int w=GetSystemMetrics(0), h=GetSystemMetrics(1);
        bool moving=mode=="moving";
        Check(scale,out int previousX,out int previousY);
        int changes=0,steps=0,reads=0,ramReads=0;
        double ws=0, priv=0;
        app.Refresh(); dwm.Refresh();
        var c0=app.TotalProcessorTime;
        var d0=dwm.TotalProcessorTime;
        var y0=Cycles(app);
        var stop=Stopwatch.StartNew();
        while (stop.Elapsed.TotalSeconds<seconds) {
            double elapsed=stop.Elapsed.TotalSeconds;
            if(moving){ Move(w,h,elapsed); steps++; }
            if(elapsed>=reads*0.05){
                Check(scale,out int x,out int y);
                if (previousX!=x || previousY!=y) changes++;
                previousX=x; previousY=y; reads++;
            }
            if(elapsed>=ramReads*0.5){
                app.Refresh();
                ws+=app.WorkingSet64;
                priv+=app.PrivateMemorySize64;
                ramReads++;
            }
            Thread.Sleep(moving ? 12 : 30);
        }
        double dt=stop.Elapsed.TotalSeconds;
        var y1=Cycles(app);
        app.Refresh(); dwm.Refresh();
        double cpu=(app.TotalProcessorTime-c0).TotalMilliseconds;
        double compositor=(dwm.TotalProcessorTime-d0).TotalMilliseconds;
        Check(scale,out _,out _);
        if(app.HasExited || (moving && changes<seconds*5)) throw new Exception("Zoom was not tracking");
        Console.WriteLine(FormattableString.Invariant(
            $"RESULT,{build},{round},{mode},{dt:F3},{cpu:F4},{cpu/dt:F4},{(y1-y0)/dt/1e6:F4},{ws/ramReads/1048576:F3},{priv/ramReads/1048576:F3},{compositor/dt:F4},{steps},{changes},{reads}"));
    }
    public static void Run(Process app,Process dwm,string build,int round) {
        int ui=ReadUI(app);
        if(ui != (build=="RC5"?1:0))throw new Exception("Wrong token");
        if(!MagInitialize())throw new Exception("Cannot open observer");
        try {
            int w=GetSystemMetrics(0),h=GetSystemMetrics(1);
            Console.WriteLine($"READY {build} round {round} pid {app.Id} UIAccess={ui} screen {w}x{h} DWM={dwm.Id}");
            Check(1,out _,out _);
            if(!SetCursorPos(w/8,h/8))throw new Exception("Desktop unavailable");
            Thread.Sleep(650);
            Measure(build,round,app,dwm,"initial",1,4);
            if(build=="RC6"){
                app.Refresh();
                if (app.MainWindowTitle!="LumiZoom RC6 Test 1")throw new Exception("Missing pilot panel");
                var panel=app.MainWindowHandle;
                ShowWindow(panel,7);
                Thread.Sleep(600);
                if (!IsIconic(panel)) throw new Exception("Cannot minimize pilot panel");
            }
            Move(w,h,0);
            Toggle(2);
            // Warm up both paths and their JIT before the measured passes.
            var warm=Stopwatch.StartNew();
            while(warm.ElapsedMilliseconds<2000){Move(w,h,warm.Elapsed.TotalSeconds);Thread.Sleep(12);}
            Move(w,h,0);
            Thread.Sleep(550);
            Measure(build,round,app,dwm,"still",2,10);
            Measure(build,round,app,dwm,"moving",2,12);
            Move(w,h,0);
            Thread.Sleep(350);
            Toggle(1);
            Measure(build,round,app,dwm,"off",1,6);
        } finally { MagUninitialize(); }
    }
}
'@
$stage=Join-Path $Work 'stage'
New-Item -ItemType Directory -Force "$stage\Assets" | Out-Null
Add-Type -AssemblyName System.Drawing
$master = [Drawing.Image]::FromFile((Resolve-Path 'RC6/LumiZoom-icon-master.png').Path)
try {
  foreach ($asset in @(@('StoreLogo.png',50),@('Square150x150Logo.png',150),@('Square44x44Logo.png',44))) {
    $dim = [int]$asset[1]
    $bitmap = [Drawing.Bitmap]::new($dim,$dim)
    try {
      $g = [Drawing.Graphics]::FromImage($bitmap)
      try { $g.InterpolationMode = 'HighQualityBicubic'; $g.DrawImage($master,0,0,$dim,$dim) }
      finally { $g.Dispose() }
      $bitmap.Save("$stage\Assets\$($asset[0])",[Drawing.Imaging.ImageFormat]::Png)
    } finally { $bitmap.Dispose() }
  }
} finally { $master.Dispose() }

$cert=$null
$registered=@{}
try {
    $cert=New-SelfSignedCertificate -Subject 'CN=LumiZoom Benchmark' -Type CodeSigningCert -CertStoreLocation Cert:\CurrentUser\My -NotAfter (Get-Date).AddDays(1) -KeyExportPolicy NonExportable
    Export-Certificate -Cert $cert -FilePath "$Work\lab.cer" | Out-Null
    foreach($store in 'Cert:\LocalMachine\Root','Cert:\LocalMachine\TrustedPeople'){
        Import-Certificate -FilePath "$Work\lab.cer" -CertStoreLocation $store | Out-Null
    }
    foreach($version in 'RC5','RC6') {
        Copy-Item -LiteralPath "$Work\$version\LumiZoom.exe" -Destination $stage -Force
        $exe="$stage\LumiZoom.exe"
        $expected=if($version -eq 'RC5'){'608465421182E666AB78D87E603532BC1D90A60087C64A1CFFB44A52FA58D9DE'}else{'76707D6BCE1C9456496DA8C48E7556AD408A42C8174212F155EC7E209FA8E7B6'}
        $hash=(Get-FileHash $exe).Hash
        Write-Host "INPUT $version SHA256 $hash"
        if ($hash -ne $expected) { throw 'Binary mismatch before lab signing' }
        $name="LumiZoom.Benchmark.$version"
        $manifest=(Get-Content 'RC6/packaging/AppxManifest.xml' -Raw).Replace('LumiZoom.RC6.CursorTest',$name).Replace('CN=LumiZoom RC6 Lab','CN=LumiZoom Benchmark').Replace('LumiZoom RC6 Test 1',"LumiZoom Bench $version")
        if ($version -eq 'RC5') {
            $manifest=$manifest.Replace('</Capabilities>','<rescap:Capability Name="uiAccess"/></Capabilities>')
            & "$Sdk\signtool.exe" sign /fd SHA256 /s My /sha1 $cert.Thumbprint $exe
            if ($LASTEXITCODE) {throw 'Signing RC5 failed'}
        }
        $manifest | Set-Content "$stage\AppxManifest.xml" -Encoding utf8
        & "$Sdk\makeappx.exe" pack /d $stage /p "$Work\$version.msix" /no
        if ($LASTEXITCODE) {throw 'Packing failed'}
        & "$Sdk\signtool.exe" sign /fd SHA256 /s My /sha1 $cert.Thumbprint "$Work\$version.msix"
        if ($LASTEXITCODE) {throw 'MSIX signing failed'}
        Add-AppxPackage -Path "$Work\$version.msix" -ErrorAction Stop
        $registered[$version]=Get-AppxPackage -Name $name
        if (!$registered[$version] -or (Get-FileHash (Join-Path $registered[$version].InstallLocation 'LumiZoom.exe')).Hash -ne (Get-FileHash $exe).Hash) {throw 'Registration mismatch'}
    }
    $os=Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion'
    $graphics=(Get-CimInstance Win32_VideoController).Name -join ','
    Write-Host "HOST $($os.ProductName) $($os.CurrentBuild).$($os.UBR) logical CPUs=$([Environment]::ProcessorCount) display=$graphics"
    Write-Host 'COLUMNS,version,round,mode,seconds,cpu_ms,cpu_ms_per_s,million_cycles_per_s,working_set_mib,private_mib,dwm_ms_per_s,positions,transform_changes,transform_reads'
    $n=0
    foreach ($version in 'RC5','RC6','RC6','RC5') {
        $n++
        $package=$registered[$version]
        if (Get-Process LumiZoom -ErrorAction SilentlyContinue) {throw 'Unexpected overlapping run'}
        $id="$($package.PackageFamilyName)!LumiZoom"
        Start-Process explorer.exe -ArgumentList "shell:AppsFolder\$id" -WindowStyle Hidden
        Start-Sleep -Seconds 5
        $running=Get-Process LumiZoom -ErrorAction Stop | Where-Object { $_.Path -eq (Join-Path $package.InstallLocation 'LumiZoom.exe') } | Select-Object -First 1
        if (!$running) { throw "Cannot find launched $version" }
        $dwm=Get-Process dwm | Where-Object SessionId -eq $running.SessionId | Select-Object -First 1
        if (!$dwm) { throw 'Desktop compositor missing' }
        [ZoomPerf]::Run($running,$dwm,$version,$n)
        # Scale has been verified at 100%. End only this test process on the disposable VM.
        if (!$running.HasExited) { $running.Kill(); $running.WaitForExit(4000) | Out-Null }
        Start-Sleep -Seconds 1
    }
} finally {
    foreach ($installed in $registered.Values) {
        if ($installed) { Remove-AppxPackage -Package $installed.PackageFullName -ErrorAction Continue }
    }
    if ($cert) {
        foreach ($store in 'Cert:\LocalMachine\TrustedPeople','Cert:\LocalMachine\Root','Cert:\CurrentUser\My') {
            $entry=Join-Path $store $cert.Thumbprint
            if (Test-Path -LiteralPath $entry) { Remove-Item -LiteralPath $entry -ErrorAction Continue }
        }
    }
}