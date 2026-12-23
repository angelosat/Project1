using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Project1.Core.Entities;
using Project1.Core.Input;
using Project1.Core.UI;
using Project1.Core.UI;
using Project1.Framework.Input;
using Project1.Framework.UI;

namespace Project1.Core
{
    public class ContextArgs : EventArgs
    {
        public List<ContextAction> Actions;
        public object[] Parameters;

        public ContextArgs()
        {
            this.Actions = new List<ContextAction>();
        }
        public ContextArgs(params ContextAction[] actions)
        {
            this.Actions = new List<ContextAction>(actions);
        }
    }
  
    public interface IContextable
    {
        void GetContextActions(GameObject playerEntity, ContextArgs a);
    }

    class ContextMenuManager : InputHandler, IInputEventHandler
    {
        static ContextMenuManager _Instance;
        public static ContextMenuManager Instance => _Instance ??= new ContextMenuManager();
        static IContextable Object;
        static float DelayInterval = Ticks.PerSecond / 2f;
        static float Delay;

        static public void PopUp(params (string, Action)[] a)
        {
            PopUp(a.Select(i => new ContextAction(i)).ToArray());
        }
        static public void PopUp(params ContextAction[] a)
        {
            ContextMenu2.Instance.Initialize(new ContextArgs(a));
        }

        public override void HandleRButtonDown(System.Windows.Forms.HandledMouseEventArgs e)
        {
            if (ContextMenu2.Instance.Hide())
            {
                e.Handled = true;
                return;
            }
            Object = Controller.Instance.Mouseover.Object as IContextable;
            Delay = DelayInterval;
        }

        public override void HandleRButtonUp(System.Windows.Forms.HandledMouseEventArgs e)
        {
            Object = null;
        }

        public static Window CreateContextSubMenu(string title, IEnumerable<(string, Action)> items)
        {
            //var box = new ListBoxNoScroll<(string, Action), ButtonFinal>(createButton, 0).AddItems(items);
            var box = new ListBoxFinal<(string, Action)>(createButton, 0).AddItems(items);
            //box.Layout(96, 200);

            box.BackgroundColor = Microsoft.Xna.Framework.Color.Black * .5f;
            var win = box.ToWindow(title);//.Transparent();
            win.Location = UIManager.MouseScaled;// Controller.Instance.MouseLocation;
            return win;

            static ButtonFinal createButton((string label, Action action) item)
            {
                var btn = new ButtonFinal(item.label, item.action, 96);
                //btn.IsToggledFunc = () => ToolManager.Instance.ActiveTool is ToolDigging tool && btn.Tag == tool.DesignationDef;
                return btn;
            }
        }
    }
}
