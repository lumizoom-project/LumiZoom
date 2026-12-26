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

    static void TestStart(IntPtr overlay,int w,int h,bool reference)
    {
        var control=File.ReadAllText(Path.Combine(Path.GetTempPath(),"start-control.txt")).Split(',').Select(int.Parse).ToArray();
        for(int round=0;round<2;round++)
        {
            int x=w/3,y=h/3;
            MouseMove(x,y,w,h);
            Pump(400);
            Check(IsWindowVisible(overlay),"Arrow missing before Start");
            Win();
            for(int i=0;i<60 && !IsStartFocus();i++) Pump(120);
            Pump(1600);
            var start=GetForegroundWindow();
            Console.WriteLine($"Start foreground {Host(start)}; z-order Start={Rank(start)} arrow={Rank(overlay)}");
            Check(IsStartFocus() && StartSurface(w,h),"Start menu body not confirmed");
            try
            {
                for(int step=0;step<3;step++)
                {
                    if(step>0) {
                        x=w*(step+1)/5; y=h*(step+1)/5;
                        MouseMove(x,y,w,h);
                    }
                    var state=ReadCursor();
                    Check(MagGetFullscreenTransform(out var z,out var ox,out var oy),"Transform readback failed");
                    bool drawn=IsWindowVisible(overlay);
                    Console.WriteLine($"Start round={round} step={step} pointer={state.position} flags={state.flags} arrow={drawn} scale={z} offset={ox},{oy}");
                    Check(z==2 && Cursor.Position==new Point(x,y),"Zoom or real cursor changed");
                    if(reference) Check(drawn,"Missing baseline overlay");
                    else {
                        Check(!drawn,"App overlay still enabled");
                        if ((state.flags & 1)!=0)
                            Check(state.cursor!=IntPtr.Zero,"No native cursor handle");
                        else {
                            Check(state.flags==2 && control[step==0?0:1]==2,"Cursor missing with magnification only");
                            Console.WriteLine("LIMIT: system cursor suppressed even without LumiZoom. Visibility needs a physical display.");
                        }
                        Check(Math.Abs(ox-x/2.0)<=1 && Math.Abs(oy-y/2.0)<=1,"Wrong offset for system cursor");
                    }
                }
            }
            finally { if(IsStartFocus()) Win(); }
            Pump(1600);
            Check(IsWindowVisible(overlay),"Arrow missing after Start");
            Check(MagGetFullscreenTransform(out var after,out var ax,out var ay) && after==2 &&
                  ax==x-(w+2)/4 && ay==y-(h+2)/4,"Stable edges not restored");
        }
        Console.WriteLine(reference?"PASS baseline retained the drawn arrow under Start":"PASS native fallback with stationary and moving mouse in Start, restored edge tracking twice");
    }
}
