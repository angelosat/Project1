using Project1.Core.UI;
using System;
using Project1.Core.UI.Settings;
using Project1.Framework.UI;
using Project1.Core.Networking;

namespace Project1.Core.Screens;

class IngameMenu : Window
{
    public Panel PanelButtons;

    public IngameMenu()
    {
        this.PanelButtons = new();
        this.PanelButtons.AutoSize = true;
        int w = 150;

        var save = new ButtonFinal("Save", Save_Click, w);
        var load = new ButtonFinal("Load", Load_Click, w);
        var settings = new ButtonFinal("Settings", Settings_Click, w);
        var debug = new ButtonFinal("Debug", Debug_Click, w);
        var help = new ButtonFinal("Help", Help_Click, w);
        var quit = new ButtonFinal("Quit to main menu", Quit_Click, w);
        var saveexit = new ButtonFinal("Save & exit", Saveexit_Click, w);
        var exit = new ButtonFinal("Exit to desktop", Exit_Click, w);

        this.PanelButtons.AddControlsVertically(settings, debug, help, quit, exit);
        this.Client.Controls.Add(this.PanelButtons);
        SizeToControl(this.PanelButtons);
        this.AnchorToScreenCenter();
        Title = "Options";
    }

    void Debug_Click()
    {
        GlobalVars.DebugMode = !GlobalVars.DebugMode;
    }

    void Exit_Click()
    {
        var exitbox = new MessageBox("Quit game", "Are you sure you want to exit the game without saving?", Exitbox_Yes, () => { });
        exitbox.ShowDialog();
    }

    void Exitbox_Yes()
    {
        Game1.Instance.Exit();
    }

    void Help_Click()
    {
        HelpWindow.Instance.Toggle();
    }

    void Load_Click()
    {
        Console.WriteLine("load");
    }

    void Quit_Click()
    {
        new MessageBox("Quit game", "Are you sure you want to quit to main menu?",
            new ContextAction(() => "Yes",
                () =>
                {
                    Server.Stop();
                    ScreenManager.Remove();
                    Networking.Client.Instance.Disconnect();
                }),
        new ContextAction(() => "No", () => { })).ShowDialog();
    }

    void Save_Click()
    {
        Console.WriteLine("save");
    }

    void Saveexit_Click()
    {
        Networking.Client.Instance.Disconnect();
        ScreenManager.Remove();
    }

    void Settings_Click()
    {
        SettingsWindow.Instance.ToggleDialog();
    }
}
