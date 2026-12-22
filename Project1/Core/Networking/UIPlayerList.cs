using System.Collections.Generic;
using Project1.Framework.UI;

namespace Project1.Core.Networking
{
    class UIPlayerList : GroupBox
    {
        ListBoxNoScroll<PlayerData, ButtonFinal> List_Players;
        static readonly int DefaultWidth = 150;
        
        public UIPlayerList(NetEndpoint net)
        {
            var pList = net.GetPlayers();
            this.HideAction = net.Events.ListenTo<PlayerConnectedEvent>(HandlePlayerConnected);
            this.AutoSize = true;
            List_Players = new ListBoxNoScroll<PlayerData, ButtonFinal>(foo =>
            {
                var ctrl = new ButtonFinal(foo.Name, DefaultWidth)
                {
                    TextColorFunc = () => foo.Color
                };
                ctrl.OnUpdate = () => ctrl.Text = foo.ID + ": " + foo.Name + " " + foo.Ping.ToString("###0ms");
                return ctrl;
            });
            this.List_Players.MouseThrough = true;
            this.Refresh(pList);
            this.AddControls(List_Players);
        }
       
        public UIPlayerList Refresh(IEnumerable<PlayerData> pList)
        {
            List_Players.Clear();
            List_Players.AddItems(pList);
            return this;
        }
        void HandlePlayerConnected(PlayerConnectedEvent e)
        {
            if(e.Connected)
                this.List_Players.AddItems(e.Player);
            else
                this.List_Players.RemoveItems(e.Player);
        }
    }
}
