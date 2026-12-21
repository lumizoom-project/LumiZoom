# Tests a lab package or the matching standalone EXE on a disposable GitHub runner.
[CmdletBinding()]
param(
    [Parameter(Mandatory)] [Diagnostics.Process]$App,
    [Parameter(Mandatory)] [string]$ExpectedExe,
    [Parameter(Mandatory)] [string]$LogFolder,
    [string]$Aumid
)
$ErrorActionPreference = 'Stop'
if ($env:GITHUB_ACTIONS -ne 'true' -or $env:RUNNER_ENVIRONMENT -ne 'github-hosted' -or
    $App.ProcessName -ne 'LumiZoom' -or $App.Path -ne $ExpectedExe) { throw 'Wrong process or environment.' }

if (-not ('Test2Desktop' -as [type])) {
Add-Type -TypeDefinition @'
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
public static class Test2Desktop {
    delegate bool Callback(IntPtr window,IntPtr data);
    [DllImport("user32.dll")] static extern bool EnumWindows(Callback callback,IntPtr data);
    [DllImport("user32.dll")] static extern bool EnumChildWindows(IntPtr parent,Callback callback,IntPtr data);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window,out uint pid);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr hwnd);
    [DllImport("user32.dll")] static extern IntPtr GetParent(IntPtr hwnd);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetWindowText(IntPtr hwnd,StringBuilder text,int max);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr SendMessageTimeout(IntPtr w,int msg,IntPtr wp,StringBuilder lp,int flags,int ms,out IntPtr result);
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr w,int msg,IntPtr wp,IntPtr lp);
    [DllImport("user32.dll")] static extern bool SetCursorPos(int x,int y);
    [DllImport("user32.dll")] static extern void keybd_event(byte k,byte scan,uint flags,UIntPtr info);
    [DllImport("Magnification.dll")] static extern bool MagInitialize();
    [DllImport("Magnification.dll")] static extern bool MagUninitialize();
    [DllImport("Magnification.dll")] static extern bool MagGetFullscreenTransform(out float z,out int x,out int y);

    static IntPtr Find(int id,bool settings) {
        IntPtr found=IntPtr.Zero;
        EnumWindows((w,unused)=>{
            GetWindowThreadProcessId(w,out uint pid);
            if(pid!=id)return true;
            var caption=new StringBuilder(160);
            GetWindowText(w,caption,160);
            var title=caption.ToString();
            if(settings ? IsWindowVisible(w) && title.StartsWith("LumiZoom") && title.EndsWith("RC6 Test 2")
                        : title=="LumiZoom.RC6.DailyTest.TrayWindow"){
                found=w;return false;
            }
            return true;
        },IntPtr.Zero);
        return found;
    }
    public static void RequireTray(int id) {
        if(Find(id,false)==IntPtr.Zero||Find(id,true)!=IntPtr.Zero) throw new Exception("Expected tray mode");
        Console.WriteLine($"Tray mode, no open settings, pid={id}");
    }
    public static void InspectSettings(int id,bool save) {
        IntPtr form=IntPtr.Zero;
        for(int i=0;i<60 && form==IntPtr.Zero;i++){ Thread.Sleep(150); form=Find(id,true); }
        if(form==IntPtr.Zero)throw new Exception("No visible Test 2 settings");
        Thread.Sleep(450);
        IntPtr submit=IntPtr.Zero;
        bool hint=false;
        EnumChildWindows(form,(child,unused)=>{
            if(!IsWindowVisible(child))return true;
            var text=new StringBuilder(350);
            SendMessageTimeout(child,13,(IntPtr)350,text,2,500,out _);
            string label=text.ToString();
            if(label.Contains("Ctrl + Alt + Shift + 9") && label.Contains("Esc"))hint=true;
            if(GetParent(child)==form && (label=="Save" || label=="Zapisz"))submit=child;
            return true;
        },IntPtr.Zero);
        Console.WriteLine($"Settings visible pid={id} shortcutHint={hint} saveButton={submit!=IntPtr.Zero}");
        if(!hint || submit==IntPtr.Zero)throw new Exception("Settings missing controls");
        if(!PostMessage(save ? submit : form,save ? 0x00F5 : 0x0010,IntPtr.Zero,IntPtr.Zero))throw new Exception("Cannot dismiss settings");
        Thread.Sleep(850);
        RequireTray(id);
    }
    public static void Stop(int id){
        IntPtr w=Find(id,false);
        if(w==IntPtr.Zero || !PostMessage(w,0x0010,IntPtr.Zero,IntPtr.Zero))throw new Exception("Cannot request clean shutdown");
    }
    public static void Scale(int expected,int px=-1,int py=-1) {
        if(!MagInitialize())throw new Exception("Observer initialization failed");
        try{
            if(px>=0 && !SetCursorPos(px,py))throw new Exception("Pointer unavailable");
            Thread.Sleep(360);
            if(!MagGetFullscreenTransform(out var z,out var x,out var y))throw new Exception("Cannot read scale");
            Console.WriteLine($"Readback factor={z} offset={x},{y} cursor={px},{py}");
            if(Math.Abs(z-expected)>0.001)throw new Exception("Scale mismatch");
            if(px>=0 && (Math.Abs(x-px*0.5)>1 || Math.Abs(y-py*0.5)>1)) throw new Exception("Offset mismatch");
        } finally { MagUninitialize(); }
    }
    public static void Zoom(int id,bool escape) {
        RequireTray(id);
        byte[] keys=escape?new byte[]{0x1B}:new byte[]{0x11,0x12,0x10,0x39};
        foreach (byte k in keys) keybd_event(k,0,0,UIntPtr.Zero);
        Thread.Sleep(45);
        for(int i=keys.Length-1;i>=0;i--)keybd_event(keys[i],0,2,UIntPtr.Zero);
        Thread.Sleep(600);
        Scale(escape?1:2);
    }
}
'@
}
function Request-Test2Launch {
    if ($Aumid) {
        Start-Process explorer.exe -ArgumentList "shell:AppsFolder\$Aumid" -WindowStyle Hidden
    } else {
        Start-Process -FilePath $ExpectedExe
    }
    Start-Sleep -Seconds 4
}
function Stop-Test2([Diagnostics.Process]$Target) {
    [Test2Desktop]::Stop($Target.Id)
    if (!$Target.WaitForExit(7000) -or $Target.ExitCode -ne 0) { throw 'Unclean shutdown' }
    [Test2Desktop]::Scale(1,-1,-1)
}
$log=Join-Path $LogFolder 'startup.log'
function Assert-Test2Log([int]$TargetId,[string]$Step) {
    if (!(Test-Path -LiteralPath $log)) {throw "Missing log $log" }
    $lines=Get-Content -LiteralPath $log
    if (!($lines -match "pid=$TargetId $Step$") -or $lines -match 'fatal|marker-error|settings-write-failed') {
        $lines | Write-Host
        throw "Unexpected log at $Step"
    }
    Write-Host "Verified startup.log: pid=$TargetId $Step"
}

[void]$App.Handle
Write-Host "Testing first launch $($App.Id), package=$([bool]$Aumid)"
[Test2Desktop]::Scale(1,-1,-1)
[Test2Desktop]::InspectSettings($App.Id,$true)
Assert-Test2Log $App.Id 'first-run'
Assert-Test2Log $App.Id 'settings-visible'
Assert-Test2Log $App.Id 'settings-closed'
[Test2Desktop]::Zoom($App.Id,$false)
foreach ($point in @(@(210,165),@(612,397),@(788,530))) {
    [Test2Desktop]::Scale(2,$point[0],$point[1])
}
[Test2Desktop]::Zoom($App.Id,$true)
Stop-Test2 $App
Assert-Test2Log $App.Id 'exit'
Request-Test2Launch
$second=Get-Process LumiZoom | Where-Object Path -eq $ExpectedExe | Select-Object -First 1
if (!$second -or $second.Id -eq $App.Id) {throw 'Expected a new process'}
[void]$second.Handle
[Test2Desktop]::RequireTray($second.Id)
Assert-Test2Log $second.Id 'tray-ready'
Request-Test2Launch
$live=@(Get-Process LumiZoom)
if ($live.Count -ne 1 -or $live[0].Id -ne $second.Id) { throw 'Duplicate or missing process' }
[Test2Desktop]::InspectSettings($second.Id,$false)
Assert-Test2Log $second.Id 'settings-visible'
[Test2Desktop]::Zoom($second.Id,$false)
Stop-Test2 $second
Assert-Test2Log $second.Id 'exit'
Write-Host "PASS Test 2: first settings, save, hotkey, cursor, Esc, tray restart, activation, X, 2x exit, restore. Package=$([bool]$Aumid)"
