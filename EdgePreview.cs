using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace LumiZoom;

// Opt-in portable experiment only. We never move the real pointer, intercept
// clicks, change Windows mouse settings or attempt to transform input.
// Windows magnifies this transparent window with the rest of the desktop.
internal sealed class EdgePreview : Form
{
#if STABLE_EDGES
    internal static bool IsPreview => true;
#else
    internal static bool IsPreview => false;
#endif

    const int Hot = 2;
    bool hidden;
    static readonly Point[] Arrow = {
        new(Hot, Hot), new(Hot, 23), new(8, 17), new(13, 27),
        new(18, 24), new(13, 15), new(22, 15)
    };

    [DllImport("Magnification.dll", SetLastError = true)]
    static extern bool MagShowSystemCursor(bool show);

    internal EdgePreview()
    {
        Text = "LumiZoom.EdgePointer";
        AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        BackColor = TransparencyKey = Color.Magenta;
        StartPosition = FormStartPosition.Manual;
        ClientSize = new Size(26, 30);
    }

    protected override bool ShowWithoutActivation => true;
    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            // WS_EX_NOACTIVATE | LAYERED | TOOLWINDOW | TRANSPARENT
            cp.ExStyle |= 0x08000000 | 0x80000 | 0x80 | 0x20;
            return cp;
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.FillPolygon(Brushes.White, Arrow);
        using var outline = new Pen(Color.Black, 2) { LineJoin = System.Drawing.Drawing2D.LineJoin.Round };
        e.Graphics.DrawPolygon(outline, Arrow);
    }

    internal bool Track(int x, int y)
    {
        var next = new Point(x - Hot, y - Hot);
        if (Location != next) Location = next;
        if (!Visible)
        {
            Show();
            Location = next;
            Update();
        }
        if (!Visible || Location != next) return false;
        if (hidden) return true;
        if (!MagShowSystemCursor(false)) return false;
        hidden = true;
        StartupLog.Record("edge-pointer-on");
        return true;
    }

    internal void ReleasePointer()
    {
        if (hidden)
        {
            hidden = !MagShowSystemCursor(true);
            StartupLog.Record(hidden ? "edge-pointer-restore-failed" : "edge-pointer-off");
        }
        if (Visible) Hide();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) ReleasePointer();
        base.Dispose(disposing);
    }
}
