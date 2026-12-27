using System;
using System.Drawing;
using System.Windows.Forms;

namespace LumiZoom;

sealed partial class TrayContext
{
    const uint NoRepeat = 0x4000;
    const int EscapeId = ID + 1;
    const int VirtualX = 76, VirtualY = 77, VirtualWidth = 78, VirtualHeight = 79;
    bool hotkeyReady, escapeReady, ownsZoom, exiting;
    int lastX, lastY;
    float lastScale = 1;
    ZoomPointer? edgePointer;
    readonly ShellPointer shellPointer = new();
    bool edgeUnavailable;
    int restoreRetries;

    void OnHotkey(int id)
    {
        if (id == EscapeId) ResetZoom();
        else if (id == ID) Toggle();
    }

    void Toggle()
    {
        if (exiting) return;
        if (!enabled)
        {
            if (!magnificationInitialized ||
                !Native.MagGetFullscreenTransform(out var current, out _, out _))
            {
                ReportProblem(L("Powiększanie nie jest obsługiwane w tej konfiguracji systemu."));
                return;
            }
            if (!ownsZoom && current != 1f)
            {
                ReportProblem(L("Wyłącz najpierw inne powiększenie ekranu."));
                return;
            }
            if (!escapeReady) escapeReady = Native.RegisterHotKey(window.Handle, EscapeId, NoRepeat, 0x1B);
            if (!escapeReady)
            {
                ReportProblem(L("Esc jest zajęty. Nie włączono lupy."));
                return;
            }
        }
        enabled = !enabled;
        fromLevel = level;
        toLevel = enabled ? zoom / 100f : 1f;
        animationStart = DateTime.UtcNow;
        animating = true;
        UpdateTray();
        timer.Start();
        Tick();
    }

    void Tick()
    {
        if (exiting) return;
        if (!enabled && !animating)
        {
            // Retry only a failed restore of a cursor we hid ourselves.
            if (edgePointer?.ReleasePointer() != false || --restoreRetries <= 0) timer.Stop();
            return;
        }
        if (animating)
        {
            double t = animationMs <= 0 ? 1 : Math.Clamp((DateTime.UtcNow - animationStart).TotalMilliseconds / animationMs, 0, 1);
            level = t == 1 ? toLevel : (float)(fromLevel + (toLevel - fromLevel) * (1 - Math.Pow(1 - t, 3)));
            if (t == 1)
            {
                animating = false;
                if (!enabled) { ResetZoom(); return; }
                UpdateTray();
            }
        }

        int width = Native.GetSystemMetrics(VirtualWidth), height = Native.GetSystemMetrics(VirtualHeight);
        if (width < 1 || height < 1 || !Native.GetCursorPos(out var p))
        {
            ResetZoom(L("Utracono pozycję kursora."));
            return;
        }

        // A shell popup can obscure our pointer window. Switch pointer
        // rendering independently of the viewport, including the exit delay.
        const int MonitorCount = 80;
        bool centered = !edgeUnavailable && level > 1f && Native.GetSystemMetrics(MonitorCount) == 1;
        // Once Windows is drawing the pointer, never take it back during zoom-out.
        bool drawPointer = centered && (enabled || edgePointer?.HidingSystemCursor == true)
            && !shellPointer.UseNative(p.X, p.Y);
        if (drawPointer)
        {
            edgePointer ??= new ZoomPointer();
            if (!edgePointer.Track(p.X, p.Y))
            {
                centered = drawPointer = false;
                edgeUnavailable = true;
                StartupLog.Record("edge-pointer-unavailable");
            }
        }
        if (!drawPointer) edgePointer?.ReleasePointer();
        int left = Native.GetSystemMetrics(VirtualX), top = Native.GetSystemMetrics(VirtualY);
        int x = centered ? CursorAnchor.CenteredOffset(p.X, left, width, level)
                         : CursorAnchor.Offset(p.X, left, width, level);
        int y = centered ? CursorAnchor.CenteredOffset(p.Y, top, height, level)
                         : CursorAnchor.Offset(p.Y, top, height, level);
        if (lastScale != level || x != lastX || y != lastY)
        {
            if (!Native.MagSetFullscreenTransform(level, x, y))
            {
                ResetZoom(L("Windows odrzucił zmianę powiększenia."));
                return;
            }
            ownsZoom = level != 1f;
            lastScale = level;
            lastX = x;
            lastY = y;
        }
        if (enabled && cursorHighlight)
        {
            halo.SetAppearance(Color.FromArgb(highlightColorArgb), highlightOpacity);
            halo.ShowAt(p.X, p.Y);
        }
        else halo.Hide();
    }

    void ResetZoom(string? message = null)
    {
        timer.Stop();
        enabled = animating = false;
        halo.Hide();
        bool reset = !ownsZoom || Native.MagSetFullscreenTransform(1, 0, 0);
        // Restore after the last transform, even if Windows rejected it.
        if (edgePointer?.ReleasePointer() == false && !exiting)
        {
            restoreRetries = 3;
            timer.Start();
        }
        if (!reset)
        {
            // Keep Esc registered for another attempt.
            ReportProblem(L("Nie udało się wrócić do 100%. Naciśnij Esc ponownie."));
            return;
        }
        ownsZoom = false;
        level = lastScale = 1f;
        lastX = lastY = 0;
        if (escapeReady) Native.UnregisterHotKey(window.Handle, EscapeId);
        escapeReady = false;
        if (!exiting)
        {
            UpdateTray();
            if (message != null) ReportProblem(message);
        }
    }

    void ExitApp()
    {
        if (exiting) return;
        exiting = true;
        optionsForm?.Close();
        ExitThread();
    }

    internal void Shutdown()
    {
        exiting = true;
        Application.Idle -= OnFirstIdle;
        ResetZoom();
        edgePointer?.Dispose();
        mouseShortcuts.Dispose();
        if (magnificationInitialized) Native.MagUninitialize();
        if (hotkeyReady) Native.UnregisterHotKey(window.Handle, ID);
        tray.Visible = false;
        tray.Dispose();
        trayMenu.Dispose();
        halo.Dispose();
        window.Dispose();
        timer.Dispose();
    }
}
