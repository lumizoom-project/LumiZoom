using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;

namespace LumiZoom;

// Start, Search and the taskbar can be presented above ordinary topmost windows.
// Use the real Windows pointer there. Keep viewport policy in CursorZoom.
internal sealed class ShellPointer
{
    [DllImport("user32.dll")] static extern nint GetForegroundWindow();
    [DllImport("user32.dll")] static extern nint WindowFromPoint(Point point);
    [DllImport("user32.dll")] static extern nint GetAncestor(nint window, uint flag);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(nint window, out int pid);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern int GetClassName(nint window, StringBuilder value, int capacity);

    sealed class Surface(bool underPointer)
    {
        nint last;
        int lastPid;
        bool native;

        internal bool IsShell(nint hwnd)
        {
            if (hwnd == 0) return false;
            GetWindowThreadProcessId(hwnd, out int pid);
            if (pid == Environment.ProcessId || pid == 0) return false;
            if (last == hwnd && lastPid == pid) return native;
            last = hwnd;
            lastPid = pid;
            var cls = new StringBuilder(128);
            GetClassName(hwnd, cls, cls.Capacity);
            var name = cls.ToString();
            if (name == "#32768") return native = true;
            // Explorer owns both ordinary folders and shell surfaces. Use
            // the root under the pointer, independent of taskbar placement.
            // A focused taskbar alone must not lock the entire desktop.
            if (underPointer && name is ("Shell_TrayWnd" or "Shell_SecondaryTrayWnd" or
                "NotifyIconOverflowWindow" or "TopLevelWindowForOverflowXamlIsland" or
                "TaskListThumbnailWnd")) return native = true;
            try
            {
                // Check the host only when a surface changes. Never inspect
                // titles, search terms or UI text, or log process names.
                using var owner = Process.GetProcessById(pid);
                native = owner.ProcessName is "StartMenuExperienceHost" or "SearchHost" or
                    "SearchApp" or "SearchUI" or "ShellExperienceHost" or "ShellHost";
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or
                                       System.ComponentModel.Win32Exception or NotSupportedException)
            {
                native = name == "Windows.UI.Core.CoreWindow";
            }
            return native;
        }
    }

    readonly Surface foreground = new(false), pointed = new(true);
    long holdUntil;

    internal bool UseNative(int x, int y)
    {
        long now = Environment.TickCount64;
        // Check the foreground even if the pointer has not moved. A menu
        // opened from the keyboard does not necessarily cover the pointer.
        if (foreground.IsShell(GetForegroundWindow()) ||
            pointed.IsShell(GetAncestor(WindowFromPoint(new Point(x,y)), 2)))
        {
            holdUntil = now + 140;
            return true;
        }
        return now < holdUntil;
    }
}
