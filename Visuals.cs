using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using static LumiZoom.Art;

namespace LumiZoom;

internal readonly struct Palette(bool dark)
{
    internal readonly bool Dark = dark;
    internal bool HC => SystemInformation.HighContrast;
    Color Pick(int day, int night, Color contrast) => HC ? contrast : Hex(Dark ? night : day);
    internal Color Paper => Pick(0xFFFFFF, 0x141C2A, SystemColors.Window);
    internal Color Rail => Pick(0xF1F5FB, 0x0F1622, SystemColors.Control);
    internal Color Line => Pick(0xDBE3EF, 0x313E53, SystemColors.WindowText);
    internal Color Ink => Pick(0x132947, 0xF2F6FF, SystemColors.WindowText);
    internal Color Muted => Pick(0x485F7D, 0xB4C4DB, SystemColors.WindowText);
    internal Color Edge => Pick(0xB4C3D7, 0x627590, SystemColors.WindowText);
    internal Color Tint => Pick(0xDAEAFF, 0x203D62, SystemColors.Highlight);
    internal Color Accent => Pick(0x085AC5, 0x81C1FF, SystemColors.HotTrack);
    internal Color Active => HC ? SystemColors.HighlightText : Accent;
    internal Color Solid => Pick(0x085AC5, 0x80C3FF, SystemColors.Highlight);
    internal Color OnSolid => Pick(0xFFFFFF, 0x09233F, SystemColors.HighlightText);
    internal Color Ocean => Pick(0x10469C, 0x113A7A, SystemColors.Window);
    internal Color Foam => HC ? Ink : Color.White;
}

internal static class Art
{
    internal static Color Hex(int rgb) => Color.FromArgb(unchecked((int)0xff000000) | rgb);
    internal static int Px(this Control c, int value) => (int)Math.Round(value * c.DeviceDpi / 96d);
    internal static GraphicsPath Round(RectangleF r, float rad)
    {
        float d = Math.Max(1, Math.Min(Math.Min(r.Width, r.Height), 2 * rad));
        var p = new GraphicsPath();
        p.AddArc(r.Left, r.Top, d, d, 180, 90);
        p.AddArc(r.Right-d, r.Top, d, d, 270, 90);
        p.AddArc(r.Right-d, r.Bottom-d, d, d, 0, 90);
        p.AddArc(r.Left, r.Bottom-d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }
    internal static void Box(this Graphics g, RectangleF r, float radius, Color fill, Color? stroke = null, float weight = 1)
    {
        if (r.Width < 1 || r.Height < 1) return;
        using var shape = Round(r, radius);
        using var brush = new SolidBrush(fill);
        g.FillPath(brush, shape);
        if (stroke is Color color) { using var pen = new Pen(color, weight); g.DrawPath(pen, shape); }
    }
    internal static void Words(this Graphics g, string s, Font font, Rectangle rect, Color color,
                               TextFormatFlags align = TextFormatFlags.Left)
    {
        TextRenderer.DrawText(g, s, font, rect, color, TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding |
            TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | align);
    }
    internal static int Tw(string s, Font f) => TextRenderer.MeasureText(s, f, Size.Empty,
        TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine).Width;
    internal static void Glyph(this Graphics g, string name, int x, int y, int size, Color ink)
    {
        var state = g.Save();
        g.TranslateTransform(x,y); g.ScaleTransform(size/24f, size/24f);
        using var p = new Pen(ink, 1.9f) { StartCap=LineCap.Round, EndCap=LineCap.Round, LineJoin=LineJoin.Round };
        using var b = new SolidBrush(ink);
        switch (name)
        {
            case "zoom":
                g.DrawEllipse(p, 3, 3, 14, 14); g.DrawLine(p,15,15,21,21);
                g.DrawLine(p,7,10,13,10);g.DrawLine(p,10,7,10,13);break;
            case "input":
                using (var border = Round(new Rectangle(1,5,22,14),3)) g.DrawPath(p,border);
                for (int i=5;i<=19;i+=  4) for(int j=8;j<=12;j+=4) g.FillEllipse(b,i,j,1.8f,1.8f);
                g.DrawLine(p,8,16,16,16); break;
            case "pointer":
                g.DrawPolygon(p, new Point[]{new(4,2),new(20,11),new(13,13),new(17,20),new(14,22),
                    new(10,15),new(5,20)});break;
            case "look":
                g.DrawEllipse(p,3,3,18,18);g.FillPie(b,3,3,18,18,90,180);break;
            case "info":
                g.DrawEllipse(p,3,3,18,18);g.DrawLine(p,12,11,12,16);g.FillEllipse(b,10.6f,6.6f,2.8f,2.8f);break;
            case "reset":
                g.DrawArc(p,4,4,16,16,-136,282);g.DrawLines(p,new Point[]{new(4,3),new(4,8),new(9,8)});break;
            case "bookmark":
                g.DrawPolygon(p,new Point[]{new(5,3),new(19,3),new(19,21),new(12,16),new(5,21)});break;
            case "check":
                g.DrawLines(p,new Point[]{new(4,12),new(10,18),new(20,6)});break;
            case "plus": case "minus":
                g.DrawLine(p,5,12,19,12);if(name=="plus")g.DrawLine(p,12,5,12,19);break;
            case "exit":
                g.DrawLine(p,5,5,19,19);g.DrawLine(p,19,5,5,19);break;
        }
        g.Restore(state);
    }
}

internal sealed class ActionButton : Button
{
    internal Palette Colors;
    internal bool Selected;
    internal readonly string Kind, Symbol;
    internal int Index;
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    internal Color Swatch { get; set; }
    bool hover, down;
    internal ActionButton(string caption, string kind = "", string symbol = "")
    {
        Kind=kind; Symbol=symbol; Text=caption; FlatStyle=FlatStyle.Flat; FlatAppearance.BorderSize=0;
        SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.OptimizedDoubleBuffer, true);
        UseMnemonic=false; Cursor=Cursors.Hand; AutoSize=false;
    }
    protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);hover=true;Invalidate();}
    protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hover=down=false;Invalidate();}
    protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);down=true;Invalidate();}
    protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);down=false;Invalidate();}
    protected override void OnPaint(PaintEventArgs e)
    {
        var g=e.Graphics;var p=Colors;g.SmoothingMode=SmoothingMode.AntiAlias;
        int D(int v)=>this.Px(v);
        bool nav=Kind=="nav", tile=Kind is "theme" or "size", hot=Enabled && hover;
        Color fg=Enabled?p.Ink:p.Muted, fill=p.Paper;
        Color? edge=p.Edge;
        if(nav || Kind=="link"){edge=null; fill=BackColor; fg=nav?p.Ink:p.Muted;}
        if(Kind=="primary"){fill=p.Solid;fg=p.OnSolid;edge=null;}
        if(Kind=="preset") {fill=p.Rail;edge=null;}
        if(Kind=="step"){fill=p.HC?p.Paper:Hex(0xEEF7FF);fg=p.HC?p.Ink:Hex(0x103B7B);edge=p.HC?p.Ink:null;}
        if(Selected || (hot && Kind!="primary"))
        {
            fill=p.Tint;fg=p.Active;
            if(!nav && Kind!="link")edge=p.Accent;
        }
        if(!Enabled) {fill=p.Rail; edge=p.Line;}
        if((down || (hot && Kind=="primary")) && !p.HC)fill=ControlPaint.Dark(fill,0.07f);
        var bounds=new Rectangle(1,1,Width-3,Height-3);
        if(Kind=="swatch")
        {
            int m=D(5); var circle=new Rectangle(m,m,Width-2*m-1,Height-2*m-1);
            if(Selected || hot)g.Box(bounds,Height,p.Paper,p.Accent,D(2));
            g.Box(circle,Height,Swatch,p.Muted);
            if(Selected)g.Glyph("check",D(10),D(10),Height-2*D(10),Swatch.GetBrightness()>.55 || Swatch.G>150?Color.Black:Color.White);
        }
        else
        {
            g.Box(bounds,Kind=="step"?Height:D(9),fill,edge,Selected?D(2):1);
            if(nav)
            {
                if(Selected)g.Box(new Rectangle(0,Height/4,D(4),Height/2),D(2),fg);
                int ic=D(23);
                int pad=Width<D(110)?(Width-ic)/2:D(15);
                g.Glyph(Symbol,pad,(Height-ic)/2,ic,fg);
                if(Width>=D(110))g.Words(Text,Font,new Rectangle(D(50),0,Width-D(56),Height),fg);
            }
            else if(tile)
            {
                int w=D(66),h=D(37),x=(Width-w)/2,y=D(13);
                if(Kind=="theme")
                {
                    Color white=Hex(0xF9FBFF),black=Hex(0x142137);
                    g.Box(new Rectangle(x,y,w,h),D(5),Index==2?black:white,Hex(0x7087A7));
                    if(Index==0)g.Box(new Rectangle(x+w/2,y,w/2,h),D(4),black);
                    g.Box(new Rectangle(x+D(6),y+D(6),D(12),h-D(12)),D(3),Hex(0x598CE1));
                    for(int i=0;i<3;i++)g.Box(new Rectangle(x+D(23),y+D(8+8*i),D(i==2?24:34),D(3)),D(1),Hex(0x90A7C6));
                }
                else
                {
                    using var sample=new Font("Segoe UI Semibold",13+Index*5);
                    g.Words("Aa",sample,new Rectangle(0,D(7),Width,D(46)),fg,TextFormatFlags.HorizontalCenter);
                }
                g.Words(Text,Font,new Rectangle(D(4),y+h+D(4),Width-D(8),Height-y-h-D(9)),fg,TextFormatFlags.HorizontalCenter);
                if(Selected) g.Glyph("check",Width-D(25),D(6),D(18),fg);
            }
            else if(Kind=="step" || (Text=="" && Symbol!=""))g.Glyph(Symbol,(Width-D(26))/2,(Height-D(26))/2,D(26),fg);
            else
            {
                int length=Tw(Text,Font),left=(Width-length)/2;
                if(Symbol!="" && Width>length+D(31)) {
                    left+=D(14);g.Glyph(Symbol,left-D(28),(Height-D(20))/2,D(20),fg);
                }
                g.Words(Text,Font,new Rectangle(Math.Max(D(4),left),0,Math.Max(1,Width-Math.Max(D(4),left)-D(3)),Height),fg);
            }
        }
        if(Focused && ShowFocusCues) ControlPaint.DrawFocusRectangle(g,Rectangle.Inflate(ClientRectangle,-D(4),-D(4)),fg,fill);
    }
}

internal sealed class Switch : CheckBox
{
    internal Palette Colors;
    internal Switch(string caption){Text=caption;AutoSize=false;Cursor=Cursors.Hand;UseMnemonic=false;SetStyle(ControlStyles.OptimizedDoubleBuffer|ControlStyles.UserPaint,true);}
    protected override void OnPaint(PaintEventArgs e)
    {
        var g=e.Graphics;var p=Colors;g.SmoothingMode=SmoothingMode.AntiAlias;
        int w=this.Px(48),h=this.Px(26),x=Width-w-2,y=(Height-h)/2,pad=this.Px(4),size=h-2*pad;
        TextRenderer.DrawText(g,Text,Font,new Rectangle(0,0,x-this.Px(10),Height),Enabled?p.Ink:p.Muted,TextFormatFlags.NoPrefix|TextFormatFlags.NoPadding|TextFormatFlags.WordBreak|TextFormatFlags.VerticalCenter);
        g.Box(new Rectangle(x,y,w,h),h,Checked?p.Solid:p.Rail,Checked?p.Solid:p.Muted);
        g.Box(new Rectangle(Checked?x+w-size-pad:x+pad,y+pad,size,size),size,Checked?p.OnSolid:p.Muted);
        if(Focused&&ShowFocusCues) ControlPaint.DrawFocusRectangle(g,ClientRectangle,p.Ink,p.Paper);
    }
}

internal sealed class Surface : Panel
{
    internal Surface() { DoubleBuffered=true; ResizeRedraw=true; AutoScroll=false; }
}

internal sealed class Rail : Panel
{
    internal Palette Colors;
    internal bool Compact;
    internal Image? Logo;
    internal Rail(){ DoubleBuffered=true;ResizeRedraw=true; }
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g=e.Graphics;var p=Colors;
        int D(int v)=>this.Px(v);
        using var edge=new Pen(p.Line);
        g.DrawLine(edge,Width-1,0,Width-1,Height);
        int size=D(41),x=Compact?(Width-size)/2:D(20);
        if(Logo!=null) {
            g.InterpolationMode=InterpolationMode.HighQualityBicubic;
            g.DrawImage(Logo,x,D(23),size,size);
        }
        if(!Compact) {
            using var brand=new Font("Segoe UI",18f,FontStyle.Bold);
            int start=x+size+D(9);
            g.Words("Lumi",brand,new Rectangle(start,D(22),Width-start,size),p.Ink);
            start+=Tw("Lumi",brand);
            g.Words("Zoom",brand,new Rectangle(start,D(22),Math.Max(1,Width-start),size),p.Accent);
        }
    }
}

internal sealed class LevelField : NumericUpDown
{
    internal LevelField() { BorderStyle=BorderStyle.None; TextAlign=HorizontalAlignment.Left; }
    protected override void OnLayout(LayoutEventArgs levent)
    {
        base.OnLayout(levent);
        foreach (Control child in Controls) {
            if (child is TextBox) child.Bounds=ClientRectangle;
            else child.Visible=false;
        }
    }
}

// Let the native TrackBar own keyboard, range accessibility and mouse capture.
// Use its actual thumb coordinates, including high DPI and the native end insets.
internal sealed class Track : TrackBar
{
    [DllImport("user32.dll", EntryPoint="SendMessageW")]
    static extern IntPtr Query(IntPtr h, int message, IntPtr w, out RECT r);
    [StructLayout(LayoutKind.Sequential)] struct RECT { public int Left,Top,Right,Bottom; }
    internal Palette Colors;
    internal bool OnBlue;
    internal Track()
    {
        TickStyle=TickStyle.None;AutoSize=false;Cursor=Cursors.Hand;
        SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);
    }
    protected override void OnValueChanged(EventArgs e){base.OnValueChanged(e);Invalidate();}
    protected override void OnPaint(PaintEventArgs e)
    {
        var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;var p=Colors;
        Query(Handle,0x419,IntPtr.Zero,out var thumb);Query(Handle,0x41A,IntPtr.Zero,out var channel);
        int margin=Math.Max(this.Px(11),channel.Left),end=Width-margin;
        int y=Height/2,sz=this.Px(20),line=this.Px(6);
        if (end<=margin) return;
        int pos=Math.Clamp((thumb.Left+thumb.Right)/2,margin,end);
        if(thumb.Right<=thumb.Left)pos=margin+(int)((end-margin)*(Value-Minimum)/(double)(Maximum-Minimum));
        Color ink=OnBlue&&!p.HC?Hex(0x74E8FF):p.Accent;
        g.Box(new Rectangle(margin,y-line/2,end-margin,line),line,OnBlue&&!p.HC?Hex(0x6086BC):p.Edge);
        if(pos>margin) g.Box(new Rectangle(margin,y-line/2,pos-margin,line),line,ink);
        g.Box(new Rectangle(pos-sz/2,y-sz/2,sz,sz),sz,OnBlue?p.Foam:p.Paper,ink,this.Px(3));
        if(Focused&&ShowFocusCues) ControlPaint.DrawFocusRectangle(g,ClientRectangle,ink,BackColor);
    }
}

internal sealed class Hero : Panel
{
    internal Palette Colors;
    internal Hero(){ DoubleBuffered=true; ResizeRedraw=true; }
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var p=Colors; var g=e.Graphics;
        g.SmoothingMode=SmoothingMode.AntiAlias;
        int D(int a)=>this.Px(a);
        using var mask=Round(new Rectangle(0,0,Width-1,Height-1),D(17));
        using var bg=new SolidBrush(p.Ocean);
        g.FillPath(bg,mask);
        if(p.HC) { using var pen = new Pen(p.Ink); g.DrawPath(pen,mask); return; }
        var state=g.Save(); g.SetClip(mask);
        // Repeated contours recall the edge of a lens. The slider has a flat backdrop.
        int top=Height-D(49);
        if(Width>D(410) && top>0) {
            g.IntersectClip(new Rectangle(D(198),0,Width-D(198),top));
            int cx=Width-D(83);
            for (int i=0;i<20;i++) {
                int rx=D(248-9*i), ry=D(135-5*i);
                var r=new Rectangle(cx-rx,-ry-D(20),rx*2,ry*2);
                using var b=new SolidBrush(Color.FromArgb(6,21,206,254));
                using var outline=new Pen(Color.FromArgb(38,112,208,255),Math.Max(1,D(1)));
                g.FillEllipse(b,r);g.DrawEllipse(outline,r);
            }
            using var fade=new LinearGradientBrush(new Rectangle(0,top-D(32),Width,D(33)),Color.FromArgb(0,p.Ocean),p.Ocean,90);
            g.FillRectangle(fade,0,top-D(32),Width,D(33));
        }
        g.Restore(state);
    }
}

internal sealed class PointerPreview : Control
{
    internal Palette Colors;
    internal Color Highlight;
    internal int Alpha;
    internal PointerPreview(){SetStyle(ControlStyles.ResizeRedraw|ControlStyles.OptimizedDoubleBuffer,true);TabStop=false;}
    protected override void OnPaint(PaintEventArgs e)
    {
        var g=e.Graphics;var p=Colors;g.SmoothingMode=SmoothingMode.AntiAlias;
        g.Box(new Rectangle(0,0,Width-1,Height-1),this.Px(15),p.Rail,p.Line);
        int step=this.Px(16),x=Width/2,y=Height/2;
        using var b=new SolidBrush(p.Edge);
        for(int i=step;i<Width-step/2;i+=step)for(int j=step;j<Height-step/2;j+=step)g.FillEllipse(b,i,j,2,2);
        int r=this.Px(39);
        using var ring=new Pen(Color.FromArgb(Alpha*255/100,Highlight),this.Px(8));
        g.DrawEllipse(ring,x-r,y-r,2*r,2*r);
        g.Glyph("pointer",x-this.Px(5),y-this.Px(4),this.Px(26),p.Ink);
    }
}

internal sealed class TrayPainter(Palette palette) : ToolStripProfessionalRenderer
{
    protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)=>e.Graphics.Clear(palette.Paper);
    protected override void OnRenderImageMargin(ToolStripRenderEventArgs e){}
    protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
    {
        using var p=new Pen(palette.Edge);
        e.Graphics.DrawRectangle(p,0,0,e.ToolStrip.Width-1,e.ToolStrip.Height-1);
    }
    protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
    {
        var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
        if(e.Item.Selected && e.Item.Enabled)
            g.Box(new Rectangle(3,1,e.Item.Width-6,e.Item.Height-2),6,palette.Tint);
        if(e.Item.Tag is string symbol) {
            int sz=Math.Min(24,e.Item.Height-4);
            g.Glyph(symbol,6,(e.Item.Height-sz)/2,sz,e.Item.Selected?palette.Active:palette.Accent);
        }
    }
    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
    {
        e.TextColor=!e.Item.Enabled?palette.Muted:e.Item.Selected?palette.Active:palette.Ink;
        base.OnRenderItemText(e);
    }
    protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
    {
        using var pen=new Pen(palette.Line);int y=e.Item.Height/2;
        e.Graphics.DrawLine(pen,10,y,e.Item.Width-10,y);
    }
}
