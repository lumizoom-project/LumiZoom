using System;
using System.Drawing;
using System.Windows.Forms;
using Timer = System.Windows.Forms.Timer;

namespace LumiZoom;

sealed partial class TrayContext
{
    internal TrayContext()
    {
        StartupLog.Record("settings-load");
        Load();
        StartupLog.Record("message-window");
        window = new MessageWindow();
        window.HotkeyPressed += OnHotkey;
        window.MouseZoom += ApplyMouseZoom;
        window.SettingsRequested += ShowSettings;
        window.CloseRequested += ExitApp;
        mouseShortcuts = new MouseShortcutHook(HandleMouseShortcut);
        if (HasMouseShortcuts && !mouseShortcuts.Enable())
        {
            StartupLog.Record("mouse-shortcut-unavailable");
            mouseZoomEnabled = false;
        }
        StartupLog.Record("magnification-init");
        try { magnificationInitialized = Native.MagInitialize(); }
        catch (Exception ex) { StartupLog.Record("magnification-exception", ex); }
        if (!magnificationInitialized) StartupLog.Record("magnification-unavailable");

        hotkeyReady = Native.RegisterHotKey(window.Handle, ID, hotkeyModifiers | NoRepeat, hotkeyKey);
        if (!hotkeyReady) StartupLog.Record("shortcut-unavailable");
        StartupLog.Record("tray-init");
        trayMenu = new ContextMenuStrip();
        toggleMenu = new ToolStripMenuItem(L("Włącz / wyłącz") + "   " + HotkeyText(hotkeyModifiers, hotkeyKey), null, (_, _) => Toggle());
        optionsMenu = new ToolStripMenuItem(L("Opcje..."), null, (_, _) => ShowSettings());
        exitMenu = new ToolStripMenuItem(L("Zamknij"), null, (_, _) => ExitApp());
        trayMenu.Items.AddRange(new ToolStripItem[] { toggleMenu, optionsMenu, new ToolStripSeparator(), exitMenu });
        ApplyMenuStyle();
        tray = new NotifyIcon
        {
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath) ?? SystemIcons.Application,
            Text = StartupLog.Version, ContextMenuStrip = trayMenu, Visible = true
        };
        tray.MouseDoubleClick += (_, e) => { if (!trayClick && e.Button == MouseButtons.Left) Toggle(); };
        tray.MouseClick += (_, e) => { if (trayClick && e.Button == MouseButtons.Left) Toggle(); };
        AddZoomProfilesMenu();
        timer = new Timer { Interval = 16 };
        timer.Tick += (_, _) => Tick();
        halo = new CursorHalo();
        UpdateTray();
        Application.Idle += OnFirstIdle;
    }

    void OnFirstIdle(object? sender, EventArgs e)
    {
        Application.Idle -= OnFirstIdle;
        if (exiting) return;
        bool first = StartupLog.FirstRun;
        StartupLog.Record(first ? "first-run" : "tray-ready");
        if (first || !hotkeyReady || !magnificationInitialized) ShowSettings();
    }

    void ShowSettings()
    {
        if (exiting) return;
        if (optionsForm is { IsDisposed: false } open)
        {
            if (open.WindowState == FormWindowState.Minimized) open.WindowState = FormWindowState.Normal;
            open.Activate();
            open.BringToFront();
            return;
        }
        StartupLog.Record("settings-opening");
        try { Options(); }
        finally { optionsForm = null; syncSettingsZoom = null; }
        StartupLog.Record("settings-closed");
    }

    string StatusHint()
    {
        if (!magnificationInitialized) return L("Powiększanie nie jest obsługiwane w tej konfiguracji systemu.");
        if (!hotkeyReady) return L("Wybrany skrót jest zajęty.");
        return string.Format(L("{0} przełącza lupę. Esc wyłącza powiększenie."), HotkeyText(hotkeyModifiers, hotkeyKey));
    }

    void UpdateTray()
    {
        if (exiting) return;
        string status = enabled ? L("aktywny") + " " + zoom + "%" :
            hotkeyReady ? HotkeyText(hotkeyModifiers, hotkeyKey) : L("Wybrany skrót jest zajęty.");
        string text = (EdgePreview.IsPreview ? "LumiZoom · Edge test — " : "LumiZoom RC6 — ") + status;
        tray.Text = text.Length <= 63 ? text : text.Substring(0, 62) + "…";
    }

    void ReportProblem(string message)
    {
        if (exiting) return;
        StartupLog.Record("zoom-unavailable");
        MessageBox.Show(optionsForm, message, StartupLog.Version, MessageBoxButtons.OK, MessageBoxIcon.None);
    }
}
