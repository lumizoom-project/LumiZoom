# Tests a lab package or the matching standalone EXE on a disposable GitHub runner.
[CmdletBinding()]
param(
    [Parameter(Mandatory)] [Diagnostics.Process]$App,
    [Parameter(Mandatory)] [string]$ExpectedExe,
    [Parameter(Mandatory)] [string]$LogFolder,
    [string]$Aumid,
    [string]$EdgeProbe = "$env:RUNNER_TEMP\edge-probe\Probe.dll",
    [switch]$EdgeBaseline,
    [string]$StartTest
)
$ErrorActionPreference = 'Stop'
if ($env:GITHUB_ACTIONS -ne 'true' -or $env:RUNNER_ENVIRONMENT -ne 'github-hosted' -or
    $App.ProcessName -ne 'LumiZoom' -or $App.Path -ne $ExpectedExe) { throw 'Wrong process or environment.' }

if (-not ('RC6Desktop' -as [type])) {
Add-Type -TypeDefinition @'
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
public static class RC6Desktop {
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
            if(settings ? IsWindowVisible(w) && title.StartsWith("LumiZoom") && title.Contains(" — ")
                        : title=="LumiZoom.RC6.TrayWindow"){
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
        if(form==IntPtr.Zero)throw new Exception("No visible RC6 settings");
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
    static IntPtr Setting(int id, string en, string pl) {
        for(int i=0;i<30;i++) {
            Thread.Sleep(150);
            IntPtr form=Find(id,true), found=IntPtr.Zero;
            if(form==IntPtr.Zero) continue;
            EnumChildWindows(form,(child,unused)=>{
                if(!IsWindowVisible(child)) return true;
                var text=new StringBuilder(160);
                SendMessageTimeout(child,13,(IntPtr)160,text,2,500,out _);
                if(text.ToString()!=en && text.ToString()!=pl) return true;
                found=child;
                return false;
            },IntPtr.Zero);
            if(found!=IntPtr.Zero) return found;
        }
        throw new Exception("Missing setting: "+en);
    }
    public static void ToggleStartup(int id,bool save) {
        PostMessage(Setting(id,"Controls","Sterowanie"),0x00F5,IntPtr.Zero,IntPtr.Zero);
        var option=Setting(id,"Start with Windows","Uruchamiaj razem z Windows");
        // Send Space only to the installed app's check box.
        PostMessage(option,0x0100,(IntPtr)32,(IntPtr)1);
        PostMessage(option,0x0101,(IntPtr)32,new IntPtr(unchecked((int)0xC0000001)));
        var button=save?Setting(id,"Save","Zapisz"):Setting(id,"Cancel","Anuluj");
        PostMessage(button,0x00F5,IntPtr.Zero,IntPtr.Zero);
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
    [DllImport("user32.dll")] static extern int GetSystemMetrics(int index);
    public static void OriginalEdges() {
        int h=GetSystemMetrics(1);
        Console.WriteLine($"Reference desktop {GetSystemMetrics(0)} x {h}");
        Scale(2,0,h-1);
        Scale(2,35,h-46);
        Scale(2,35,h-75);
        Scale(2,35,h/2+(h+2)/4);
        Scale(2,35,h/2+(h+2)/4-1);
    }
    public static void Zoom(int id,bool escape,bool toggleOff=false) {
        RequireTray(id);
        byte[] keys=escape?new byte[]{0x1B}:new byte[]{0x11,0x12,0x10,0x39};
        foreach (byte k in keys) keybd_event(k,0,0,UIntPtr.Zero);
        Thread.Sleep(45);
        for(int i=keys.Length-1;i>=0;i--)keybd_event(keys[i],0,2,UIntPtr.Zero);
        Thread.Sleep(600);
        Scale(escape||toggleOff?1:2);
    }
}
'@
}
function Request-RC6Launch {
    if ($Aumid) {
        Start-Process explorer.exe -ArgumentList "shell:AppsFolder\$Aumid" -WindowStyle Hidden
    } else {
        Start-Process -FilePath $ExpectedExe
    }
    Start-Sleep -Seconds 4
}
function Stop-RC6([Diagnostics.Process]$Target) {
    [RC6Desktop]::Stop($Target.Id)
    if (!$Target.WaitForExit(7000) -or $Target.ExitCode -ne 0) { throw 'Unclean shutdown' }
    [RC6Desktop]::Scale(1,-1,-1)
}
$log=Join-Path $LogFolder 'startup.log'
function Assert-RC6Log([int]$TargetId,[string]$Step) {
    if (!(Test-Path -LiteralPath $log)) {throw "Missing log $log" }
    $lines=Get-Content -LiteralPath $log
    if (!($lines -match "pid=$TargetId $Step$") -or $lines -match 'fatal|marker-error|settings-write-failed|startup-read-failed|startup-change-failed|edge-pointer-unavailable|edge-pointer-restore-failed') {
        $lines | Write-Host
        throw "Unexpected log at $Step"
    }
    Write-Host "Verified startup.log: pid=$TargetId $Step"
}

[void]$App.Handle
Write-Host "Testing first launch $($App.Id), package=$([bool]$Aumid)"
[RC6Desktop]::Scale(1,-1,-1)
[RC6Desktop]::InspectSettings($App.Id,$true)
Assert-RC6Log $App.Id 'first-run'
Assert-RC6Log $App.Id 'settings-visible'
Assert-RC6Log $App.Id 'settings-closed'
[RC6Desktop]::Zoom($App.Id,$false)
if ($EdgeBaseline) {
    [RC6Desktop]::OriginalEdges()
} elseif ($EdgeProbe) {
    Assert-RC6Log $App.Id 'edge-pointer-on'
    if ($StartTest) { & dotnet $EdgeProbe $App.Id $StartTest }
    else { & dotnet $EdgeProbe $App.Id }
    if ($LASTEXITCODE) {throw 'Edge tracking test failed'}
} else {
    foreach ($point in @(@(210,165),@(612,397),@(788,530))) {
        [RC6Desktop]::Scale(2,$point[0],$point[1])
    }
}
[RC6Desktop]::Zoom($App.Id,$true)
if ($EdgeProbe) {
    Assert-RC6Log $App.Id 'edge-pointer-off'
    [RC6Desktop]::Zoom($App.Id,$false)
    [RC6Desktop]::Zoom($App.Id,$false,$true)
    $restored=@(Get-Content $log | Where-Object {$_ -match "pid=$($App.Id) edge-pointer-off$"})
    $minimum=if ($StartTest -eq 'candidate') {4} else {2}
    if ($restored.Count -lt $minimum) {throw 'Missing pointer restoration for Start, Esc or toggle'}
    Write-Host 'PASS second shortcut restored 100% and released the pointer'
}
Stop-RC6 $App
Assert-RC6Log $App.Id 'exit'
Request-RC6Launch
$second=Get-Process LumiZoom | Where-Object Path -eq $ExpectedExe | Select-Object -First 1
if (!$second -or $second.Id -eq $App.Id) {throw 'Expected a new process'}
[void]$second.Handle
[RC6Desktop]::RequireTray($second.Id)
Assert-RC6Log $second.Id 'tray-ready'
Request-RC6Launch
$live=@(Get-Process LumiZoom)
if ($live.Count -ne 1 -or $live[0].Id -ne $second.Id) { throw 'Duplicate or missing process' }
[RC6Desktop]::InspectSettings($second.Id,$false)
Assert-RC6Log $second.Id 'settings-visible'
[RC6Desktop]::Zoom($second.Id,$false)
Stop-RC6 $second
if ($EdgeProbe) { Assert-RC6Log $second.Id 'edge-pointer-off' }
Assert-RC6Log $second.Id 'exit'
Write-Host "PASS RC6: first settings, save, hotkey, cursor, Esc, tray restart, activation, X, 2x exit, restore. Package=$([bool]$Aumid)"
