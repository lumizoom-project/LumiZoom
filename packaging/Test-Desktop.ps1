# Only for the disposable GitHub-hosted desktop after verifying UIAccess = 0.
param([Parameter(Mandatory)][System.Diagnostics.Process]$App)
$ErrorActionPreference = 'Stop'
if ($env:GITHUB_ACTIONS -ne 'true' -or $env:RUNNER_ENVIRONMENT -ne 'github-hosted' -or
    $App.ProcessName -ne 'LumiZoom' -or $App.Path -notlike '*\LumiZoom.RC6.CursorTest_*\LumiZoom.exe') {
    throw 'This check requires the isolated test package on GitHub Actions.'
}
Add-Type -TypeDefinition @'
using System;
using System.Text;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;
public static class ZoomDesktop {
    delegate bool Callback(IntPtr window, IntPtr param);
    [StructLayout(LayoutKind.Sequential)] struct RECT { public int Left,Top,Right,Bottom; }
    [DllImport("user32.dll")] static extern bool EnumChildWindows(IntPtr w, Callback cb, IntPtr param);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr SendMessageTimeout(IntPtr w,int msg,IntPtr wp,StringBuilder lp,int flags,int ms,out IntPtr result);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr w, out RECT r);
    [DllImport("user32.dll")] static extern bool SetCursorPos(int x,int y);
    [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(long xy);
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr w);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern void mouse_event(uint flags,uint x,uint y,uint buttons,UIntPtr info);
    [DllImport("user32.dll")] static extern void keybd_event(byte key,byte scan,uint flags,UIntPtr info);
    [DllImport("Magnification.dll")] static extern bool MagInitialize();
    [DllImport("Magnification.dll")] static extern bool MagUninitialize();
    [DllImport("Magnification.dll")] static extern bool MagGetFullscreenTransform(out float level,out int x,out int y);
    static Dictionary<string,IntPtr> Controls(IntPtr panel) {
        var items=new Dictionary<string,IntPtr>();
        EnumChildWindows(panel,(child,unused)=>{
            var text=new StringBuilder(240);
            SendMessageTimeout(child,13,(IntPtr)240,text,2,500,out _);
            if(text.Length>0)items[text.ToString()]=child;
            return true;
        },IntPtr.Zero);
        return items;
    }
    static void Check(float expected,int px=-1,int py=-1) {
        if(!MagGetFullscreenTransform(out float level,out int x,out int y))throw new Exception("Cannot read the desktop transform");
        Console.WriteLine($"Readback scale={level} offset={x},{y} cursor={px},{py}");
        if(Math.Abs(level-expected)>0.001)throw new Exception("Unexpected scale");
        if(px>=0 && (Math.Abs(x-px*0.5)>1 || Math.Abs(y-py*0.5)>1)) throw new Exception("Anchor mismatch");
    }
    static void Click(IntPtr panel,IntPtr child,bool zoomed) {
        if(!GetWindowRect(child,out RECT r))throw new Exception("Missing button");
        int x=(r.Left+r.Right)/2,y=(r.Top+r.Bottom)/2;
        if(!SetCursorPos(x,y))throw new Exception("Cannot move pointer on hosted desktop");
        Thread.Sleep(320);
        if(zoomed) Check(2,x,y);
        if(GetForegroundWindow()!=panel || WindowFromPoint(((long)y<<32)|(uint)x)!=child)
            throw new Exception("Test target is not under pointer. Input cancelled.");
        mouse_event(2,0,0,0,UIntPtr.Zero);
        mouse_event(4,0,0,0,UIntPtr.Zero);
        Thread.Sleep(350);
    }
    public static void Run(IntPtr panel) {
        SetForegroundWindow(panel);
        Thread.Sleep(350);
        if(!MagInitialize())throw new Exception("Cannot initialize the observer");
        try {
            var buttons=Controls(panel);
            Console.WriteLine("Panel controls: "+string.Join(" | ",buttons.Keys));
            Check(1);
            Click(panel,buttons["Zoom in 200%"],false);
            Thread.Sleep(450);
            Check(2);
            foreach(string k in new[]{"A","C","E","B","D"}){
                Click(panel,buttons[k],true);
                string selection="";
                foreach(string s in Controls(panel).Keys) if(s.StartsWith("Last selection"))selection=s;
                Console.WriteLine($"Target {k} -> {selection}");
                if(!selection.StartsWith("Last selection  "+k+" ")) throw new Exception("Wrong selection");
            }
            if(GetForegroundWindow()!=panel) throw new Exception("Test window no longer active");
            keybd_event(0x1B,0,0,UIntPtr.Zero);
            keybd_event(0x1B,0,2,UIntPtr.Zero);
            Thread.Sleep(450);
            Check(1);
            Console.WriteLine("Esc restored 100%.");
            Click(panel,buttons["Zoom in 200%"],false);
            Thread.Sleep(450);
            Check(2);
        } finally { MagUninitialize(); }
    }
    public static void CheckAfterExit() {
        if(!MagInitialize())throw new Exception("Cannot initialize the observer");
        try {Check(1);} finally {MagUninitialize();}
    }
}
'@
$App.Refresh()
Write-Host "Visible test window: $($App.MainWindowTitle) responding: $($App.Responding)"
if ($App.MainWindowTitle -ne 'LumiZoom RC6 Test 1' -or !$App.Responding) { throw 'Test panel not ready' }
try { [ZoomDesktop]::Run($App.MainWindowHandle) }
finally { if (!$App.HasExited) { $App.CloseMainWindow() | Out-Null } }
if (!$App.WaitForExit(6000) -or $App.ExitCode -ne 0) { throw 'Unclean exit' }
[ZoomDesktop]::CheckAfterExit()
Write-Host 'Closing the zoomed app restored 100%.'
