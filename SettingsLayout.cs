using System.Runtime.InteropServices;
using static LumiZoom.Art;
namespace LumiZoom;

sealed partial class TrayContext
{
    void ApplyTheme(Control root)
    {
        Palette pal=new(IsDark());
        void Set(Control w)
        {
            w.ForeColor=pal.Ink;w.BackColor=pal.Paper;
            if(w is Button b) { b.FlatStyle=FlatStyle.Flat; b.FlatAppearance.BorderColor=pal.Edge; }
            foreach(Control c in w.Controls) Set(c);
        }
        Set(root);
    }

    void ApplyMenuStyle()
    {
        Palette pal=new(IsDark());
        trayMenu.Renderer=new TrayPainter(pal);
        trayMenu.BackColor=pal.Paper; trayMenu.ForeColor=pal.Ink;
        if(trayMenu.Font.Size!=UiFontSize())trayMenu.Font=new Font("Segoe UI",UiFontSize());
        toggleMenu.Tag="zoom";optionsMenu.Tag="look";exitMenu.Tag="exit";
        foreach(ToolStripItem item in trayMenu.Items)
        {
            item.BackColor=pal.Paper;item.ForeColor=pal.Ink;
            if(item is ToolStripMenuItem)item.Padding=new Padding(5,7,10,7);
        }
    }

    sealed partial class Preferences
    {
        [DllImport("dwmapi.dll")]
        static extern int DwmSetWindowAttribute(IntPtr hwnd,int attr,ref int val,int length);
        void RefreshStyle()
        {
            if(arranging || IsDisposed)return;
            arranging=true;
            try
            {
                p=new Palette(owner.IsDark());
                float size=owner.UiFontSize();
                Font=Face(size);
                Localizer.Apply(this,owner.languageMode);
                Text=L("LumiZoom — ustawienia");
                version.Text=L("Wersja")+"  "+AppVersion;author.Text=L("Autor")+"  "+AppAuthor;
                hint.Text=owner.StatusHint();
                startupHint.Text=StartupHint();
                startupHint.Visible=startupHint.Text.Length!=0;
                startWithWindows.AccessibleDescription=startupHint.Text;
                hint.Key=HotkeyText(owner.hotkeyModifiers,owner.hotkeyKey);hint.Colors=p;
                faster.AccessibleName=durationLabel.Text+" −100 ms";slower.AccessibleName=durationLabel.Text+" +100 ms";
                profiles.Choice.AccessibleName=L("Profil do usunięcia");
                scale.AccessibleName=amount.AccessibleName=zoomLabel.Text;
                minus.AccessibleName=L("Zmniejsz zoom");plus.AccessibleName=L("Zwiększ zoom");
                alpha.AccessibleName=alphaLabel.Text;duration.AccessibleName=durationLabel.Text;
                language.AccessibleName=languageLabel.Text;shortcut.AccessibleName=shortcutLabel.Text;
                mouse.InField.AccessibleName=mouse.InLabel.Text;mouse.OutField.AccessibleName=mouse.OutLabel.Text;
                mouse.InChoose.AccessibleName=L("Ustaw skrót")+" "+mouse.InLabel.Text;
                mouse.OutChoose.AccessibleName=L("Ustaw skrót")+" "+mouse.OutLabel.Text;
                help.SetToolTip(mouse.InField,L(MouseShortcutSettings.Hint));help.SetToolTip(mouse.OutField,L(MouseShortcutSettings.Hint));
                help.SetToolTip(mouse.InChoose,mouse.InChoose.AccessibleName);help.SetToolTip(mouse.OutChoose,mouse.OutChoose.AccessibleName);
                if(!mouse.InField.Focused)mouse.InField.Text=mouse.In.Label(L);
                if(!mouse.OutField.Focused)mouse.OutField.Text=mouse.Out.Label(L);
                foreach(var tile in sizes)tile.Selected=owner.fontSizeMode==tile.Index;
                foreach(var tile in themes)tile.Selected=owner.themeMode==tile.Index;
                foreach(var c in nav){help.SetToolTip(c,c.Text);c.AccessibleName=c.Text;}
                foreach(var b in swatches){b.AccessibleName=L(b.Swatch.Name);help.SetToolTip(b,b.AccessibleName);}
                help.SetToolTip(minus,minus.AccessibleName);help.SetToolTip(plus,plus.AccessibleName);
                void Apply(Control c)
                {
                    c.BackColor=p.Paper;c.ForeColor=p.Ink;
                    switch(c)
                    {
                        case Rail n:n.BackColor=p.Rail;n.Colors=p;break;
                        case ActionButton b:
                            b.Colors=p;
                            b.Font=Face(Math.Max(11,size-1),true);
                            if(b.Kind=="nav") b.BackColor=p.Rail;
                            if(b.Kind=="step") b.BackColor=p.Ocean;
                            break;
                        case Switch s:s.Colors=p;break;
                        case Hero h:h.Colors=p;break;
                        case PointerPreview pv:pv.Colors=p;break;
                        case Track track:track.Colors=p;break;
                        case LinkLabel l:l.LinkColor=l.ActiveLinkColor=l.VisitedLinkColor=p.Accent;break;
                        case TextBox or NumericUpDown or ComboBox:c.BackColor=p.Rail;return;
                    }
                    foreach(Control control in c.Controls)Apply(control);
                }
                Apply(this);
                foreach(var line in dividers)line.BackColor=p.Line;
                heading.Font=Face(size+8,true);
                amount.Font=Face(35,true);unit.Font=Face(24,true);
                zoomLabel.Font=Face(Math.Max(size-2,11),true);
                foreach(var c in new Control[]{zoomLabel,amount,unit,scale}) { c.BackColor=p.Ocean;c.ForeColor=p.Foam; }
                zoomLabel.BackColor=Color.Transparent;
                duration.BackColor=p.Paper;
                foreach(var label in new[]{hint,trayHint,startupHint,mouse.Scope,version,author,projectLabel,contactLabel}) {
                    label.Font=Face(Math.Max(11,size-1));label.ForeColor=p.Muted;
                }
                if(!owner.hotkeyReady || !owner.magnificationInitialized)hint.ForeColor=p.HC?p.Ink:p.Dark?Hex(0xFFBD83):Hex(0x9E390D);
                foreach(var c in new[]{sizeLabel,themeLabel,languageLabel,colorLabel,shortcutLabel}) c.Font=Face(size,true);
                language.ItemHeight=Math.Max(D(30),Font.Height+D(8));
                if(IsHandleCreated&&!p.HC) {int dark=p.Dark?1:0;DwmSetWindowAttribute(Handle,20,ref dark,sizeof(int));}
            }
            finally {arranging=false;}
            Arrange();Invalidate(true);
        }

        void ResizeLimit()
        {
            var work=Screen.FromControl(this).WorkingArea;
            MinimumSize=new Size(Math.Min(D(493),work.Width),Math.Min(D(410),work.Height));
        }
        void SizeForDesktop()
        {
            ResizeLimit();
            var work=Screen.FromControl(this).WorkingArea;
            int extra=owner.fontSizeMode==2?100:0;
            ClientSize=new Size(Math.Min(work.Width-(Width-ClientSize.Width)-D(12),D(910+extra)),
                                Math.Min(work.Height-(Height-ClientSize.Height)-D(12),D(648+extra)));
        }

        int TextHeight(Control c,int width)
        {
            return TextRenderer.MeasureText(c.Text,c.Font,new Size(Math.Max(1,width-D(4)),32767),
                TextFormatFlags.WordBreak|TextFormatFlags.NoPrefix).Height+D(6);
        }
        void PositionAmount()
        {
            int valueWidth=Tw(amount.Text,amount.Font);
            int y=zoomLabel.Bottom-D(2);
            amount.SetBounds(D(23),y,Tw("1000",amount.Font)+D(14),amount.PreferredHeight);
            unit.SetBounds(D(27)+valueWidth,y+D(11),D(55),unit.Font.Height+D(6));
            unit.BringToFront();
        }

        void Arrange()
        {
            if(arranging||IsDisposed||WindowState==FormWindowState.Minimized)return;
            arranging=true;
            int w=ClientSize.Width,h=ClientSize.Height;
            var body=pages[page];
            SuspendLayout();body.SuspendLayout();hero.SuspendLayout();rail.SuspendLayout();
            try
            {
                int railWidth=Math.Max(D(218),nav.Max(b=>Tw(b.Text,b.Font))+D(92));
                int navHeight=Math.Max(D(49),nav[0].Font.Height+D(17));
                int gap=D(6),pad=D(12);
                rail.Compact = w-railWidth<D(550);
                if(rail.Compact)railWidth=D(72);
                rail.SetBounds(0,0,railWidth,h);
                if(rail.Compact)pad=D(9);
                bool tiny=h<D(94)+5*(navHeight+gap);
                if(tiny)navHeight=Math.Max(D(34),(h-D(96))/5-gap);
                int y=D(93);
                for(int i=0;i<nav.Length;i++)
                {
                    var item=nav[i];item.Selected=i==page;item.TabStop=item.Selected;
                    item.SetBounds(pad,i==4?Math.Max(y,h-navHeight-D(19)):y,railWidth-2*pad,navHeight);
                    y+=navHeight+gap;
                    item.AccessibleDescription=item.Selected?L("Wybrano"):"";
                    item.Invalidate();
                }
                int m=w-railWidth<D(560)?D(16):D(31);
                int x=railWidth+m,room=w-railWidth-2*m;
                int bh=Math.Max(D(43),ok.Font.Height+D(18));
                int Btn(ActionButton btn,int min)=>Math.Max(D(min),Tw(btn.Text,btn.Font)+D(btn.Symbol==""?32:55));
                int okW=Btn(ok,116),cancelW=Btn(cancel,103),resetW=Btn(reset,0),btnGap=D(10);
                int by=h-D(19)-bh;
                bool stacked=resetW+cancelW+okW+2*btnGap>room;
                if(cancelW+okW+btnGap>room){okW=cancelW=(room-btnGap)/2;}
                ok.SetBounds(w-m-okW,by,okW,bh);cancel.SetBounds(ok.Left-btnGap-cancelW,by,cancelW,bh);
                reset.SetBounds(x,stacked?by-bh-gap:by,Math.Min(room,resetW),bh);
                heading.Text=nav[page].Text;heading.SetBounds(x,D(18),room,heading.Font.Height+D(7));
                int top=heading.Bottom+D(7);
                body.SetBounds(x,top,room+Math.Min(m-D(2),SystemInformation.VerticalScrollBarWidth),Math.Max(D(40),reset.Top-D(20)-top));
                int oldScroll=-body.AutoScrollPosition.Y;
                body.AutoScrollPosition=Point.Empty;
                room=Math.Min(room,body.Width-SystemInformation.VerticalScrollBarWidth);
                int content=PlaceContent(room);
                body.AutoScrollMinSize=new Size(0,content);
                body.ResumeLayout();
                body.AutoScrollPosition=new Point(0,Math.Max(0,Math.Min(oldScroll,content-body.ClientSize.Height)));
                rail.Invalidate();Invalidate();
            }
            finally {hero.ResumeLayout();rail.ResumeLayout();body.ResumeLayout();ResumeLayout();arranging=false;}
        }

        int PlaceContent(int width)
        {
            int y=0,gap=D(9),height=Math.Max(D(42),Font.Height+D(13));
            void Space(int n)=>y+=D(n);
            void LabelRow(Control c,int spare=0)
            {
                int h=TextHeight(c,width-spare);
                c.SetBounds(0,y,width-spare,h);y+=h;
            }
            void Toggle(Switch c)
            {
                int h=Math.Max(height,TextHeight(c,width-D(66)));
                c.SetBounds(0,y,width,h);y+=h;
            }
            void Line(int n){Space(12);dividers[n].SetBounds(0,y,width,1);y++;Space(12);}
            void Tiles(ActionButton[] list,int desired,int ht)
            {
                int cols=Math.Max(1,Math.Min(list.Length,(width+gap)/(desired+gap)));
                int cell=(width-(cols-1)*gap)/cols;
                for(int i=0;i<list.Length;i++)
                {
                    if(i>0&&i%cols==0)y+=ht+gap;
                    list[i].SetBounds(i%cols*(cell+gap),y,cell,ht);
                }
                y+=ht;
            }
            void Field(Label caption,Control field,int preferred,int end=0)
            {
                int fieldWidth=Math.Min(width-end,preferred);
                bool wrap=Tw(caption.Text,caption.Font)+fieldWidth+end+D(28)>width;
                if(wrap){LabelRow(caption);Space(5);}
                int ht=Math.Max(height,field.PreferredSize.Height);
                if(!wrap)caption.SetBounds(0,y,width-fieldWidth-end-D(12),ht);
                field.SetBounds(wrap?0:width-end-fieldWidth,y+(ht-field.PreferredSize.Height)/2,fieldWidth,field.PreferredSize.Height);
                y+=ht;
            }
            switch(page)
            {
                case 0:
                    hint.SetBounds(0,y,width,Math.Max(TextHeight(hint,width),hint.Font.Height+D(14)));
                    y+=hint.Height;Space(13);
                    int labelH=zoomLabel.Font.Height+D(4),step=D(47);
                    bool narrow=width<D(344);
                    hero.SetBounds(0,y,width,labelH+D(narrow?180:130));
                    zoomLabel.SetBounds(D(23),D(13),width-D(40),labelH);
                    PositionAmount();
                    int stepY=narrow?amount.Bottom+D(4):D(30)+labelH/2;
                    plus.SetBounds(width-step-D(23),stepY,step,step);
                    minus.SetBounds(plus.Left-step-D(12),stepY,step,step);
                    scale.SetBounds(D(14),hero.Height-D(49),width-D(28),D(37));
                    y=hero.Bottom;Space(12);
                    Tiles(choices,Tw("400%",choices[0].Font)+D(19),height);
                    Space(15);Toggle(live);Line(0);
                    int digits=Tw("2000",Font)+D(9),unitWidth=Tw("ms",Font)+D(18);
                    int left=width-2*height-digits-unitWidth-D(16);
                    if(Tw(durationLabel.Text,Font)+D(12)>left){LabelRow(durationLabel);Space(4);}
                    else durationLabel.SetBounds(0,y,left,height);
                    faster.SetBounds(left,y,height,height);
                    duration.SetBounds(faster.Right+D(8),y+(height-duration.PreferredHeight)/2,digits,duration.PreferredHeight);
                    ms.SetBounds(duration.Right,y,unitWidth,height);
                    slower.SetBounds(width-height,y,height,height);y+=height;
                    Line(1);
                    bool hasProfiles=profiles.Choice.Items.Count>0;
                    profiles.Choice.Visible=profiles.Delete.Visible=hasProfiles;
                    int saveWidth=Math.Min(width,Tw(profiles.Save.Text,profiles.Save.Font)+D(58));
                    profiles.Save.SetBounds(0,y,saveWidth,height);
                    if(hasProfiles){
                        int deleteWidth=Math.Min(width,Tw(profiles.Delete.Text,profiles.Delete.Font)+D(30));
                        int start=width-saveWidth-deleteWidth>D(170)?saveWidth+gap:0;
                        if(start==0)y+=height+gap;
                        int fieldW=width-start-deleteWidth-gap;
                        if(fieldW<D(130)){fieldW=width;profiles.Choice.SetBounds(0,y,width,profiles.Choice.PreferredHeight);y+=height+gap;}
                        else profiles.Choice.SetBounds(start,y+(height-profiles.Choice.PreferredHeight)/2,fieldW,profiles.Choice.PreferredHeight);
                        profiles.Delete.SetBounds(width-deleteWidth,y,deleteWidth,height);
                    }
                    y+=height;break;
                case 1:
                    Space(15);Field(shortcutLabel,shortcut,Math.Max(D(260),Tw(shortcut.Text,Font)+D(26)));
                    Line(2);Toggle((Switch)mouse.Enabled);
                    if(mouse.Enabled.Checked){
                        void MouseRow(Label label, TextBox field, Button button){
                            Space(8);Field(label,field,D(258),height+gap);
                            button.SetBounds(field.Right+gap,y-height,height,height);
                        }
                        MouseRow(mouse.InLabel,mouse.InField,mouse.InChoose);
                        MouseRow(mouse.OutLabel,mouse.OutField,mouse.OutChoose);
                        Space(12);LabelRow(mouse.Scope);
                    }
                    Line(3);Toggle(startWithWindows);
                    if(startupHint.Text.Length>0){Space(5);LabelRow(startupHint);}
                    Space(10);Toggle(clickIcon);Space(8);LabelRow(trayHint); break;
                case 2:
                    Space(10);Toggle(highlight);Space(15);
                    preview.SetBounds(0,y,width,D(138));y=preview.Bottom;Space(18);
                    LabelRow(colorLabel);Space(9);
                    int s=D(43),dx=s+D(6);
                    for(int i=0;i<swatches.Length;i++)swatches[i].SetBounds(i*dx,y,s,s);
                    int otherWidth=Math.Min(width,Tw(other.Text,other.Font)+D(34));
                    if(width-otherWidth<dx*swatches.Length)y+=s+gap;
                    other.SetBounds(width-otherWidth,y,otherWidth,Math.Max(s,height));y=other.Bottom;
                    Line(4);
                    int valueWidth=Tw("100%",Font)+D(12);
                    int startY=y;LabelRow(alphaLabel,valueWidth);
                    alphaValue.TextAlign=ContentAlignment.MiddleRight;
                    alphaValue.SetBounds(width-valueWidth,startY,valueWidth,y-startY);
                    alpha.SetBounds(0,y,width,D(40));y=alpha.Bottom;break;
                case 3:
                    Space(12); LabelRow(sizeLabel);Space(9);
                    int tileHeight=themes[0].Font.Height+D(72);
                    Tiles(sizes,sizes.Max(b=>Tw(b.Text,b.Font))+D(32),tileHeight);
                    Space(21); LabelRow(themeLabel);Space(9);
                    Tiles(themes,themes.Max(b=>Tw(b.Text,b.Font))+D(32),tileHeight);
                    Line(5);Field(languageLabel,language,D(250));break;
                case 4:
                    Space(17);LabelRow(purpose);Space(15);LabelRow(version);LabelRow(author);
                    Space(25);LabelRow(projectLabel);LabelRow(project);
                    Space(20);LabelRow(contactLabel);LabelRow(mail);break;
            }
            return y+D(6);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using var pen = new Pen(p.Line);
            e.Graphics.DrawLine(pen,rail.Right,reset.Top-D(12),Width,reset.Top-D(12));
        }
    }
}
