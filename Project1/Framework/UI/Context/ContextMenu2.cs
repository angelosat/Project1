using Microsoft.Xna.Framework;
using Project1.Framework.UI;

namespace Project1.Core.UI
{
    class ContextMenu2 : Panel
    {
        ListBoxNoScroll<ContextAction, ButtonFinal> Panel_List;

        static ContextMenu2 _Instance;
        public static ContextMenu2 Instance
        {
            get
            {
                if (_Instance == null)
                    _Instance = new ContextMenu2();
                return _Instance;
            }
        }

        ContextMenu2()
        {
            AutoSize = true;
            Panel_List = new ListBoxNoScroll<ContextAction, ButtonFinal>(act =>
            {
                var btn = new ButtonFinal(act.Name(), delegate { });
                btn.Color = Color.White * 0.5f;
                btn.IdleColor = Color.Transparent;
                act.ControlInit(act, btn);
                btn.LeftClickAction = () => act.Action();
                btn.LeftClickAction += () => this.Hide();
                return btn;
            });
        }

        public void Initialize(ContextArgs a)
        {
            var actions = a.Actions;
            if (actions.Count == 0)
                return;
            this.Controls.Clear();
            this.Panel_List.Clear();
            this.Panel_List.AddItems(a.Actions);
            this.Controls.Add(Panel_List);
            //this.Location = UIManager.Mouse - ClientLocation - Panel_List.Location - (Panel_List.Controls.Count > 0 ? Panel_List.Controls.First().Location : Vector2.Zero) - new Vector2(Label.DefaultHeight / 2);
            this.SnapToMouse();
            this.Show();
            this.Invalidate();
            this.Texture = null;
        }
    }
}
