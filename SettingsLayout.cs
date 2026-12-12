using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace LumiZoom
{
 sealed class SettingsDivider : Control
 {
  internal SettingsDivider(){TabStop=false;SetStyle(ControlStyles.Selectable,false);}
  protected override void OnPaint(PaintEventArgs e)
  {
   using var pen=new Pen(Color.FromArgb(72,ForeColor));
   e.Graphics.DrawLine(pen,0,Height/2,Width-1,Height/2);
  }
 }

 static class SettingsLayout
 {
  internal static int Px(int logical, int dpi) => (int)Math.Round(logical * dpi / 96d);

  // The text and a small padding determine the size, never the control's
  // previous Bounds or its preferred size. Repeated previews are idempotent.
  static Size Measure(Control c, string text, int maxWidth = 32767)
  {
   int w = Math.Max(1, maxWidth), h = 0, widest = 0;
   foreach (string line in text.Replace("\r","").Split('\n'))
   {
    var measured = TextRenderer.MeasureText(line.Length == 0 ? " " : line, c.Font,
     new Size(w,32767),TextFormatFlags.NoPrefix|TextFormatFlags.WordBreak);
    widest=Math.Max(widest,measured.Width);
    h+=measured.Height;
   }
   return new Size(Math.Max(1,widest),Math.Max(c.Font.Height,h));
  }

  static int ButtonWidth(Control c,int dpi,bool card=false)
  {
   int min=Px(card?104:80,dpi);
   return Math.Max(min,Measure(c,c.Text).Width+Px(card?14:18,dpi));
  }

  static int ButtonHeight(Control c,int dpi,int width,bool card=false) =>
   Math.Max(Px(card?53:29,dpi),Measure(c,c.Text,width-Px(14,dpi)).Height+Px(card?8:7,dpi));

  internal static int Rows(ScrollableControl page,int dpi,int width,params Control[][] rows)
  {
   int left=Px(13,dpi), top=Px(10,dpi), gap=Px(7,dpi), rowGap=Px(5,dpi);
   int room=Math.Max(1,width-2*left), y=top;
   int oldScroll=-page.AutoScrollPosition.Y;
   page.SuspendLayout();
   try
   {
    page.AutoScroll=true;
    page.AutoScrollPosition=Point.Empty;
    foreach(var row in rows)
    {
     if(row.Length==0)continue;
     int x=left, height=0;
     bool cards=row.Length==3 && row.All(c=>Equals(c.Tag,"sizeIcon")||Equals(c.Tag,"themeIcon"));
     int cardNatural=cards?row.Max(c=>ButtonWidth(c,dpi,true)):0;
     int threeAcross=(room-2*gap)/3;
     int cardWidth=cards && threeAcross>=row.Max(c=>Measure(c,c.Text).Width+Px(14,dpi))?Math.Min(cardNatural,threeAcross):cardNatural;
     int cardHeight=cards?row.Max(c=>ButtonHeight(c,dpi,Math.Min(room,cardWidth),true)):0;
     foreach(var c in row)
     {
      if(!ReferenceEquals(c.Parent,page))page.Controls.Add(c);
      int w,h;
      switch(c)
      {
       case SettingsDivider:
        w=room;h=Px(10,dpi);break;
       case TrackBar:
        w=room-(row.Length>1?Px(56,dpi):0); h=Px(35,dpi); break;
       case NumericUpDown num:
        w=Px(82,dpi); h=num.PreferredHeight; break;
       case TextBox tb:
        w=Equals(tb.Tag,"mouseBinding")?Math.Min(room*53/100,Px(272,dpi)):Math.Min(room*56/100,Px(264,dpi));
        h=tb.PreferredHeight; break;
       case ComboBox cb:
        w=Equals(cb.Tag,"profileChoice")?Math.Min(room*42/100,Px(169,dpi)):Math.Min(room*55/100,Px(270,dpi));h=cb.PreferredHeight;break;
       case Button b when Equals(b.Tag,"colorPreset"):
        w=Px(29,dpi);h=w;break;
       case Button b when Equals(b.Tag,"mouseChoose"):
        b.AutoSize=false;w=Px(36,dpi);h=ButtonHeight(b,dpi,w);break;
       case Button b:
        b.AutoSize=false;
        w=Math.Min(room,cards?cardWidth:ButtonWidth(b,dpi));
        h=cards?cardHeight:ButtonHeight(b,dpi,w);break;
       case Panel p when Equals(p.Tag,"colorSwatch"):
        w=Px(40,dpi);h=Px(26,dpi);break;
       case Label:
       case CheckBox:
        int chrome=c is CheckBox?Px(33,dpi):Px(10,dpi);
        Size label=Measure(c,c.Text,room-chrome);
        w=label.Width+chrome;h=label.Height+Px(6,dpi);
        if(Equals(c.Tag,"mouseLabel"))w=Math.Max(w,Px(128,dpi));
        if(c is Label l){l.AutoSize=false;l.TextAlign=ContentAlignment.MiddleLeft;}
        if(c is CheckBox check){check.AutoSize=false;check.TextAlign=ContentAlignment.MiddleLeft;}
        break;
       default:
        w=Px(130,dpi);h=Math.Max(c.Font.Height,Px(23,dpi));break;
      }
      w=Math.Clamp(w,1,room);
      if(x>left&&x+w>left+room){y+=height+rowGap;x=left;height=0;}
      c.SetBounds(x,y,w,h);
      x+=w+gap;
      height=Math.Max(height,c.Height);
     }
     y+=height+rowGap;
    }
    page.AutoScrollMinSize=new Size(0,y+top);
   }
   finally {page.ResumeLayout();}
   if(oldScroll!=0)page.AutoScrollPosition=new Point(0,Math.Min(oldScroll,Math.Max(0,y+top-page.ClientSize.Height)));
   return y+top;
  }

  internal static void InitialSize(Form f,int fontMode)
  {
   int dpi=f.DeviceDpi;
   ResizeWithinWorkArea(f,new Size(Px(560+fontMode*35,dpi),Px(650+fontMode*35,dpi)));
   Rectangle work=Screen.FromControl(f).WorkingArea;
   f.MinimumSize=new Size(Math.Min(work.Width,Px(428,dpi)),Math.Min(work.Height,Px(375,dpi)));
  }

  internal static bool GrowForContent(Form f,int verticalShortfall)
  {
   if(verticalShortfall<=0||f.WindowState!=FormWindowState.Normal)return false;
   int dpi=f.DeviceDpi;
   // At most a modest automatic widening and height; user can still maximize.
   int currentWidth=f.ClientSize.Width,currentHeight=f.ClientSize.Height;
   int width=Math.Max(currentWidth,Math.Min(currentWidth+Px(60,dpi),Px(712,dpi)));
   int height=Math.Max(currentHeight,Math.Min(currentHeight+verticalShortfall+Px(9,dpi),Px(835,dpi)));
   return ResizeWithinWorkArea(f,new Size(width,height));
  }

  static bool ResizeWithinWorkArea(Form f,Size desired)
  {
   Rectangle work=Screen.FromControl(f).WorkingArea;
   int pad=Px(8,f.DeviceDpi);
   int chromeX=Math.Max(0,f.Width-f.ClientSize.Width),chromeY=Math.Max(0,f.Height-f.ClientSize.Height);
   int maxW=Math.Max(1,work.Width-2*pad-chromeX),maxH=Math.Max(1,work.Height-2*pad-chromeY);
   var size=new Size(Math.Min(desired.Width,maxW),Math.Min(desired.Height,maxH));
   if(f.ClientSize==size)return false;
   f.ClientSize=size;
   if(f.Visible) f.Location=new Point(
    Math.Clamp(f.Left,work.Left,Math.Max(work.Left,work.Right-f.Width)),
    Math.Clamp(f.Top,work.Top,Math.Max(work.Top,work.Bottom-f.Height)));
   return true;
  }

  internal static void FitDialog(Form f,Control title,StyledTabControl tabs,Control defaults,Control cancel,Control ok)
  {
   int dpi=f.DeviceDpi,m=Px(14,dpi),gap=Px(7,dpi);
   int width=f.ClientSize.Width,height=f.ClientSize.Height;
   Control[] buttons={defaults,cancel,ok};
   int room=Math.Max(1,width-2*m);
   int[] widths=buttons.Select(b=>Math.Min(room,ButtonWidth(b,dpi))).ToArray();
   int buttonHeight=buttons.Select((b,i)=>ButtonHeight(b,dpi,widths[i])).Max();
   int x=m,rows=1;
   var pos=new (int X,int Row)[3];
   bool single=widths.Sum()+2*gap<=room;
   for(int i=0;i<3;i++)
   {
    if(single&&i==1)x=width-m-widths[1]-gap-widths[2];
    if(x>m&&x+widths[i]>width-m){x=m;rows++;}
    pos[i]=(x,rows-1);x+=widths[i]+gap;
   }
   for(int i=0;i<3;i++)buttons[i].SetBounds(pos[i].X,height-m-rows*(buttonHeight+gap)+gap+pos[i].Row*(buttonHeight+gap),widths[i],buttonHeight);
   int headerHeight=Math.Max(Px(49,dpi),title.Font.Height+Px(5,dpi));
   title.SetBounds(m,Px(4,dpi),room,headerHeight);
   int tabsTop=title.Bottom+gap, footerTop=buttons[0].Top;
   tabs.SetBounds(m,tabsTop,room,Math.Max(1,footerTop-gap-tabsTop));
   tabs.UpdateTabWidths();
  }
 }
}
