using System.Runtime.InteropServices;

// Interactive integration probe. Never run on a personal desktop.
internal static class Probe
{
    [DllImport("Magnification.dll")] static extern bool MagInitialize();
    [DllImport("Magnification.dll")] static extern bool MagUninitialize();
    [DllImport("Magnification.dll")] static extern bool MagGetFullscreenTransform(out float z, out int x, out int y);
    [DllImport("user32.dll")] static extern bool SetCursorPos(int x, int y);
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
        int pid=int.Parse(args.Single());
        var bounds=SystemInformation.VirtualScreen;
        Check(SystemInformation.MonitorCount==1 && bounds.Location==Point.Empty,"Need single display");
        int w=bounds.Width,h=bounds.Height;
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
            return 0;
        } catch(Exception e) {Console.WriteLine(e);return 1;}
        finally {MagUninitialize();}
    }
}
