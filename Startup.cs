using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace LumiZoom;

static class Program
{
    [STAThread]
    static void Main()
    {
        StartupLog.Record("main");
        try
        {
            // Keep the shared mutex so a test and an older LumiZoom cannot both own the desktop.
            using var instance = new Mutex(false, @"Local\LumiZoom.SingleInstance", out bool first);
            if (!first)
            {
                if (MessageWindow.RequestSettings()) return;
                StartupLog.Record("other-version-running");
                MessageBox.Show(Localizer.DefaultLanguage() == 1
                    ? "LumiZoom już działa. Zamknij poprzednią wersję z zasobnika przed próbą RC6."
                    : "LumiZoom is running. Exit the previous version from the tray before starting RC6.",
                    StartupLog.Version);
                return;
            }

            Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            using var context = new TrayContext();
            try { Application.Run(context); }
            finally { context.Shutdown(); }
            StartupLog.Record("exit");
        }
        catch (Exception ex)
        {
            StartupLog.Record("fatal", ex);
            throw; // Keep normal Windows error reporting.
        }
    }
}

static class StartupLog
{
    internal const string Version = "LumiZoom";
    static readonly object Gate = new();
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    static extern int GetCurrentPackageFamilyName(ref uint length, StringBuilder name);

    internal static bool HasPackageIdentity()
    {
        uint length = 256;
        int result = GetCurrentPackageFamilyName(ref length, new StringBuilder((int)length));
        return result switch
        {
            0 => true,
            15700 => false, // APPMODEL_ERROR_NO_PACKAGE
            _ => throw new System.ComponentModel.Win32Exception(result)
        };
    }

    static string DirectoryPath()
    {
        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (!Path.IsPathFullyQualified(local)) throw new IOException("LocalAppData unavailable");
        uint length = 256;
        var family = new StringBuilder((int)length);
        if (GetCurrentPackageFamilyName(ref length, family) == 0)
            return Path.Combine(local, "Packages", family.ToString(), "LocalState", "RC6");
        return Path.Combine(local, "LumiZoom", EdgePreview.IsPreview ? "EdgeTest" : "RC6");
    }

    internal static bool FirstRun
    {
        get
        {
            try { return !File.Exists(Path.Combine(DirectoryPath(), "settings-shown")); }
            catch { return true; }
        }
    }

    internal static void MarkShown()
    {
        try
        {
            var dir = Directory.CreateDirectory(DirectoryPath());
            var path = Path.Combine(dir.FullName, "settings-shown");
            if (!File.Exists(path)) File.WriteAllText(path, Version);
        }
        catch (Exception ex) { Record("marker-error", ex); }
    }

    // No network, screenshots, settings, profile names, raw user input or exception messages.
    internal static void Record(string stage, Exception? ex = null)
    {
        try
        {
            lock (Gate)
            {
                var dir = Directory.CreateDirectory(DirectoryPath());
                var path = Path.Combine(dir.FullName, "startup.log");
                if (File.Exists(path) && new FileInfo(path).Length >= 65536)
                    File.Move(path, path + ".previous", true);
                string info = stage == "main" ? $" {Version} Windows {Environment.OSVersion.Version}" : "";
                if (ex != null)
                {
                    info = $" {ex.GetType().FullName} HRESULT=0x{ex.HResult:X8} " + new StackTrace(ex, false);
                    if (info.Length > 4096) info = info.Substring(0, 4096);
                }
                File.AppendAllText(path, $"{DateTime.UtcNow:O} pid={Environment.ProcessId} {stage}{info}{Environment.NewLine}");
            }
        }
        catch { /* Logging must never block magnifier startup or shutdown. */ }
    }
}

sealed class MessageWindow : NativeWindow, IDisposable
{
    const int MouseStep = 0x8034, OpenSettings = 0x8035;
    const string Caption = "LumiZoom.RC6.TrayWindow";
    public event Action<int>? HotkeyPressed;
    public event Action<int>? MouseZoom;
    public event Action? SettingsRequested;
    public event Action? CloseRequested;

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern bool PostMessage(IntPtr hwnd, int message, IntPtr wp, IntPtr lp);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr FindWindow(string? cls, string name);

    public MessageWindow() => CreateHandle(new CreateParams { Caption = Caption });
    public bool QueueMouseZoom(int amount) => PostMessage(Handle, MouseStep, (IntPtr)amount, IntPtr.Zero);
    public static bool RequestSettings()
    {
        for (int attempt = 0; attempt < 12; attempt++)
        {
            var target = FindWindow(null, Caption);
            if (target != IntPtr.Zero && PostMessage(target, OpenSettings, IntPtr.Zero, IntPtr.Zero)) return true;
            Thread.Sleep(50);
        }
        return false;
    }

    protected override void WndProc(ref Message m)
    {
        switch (m.Msg)
        {
            case 0x0312: HotkeyPressed?.Invoke(unchecked((int)(long)m.WParam)); return;
            case OpenSettings: SettingsRequested?.Invoke(); return;
            case 0x0010: CloseRequested?.Invoke(); return;
            case MouseStep:
                int step = unchecked((int)(long)m.WParam);
                if (step == 25 || step == -25) MouseZoom?.Invoke(step);
                return;
            default: base.WndProc(ref m); return;
        }
    }
    public void Dispose() => DestroyHandle();
}
