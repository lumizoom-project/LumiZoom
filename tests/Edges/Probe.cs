using System.IO;
using System.Runtime.InteropServices;

// Interactive integration probe. Never run on a personal desktop.
internal static class Probe
{
    [DllImport("Magnification.dll")] static extern bool MagInitialize();
    [DllImport("Magnification.dll")] static extern bool MagUninitialize();
    [DllImport("Magnification.dll")] static extern bool MagGetFullscreenTransform(out float z, out int x, out int y);
    [DllImport("user32.dll")] static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern void keybd_event(byte key, byte scan, uint flags, UIntPtr info);
    [DllImport("user32.dll")] static extern IntPtr GetTopWindow(IntPtr parent);
    [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr window, uint cmd);
    [StructLayout(LayoutKind.Sequential)] struct CursorInfo { public int size, flags; public IntPtr cursor; public Point position; }
    [DllImport("user32.dll")] static extern bool GetCursorInfo(ref CursorInfo info);
    [DllImport("user32.dll")] static extern int GetSystemMetrics(int index);
    static CursorInfo ReadCursor()
    {
        var state=new CursorInfo{size=Marshal.SizeOf<CursorInfo>()};
        Check(GetCursorInfo(ref state),"Cannot read pointer");
        return state;
    }

    static void MouseMove(int x,int y,int w,int h)
    {
        // A position warp alone does not dispatch a hardware-like mouse move.
        mouse_event(0x8001,(uint)((x*65536L+32768)/w),(uint)((y*65536L+32768)/h),0,UIntPtr.Zero);
        Pump(320);
        Check(Cursor.Position==new Point(x,y),"Unexpected mouse coordinates");
    }
    [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Point p);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr FindWindow(string? cls, string title);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr hwnd);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr hwnd, out Rectangle rect);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hwnd, out int pid);
    [DllImport("user32.dll")] static extern void mouse_event(uint flags,uint x,uint y,uint data,UIntPtr info);
    static void Check(bool ok,string message) { if(!ok) throw new Exception(message); }
    static void Pump(int ms)
    {
        long end=Environment.TickCount64+ms;
        while(Environment.TickCount64<end) {Application.DoEvents(); Thread.Sleep(10);}
    }

    [STAThread] static int Main(string[] args)
    {
        if(Environment.GetEnvironmentVariable("RUNNER_ENVIRONMENT")!="github-hosted" ||
           Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true") return 2;
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        var bounds=SystemInformation.VirtualScreen;
        Check(SystemInformation.MonitorCount==1 && bounds.Location==Point.Empty,"Need single display");
        int w=bounds.Width,h=bounds.Height;
        if(args[0]=="control")
        {
            MouseMove(w/3,h/3,w,h);
            Console.WriteLine($"Unmagnified desktop flags={ReadCursor().flags}, mouse present={GetSystemMetrics(19)}");
            Win();
            for(int i=0;i<60 && !IsStartFocus();i++) Pump(120);
            Pump(1600);
            try
            {
                Check(IsStartFocus() && StartSurface(w,h),"Start not open for control");
                int stationary=ReadCursor().flags;
                MouseMove(w*2/5,h*2/5,w,h);
                int moving=ReadCursor().flags;
                Console.WriteLine($"Unmagnified Start stationary={stationary} moving={moving}");
                File.WriteAllText(Path.Combine(Path.GetTempPath(),"start-control.txt"),$"{stationary},{moving}");
            }
            finally { if(IsStartFocus()) Win(); Pump(1600); }
            return 0;
        }
        int pid=int.Parse(args[0]);
        Console.WriteLine($"Test desktop {w} x {h}");
        Check(MagInitialize(),"Cannot initialize observer");
        try {
            // Cover the test desktop with our own blank, disposable click target.
            using var target=new Form { StartPosition=FormStartPosition.Manual, FormBorderStyle=FormBorderStyle.None,
                Bounds=bounds,ShowInTaskbar=false,BackColor=Color.Navy };
            Point? received=null;
            target.MouseDown+=(_,e)=>received=target.PointToScreen(e.Location);
            target.Paint+=(_,e)=>e.Graphics.FillRectangle(Brushes.Cyan,w/8,h/8,18,18);
            target.Show();
            Pump(300);
            var overlay=FindWindow(null,"LumiZoom.EdgePointer");
            GetWindowThreadProcessId(overlay,out int owner);
            Check(owner==pid && IsWindowVisible(overlay),"Missing pointer surface");
            void Move(int px,int py,bool click=false)
            {
                var point=new Point(px,py);
                Check(SetCursorPos(px,py),"Cannot position test mouse");
                Pump(240);
                Check(MagGetFullscreenTransform(out var z,out var ox,out var oy),"Transform readback failed");
                Check(GetWindowRect(overlay,out var r),"Missing overlay geometry");
                Console.WriteLine($"mouse {px},{py} scale {z} view {ox},{oy} pointer {r.X+2},{r.Y+2}");
                Check(z==2 && ox==Math.Clamp(px-(w+2)/4,0,w/2) && oy==Math.Clamp(py-(h+2)/4,0,h/2),"Unexpected view");
                Check(r.X+2==px && r.Y+2==py && Cursor.Position==point,"Pointer hotspot mismatch");
                if(!click) return;
                received=null;
                Check(WindowFromPoint(point)==target.Handle && Form.ActiveForm==target,"Refusing to click outside the probe");
                mouse_event(2,0,0,0,UIntPtr.Zero);
                mouse_event(4,0,0,0,UIntPtr.Zero);
                Pump(160);
                Check(received==point,$"Target mismatch: {received}");
                Console.WriteLine($"PASS target received {received}");
            }
            Move(0,h-1);
            Move(35,h-46);
            Move(35,h-75);
            Move(35,h/2+(h+2)/4);
            Move(35,h/2+(h+2)/4-1);
            Move(w/4,h-1);
            Move(w/4+1,h-1);
            Move(w-1,0);
            Move(w-1,h-1);
            Move(0,0);
            Calibrate(w,h);
            Move(w/8,h*7/8,true);
            Move(w/2,h/2,true);
            Move(w*7/8,h/8,true);
            Console.WriteLine("PASS stationary edges, centre crossing, four corners and pointer hit tests");
            if (args.Length > 1) TestStart(overlay, w, h, args[1]=="reference");
            return 0;
        } catch(Exception e) {Console.WriteLine(e);return 1;}
        finally {MagUninitialize();}
    }

    static int Rank(IntPtr hwnd)
    {
        int n=0;
        for(var item=GetTopWindow(IntPtr.Zero);item!=IntPtr.Zero && n<1000;item=GetWindow(item,2),n++)
            if(item==hwnd) return n;
        return -1;
    }

    static void Win()
    {
        keybd_event(0x5B,0x5B,1,UIntPtr.Zero);
        Thread.Sleep(60);
        keybd_event(0x5B,0x5B,3,UIntPtr.Zero);
    }

    static string Host(IntPtr hwnd)
    {
        GetWindowThreadProcessId(hwnd,out int id);
        try { using var p=System.Diagnostics.Process.GetProcessById(id); return p.ProcessName; }
        catch {return "unknown";}
    }

    static bool IsStartFocus() => Host(GetForegroundWindow()) is "StartMenuExperienceHost" or "SearchHost";

    static bool StartSurface(int width, int height)
    {
        // Windows can put the keyboard focus in the search box. Independently
        // check which process owns the menu body without clicking in it.
        var hosts = new HashSet<string>();
        for (int i=1;i<=5;i++)
            for (int j=1;j<=5;j++)
                hosts.Add(Host(WindowFromPoint(new Point(width*i/6,height*j/6))));
        Console.WriteLine("Visible hosts on the disposable desktop: "+string.Join(", ",hosts));
        return hosts.Contains("StartMenuExperienceHost");
    }

    // On the disposable runner only. Identify the coordinate space exposed
    // by screen capture with a synthetic marker before sampling menu hovers.
    static bool capturedZoom;
    static void Calibrate(int w,int h)
    {
        using var sample=new Bitmap(w,h);
        using(var g=Graphics.FromImage(sample)) g.CopyFromScreen(0,0,0,0,sample.Size);
        bool original=sample.GetPixel(w/8+3,h/8+3).ToArgb()==Color.Cyan.ToArgb();
        bool scaled=sample.GetPixel(w/4+6,h/4+6).ToArgb()==Color.Cyan.ToArgb();
        Console.WriteLine($"Frame calibration source={original} magnified={scaled}");
        Check(original!=scaled,"Could not establish frame coordinates");
        capturedZoom=scaled;
    }

    [DllImport("Magnification.dll")] static extern bool MagShowSystemCursor(bool show);

    // Independent observer on an ephemeral test desktop. A cursor can be
    // composed in hardware after a frame grab. Report that case explicitly.
    static void CheckCapturedPointer(Point native,Point zoomed,int w,int h)
    {
        if(!capturedZoom) {Console.WriteLine("LIMIT: no zoom in captured frames");return;}
        int[] Grab(Point origin) {
            var a=new int[80*80];
            using var bm=new Bitmap(80,80);
            using(var g=Graphics.FromImage(bm))
                g.CopyFromScreen(Math.Clamp(origin.X-8,0,w-80),Math.Clamp(origin.Y-8,0,h-80),0,0,bm.Size);
            for(int y=0;y<80;y++)
                for(int x=0;x<80;x++)a[80*y+x]=bm.GetPixel(x,y).ToArgb();
            return a;
        }
        int[][] ReadPair(bool show) {
            Check(MagShowSystemCursor(show),"Could not toggle system pointer in observer");
            Pump(180);
            return new[]{Grab(native),Grab(zoomed)};
        }
        try {
            var on=ReadPair(true);
            var off=ReadPair(false);
            var on2=ReadPair(true);
            var off2=ReadPair(false);
            int Delta(int pos) => Enumerable.Range(0,on[pos].Length).Count(i=>
                on[pos][i]==on2[pos][i] && off[pos][i]==off2[pos][i] &&
                Math.Abs((on[pos][i]&255)-(off[pos][i]&255))>32);
            int rawPixels=Delta(0), targetPixels=Delta(1);
            Console.WriteLine($"System cursor visible/hidden frame deltas: raw={rawPixels}, transformed={targetPixels}");
            if(rawPixels<12 && targetPixels<12)
                Console.WriteLine("LIMIT: frame grab does not resolve cursor pixels; hardware position unverified");
            else if(Math.Abs(native.X-zoomed.X)>90 || Math.Abs(native.Y-zoomed.Y)>90) {
                Check(targetPixels>=12 && rawPixels<12,"Cursor visible in the unscaled position");
                Console.WriteLine("PASS captured native pointer over the transformed Start target");
            }
        }
        finally { Check(MagShowSystemCursor(true),"Pointer restoration failed"); }
    }

    static void CheckStartHover(int w,int h)
    {
        // Windows Server may expose only the root XAML surface to UIA.
        // Look for a repeatable, reversible, local change around a point
        // inside Start. No clicks, names, captures or image files are sent.
        int[] Patch(int x,int y)
        {
            Check(MagGetFullscreenTransform(out var z,out var ox,out var oy) && z==2,"Lost zoom during hover");
            int cx=capturedZoom?2*(x-ox):x,cy=capturedZoom?2*(y-oy):y;
            using var bmp=new Bitmap(41,41);
            using(var g=Graphics.FromImage(bmp))g.CopyFromScreen(cx-20,cy-20,0,0,bmp.Size);
            var pixels=new List<int>();
            for(int j=0;j<41;j+=2)
            for(int i=0;i<41;i+=2)
                if(i<15 || j<15) pixels.Add(bmp.GetPixel(i,j).ToArgb());
            return pixels.ToArray();
        }
        static int Contrast(int a,int b)
        {
            var c=Color.FromArgb(a);var d=Color.FromArgb(b);
            return Math.Max(Math.Abs(c.R-d.R),Math.Max(Math.Abs(c.G-d.G),Math.Abs(c.B-d.B)));
        }
        int tries=0,best=0;
        foreach(int row in new[]{3,4,2,5,6,7,8,1,9})
        foreach(int col in new[]{3,4,6,7,5,2,8,1,9})
        {
            int x=w*col/10,y=h*row/10;
            if(Host(WindowFromPoint(new Point(x,y)))!="StartMenuExperienceHost") continue;
            int awayX=x+(x<w/2?126:-126),awayY=y+(y<h/2?96:-96);
            MouseMove(awayX,awayY,w,h);
            var a=Patch(x,y);
            MouseMove(x,y,w,h);
            var b=Patch(x,y);
            tries++;
            if(Enumerable.Range(0,a.Length).Count(i=>Contrast(a[i],b[i])>=4)<32)continue;
            MouseMove(awayX,awayY,w,h);
            var c=Patch(x,y);
            MouseMove(x,y,w,h);
            var d=Patch(x,y);
            int changed=Enumerable.Range(0,a.Length).Count(i=>Contrast(a[i],b[i])>=4 &&
                Contrast(c[i],d[i])>=4 && Contrast(a[i],c[i])<=2 && Contrast(b[i],d[i])<=2);
            best=Math.Max(changed,best);
            if(changed<32)continue;
            var state=ReadCursor();
            Check(state.position==new Point(x,y) && IsStartFocus() &&
                Host(WindowFromPoint(state.position))=="StartMenuExperienceHost","Hover point left Start");
            Check(MagGetFullscreenTransform(out var scale,out var left,out var top) && scale==2,"Missing transform");
            CheckCapturedPointer(state.position,new Point(2*(x-left),2*(y-top)),w,h);
            Console.WriteLine($"PASS Windows Start hover at {x},{y}, repeatable changed samples={changed}/{a.Length}, zoomed target={2*(x-left)},{2*(y-top)}, native flags={state.flags}, captured zoom={capturedZoom}");
            return;
        }
        throw new Exception($"No repeatable Start hover among {tries} points; best={best}");
    }

    static void TestStart(IntPtr overlay,int w,int h,bool reference)
    {
        var control=File.ReadAllText(Path.Combine(Path.GetTempPath(),"start-control.txt")).Split(',').Select(int.Parse).ToArray();
        int halfX=(w+2)/4,halfY=(h+2)/4;
        for(int round=0;round<2;round++)
        {
            int x=round==0?8:w-9,y=round==0?8:h-9;
            MouseMove(x,y,w,h);
            Check(IsWindowVisible(overlay),"Arrow missing before Start");
            Check(MagGetFullscreenTransform(out var beforeScale,out var bx,out var by) && beforeScale==2,"No zoom before menu");
            Win();
            for(int i=0;i<60 && !IsStartFocus();i++) Pump(120);
            Pump(1600);
            Check(IsStartFocus() && StartSurface(w,h),"Start menu body not confirmed");
            try
            {
                void Sample(int px,int py,bool stationary=false) {
                    if(!stationary) MouseMove(px,py,w,h);
                    x=px;y=py;
                    var state=ReadCursor();
                    Check(MagGetFullscreenTransform(out var z,out var ox,out var oy),"Transform readback failed");
                    Check(z==2 && Cursor.Position==new Point(x,y) && state.position==Cursor.Position,"Mouse or scale changed");
                    Check(IsStartFocus() && !IsWindowVisible(overlay),"Shell pointer fallback lost");
                    if ((state.flags & 1)!=0) Check(state.cursor!=IntPtr.Zero,"No native cursor handle");
                    else Check(state.flags==2 && control[stationary?0:1]==2,"Cursor suppressed only with zoom");
                    int tx=Math.Clamp(x-halfX,0,w/2),ty=Math.Clamp(y-halfY,0,h/2);
                    Console.WriteLine($"Start {round} at {x},{y} flags={state.flags} offset={ox},{oy} expected centered={tx},{ty}");
                    if(reference) Check(Math.Abs(ox-x/2.0)<=1 && Math.Abs(oy-y/2.0)<=1,"Unexpected baseline");
                    else {
                        Check(ox==tx && oy==ty,"Menu panned before midpoint or lagged");
                        if(stationary)Check(bx==ox && by==oy,"Opening Start jumped");
                    }
                }
                Sample(x,y,true);
                if(round==0){
                    Sample(35,46);Sample(halfX-1,halfY-1);Sample(halfX,halfY);Sample(halfX+1,halfY);Sample(halfX+1,halfY+1);
                }else{
                    Sample(w-36,h-47);Sample(w-halfX+1,h-halfY+1);Sample(w-halfX,h-halfY);Sample(w-halfX-1,h-halfY);Sample(w-halfX-1,h-halfY-1);
                }
                if(round==0)CheckStartHover(w,h);
                Sample(35,h-46);
                Sample(halfX,h-halfY);
                Sample(halfX+1,h-halfY-1);
                Sample(35,h-46);
            }
            finally { if(IsStartFocus()) Win(); }
            Pump(1600);
            Check(IsWindowVisible(overlay),"Arrow missing after Start");
            Check(MagGetFullscreenTransform(out var after,out var ax,out var ay) && after==2 &&
                ax==Math.Clamp(x-halfX,0,w/2) && ay==Math.Clamp(y-halfY,0,h/2),"Wrong offset after Start");
        }
        Console.WriteLine(reference?"PASS previous proportional movement reproduced":"PASS centered Start, 20 checks, independent axes and native cursor mode");
    }
}
