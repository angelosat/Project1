using Project1.Framework.Helpers;
using Project1.Framework.UI;
using System;
using System.Linq;
using System.Reflection;

namespace Project1.Core.UI.Settings;

sealed class SettingsWindow : Window
{
    SettingsWindow()
    {
        this.Title = "Settings";
        this.Closable = false;
        this.AutoSize = true;
        GameSettings selectedSettings = null;

        var size = 400;
        var panel = new PanelLabeledScrollable(() => selectedSettings?.Name, size, size / 2, ScrollModes.Vertical);

        var settingsTypes = Assembly.GetExecutingAssembly().GetTypes().Where(t => t.IsSubclassOf(typeof(GameSettings)));
        var allSettings = settingsTypes.Select(t => Activator.CreateInstance(t) as GameSettings).ToList(); // need to consolidate the ienumerable otherwise new instances are created when iterating

        var tabs = UIHelper.Wrap(allSettings.Select(tab => new ButtonFinal(tab.Gui.Name, () => selectTab(tab))), panel.Client.Width);

        selectTab(allSettings.First());

        var btnapply = new ButtonFinal("Apply", apply, 50);
        var btncancel = new ButtonFinal("Back", back, 50);
        var btndefaults = new ButtonFinal("Restore Defaults", defaults, 100);//, 50);

        var footer = new GroupBox();

        this.Client.AddControlsVertically(0, Alignment.Horizontal.Right,
            tabs.ToPanel(),
            panel,
            footer
        );

        //this.Client.AddControlsVertically(0, Alignment.Horizontal.Right,
        //    tabs.ToPanel(),
        //    panel,
        //    UIHelper.WrapNew(btnapply, btncancel, btndefaults)
        //    );

        this.AnchorToScreenCenter();
        void updateApplyButton()
        {
            footer.ClearControls();

            var buttons = allSettings.Any(settings => settings.IsDirty)
                ? new Control[] { btnapply, btncancel, btndefaults }
                : new Control[] { btncancel, btndefaults };

            footer.AddControls(UIHelper.WrapNew(buttons));
        }
        foreach (var settings in allSettings)
            settings.DirtyStateChanged += updateApplyButton;

        updateApplyButton();
        void ok()
        {
            apply();
            this.Hide();
        }
        void apply()
        {
            var dirtySettings = allSettings
                .Where(m => m.IsDirty)
                .ToList();

            if (dirtySettings.Count == 0)
                return;

            int pendingSettings = dirtySettings.Count;

            //void OnSettingsApplied()
            //{
            //    pendingSettings--;

            //    if (pendingSettings == 0)
            //        Engine.SaveConfig();
            //}
            void OnSettingsApplied(GameSettings settings)
            {
                settings.MarkClean();

                pendingSettings--;

                if (pendingSettings == 0)
                    Engine.SaveConfig();
            }
            //foreach (var settings in dirtySettings)
            //{
            //    settings.Apply(OnSettingsApplied);
            //}
            foreach (var settings in dirtySettings)
            {
                settings.Apply(() => OnSettingsApplied(settings));
            }
        }
        void back()
        {
            if (!allSettings.Any(settings => settings.IsDirty))
            {
                this.Hide();
                return;
            }

            new MessageBox(
                "Discard Changes?",
                "You have unapplied changes. Are you sure you want to discard them?",
                new ContextAction(() => "Discard", discard),
                new ContextAction(() => "Keep Editing", () => { }))
                .ShowDialog();
        }
        void discard()
        {
            foreach (var settings in allSettings)
            {
                settings.Cancel();
                settings.MarkClean();
            }

            this.Hide();
        }
        void cancel()
        {
            foreach (var settings in allSettings)
            {
                settings.Cancel();
                settings.MarkClean();
            }

            this.Hide();
        }
        //void defaults()
        //{
        //    selectedSettings.ResetToDefaults();
        //}
        void defaults()
        {
            new MessageBox(
                "Restore Defaults?",
                $"Are you sure you want to restore the default settings for {selectedSettings.Name}?",
                new ContextAction(
                    () => "Restore Defaults",
                    () => selectedSettings.ResetToDefaults()),
                new ContextAction(
                    () => "Cancel",
                    () => { }))
                .ShowDialog();
        }
        void selectTab(GameSettings settings)
        {
            var tab = settings.Gui;
            selectedSettings = settings;
            panel.Client.ClearControls();
            panel.Client.AddControls(tab);
        }
    }

    static public SettingsWindow Instance => field ??= new SettingsWindow();
}