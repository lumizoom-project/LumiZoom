# Run the shipping and candidate calculations without moving the system pointer.
$ErrorActionPreference = 'Stop'
$source = Get-Content -Raw -LiteralPath (Join-Path $PSScriptRoot '../CursorAnchor.cs')
$source = $source.Replace('namespace LumiZoom;', 'namespace EdgeProbe {') + '}'
Add-Type -TypeDefinition ($source + @'
public static class EdgeChecks {
    static int Center(int p, int origin, int extent, float scale) =>
        EdgeProbe.CursorAnchor.CenteredOffset(p,origin,extent,scale);
    static void Check(bool ok,string message) { if (!ok) throw new Exception(message); }
    public static void Run() {
        // 1920 x 1080 model. Date occupies approx. rows 1051..1060.
        Console.WriteLine("2x, pointer y | RC6.1 top, bottom (exclusive) | candidate top, bottom");
        foreach (int y in new[] {1079,1057,1034,1000,811,810,809,750}) {
            int old=EdgeProbe.CursorAnchor.Offset(y,0,1080,2);
            int next=Center(y,0,1080,2);
            Console.WriteLine($"{y,4} | {old,3}, {old+540,4} | {next,3}, {next+540,4}");
        }
        Check(EdgeProbe.CursorAnchor.Offset(1034,0,1080,2)==517,"missing baseline reproduction");
        for (int y=1079; y>=810; --y) Check(Center(y,0,1080,2)==540,"bottom moved too soon");
        for (int x=0; x<=480; ++x) Check(Center(x,0,1920,2)==0,"left moved too soon");
        Check(Center(809,0,1080,2)==539 && Center(481,0,1920,2)==1,"panning threshold");
        Check(Center(750,0,1080,2)==480 && Center(17,0,1920,2)==0,"independent axes");
        int samples=0;
        foreach (int extent in new[]{720,768,900,1080,1366,1440,1920,2160,2560,3840,5760}) {
            foreach(int start in new[]{0,-1920}) {
                for(int percent=100;percent<=1000;percent+=5) {
                    float scale=percent/100f;
                    double visible=extent/(double)scale;
                    int stop=(int)Math.Floor(extent-visible);
                    int prev=0;
                    for(int i=0;i<extent;++i) {
                        int offset=Center(start+i,start,extent,scale);
                        double projected=scale*(i-offset);
                        if(offset<prev || offset-prev>1 || offset<0 || offset>stop ||
                           projected < 0 || projected >= extent+0.00001 ||
                           (i<=visible/2 && offset!=0) ||
                           (i>=extent-visible/2 && offset!=stop) ||
                           (offset>0 && offset<stop && Math.Abs(i-offset-visible/2)>0.50001))
                            throw new Exception($"pan {start}/{extent} {percent}% at {i}: {prev}->{offset}, cursor {projected}");
                        ++samples;
                        prev=offset;
                    }
                    Check(Center(start-1,start,extent,scale)==0 && Center(start+extent,start,extent,scale)==stop,"out of range");
                }
            }
        }
        Console.WriteLine($"PASS {samples} positions, 100-1000%, both axes, corners, centre and negative origins");
    }
}
'@)
[EdgeChecks]::Run()
