using System;

namespace LumiZoom;

internal static class CursorAnchor
{
    // Keep an edge still until the pointer reaches the middle of the visible
    // source rectangle. The two axes pan independently. Coordinates are in
    // desktop pixels, before Windows applies the full-screen scale.
    internal static int CenteredOffset(int cursor, int origin, int extent, float scale)
    {
        if (extent <= 0 || !float.IsFinite(scale) || scale < 1f || scale > 10f)
            throw new ArgumentOutOfRangeException();
        double visible = extent / (double)scale;
        double position = (long)cursor - origin;
        // Round the half-width once. Rounding each position to even would
        // alternate between zero and two pixels for an odd source width.
        double half = Math.Floor(visible / 2 + 0.5);
        return (int)Math.Clamp(position - half, 0, Math.Floor(extent - visible));
    }

    // At a fixed pointer p, scale * (p - offset) should equal p.
    // Windows accepts whole-pixel offsets relative to the virtual desktop.
    // Rounding costs <= 0.5 source pixels, or < 1 at the far viewport edge.
    internal static int Offset(int cursor, int origin, int extent, float scale)
    {
        if (extent <= 0 || !float.IsFinite(scale) || scale < 1f || scale > 10f)
            throw new ArgumentOutOfRangeException();
        var position = Math.Clamp((long)cursor - origin, 0, extent - 1L);
        var factor = 1d - 1d / scale;
        return (int)Math.Min(Math.Round(position * factor), Math.Floor(extent * factor));
    }
}
