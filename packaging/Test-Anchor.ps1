# Tests the actual scaling code without starting LumiZoom or changing the desktop.
$ErrorActionPreference = 'Stop'
$source = Get-Content -Raw -LiteralPath (Join-Path $PSScriptRoot '../CursorAnchor.cs')
# Use block namespace syntax for PowerShell hosts with older Roslyn.
$source = $source.Replace('namespace LumiZoom;', 'namespace LumiZoom {') + '}'
Add-Type -TypeDefinition ($source + @'
public static class TestCoordinates {
  public static int Run() {
    int samples = 0;
    foreach (int width in new[] {1366, 1920, 3840, 5760}) {
      foreach (int start in new[] {0, -1920}) {
        for (int percent=100; percent<=1000; percent+=5) {
          float scale = percent/100f;
          int prev = -1;
          for (int x=0; x<width; ++x) {
            int dx = LumiZoom.CursorAnchor.Offset(start+x, start, width, scale);
            double ideal = x*(1d-1d/scale);
            if (dx < prev || dx < 0 || dx + width/(double)scale > width + 1e-6 ||
                Math.Abs(ideal-dx) >= 1 || (scale==1 && dx!=0))
              throw new Exception($"Invalid anchor at {x}, scale {scale}, offset {dx}");
            ++samples;
            prev = dx;
          }
        }
      }
    }
    return samples;
  }
}
'@)
Write-Output ("Passed {0} coordinate checks" -f [TestCoordinates]::Run())
