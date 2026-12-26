using Windows.ApplicationModel;
using System.Drawing.Imaging;
using System.Xml.Linq;

namespace LumiZoom;
sealed partial class TrayContext {
    // No tray, hardware shortcuts, startup registrations, system zoom or real profile changes.
    TrayContext(bool preview) {
        tray=null!;window=null!;timer=null!;mouseShortcuts=null!;halo=null!;
        toggleMenu=null!;exitMenu=null!;optionsMenu=null!;trayMenu=null!;
        zoom=200;animationMs=300;hotkeyReady=true;magnificationInitialized=true;
        highlightColorArgb=Color.Yellow.ToArgb();highlightOpacity=45;
        hotkeyKey=0x39;hotkeyModifiers=7;fontSizeMode=1;themeMode=1;languageMode=1;
    }
    sealed class FakeLogin : ILoginStartup {
        internal LoginMode State=LoginMode.Off;
        internal int Writes;
        internal bool Deny;
        public Task<LoginMode> ReadAsync()=>Task.FromResult(State);
        public Task<LoginMode> SetAsync(bool enable) {
            Writes++;
            State=Deny? LoginMode.SystemOff:enable?LoginMode.On:LoginMode.Off;
            return Task.FromResult(State);
        }
    }
    static void Check(bool success,string what) {if(!success)throw new InvalidOperationException(what);}
    static void BackendTests(){
        string exe=@"C:\Users\Test profile\AppData\Local\Programs\LumiZoom RC6\LumiZoom.exe";
        string? value=null;
        int writes=0;
        LoginMode Run(bool? enable)=>StartWithWindows.ApplyDesktop(enable,exe,()=>value,s=>{writes++;value=s;});
        Check(Run(null)==LoginMode.Off&&Run(false)==LoginMode.Off&&writes==0,"read only");
        Check(Run(true)==LoginMode.On&&value=="\""+exe+"\"","quote spaces");
        Check(Run(true)==LoginMode.On&&writes==1,"idempotence");
        Check(Run(false)==LoginMode.Off&&value==null&&writes==2,"turn off");
        value="\"C:\\other\\LumiZoom.exe\"";
        Check(Run(false)==LoginMode.Unavailable&&Run(true)==LoginMode.Unavailable&&writes==2,"other path");
        Check(StartWithWindows.ApplyDesktop(true,@"C:\"+new string('x',262),()=>null,_=>throw new Exception())==LoginMode.Unavailable,"length");
        Check(StartWithWindows.ApplyDesktop(true,exe,()=>null,_=>{})==LoginMode.Off,"readback");
        Check(!StartupLog.HasPackageIdentity(),"unpackaged test host");
        Console.WriteLine("PASS desktop registration, quotes, idempotence, path ownership, length and readback (in memory)");
        var map=new[]{LoginMode.Off,LoginMode.SystemOff,LoginMode.On,LoginMode.SystemOff,LoginMode.SystemOn};
        for(int i=0;i<map.Length;i++)Check(StartWithWindows.FromWindows((StartupTaskState)i)==map[i],"MSIX mode "+i);
        var doc=XDocument.Load("packaging/AppxManifest.xml");
        XNamespace desktop="http://schemas.microsoft.com/appx/manifest/desktop/windows10";
        var task=doc.Descendants(desktop+"StartupTask").Single();
        Check((string?)task.Attribute("TaskId")==StartWithWindows.TaskId&&(string?)task.Attribute("Enabled")=="false","manifest opt in");
        Check((string?)task.Parent!.Attribute("Category")=="windows.startupTask"&&(string?)task.Parent.Attribute("Executable")=="LumiZoom.exe","task registration");
        Console.WriteLine("PASS all five Windows startup states, manifest executable, task ID and opt-in");
    }
    [STAThread] static int Main(string[] args) {
        try {
            BackendTests();
            Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
            Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
            using var c=new TrayContext(true);
            foreach(string item in new[]{"layout","nochange","enable","cancel","disable","reset","deny"}) {
                var fake=new FakeLogin();
                using var f=new Preferences(c,fake);
                f.Probe(item,fake,args.FirstOrDefault());
            }
            return 0;
        }catch(Exception e){Console.WriteLine(e);return 1;}
    }
    sealed partial class Preferences {
        protected override bool ShowWithoutActivation=>true;
        protected override void OnShown(EventArgs e) { } // skip the normal first-run marker
        protected override void OnFormClosed(FormClosedEventArgs e) { } // skip Finish and registry writes
        internal void Probe(string item,FakeLogin fake,string? output) {
            ShowInTaskbar=false;StartPosition=FormStartPosition.Manual;Location=new Point(-27000,-27000);
            Opacity=0;FormBorderStyle=FormBorderStyle.None;
            Shown+=(_,_)=>throw new Exception("unexpected Shown");
            void Shot(string file) {
                if(output==null)return;
                Directory.CreateDirectory(output);
                using var bmp=new Bitmap(ClientSize.Width,ClientSize.Height);
                DrawToBitmap(bmp,ClientRectangle);
                bmp.Save(Path.Combine(output,file+".png"),ImageFormat.Png);
            }
            // Run a real modal message loop. OnShown and OnFormClosed stay suppressed.
            Exception? error=null;
            Load+=(_,_)=>BeginInvoke((Action)(()=>{
                try {
                    if(item=="disable"||item=="reset")fake.State=LoginMode.On;
                    ReadStartupAsync().GetAwaiter().GetResult();
                    Navigate(1);RefreshStyle();
                    Check(startWithWindows.Enabled&&startWithWindows.Checked==(fake.State==LoginMode.On),"initial read");
                    if(item=="layout"){
                        int checks=0;
                        foreach(var size in new[]{new Size(910,648),new Size(600,485)})
                        foreach(var font in new[]{1,2})
                        for(int lang=0;lang<8;lang++)
                        foreach(var mode in new[]{LoginMode.Off,LoginMode.On,LoginMode.SystemOff,LoginMode.SystemOn,LoginMode.Unavailable}){
                            ClientSize=size;owner.fontSizeMode=font;language.SelectedIndex=lang;
                            owner.themeMode=lang==1?2:1;
                            DisplayStartup(mode);ActiveControl=null;
                            Check(startWithWindows.Enabled==(mode is LoginMode.On or LoginMode.Off),"editable");
                            Check(startWithWindows.Checked==(mode is LoginMode.On or LoginMode.SystemOn),"actual state");
                            Check(startWithWindows.Visible&&startWithWindows.Text==Localizer.Get("Uruchamiaj razem z Windows",lang),"caption");
                            Check(startWithWindows.Width>50 && startWithWindows.Bottom<=clickIcon.Top,"layout");
                            Check(!startupHint.Visible||startupHint.Bottom<=clickIcon.Top,"explanation overlaps");
                            Check((!startWithWindows.Enabled)==startupHint.Visible,"locked explanation");
                            if(size.Width==910&&font==1&&mode==LoginMode.Off&&lang<2)Shot(lang==1?"Sterowanie-PL":"Controls-EN");
                            checks++;
                        }
                        Console.WriteLine($"PASS {checks} layout cases across 8 languages, 2 sizes, 2 fonts and 5 startup states");
                        DialogResult=DialogResult.Cancel;
                    }else if(item=="deny"){
                        fake.Deny=true;startWithWindows.Checked=true;
                        Check(!CommitStartupAsync().GetAwaiter().GetResult()&&!startWithWindows.Enabled&&!startWithWindows.Checked,"denied");
                        DialogResult=DialogResult.Cancel;
                    }else{
                        if(item=="reset")reset.PerformClick();
                        else if(item!="nochange") startWithWindows.Checked=!startWithWindows.Checked;
                        Check(fake.Writes==0,"premature change");
                        if(item=="cancel")cancel.PerformClick();else ok.PerformClick();
                    }
                }catch(Exception ex){error=ex;DialogResult=DialogResult.Cancel;}
            }));
            var result=ShowDialog();
            if(error!=null)throw error;
            Check(result==((item is "layout" or "cancel" or "deny")?DialogResult.Cancel:DialogResult.OK),"dialog "+item);
            Check(fake.Writes==((item is "layout" or "nochange" or "cancel")?0:1),"write count "+item);
            Check(fake.State==(item=="enable"?LoginMode.On:item=="deny"?LoginMode.SystemOff:LoginMode.Off),"mode "+item);
            Console.WriteLine("PASS "+item);
        }
    }
}
