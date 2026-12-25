using Project1.Core.Entities;
using Project1.Core.Input;
using Project1.Core.Screens;
using Project1.Framework.Helpers;
using Project1.Framework.UI;

namespace Project1.Core.UI
{
    class ObjectTemplatesWindow : Window
    {
        static ObjectTemplatesWindow _Instance;
        public static ObjectTemplatesWindow Instance => _Instance ??= new ObjectTemplatesWindow();

        ObjectTemplatesWindow()
        {
            Title = "Objects";
            AutoSize = true;
            Movable = true;

            var items = GameObject.Templates;

            //var list = new ListBoxNoScroll<int, LabelNew>(id =>
            var list = new ListBoxFinal<int>(id =>
            {
                var obj = items[id];
                return new LabelNew(obj.Name, () => ScreenManager.CurrentScreen.ToolManager.SetActiveTool(new ObjectSpawnToolFromTemplate(obj, id)));
            });
            list.AddItems(items.Keys);
            var box = new ScrollableBoxNewNewNew(list, 200, 400, ScrollModes.Vertical) { SmallStep = UIManager.DefaultLabelHeight + list.Spacing };
            this.Client.AddControlsBottomLeft(new SearchBarNew<int>(200, id => items[id].Name).BindTo(list).ToPanelLabeled("Search"));
            this.Client.AddControlsBottomLeft(box.ToPanelLabeled("Templates"));
        }
    }
}
