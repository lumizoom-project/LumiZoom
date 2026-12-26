using System.Runtime.InteropServices;
using static LumiZoom.Art;

namespace LumiZoom;

sealed partial class TrayContext
{
    void Options()
    {
        using var settings = new Preferences(this);
        optionsForm=settings;
        try { settings.ShowDialog(); }
        finally { syncSettingsZoom=null; }
    }

    sealed partial class Preferences : Form
    {
        readonly TrayContext owner;
        readonly Rail rail=new();
        readonly Surface[] pages=Enumerable.Range(0,5).Select(_=>new Surface{AutoScroll=true}).ToArray();
        readonly ActionButton[] nav = {
            new("Powiększenie","nav","zoom"),new("Sterowanie","nav","input"),
            new("Kursor","nav","pointer"),new("Wygląd","nav","look"),new("O LumiZoom","nav","info")
        };
        readonly Label heading=Caption(""),unit=Caption("%"),zoomLabel=Caption("Poziom powiększenia");
        readonly KeyHint hint=new();
        readonly Hero hero=new();
        readonly LevelField amount=new(){Minimum=100,Maximum=1000,Increment=25};
        readonly ActionButton minus=new("","step","minus"),plus=new("","step","plus");
        readonly Track scale=new(){Minimum=100,Maximum=1000,SmallChange=25,LargeChange=50,OnBlue=true};
        readonly ActionButton[] choices=new[]{125,150,200,300,400}.Select(i=>new ActionButton(i+"%","preset"){ Index=i }).ToArray();
        readonly Switch live=new("Zastosuj zmiany powiększenia na żywo");
        readonly Label durationLabel=Caption("Czas animacji"),ms=Caption("ms");
        readonly LevelField duration=new(){Minimum=0,Maximum=2000,Increment=100,TextAlign=HorizontalAlignment.Right};
        readonly ActionButton faster=new("","preset","minus"),slower=new("","preset","plus");
        readonly (Button Save, ComboBox Choice, Button Delete) profiles;
        readonly Panel[] dividers=Enumerable.Range(0,6).Select(_=>new Panel{TabStop=false}).ToArray();
        readonly Switch clickIcon=new("Lewy klik ikony w zasobniku przełącza zoom");
        readonly Label trayHint=Caption("Po zamknięciu ustawień LumiZoom działa w zasobniku. Kliknij ikonę prawym przyciskiem, aby otworzyć menu.");
        readonly Label shortcutLabel=Caption("Skrót włącz/wyłącz");
        readonly TextBox shortcut=new(){ShortcutsEnabled=false,ReadOnly=true,BorderStyle=BorderStyle.FixedSingle};
        readonly MouseShortcutSettings mouse;
        readonly Switch highlight=new("Podświetlaj położenie kursora");
        readonly PointerPreview preview=new();
        readonly Label colorLabel=Caption("Wybrany kolor"),alphaLabel=Caption("Przezroczystość podświetlenia"),alphaValue=Caption("");
        readonly Track alpha=new(){Minimum=10,Maximum=100,SmallChange=1,LargeChange=10};
        readonly ActionButton other=new("Inny kolor…");
        readonly ActionButton[] swatches=new[]{Color.Yellow,Color.Red,Color.Lime,Color.Cyan,Color.Magenta,Color.White}
            .Select(c=>new ActionButton("","swatch"){ Swatch=c }).ToArray();
        readonly Label sizeLabel=Caption("Rozmiar interfejsu"),themeLabel=Caption("Motyw kolorystyczny"),languageLabel=Caption("Język aplikacji");
        readonly ActionButton[] sizes=new[]{"Mały","Średni","Duży"}.Select((s,i)=>new ActionButton(s,"size"){Index=i}).ToArray();
        readonly ActionButton[] themes=new[]{"System","Jasny","Ciemny"}.Select((s,i)=>new ActionButton(s,"theme"){Index=i}).ToArray();
        readonly LanguageCombo language=new(){DropDownStyle=ComboBoxStyle.DropDownList};
        readonly Label version=Caption(""),author=Caption(""),purpose=Caption("Bezpłatna lupa ekranowa dla osób niedowidzących.");
        readonly Label projectLabel=Caption("Strona projektu"),contactLabel=Caption("Kontakt");
        readonly LinkLabel project=new(){Text=ProjectUrl,AutoSize=false,UseMnemonic=false},mail=new(){Text=ContactEmail,AutoSize=false,UseMnemonic=false};
        readonly ActionButton reset=new("Przywróć domyślne","link","reset"),cancel=new("Anuluj"){DialogResult=DialogResult.Cancel},
            ok=new("Zapisz","primary","check");
        readonly ToolTip help=new();
        readonly Dictionary<(float,bool),Font> fonts=new();
        readonly Image logo;
        readonly Icon? productIcon;
        int page;
        bool arranging,sync;
        Palette p;
        uint mods,key;
        readonly int oldZoom,oldDuration,oldAlpha,oldColor,oldSize,oldTheme,oldLanguage;
        readonly bool oldLive,oldHighlight;
        static Label Caption(string text)=>new(){Text=text,AutoSize=false,UseMnemonic=false,TextAlign=ContentAlignment.MiddleLeft};
        int D(int n)=>this.Px(n);
        string L(string key)=>owner.L(key);
        Font Face(float points,bool bold=false)
        {
            if(!fonts.TryGetValue((points,bold),out var f))
                fonts[(points,bold)]=f=new Font(bold?"Segoe UI Semibold":"Segoe UI",points);
            return f;
        }
        public Preferences(TrayContext ctx, ILoginStartup? startup=null)
        {
            loginStartup=startup??new StartWithWindows();
            owner=ctx;
            AutoScaleMode=AutoScaleMode.None;StartPosition=FormStartPosition.CenterScreen;
            MinimizeBox=false;MaximizeBox=true;DoubleBuffered=true;ResizeRedraw=true;
            productIcon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            Icon=productIcon??SystemIcons.Application;
            using(var src=typeof(Preferences).Assembly.GetManifestResourceStream("LumiZoom.Brand"))
                logo=src is null?Icon.ToBitmap():new Bitmap(src);
            rail.Logo=logo;
            oldZoom=ctx.zoom;oldDuration=ctx.animationMs;oldLive=ctx.applyZoomLive;
            oldAlpha=ctx.highlightOpacity;oldColor=ctx.highlightColorArgb;oldHighlight=ctx.cursorHighlight;
            oldSize=ctx.fontSizeMode;oldTheme=ctx.themeMode;oldLanguage=ctx.languageMode;
            mods=ctx.hotkeyModifiers;key=ctx.hotkeyKey;
            amount.Value=scale.Value=oldZoom;duration.Value=oldDuration;live.Checked=oldLive;
            shortcut.Text=HotkeyText(mods,key);clickIcon.Checked=ctx.trayClick;
            highlight.Checked=oldHighlight;alpha.Value=oldAlpha;
            language.Items.AddRange(Localizer.LanguageNames);language.SelectedIndex=oldLanguage;
            profiles=ctx.CreateProfileControls(this,amount);

            Controls.Add(rail);rail.TabIndex=0;
            rail.Controls.AddRange(nav);
            for(int i=0;i<nav.Length;i++) {
                int index=i;
                nav[i].TabIndex=i;
                nav[i].Click+=(_,_)=>Navigate(index);
                nav[i].KeyDown+=(_,e)=>{
                    if(e.KeyCode is not (Keys.Up or Keys.Down))return;
                    Navigate((page+(e.KeyCode==Keys.Down?1:nav.Length-1))%nav.Length);e.Handled=true;
                };
                Controls.Add(pages[i]); pages[i].TabIndex=1;pages[i].Visible=i==0;
            }
            Controls.Add(heading);
            Controls.AddRange([reset,cancel,ok]);reset.TabIndex=2;cancel.TabIndex=3;ok.TabIndex=4;
            AcceptButton=ok;CancelButton=cancel;
            pages[0].Controls.AddRange([hint,hero,..choices,live,durationLabel,faster,duration,ms,slower,dividers[0],dividers[1],
                profiles.Save,profiles.Choice,profiles.Delete]);
            hero.Controls.AddRange([zoomLabel,amount,unit,minus,plus,scale]);
            pages[1].Controls.AddRange([shortcutLabel,shortcut,dividers[2]]);
            mouse=ctx.MouseSettings(this,pages[1]);
            mouse.Scope.AutoSize=mouse.InLabel.AutoSize=mouse.OutLabel.AutoSize=false;
            mouse.InLabel.TextAlign=mouse.OutLabel.TextAlign=ContentAlignment.MiddleLeft;
            pages[1].Controls.AddRange([dividers[3],startWithWindows,startupHint,clickIcon,trayHint]);
            pages[2].Controls.AddRange([highlight,preview,colorLabel,..swatches,other,dividers[4],alphaLabel,alphaValue,alpha]);
            pages[3].Controls.AddRange([sizeLabel,..sizes,themeLabel,..themes,dividers[5],languageLabel,language]);
            pages[4].Controls.AddRange([purpose,version,author,projectLabel,project,contactLabel,mail]);
            foreach(Control root in pages.Cast<Control>().Append(hero))
                for(int i=0;i<root.Controls.Count;i++)root.Controls[i].TabIndex=i;

            sync=true;
            SyncLevel(oldZoom);RefreshColor();
            sync=false;
            ctx.syncSettingsZoom=percent=>{ externalZoom=percent;SyncLevel(percent); };
            amount.ValueChanged+=(_,_)=>{if(!sync)SyncLevel((int)amount.Value);};
            scale.ValueChanged+=(_,_)=>{if(!sync)SyncLevel(scale.Value);};
            minus.Click+=(_,_)=>SyncLevel(Math.Max(100,scale.Value-25));
            plus.Click+=(_,_)=>SyncLevel(Math.Min(1000,scale.Value+25));
            foreach(var item in choices)item.Click+=(_,_)=>SyncLevel(item.Index);
            live.CheckedChanged+=(_,_)=>ApplyMagnification();
            duration.ValueChanged+=(_,_)=>ApplyMagnification();
            faster.Click+=(_,_)=>duration.Value=Math.Max(0,duration.Value-100);
            slower.Click+=(_,_)=>duration.Value=Math.Min(2000,duration.Value+100);
            amount.TextChanged+=(_,_)=>PositionAmount();
            amount.Enter+=(_,_)=>amount.Select(0,amount.Text.Length);
            duration.Enter+=(_,_)=>duration.Select(0,duration.Text.Length);
            profiles.Choice.SelectedIndexChanged+=(_,_)=>Arrange();
            profiles.Save.Click+=(_,_)=>Arrange();profiles.Delete.Click+=(_,_)=>Arrange();
            highlight.CheckedChanged+=(_,_)=>RefreshColor();
            alpha.ValueChanged+=(_,_)=>RefreshColor();
            foreach(var swatch in swatches)swatch.Click+=(_,_)=>{ctx.highlightColorArgb=swatch.Swatch.ToArgb();RefreshColor();};
            other.Click+=(_,_)=>{
                using var picker=new ColorDialog{FullOpen=true,Color=Color.FromArgb(ctx.highlightColorArgb)};
                if(picker.ShowDialog(this)!=DialogResult.OK)return;
                ctx.highlightColorArgb=picker.Color.ToArgb();RefreshColor();
            };
            shortcut.Enter+=(_,_)=>{shortcut.Text=""; Native.SendMessage(shortcut.Handle,0x1501,new IntPtr(1),L("Naciśnij nowy skrót…"));};
            shortcut.Leave+=(_,_)=>{Native.SendMessage(shortcut.Handle,0x1501,IntPtr.Zero,"");shortcut.Text=HotkeyText(mods,key);};
            shortcut.KeyDown+=(_,e)=>{
                if(IsSystemScreenshotKey(e))return;
                e.SuppressKeyPress=true;
                if(e.KeyCode is Keys.Escape or Keys.Back or Keys.Delete) { shortcut.Text=HotkeyText(mods,key);return; }
                if(e.KeyCode is Keys.ControlKey or Keys.Menu or Keys.ShiftKey or Keys.LWin or Keys.RWin)return;
                mods=(e.Control?2u:0)|(e.Alt?1u:0)|(e.Shift?4u:0); key=(uint)e.KeyCode;
                shortcut.Text=HotkeyText(mods,key);shortcut.Select(shortcut.TextLength,0);
            };
            mouse.Enabled.CheckedChanged+=(_,_)=>Arrange();
            language.SelectedIndexChanged+=(_,_)=>{ctx.languageMode=language.SelectedIndex;RefreshStyle();};
            foreach(var button in sizes)button.Click+=(_,_)=>{ctx.fontSizeMode=button.Index;RefreshStyle();};
            foreach(var button in themes)button.Click+=(_,_)=>{ctx.themeMode=button.Index;RefreshStyle();};
            reset.Click+=(_,_)=>{
                SyncLevel(200);duration.Value=300;live.Checked=false;clickIcon.Checked=false;
                if(startWithWindows.Enabled)startWithWindows.Checked=false;
                ctx.highlightColorArgb=Color.Yellow.ToArgb();alpha.Value=45;highlight.Checked=false;RefreshColor();
                mods=7;key=0x39;shortcut.Text=HotkeyText(mods,key);
                mouse.In=mouse.Out=default;mouse.Enabled.Checked=false;
                ctx.fontSizeMode=1;ctx.themeMode=0;language.SelectedIndex=Localizer.DefaultLanguage();RefreshStyle();
            };
            project.LinkClicked+=(_,_)=>OpenLink(ProjectUrl);mail.LinkClicked+=(_,_)=>OpenLink("mailto:"+ContactEmail);
            void OpenLink(string uri)
            {
                try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(uri){UseShellExecute=true}); }
                catch(Exception ex){StartupLog.Record("link-error",ex);}
            }
            SizeForDesktop();
            RefreshStyle();
            ActiveControl=nav[0];
            Resize+=(_,_)=>Arrange();
            DpiChanged+=(_,_)=>BeginInvoke((Action)(()=>{if(!IsDisposed){ResizeLimit();RefreshStyle();}}));
            ok.Click+=async (_,_)=>await SaveAndCloseAsync();
            FormClosing+=(_,e)=>{if(savingStartup && !owner.exiting && e.CloseReason==CloseReason.UserClosing)e.Cancel=true;};
            FormClosed+=(_,_)=>Finish();
            Shown+=(_,_)=>{RefreshStyle();StartupLog.Record("settings-visible");StartupLog.MarkShown();};
            Shown+=async (_,_)=>await ReadStartupAsync();
        }

        int? externalZoom;

        void SyncLevel(int n)
        {
            bool before=sync;sync=true;
            try {
                amount.Value=n;scale.Value=n;
                foreach(var tile in choices){tile.Selected=n==tile.Index;tile.Invalidate();}
                minus.Enabled=n>100;plus.Enabled=n<1000;PositionAmount();
            } finally {sync=before;}
            if(!sync)ApplyMagnification();
        }
        void ApplyMagnification()
        {
            var c=owner;
            c.zoom=scale.Value;c.animationMs=(int)duration.Value;c.applyZoomLive=live.Checked;
            if(c.enabled&&c.applyZoomLive)Animate();
        }
        void Animate()
        {
            var c=owner;
            c.fromLevel=c.level;c.toLevel=c.zoom/100f;c.animationStart=DateTime.UtcNow;c.animating=true;c.timer.Start();
        }
        void RefreshColor()
        {
            var c=owner;
            c.cursorHighlight=highlight.Checked;c.highlightOpacity=alpha.Value;
            if(!c.cursorHighlight)c.halo?.Hide();
            alphaValue.Text=alpha.Value+"%";preview.Alpha=alpha.Value;
            preview.Highlight=Color.FromArgb(c.highlightColorArgb);preview.Invalidate();
            foreach(var item in swatches){item.Selected=item.Swatch.ToArgb()==c.highlightColorArgb;item.Invalidate();}
        }
        async Task SaveAndCloseAsync()
        {
            if(savingStartup || owner.exiting)return;
            if(mouse.Enabled.Checked){
                string? problem=mouse.In.ConflictsWith(mouse.Out)?"Oba skróty myszy muszą być różne.":
                    (mouse.In.Valid||mouse.Out.Valid)&&!owner.mouseShortcuts.Enable()?"Nie udało się uruchomić skrótów myszy.":null;
                if(problem!=null){Navigate(1);MessageBox.Show(this,L(problem),"LumiZoom");return;}
            }
            if(!await CommitStartupAsync()){
                if(IsDisposed || owner.exiting)return;
                Navigate(1);
                MessageBox.Show(this,L("Nie udało się zmienić autostartu. Sprawdź ustawienia Windows."),"LumiZoom");
                return;
            }
            DialogResult=DialogResult.OK;
        }
        void Finish()
        {
            var c=owner;
            if(c.exiting)return;
            if(DialogResult==DialogResult.OK)
            {
                if(mods!=c.hotkeyModifiers||key!=c.hotkeyKey||!c.hotkeyReady)
                {
                    if(c.hotkeyReady)Native.UnregisterHotKey(c.window.Handle,ID);
                    c.hotkeyReady=Native.RegisterHotKey(c.window.Handle,ID,mods|NoRepeat,key);
                    if(!c.hotkeyReady)
                    {
                        c.hotkeyReady=Native.RegisterHotKey(c.window.Handle,ID,c.hotkeyModifiers|NoRepeat,c.hotkeyKey);
                        MessageBox.Show(L("Ten skrót jest już używany. Zachowano poprzedni."),"LumiZoom");
                    }
                    else {c.hotkeyModifiers=mods;c.hotkeyKey=key;}
                }
                c.mouseIn=mouse.In;c.mouseOut=mouse.Out;c.mouseZoomEnabled=mouse.Enabled.Checked;
                ApplyMagnification();RefreshColor();c.trayClick=clickIcon.Checked;
                c.toggleMenu.Text=L("Włącz / wyłącz")+"   "+HotkeyText(c.hotkeyModifiers,c.hotkeyKey);
                c.optionsMenu.Text=L("Opcje...");c.exitMenu.Text=L("Zamknij");
                c.Save();
            }
            else
            {
                c.zoom=externalZoom??oldZoom;c.animationMs=oldDuration;c.applyZoomLive=oldLive;
                c.cursorHighlight=oldHighlight;c.highlightOpacity=oldAlpha;c.highlightColorArgb=oldColor;
                c.fontSizeMode=oldSize;c.themeMode=oldTheme;c.languageMode=oldLanguage;
                if(c.enabled)Animate();
                if(!c.cursorHighlight)c.halo.Hide();
            }
            c.ApplyMenuStyle();
            if(!c.HasMouseShortcuts)c.mouseShortcuts.Disable();
            c.UpdateTray();
        }
        void Navigate(int index)
        {
            if(page!=index) {pages[page].Visible=false;page=index;Arrange();pages[page].Visible=true;Arrange();}
            nav[index].Focus();
        }
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if(keyData==(Keys.Control|Keys.Tab)||keyData==(Keys.Control|Keys.Shift|Keys.Tab))
            {
                Navigate((page+((keyData&Keys.Shift)==0?1:nav.Length-1))%nav.Length);return true;
            }
            return base.ProcessCmdKey(ref msg,keyData);
        }
        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if(!disposing)return;
            help.Dispose();logo?.Dispose();productIcon?.Dispose();foreach(var f in fonts.Values) f.Dispose();fonts.Clear();
        }
    }
}
