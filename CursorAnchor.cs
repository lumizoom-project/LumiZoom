using System;

namespace LumiZoom;

internal static class CursorAnchor
{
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
