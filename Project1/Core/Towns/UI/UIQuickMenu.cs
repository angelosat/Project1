using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Project1.Framework.UI;

namespace Project1.Core.Towns.UI
{
    class UIQuickMenu : Window
    {
        public UIQuickMenu()
        {
            this.AutoSize = true;
            this.Closable = true;
            this.Movable = true;
            this.Color = Color.Black;
        }
      
        internal void AddItems(IEnumerable<(Func<string>, Action)> actions)
        {
            var w = ButtonFinal.GetMaxWidth(actions.Select(i => i.Item1()), BackgroundStyle.ButtonMedium);
            var row = 0;
            var x = 0;
            var y = 0;
            var spacing = 1;
            var maxrows = Math.Ceiling(actions.Count() / 2f);
            foreach (var item in actions)
            {
                var button = new ButtonFinal(item.Item1, () => { item.Item2(); this.Hide(); }, w) { Location = new Vector2(x,y) };
                this.Client.AddControls(button);

                row++;
                if (row == maxrows)
                {
                    x += button.Width + spacing;
                    y = 0;
                    row = 0;
                }
                else
                    y += button.Height + spacing;
            }
        }
    }
}
