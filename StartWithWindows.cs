using Microsoft.Win32;
using Windows.ApplicationModel;

namespace LumiZoom;

internal enum LoginMode { Off, On, SystemOff, SystemOn, Unavailable }

internal interface ILoginStartup
{
    Task<LoginMode> ReadAsync();
    Task<LoginMode> SetAsync(bool enable);
}

internal sealed class StartWithWindows : ILoginStartup
{
    internal const string TaskId = "LumiZoomStartup";
    internal const string ValueName = "LumiZoom RC6";
    const string RunPath = @"Software\Microsoft\Windows\CurrentVersion\Run";

    internal static LoginMode FromWindows(StartupTaskState state) => state switch
    {
        StartupTaskState.Enabled => LoginMode.On,
        StartupTaskState.Disabled => LoginMode.Off,
        StartupTaskState.DisabledByUser or StartupTaskState.DisabledByPolicy => LoginMode.SystemOff,
        StartupTaskState.EnabledByPolicy => LoginMode.SystemOn,
        _ => LoginMode.Unavailable
    };

    // Never claim a legacy, unrelated, or relocated copy as this executable.
    internal static LoginMode FromCommand(object? value, string command) => value switch
    {
        null => LoginMode.Off,
        string s when string.Equals(s,command,StringComparison.OrdinalIgnoreCase) => LoginMode.On,
        _ => LoginMode.Unavailable
    };

    internal static LoginMode ApplyDesktop(bool? enable, string executable,
        Func<object?> read, Action<string?> write)
    {
        string command = "\"" + executable + "\"";
        if (!Path.IsPathFullyQualified(executable) || command.Length > 260)
            return LoginMode.Unavailable;
        var mode = FromCommand(read(), command);
        if (enable == true && mode == LoginMode.Off) write(command);
        else if (enable == false && mode == LoginMode.On) write(null);
        else return mode;
        return FromCommand(read(), command);
    }

    static object? ReadRun()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunPath);
        return key?.GetValue(ValueName, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
    }

    static void WriteRun(string? command)
    {
        if (command == null)
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunPath, writable:true);
            key?.DeleteValue(ValueName, false);
        }
        else
        {
            using var key = Registry.CurrentUser.CreateSubKey(RunPath);
            key.SetValue(ValueName, command, RegistryValueKind.String);
        }
    }

    static async Task<LoginMode> ApplyAsync(bool? enable)
    {
        // A missing task or access error in an MSIX must never fall back to HKCU.
        if (!StartupLog.HasPackageIdentity())
            return ApplyDesktop(enable, Application.ExecutablePath, ReadRun, WriteRun);

        var task = await StartupTask.GetAsync(TaskId);
        if (task == null) return LoginMode.Unavailable;
        var mode = FromWindows(task.State);
        if (enable == true && mode == LoginMode.Off)
            return FromWindows(await task.RequestEnableAsync());
        if (enable == false && mode == LoginMode.On)
        {
            task.Disable();
            return FromWindows(task.State);
        }
        return mode;
    }

    // This portable trial must not replace the installed RC6 startup command.
    public Task<LoginMode> ReadAsync() => Task.FromResult(LoginMode.Unavailable);
    public Task<LoginMode> SetAsync(bool enable) => Task.FromResult(LoginMode.Unavailable);
}

sealed partial class TrayContext
{
    sealed partial class Preferences
    {
        readonly Switch startWithWindows = new("Uruchamiaj razem z Windows") { Enabled=false };
        readonly Label startupHint = Caption("");
        readonly ILoginStartup loginStartup;
        LoginMode? loginMode;
        bool savingStartup;

        void DisplayStartup(LoginMode mode)
        {
            loginMode = mode;
            startWithWindows.Checked = mode is LoginMode.On or LoginMode.SystemOn;
            startWithWindows.Enabled = mode is LoginMode.Off or LoginMode.On;
            RefreshStyle();
        }

        string StartupHint() => loginMode switch
        {
            LoginMode.SystemOff or LoginMode.SystemOn => L("Autostartem zarządza Windows. Sprawdź Ustawienia → Aplikacje → Autostart."),
            LoginMode.Unavailable => L("Autostart jest niedostępny dla tej kopii programu."),
            _ => ""
        };

        async Task ReadStartupAsync()
        {
            LoginMode mode;
            try { mode = await loginStartup.ReadAsync(); }
            catch (Exception ex)
            {
                StartupLog.Record("startup-read-failed", ex);
                mode = LoginMode.Unavailable;
            }
            if (!IsDisposed && !Disposing && !owner.exiting) DisplayStartup(mode);
        }

        async Task<bool> CommitStartupAsync()
        {
            bool requested = startWithWindows.Checked;
            if (loginMode is not (LoginMode.Off or LoginMode.On) || requested == (loginMode == LoginMode.On))
                return true;
            savingStartup = true;
            Enabled = false;
            try
            {
                var state = await loginStartup.SetAsync(requested);
                if (IsDisposed || owner.exiting) return false;
                DisplayStartup(state);
                return requested ? state == LoginMode.On : state == LoginMode.Off;
            }
            catch (Exception ex)
            {
                StartupLog.Record("startup-change-failed", ex);
                await ReadStartupAsync();
                return false;
            }
            finally
            {
                savingStartup = false;
                if (!IsDisposed) Enabled = true;
            }
        }
    }
}
