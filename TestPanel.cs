using System;
using System.Drawing;
using System.Windows.Forms;

namespace LumiZoom;

sealed partial class TrayContext
{
    readonly Form testPanel = new();
    readonly Button testToggle = new();
    readonly Label testStatus = new() { AutoSize = true, Margin = new Padding(3, 10, 3, 10) };
    readonly Label testResult = new() { AutoSize = true, Margin = new Padding(3, 12, 3, 12) };
    int clicks;

    string TestText(string pl, string en) => languageMode == 1 ? pl : en;

    void ReportProblem(string message)
    {
        if (exiting) return;
        testStatus.Text = message;
        testPanel.WindowState = FormWindowState.Normal;
        testPanel.Activate();
    }

    void RefreshTestPanel()
    {
        if (exiting) return;
        var shortcut = hotkeyReady ? HotkeyText(hotkeyModifiers, hotkeyKey) : L("Wybrany skrót jest zajęty.");
        string state = enabled ? L("aktywny") + " " + zoom + "%" : L("wyłączony");
        testToggle.Text = enabled ? TestText("Wyłącz", "Zoom off") : TestText("Włącz ", "Zoom in ") + zoom + "%";
        testStatus.Text = shortcut + "     ·     " + TestText("Esc wyłącza powiększenie", "Esc stops zoom");
        tray.Text = "LumiZoom RC6 — " + state;
    }

    void ShowTestPanel()
    {
        testPanel.Text = "LumiZoom RC6 Test 1";
        testPanel.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        testPanel.StartPosition = FormStartPosition.CenterScreen;
        testPanel.AutoScaleMode = AutoScaleMode.Dpi;
        testPanel.AutoSize = true;
        testPanel.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        testPanel.MaximizeBox = false;
        testPanel.Font = new Font("Segoe UI", 11f);
        var layout = new TableLayoutPanel
        {
            AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Dock = DockStyle.Fill,
            ColumnCount = 1, Padding = new Padding(18)
        };
        var intro = new Label
        {
            AutoSize = true, MaximumSize = new Size(480, 0), Margin = new Padding(3, 0, 3, 6),
            Text = TestText("Test myszy bez UIAccess", "Mouse test without UIAccess"),
            Font = new Font("Segoe UI", 15f, FontStyle.Bold)
        };
        layout.Controls.Add(intro);
        layout.Controls.Add(new Label {
            AutoSize = true, MaximumSize = new Size(480, 0),
            Text = TestText("Po włączeniu lupy klikaj litery i sprawdź wynik. Zacznij powoli. Przy szybkim ruchu obraz może się spóźniać. Używaj myszy, bez dotyku i pióra.",
                            "Turn zoom on, click the letters and check the result. Start slowly. The image may lag during fast movement. Use a mouse only, without touch or pen.")
        });
        layout.Controls.Add(testStatus);
        var actions = new FlowLayoutPanel { AutoSize = true, WrapContents = false };
        var settings = new Button { Text = L("Opcje..."), AutoSize = true, MinimumSize = new Size(140, 42) };
        testToggle.AutoSize = true;
        testToggle.MinimumSize = new Size(170, 42);
        testToggle.Click += delegate { Toggle(); };
        settings.Click += delegate { Options(); settings.Text = L("Opcje..."); };
        var quit = new Button { Text = L("Zamknij"), AutoSize = true, MinimumSize = new Size(120, 42) };
        quit.Click += delegate { testPanel.Close(); };
        actions.Controls.AddRange(new Control[] { testToggle, settings, quit });
        layout.Controls.Add(actions);
        var targets = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0, 14, 0, 0) };
        foreach (char letter in "ABCDE")
        {
            var target = new Button {
                Text = letter.ToString(), Width = 90, Height = 68,
                Font = new Font("Segoe UI", 17f, FontStyle.Bold),
                BackColor = SystemColors.Highlight, ForeColor = SystemColors.HighlightText, FlatStyle = FlatStyle.Flat
            };
            target.Click += delegate
            {
                testResult.Text = TestText("Ostatni wybór", "Last selection") + "  " + letter +
                    "     ·     " + TestText("Liczba trafień", "Selections") + "  " + (++clicks);
            };
            targets.Controls.Add(target);
        }
        layout.Controls.Add(targets);
        testResult.Text = TestText("Ostatni wybór  —", "Last selection  —");
        layout.Controls.Add(testResult);
        testPanel.Controls.Add(layout);
        RefreshTestPanel();
        if (!magnificationInitialized) testStatus.Text = L("Powiększanie nie jest obsługiwane w tej konfiguracji systemu.");
        testPanel.FormClosed += delegate { ExitApp(); };
        testPanel.Show();
    }
}
