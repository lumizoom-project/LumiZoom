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
                ReportProblem(TestText("Wyłącz najpierw inne powiększenie ekranu.", "Turn off the other screen magnifier first."));
                return;
            }
            if (!escapeReady) escapeReady = Native.RegisterHotKey(window.Handle, EscapeId, NoRepeat, 0x1B);
            if (!escapeReady)
            {
                ReportProblem(TestText("Esc jest zajęty. Test wstrzymany.", "Esc is in use. Zoom was not started."));
                return;
            }
        }
        enabled = !enabled;
        fromLevel = level;
        toLevel = enabled ? zoom / 100f : 1f;
        animationStart = DateTime.UtcNow;
        animating = true;
        RefreshTestPanel();
        timer.Start();
        Tick();
    }

    void Tick()
    {
        if (exiting || (!enabled && !animating)) return;
        if (animating)
        {
            double t = animationMs <= 0 ? 1 : Math.Clamp((DateTime.UtcNow - animationStart).TotalMilliseconds / animationMs, 0, 1);
            level = t == 1 ? toLevel : (float)(fromLevel + (toLevel - fromLevel) * (1 - Math.Pow(1 - t, 3)));
            if (t == 1)
            {
                animating = false;
                if (!enabled) { ResetZoom(); return; }
                RefreshTestPanel();
            }
        }

        int width = Native.GetSystemMetrics(VirtualWidth), height = Native.GetSystemMetrics(VirtualHeight);
        if (width < 1 || height < 1 || !Native.GetCursorPos(out var p))
        {
            ResetZoom(TestText("Utracono pozycję kursora.", "Pointer position unavailable."));
            return;
        }

        // Ease the scale only. Smoothing the origin would separate the pointer and the target.
        int x = CursorAnchor.Offset(p.X, Native.GetSystemMetrics(VirtualX), width, level);
        int y = CursorAnchor.Offset(p.Y, Native.GetSystemMetrics(VirtualY), height, level);
        if (lastScale != level || x != lastX || y != lastY)
        {
            if (!Native.MagSetFullscreenTransform(level, x, y))
            {
                ResetZoom(TestText("Windows odrzucił zmianę powiększenia.", "Windows rejected the zoom change."));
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
        if (ownsZoom && !Native.MagSetFullscreenTransform(1, 0, 0))
        {
            // Keep Esc registered for another attempt.
            ReportProblem(TestText("Nie udało się wrócić do 100%. Naciśnij Esc ponownie.", "Could not restore 100%. Press Esc again."));
            return;
        }
        ownsZoom = false;
        level = lastScale = 1f;
        lastX = lastY = 0;
        if (escapeReady) Native.UnregisterHotKey(window.Handle, EscapeId);
        escapeReady = false;
        if (!exiting)
        {
            RefreshTestPanel();
            if (message != null) ReportProblem(message);
        }
    }

    void ExitApp()
    {
        if (exiting) return;
        exiting = true;
        ResetZoom();
        mouseShortcuts.Dispose();
        if (magnificationInitialized) Native.MagUninitialize();
        if (hotkeyReady) Native.UnregisterHotKey(window.Handle, ID);
        tray.Visible = false;
        tray.Dispose();
        halo.Dispose();
        window.Dispose();
        timer.Dispose();
        if (!testPanel.IsDisposed && !testPanel.Disposing) testPanel.Dispose();
        ExitThread();
    }
}
