using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

namespace LumiZoom;

internal enum MouseGesture { None, WheelUp, WheelDown, Middle, X1, X2 }

internal readonly record struct MouseChord(uint Modifiers, uint Key, MouseGesture Gesture)
{
 internal bool Valid => (Modifiers & ~15u)==0 && (Key==0 || CanUseKey(Key)) &&
  (Modifiers!=0 || Key!=0) && Gesture is >= MouseGesture.WheelUp and <= MouseGesture.X2;
 internal static bool CanUseKey(uint key) =>
  key is >= 0x30 and <= 0x39 or >= 0x41 and <= 0x5A or >= 0x60 and <= 0x87;

 internal bool ConflictsWith(MouseChord other) => Valid && other.Valid && Gesture==other.Gesture &&
  Modifiers==other.Modifiers && (Key==0 || other.Key==0 || Key==other.Key);

 internal bool Matches(MouseGesture gesture,uint modifiers,Func<uint,bool> held) =>
  Valid && Gesture==gesture && Modifiers==modifiers && (Key==0 || held(Key));

 internal string Label(Func<string,string> L)
 {
  if(!Valid) return L("Brak skrótu");
  string prefix=((Modifiers&2)!=0?"Ctrl + ":"")+((Modifiers&1)!=0?"Alt + ":"")+
   ((Modifiers&4)!=0?"Shift + ":"")+((Modifiers&8)!=0?"Win + ":"");
  if(Key!=0) prefix+=(Key>=0x30 && Key<=0x39 ? ((char)Key).ToString() : ((Keys)Key).ToString())+" + ";
  return prefix+GestureLabel(Gesture,L);
 }

 internal static string GestureLabel(MouseGesture gesture,Func<string,string> L) => L(gesture switch {
   MouseGesture.WheelUp=>"Kółko w górę", MouseGesture.WheelDown=>"Kółko w dół",
   MouseGesture.Middle=>"Środkowy przycisk", MouseGesture.X1=>"Przycisk X1",
   MouseGesture.X2=>"Przycisk X2", _=>"Brak skrótu"
  });
}

internal sealed class MouseShortcutHook : IDisposable
{
 private const int WhMouseLl=14, WmMouseWheel=0x020A, WmMButtonDown=0x0207, WmMButtonUp=0x0208,
  WmXButtonDown=0x020B, WmXButtonUp=0x020C;
 private readonly HookProc proc;
 private readonly Func<MouseGesture,bool> handle;
 private IntPtr hook;
 private int suppressedButtons;
 private bool disableAfterRelease;
 internal MouseShortcutHook(Func<MouseGesture,bool> handle){this.handle=handle;proc=Callback;}
 internal bool Enable()
 {
  disableAfterRelease=false;
  if(hook==IntPtr.Zero) hook=SetWindowsHookEx(WhMouseLl,proc,GetModuleHandle(null),0);
  return hook!=IntPtr.Zero;
 }
 internal void Disable()
 {
  if(hook==IntPtr.Zero) return;
  if(suppressedButtons!=0){disableAfterRelease=true;return;}
  if(UnhookWindowsHookEx(hook))hook=IntPtr.Zero;
 }
 public void Dispose()
 {
  if(hook!=IntPtr.Zero)UnhookWindowsHookEx(hook);
  hook=IntPtr.Zero;suppressedButtons=0;
 }
 private IntPtr Callback(int code, IntPtr wParam, IntPtr lParam)
 {
  if(code==0)
  {
   int message=(int)wParam;
   // Ignore movement, ordinary clicks, and non-matching events without observing keyboard state.
   if(message is WmMouseWheel or WmMButtonDown or WmMButtonUp or WmXButtonDown or WmXButtonUp)
   {
    var info=Marshal.PtrToStructure<MouseInfo>(lParam);
    if((info.Flags&2)==0) // Accept Windows/remapped input, but not lower-integrity injected input.
    {
     MouseGesture gesture=DecodeGesture(message,info.Data);
     int bit=1<<(int)gesture;
     if(message is WmMButtonUp or WmXButtonUp)
     {
      if((suppressedButtons&bit)!=0){suppressedButtons&=~bit;if(disableAfterRelease&&suppressedButtons==0)Disable();return new IntPtr(1);}
     }
     else if(gesture!=MouseGesture.None && handle(gesture))
     {
      if(message!=WmMouseWheel)suppressedButtons|=bit;
      return new IntPtr(1);
     }
    }
   }
  }
  return CallNextHookEx(hook,code,wParam,lParam);
 }
 internal static MouseGesture DecodeGesture(int msg,uint data)
 {
  short high=unchecked((short)(data>>16));
  return msg switch {
   WmMouseWheel=>high>0?MouseGesture.WheelUp:high<0?MouseGesture.WheelDown:MouseGesture.None,
   WmMButtonDown or WmMButtonUp=>MouseGesture.Middle,
   WmXButtonDown or WmXButtonUp=>high==1?MouseGesture.X1:high==2?MouseGesture.X2:MouseGesture.None,
   _=>MouseGesture.None
  };
 }
 internal static bool Held(uint key) => (GetAsyncKeyState((int)key)&0x8000)!=0;
 internal static uint Modifiers() =>
  (Held(0x11)?2u:0)|(Held(0x12)?1u:0)|(Held(0x10)?4u:0)|((Held(0x5B)||Held(0x5C))?8u:0);
 [StructLayout(LayoutKind.Sequential)] private struct MouseInfo
 {
  internal Point Point;
  internal uint Data, Flags, Time;
  internal UIntPtr Extra;
 }
 [UnmanagedFunctionPointer(CallingConvention.Winapi)] private delegate IntPtr HookProc(int nCode, IntPtr wParam, IntPtr lParam);
 [DllImport("user32.dll",CharSet=CharSet.Unicode,SetLastError=true)] private static extern IntPtr SetWindowsHookEx(int type, HookProc callback, IntPtr module, uint thread);
 [DllImport("user32.dll",SetLastError=true)] private static extern bool UnhookWindowsHookEx(IntPtr handle);
 [DllImport("user32.dll")] private static extern IntPtr CallNextHookEx(IntPtr handle,int code,IntPtr wParam,IntPtr lParam);
 [DllImport("user32.dll")] private static extern short GetAsyncKeyState(int key);
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode)] private static extern IntPtr GetModuleHandle(string? name);
}

internal enum MouseInputRoute { Ignore, Capture, Zoom }
internal static class MouseInputRouting
{
 internal static MouseInputRoute Resolve(bool zoomActive,bool bound,bool settingsFocused,bool recording,bool pickerOpen)
 {
  if(settingsFocused&&pickerOpen)return MouseInputRoute.Ignore;
  if(settingsFocused&&recording)return MouseInputRoute.Capture;
  return zoomActive&&bound?MouseInputRoute.Zoom:MouseInputRoute.Ignore;
 }
}

sealed partial class TrayContext
{
 private readonly MouseShortcutHook mouseShortcuts;
 private MouseChord mouseIn, mouseOut;
 private bool mouseZoomEnabled;
 private bool HasMouseShortcuts => mouseZoomEnabled && (mouseIn.Valid||mouseOut.Valid);
 private Func<MouseGesture,bool>? captureMouse;
 private Action<int>? syncSettingsZoom;
 private bool mouseShortcutPickerOpen;

 // Open behind another app is not the same as currently editing settings.
 // Owned dialogs (e.g. the manual shortcut picker) count as settings too.
 private bool SettingsHasFocus()
 {
  if(optionsForm is not { IsDisposed:false } settings)return false;
  if(settings.ContainsFocus)return true;
  for(Form? active=Form.ActiveForm;active!=null;active=active.Owner)
   if(ReferenceEquals(active,settings))return true;
  return false;
 }

 private bool HandleMouseShortcut(MouseGesture gesture)
 {
  var capture=captureMouse;
  bool modalOrCapture=mouseShortcutPickerOpen||capture!=null;
  var route=MouseInputRouting.Resolve(enabled,HasMouseShortcuts,modalOrCapture&&SettingsHasFocus(),capture!=null,mouseShortcutPickerOpen);
  if(route==MouseInputRoute.Capture)return capture?.Invoke(gesture)==true;
  if(route!=MouseInputRoute.Zoom)return false;
  bool maybeIn=mouseIn.Valid&&mouseIn.Gesture==gesture;
  bool maybeOut=mouseOut.Valid&&mouseOut.Gesture==gesture;
  if(!maybeIn&&!maybeOut)return false;
  uint mods=MouseShortcutHook.Modifiers();
  // Query only an explicitly configured key; there is no keyboard hook or input history.
  int step=maybeIn&&mouseIn.Matches(gesture,mods,MouseShortcutHook.Held)?25:
   maybeOut&&mouseOut.Matches(gesture,mods,MouseShortcutHook.Held)?-25:0;
  if(step==0)return false;
  return window.QueueMouseZoom(step);
 }
 private void ApplyMouseZoom(int step)
 {
  if(!enabled || !HasMouseShortcuts)return;
  int updated=Math.Clamp(zoom+step,100,1000);
  if(updated==zoom)return;
  zoom=updated;
  syncSettingsZoom?.Invoke(updated);
  fromLevel=level;toLevel=zoom/100f;animationStart=DateTime.UtcNow;
  animating=true;timer.Start();
  tray.Text="LumiZoom — "+L("aktywny")+" "+zoom+"%";
 }
 private static MouseChord LoadMouseChord(RegistryKey key,string prefix)
 {
  if(key.GetValue(prefix+"Modifiers") is not int m || key.GetValue(prefix+"Key") is not int k ||
   key.GetValue(prefix+"Gesture") is not int g)return default;
  var c=new MouseChord((uint)m,(uint)k,(MouseGesture)g);
  return c.Valid?c:default;
 }
 private static void SaveMouseChord(RegistryKey key,string prefix,MouseChord chord)
 {
  key.SetValue(prefix+"Modifiers",(int)chord.Modifiers);
  key.SetValue(prefix+"Key",(int)chord.Key);
  key.SetValue(prefix+"Gesture",(int)chord.Gesture);
 }
}

internal sealed class MouseShortcutSettings
{
 internal readonly CheckBox Enabled=new(){ Text="Zmieniaj powiększenie myszą",AutoSize=true };
 internal readonly Label Scope=new(){Text="Skróty myszy działają po włączeniu powiększenia.",AutoSize=true};
 internal const string Hint="Wybierz pole, przytrzymaj klawisz i użyj kółka lub przycisku myszy. Backspace usuwa skrót.";
 internal readonly Label InLabel=new(){ Text="Zwiększ zoom",AutoSize=true,Tag="mouseLabel" }, OutLabel=new(){ Text="Zmniejsz zoom",AutoSize=true,Tag="mouseLabel" };
 internal readonly Button InChoose=new(){Text="…",Tag="mouseChoose"}, OutChoose=new(){Text="…",Tag="mouseChoose"};
 internal readonly TextBox InField=new(){ ReadOnly=true, ShortcutsEnabled=false,Tag="mouseBinding" }, OutField=new(){ ReadOnly=true, ShortcutsEnabled=false,Tag="mouseBinding" };
 internal MouseChord In, Out;
 internal void AddTo(Control c)
 {
  Control[] details={InLabel,InField,InChoose,OutLabel,OutField,OutChoose,Scope};
  c.Controls.Add(Enabled);c.Controls.AddRange(details);
  void ToggleDetails(){foreach(Control control in details)control.Visible=Enabled.Checked;}
  Enabled.CheckedChanged+=delegate{ToggleDetails();};
  ToggleDetails();
 }
}

sealed partial class TrayContext
{
 private MouseShortcutSettings MouseSettings(Form form, TabPage page)
 {
  var ui=new MouseShortcutSettings{In=mouseIn,Out=mouseOut};
  ui.Enabled.Checked=mouseZoomEnabled;
  ui.AddTo(page);
  Wire(ui.InField,true);
  Wire(ui.OutField,false);
  var input=new ZoomBindingMessageFilter(form,gesture=>captureMouse?.Invoke(gesture)==true);
  Application.AddMessageFilter(input);
  form.FormClosed+=delegate{captureMouse=null;Application.RemoveMessageFilter(input);};
  ui.InChoose.Click+=delegate{if(EditMouseChord(form,ui.In,out var chord)){ui.In=chord;ui.InField.Text=chord.Label(L);}};
  ui.OutChoose.Click+=delegate{if(EditMouseChord(form,ui.Out,out var chord)){ui.Out=chord;ui.OutField.Text=chord.Label(L);}};
  return ui;

  void Wire(TextBox box,bool directionIn)
  {
   uint heldKey=0;
   bool recording=false;
   MouseChord Current()=>directionIn?ui.In:ui.Out;
   void ShowCurrent()=>box.Text=Current().Label(L);
   void Start()
   {
    if(recording||!ui.Enabled.Checked)return;
    heldKey=0;
    recording=true; // Focused WinForms message capture also works without the global hook.
    mouseShortcuts.Enable();
    box.Text=L("Przytrzymaj klawisz i użyj myszy…");
    captureMouse=gesture=>{
     if(!recording||!ui.Enabled.Checked||!box.Focused||!form.ContainsFocus)return false;
     uint mods=MouseShortcutHook.Modifiers();
     if((Control.ModifierKeys&Keys.Alt)!=0)mods|=1;
     if((Control.ModifierKeys&Keys.Control)!=0)mods|=2;
     if((Control.ModifierKeys&Keys.Shift)!=0)mods|=4;
     uint key=heldKey!=0&&MouseShortcutHook.Held(heldKey)?heldKey:0;
     var chord=new MouseChord(mods,key,gesture);
     if(!chord.Valid)return false;
     if(directionIn)ui.In=chord;else ui.Out=chord;
     recording=false;
     captureMouse=null;
     if(form.IsHandleCreated&&!form.IsDisposed)
      form.BeginInvoke((Action)ShowCurrent);
     return true;
    };
   }
   void Stop()
   {
    if(!recording)return;
    recording=false;heldKey=0;captureMouse=null;ShowCurrent();
    if(!HasMouseShortcuts)mouseShortcuts.Disable();
   }
   box.Click+=delegate{Start();};
   box.Leave+=delegate{Stop();};
   form.Deactivate+=delegate{Stop();};
   box.KeyDown+=delegate(object? sender,KeyEventArgs e)
   {
    if(IsSystemScreenshotKey(e))return;
    if(!recording&&e.KeyCode==Keys.F2){Start();e.SuppressKeyPress=true;return;}
    if(e.KeyCode is Keys.Back or Keys.Delete)
    {
     if(directionIn)ui.In=default;else ui.Out=default;
     recording=false;captureMouse=null;ShowCurrent();e.SuppressKeyPress=true;return;
    }
    if(recording&&MouseChord.CanUseKey((uint)e.KeyCode))
    {
     heldKey=(uint)e.KeyCode;e.SuppressKeyPress=true;
    }
   };
   box.KeyUp+=delegate(object? sender,KeyEventArgs e){if(heldKey==(uint)e.KeyCode)heldKey=0;};
  }
 }
 private bool EditMouseChord(Form owner,MouseChord previous,out MouseChord result)
 {
  result=previous;
  using var dialog = new Form { Text=L("Ustaw skrót"), AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,
   FormBorderStyle=FormBorderStyle.FixedDialog, MaximizeBox=false,MinimizeBox=false,StartPosition=FormStartPosition.CenterParent,
   Font=owner.Font,AutoScaleMode=AutoScaleMode.Dpi,ShowInTaskbar=false };
  var layout=new FlowLayoutPanel {AutoSize=true,WrapContents=false,FlowDirection=FlowDirection.TopDown,Padding=new Padding(10),Dock=DockStyle.Fill};
  var modifiers=new FlowLayoutPanel {AutoSize=true,WrapContents=false};
  CheckBox[] checks={new(){Text="Alt",AutoSize=true},new(){Text="Ctrl",AutoSize=true},new(){Text="Shift",AutoSize=true},new(){Text="Win",AutoSize=true}};
  for(int i=0;i<checks.Length;i++){checks[i].Checked=(previous.Modifiers&(1u<<i))!=0;modifiers.Controls.Add(checks[i]);}
  var extra=new ComboBox {DropDownStyle=ComboBoxStyle.DropDownList,Width=245,AccessibleName=L("Klawisz dodatkowy")};
  var gestures=new ComboBox {DropDownStyle=ComboBoxStyle.DropDownList,Width=245,AccessibleName=L("Ruch lub przycisk myszy")};
  var keyValues=new System.Collections.Generic.List<uint>{0};
  extra.Items.Add("—");
  for(uint k=0x30;k<=0x87;k++)
   if(MouseChord.CanUseKey(k)){keyValues.Add(k);extra.Items.Add(k<=0x39?((char)k).ToString():((Keys)k).ToString());}
  extra.SelectedIndex=Math.Max(0,keyValues.IndexOf(previous.Key));
  foreach(MouseGesture g in Enum.GetValues<MouseGesture>())gestures.Items.Add(MouseChord.GestureLabel(g,L));
  gestures.SelectedIndex=(int)previous.Gesture;
  MouseChord Selected()
  {
   uint mask=0;for(int i=0;i<checks.Length;i++)if(checks[i].Checked)mask|=1u<<i;
   return gestures.SelectedIndex<=0?default:new MouseChord(mask,keyValues[extra.SelectedIndex],(MouseGesture)gestures.SelectedIndex);
  }
  var ok=new Button {Text=L("Zapisz"),AutoSize=true,DialogResult=DialogResult.OK};
  var cancel=new Button {Text=L("Anuluj"),AutoSize=true,DialogResult=DialogResult.Cancel};
  var buttons=new FlowLayoutPanel {AutoSize=true,WrapContents=false};
  buttons.Controls.Add(ok);buttons.Controls.Add(cancel);
  void Refresh(){ok.Enabled=gestures.SelectedIndex==0||Selected().Valid;}
  foreach(var check in checks)check.CheckedChanged+=(_,_)=>Refresh();
  extra.SelectedIndexChanged+=(_,_)=>Refresh();gestures.SelectedIndexChanged+=(_,_)=>Refresh();
  layout.Controls.AddRange(new Control[]{modifiers,new Label{Text=L("Klawisz dodatkowy"),AutoSize=true},extra,
   new Label{Text=L("Ruch lub przycisk myszy"),AutoSize=true},gestures,buttons});
  dialog.Controls.Add(layout);dialog.AcceptButton=ok;dialog.CancelButton=cancel;
  ApplyTheme(dialog);Refresh();
  mouseShortcutPickerOpen=true;
  try
  {
   if(dialog.ShowDialog(owner)!=DialogResult.OK)return false;
   result=Selected();return true;
  }
  finally {mouseShortcutPickerOpen=false;}
 }

}

// Fallback for mouse events delivered to the active settings window itself.
internal sealed class ZoomBindingMessageFilter(Form owner,Func<MouseGesture,bool> capture) : IMessageFilter
{
 public bool PreFilterMessage(ref Message message)
 {
  if(message.Msg is not (0x020A or 0x0207 or 0x020B)||!owner.ContainsFocus)return false;
  var gesture=MouseShortcutHook.DecodeGesture(message.Msg,unchecked((uint)(long)message.WParam));
  return gesture!=MouseGesture.None&&capture(gesture);
 }
}
