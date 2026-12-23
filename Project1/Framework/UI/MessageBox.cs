using Microsoft.Xna.Framework;
using Project1.Core;
using System;


namespace Project1.Framework.UI
{
    class MessageBox : Window
    {
        readonly Panel Panel_Text, Panel_Buttons;

        public static MessageBox Create(string title, string text, string b1text, Action b1action)
        {
            return new MessageBox(title, text, b1text, b1action);
        }
        public static MessageBox Create(string title, string text, Action yesAction = null, Action noAction = null)
        {
            return new MessageBox(title, text, yesAction, noAction);
        }
        public static MessageBox CreateDialogue(string title, string text, Action yesAction = null, Action noAction = null)
        {
            var box = Create(title, text, yesAction, noAction);
            box.ShowDialog();
            return box;
        }
        MessageBox(string title, string text, string b1text, Action b1action)
        {
            this.AutoSize = true;
            this.Title = title;
            this.AutoSize = true;

            int width = 600;

            this.Panel_Text = new Panel();
            this.Panel_Text.AutoSize = true;

            var label = new Label(new Vector2(0), StringHelper.Wrap(text, width));
            this.Panel_Text.Controls.Add(label);
            this.Panel_Text.ClientSize = new Rectangle(0, 0, width, System.Math.Max(label.Height, UIManager.SlotSprite.Height));

            this.Panel_Buttons = new Panel(new Vector2(0, this.Panel_Text.Bottom));
            this.Panel_Buttons.ClientSize = new Rectangle(0, 0, this.Panel_Text.ClientSize.Width, BackgroundStyle.ButtonMedium.Left.Height);

            var btn = new ButtonFinal(b1text, this.Panel_Buttons.ClientSize.Width) { LeftClickAction = b1action };

            this.Panel_Buttons.Controls.Add(btn);
            this.Client.Controls.Add(this.Panel_Text, this.Panel_Buttons);

            this.SnapToScreenCenter();
        }

        public MessageBox(string title, string text, Action yesAction = null, Action noAction = null)
        {
            this.Title = title;
            this.AutoSize = true;
            this.Closable = false;

            int width = 200;
            this.Panel_Text = new Panel();
            this.Panel_Text.AutoSize = true;

            var label = new Label(new Vector2(0), StringHelper.Wrap(text, width));
            this.Panel_Text.Controls.Add(label);
            this.Panel_Text.ClientSize = new Rectangle(0, 0, width, System.Math.Max(label.Height, UIManager.SlotSprite.Height));

            this.Panel_Buttons = new Panel(new Vector2(0, this.Panel_Text.Bottom)) { AutoSize = true };
            this.Panel_Buttons.ClientSize = new Rectangle(0, 0, this.Panel_Text.ClientSize.Width, Button.DefaultHeight);

            //var Yes = new ButtonFinal(Vector2.Zero, width / 2, "Yes") { LeftClickAction = () => { this.Hide(); if (yesAction != null) yesAction(); } };
            //var No = new ButtonFinal(new Vector2(Yes.Right, 0), width / 2, "No") { LeftClickAction = () => { this.Hide(); if (noAction != null) noAction(); } };
            var Yes = new ButtonFinal("Yes", width / 2) { LeftClickAction = () => { this.Hide(); if (yesAction != null) yesAction(); } };
            var No = new ButtonFinal("No", width / 2) { LeftClickAction = () => { this.Hide(); if (noAction != null) noAction(); } };
            //this.Panel_Buttons.Controls.Add(Yes, No);
            this.Panel_Buttons.AddControlsHorizontally(Yes, No);

            this.Client.Controls.Add(this.Panel_Text, this.Panel_Buttons);
        }
        public MessageBox(string title, string text, params ContextAction[] actions)
        {
            this.Title = title;
            this.AutoSize = true;
            this.Closable = false;

            int width = 200;
            this.Panel_Text = new Panel();
            this.Panel_Text.AutoSize = true;
            var label = new Label(new Vector2(0), StringHelper.Wrap(text, width)) { Width = width };
            this.Panel_Text.Controls.Add(label);
            this.Panel_Buttons = new Panel(new Vector2(0, this.Panel_Text.Bottom)) { AutoSize = true };

            this.CreateButtonsHor(actions, width);

            this.Client.Controls.Add(this.Panel_Text, this.Panel_Buttons);
        }

        // TODO refactor to button helper class
        private void CreateButtonsHor(ContextAction[] actions, int width)
        {
            var w = width / actions.Length;
            foreach (var action in actions)
            {
                var btn = new ButtonFinal(action.Name(), w) { LeftClickAction = () => { action.Action(); this.Hide(); } };
                btn.Location = this.Panel_Buttons.Controls.TopRight;
                this.Panel_Buttons.AddControlsTopRight(btn);
            }
        }
    }
}
