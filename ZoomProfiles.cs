using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Microsoft.Win32;

namespace LumiZoom
{
 sealed partial class TrayContext
 {
  const string ProfileSettingsPath = @"Software\TrayLiveZoom\ZoomProfiles";




  void AddZoomProfilesMenu()
  {
   var entries = new System.Collections.Generic.List<ToolStripItem>();
   trayMenu.Opening += delegate
   {
    foreach (var entry in entries){trayMenu.Items.Remove(entry);entry.Dispose();}
    entries.Clear();
    foreach (string name in ProfileNames())
    {
     int? percent = ReadZoomProfile(name);
     if (!percent.HasValue) continue;
     var entry = new ToolStripMenuItem(name.Replace("&", "&&") + $" — {percent}%", null, delegate { UseZoomProfile(name); })
     {
      Enabled = optionsForm == null || optionsForm.IsDisposed,
      BackColor = trayMenu.BackColor, ForeColor = trayMenu.ForeColor
     };
     trayMenu.Items.Insert(entries.Count,entry);
     entries.Add(entry);
    }
    if(entries.Count>0)
    {
     var separator=new ToolStripSeparator();
     trayMenu.Items.Insert(entries.Count,separator);
     entries.Add(separator);
    }
   };
  }

  string[] ProfileNames()
  {
   try
   {
    using var key = Registry.CurrentUser.OpenSubKey(ProfileSettingsPath);
    return (key?.GetValueNames() ?? Array.Empty<string>())
     .Where(name => name.Length > 0).OrderBy(name => name, StringComparer.CurrentCultureIgnoreCase).ToArray();
   }
   catch (Exception ex) when (IsProfileStorageError(ex)) { return Array.Empty<string>(); }
  }

  (Button Save, ComboBox Choice, Button Delete) CreateProfileControls(Form owner, NumericUpDown magnification)
  {
   var save = new Button { AutoSize = true, Text = "Zapisz profil…" };
   var choice = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
   var delete = new Button { AutoSize = true, Text = "Usuń profil" };
   string[] names = Array.Empty<string>();
   void RefreshChoices()
   {
    names = ProfileNames();
    choice.Items.Clear();
    choice.Items.AddRange(names);
    if (names.Length > 0) choice.SelectedIndex = 0;
    delete.Enabled = choice.SelectedIndex >= 0;
   }
   save.Click += delegate { PromptForProfileName(owner, (int)magnification.Value); RefreshChoices(); };
   delete.Click += delegate
   {
    if (choice.SelectedIndex < 0) return;
    string name = names[choice.SelectedIndex];
    if (MessageBox.Show(owner, string.Format(L("Usunąć profil „{0}”?"), name),
      "LumiZoom", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
    try
    {
     using var key = Registry.CurrentUser.OpenSubKey(ProfileSettingsPath, true);
     key?.DeleteValue(name, false);
     RefreshChoices();
    }
    catch (Exception ex) when (IsProfileStorageError(ex))
    {
     MessageBox.Show(owner, L("Nie udało się usunąć profilu."), "LumiZoom");
    }
   };
   RefreshChoices();
   return (save, choice, delete);
  }

  void PromptForProfileName(Form owner, int percent)
  {
   using var dialog = new Form { Text = L("Zapisz profil"), AutoSize = true,
    AutoSizeMode = AutoSizeMode.GrowAndShrink, FormBorderStyle = FormBorderStyle.FixedDialog,
    MaximizeBox = false, MinimizeBox = false, StartPosition = FormStartPosition.CenterScreen,
    Font = owner.Font, AutoScaleMode = AutoScaleMode.Dpi };
   var layout = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = false,
    FlowDirection = FlowDirection.TopDown, Padding = new Padding(12) };
   var label = new Label { AutoSize = true, Text = L("Nazwa profilu:") };
   var nameField = new TextBox { Width = 320, MaxLength = 40, AccessibleName = label.Text };
   var buttons = new FlowLayoutPanel { AutoSize = true, WrapContents = false };
   var save = new Button { AutoSize = true, Text = L("Zapisz"), Enabled = false };
   var cancel = new Button { AutoSize = true, Text = L("Anuluj"), DialogResult = DialogResult.Cancel };
   nameField.TextChanged += delegate
   {
    string name = nameField.Text.Trim();
    save.Enabled = name.Length > 0;
   };
   save.Click += delegate
   {
    string name = nameField.Text.Trim();
    if (ReadZoomProfile(name).HasValue && MessageBox.Show(dialog,
      L("Zastąpić zapisane powiększenie w tym profilu?"),
      dialog.Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
    if (SaveZoomProfile(name, percent)) dialog.DialogResult = DialogResult.OK;
   };
   buttons.Controls.AddRange(new Control[] { save, cancel });
   layout.Controls.AddRange(new Control[] { label, nameField, buttons });
   dialog.Controls.Add(layout);
   dialog.AcceptButton = save;
   dialog.CancelButton = cancel;
   dialog.ActiveControl = nameField;
   ApplyTheme(dialog);
   dialog.ShowDialog(owner);
  }

  int? ReadZoomProfile(string name)
  {
   try
   {
    using var key = Registry.CurrentUser.OpenSubKey(ProfileSettingsPath);
    if (key?.GetValue(name) is int percent && percent >= 100 && percent <= 1000)
     return percent;
   }
   catch (Exception ex) when (IsProfileStorageError(ex)) { }
   return null;
  }

  static bool IsProfileStorageError(Exception ex) =>
   ex is UnauthorizedAccessException || ex is System.Security.SecurityException || ex is System.IO.IOException;

  bool SaveZoomProfile(string name, int percent)
  {
   try
   {
    using var key = Registry.CurrentUser.CreateSubKey(ProfileSettingsPath);
    key.SetValue(name, percent, RegistryValueKind.DWord);
    return true;
   }
   catch (Exception ex) when (IsProfileStorageError(ex))
   {
    MessageBox.Show(L("Nie udało się zapisać profilu."), "LumiZoom");
    return false;
   }
  }

  void UseZoomProfile(string name)
  {
   int? percent = ReadZoomProfile(name);
   if (!percent.HasValue) return;
   try
   {
    using var key = Registry.CurrentUser.CreateSubKey(@"Software\TrayLiveZoom");
    key.SetValue("ZoomPercent", percent.Value, RegistryValueKind.DWord);
   }
   catch (Exception ex) when (IsProfileStorageError(ex))
   {
    MessageBox.Show(L("Nie udało się zastosować profilu."), "LumiZoom");
    return;
   }
   zoom = percent.Value;
   if (!enabled)
   {
    Toggle();
    return;
   }
   fromLevel = level;
   toLevel = zoom / 100f;
   animationStart = DateTime.UtcNow;
   animating = true;
   timer.Start();
   tray.Text = $"LumiZoom — {name} {zoom}%";
  }
 }
}
