using static LumiZoom.Art;
namespace LumiZoom;

internal sealed class KeyHint : Label
{
    internal string Key="";
    internal Palette Colors;
    internal KeyHint()
    {
        AutoSize=false;UseMnemonic=false;TextAlign=ContentAlignment.MiddleLeft;
        SetStyle(ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw|ControlStyles.UserPaint,true);
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        if(Key.Length==0 || !Text.Contains(Key) || !Text.Contains("Esc")) {base.OnPaint(e);return;}
        var pieces=System.Text.RegularExpressions.Regex.Split(Text,
            "("+System.Text.RegularExpressions.Regex.Escape(Key)+"|Esc)");
        int D(int n)=>this.Px(n);
        int width=pieces.Select((s,i)=>Tw(s,Font)+(i%2==1?D(23):0)).Sum();
        if(width>Width-D(5)){base.OnPaint(e);return;}
        int x=D(2),h=Font.Height+D(8);
        var g=e.Graphics;g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        for(int i=0;i<pieces.Length;i++)
        {
            string piece=pieces[i];
            int len=Tw(piece,Font);
            if(i%2==1){
                g.Box(new Rectangle(x,(Height-h)/2,len+D(19),h),D(6),Colors.Rail,Colors.Edge);
                g.Words(piece,Font,new Rectangle(x+D(9),0,len+2,Height),Colors.Ink);
                x+=len+D(23);
            }
            else {
                if(len>0)g.Words(piece,Font,new Rectangle(x,0,len+2,Height),ForeColor);
                x+=len;
            }
        }
    }
}
