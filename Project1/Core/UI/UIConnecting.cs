using Microsoft.Xna.Framework;
using Project1.Core.Networking;
using Project1.Core.Simulation;
using Project1.Framework.UI;
using System;

namespace Project1.Core.UI
{
    sealed class UIConnecting : Panel
    {
        readonly string Address;
        readonly ButtonFinal BtnBack;
        readonly Label LabelText;
        Action Unsubscribe;

        UIConnecting(string address)
        {
            this.Address = address;
            this.AutoSize = false;
            this.Size = new(300, 100);

            this.LabelText = new Label($"Awaiting response from {address}")
            {
                AutoSize = true
            };
            this.LabelText.AnchorToParentCenter();
            this.AddControls(this.LabelText);

            this.BtnBack = new ButtonFinal("Back")
            {
                Location = new Vector2(this.ClientSize.Width / 2, this.ClientSize.Height),
                Anchor = new Vector2(.5f, 1),
                LeftClickAction = () => this.Hide()
            };

            this.AnchorToScreenCenter();

            this.Unsubscribe = Client.Instance.Events.ListenTo<ServerConnectionAcceptedEvent>(_ =>
            {
                this.SetText("Connected!\nReceiving world...");
            });

            this.Unsubscribe += Client.Instance.Events.ListenTo<ServerConnectionFailedEvent>(_ =>
            {
                this.SetText($"No response from {this.Address}");
                this.AddControls(this.BtnBack);
            });

            this.Unsubscribe += Client.Instance.Events.ListenTo<ChunksLoadedEvent>(_ =>
            {
                this.Hide();
            });
        }

        private void SetText(string text)
        {
            this.LabelText.Text = text;
        }

        protected override void OnHidden()
        {
            this.Unsubscribe();
            base.OnHidden();
        }

        public static UIConnecting Create(string address)
        {
            var ui = new UIConnecting(address);
            ui.ShowDialog();
            return ui;
        }
    }
}


//using Microsoft.Xna.Framework;
//using Project1.Core.Networking;
//using Project1.Core.Simulation;
//using Project1.Framework.UI;
//using System;

//namespace Project1.Core.UI
//{
//    sealed class UIConnecting : Panel
//    {
//        readonly string Address;
//        readonly ButtonFinal BtnBack;
//        readonly Label LabelText;
//        Action Unsubscribe;

//        UIConnecting(string address)
//        {
//            this.Address = address;
//            this.AutoSize = false;
//            this.Size = new(300, 100);
//            this.LabelText = new Label($"Awaiting response from {address}") { AutoSize = true };
//            this.LabelText.AnchorToParentCenter();
//            this.AddControls(this.LabelText);
//            this.BtnBack = new ButtonFinal("Back")
//            {
//                Location = new Vector2(this.ClientSize.Width / 2, this.ClientSize.Height),
//                Anchor = new Vector2(.5f, 1),
//                LeftClickAction = () => this.Hide()
//            };
//            this.AnchorToScreenCenter();
//            //this.Unsubscribe = Client.Instance.Events.ListenTo<ServerDisconnectedEvent>(_ =>
//            this.Unsubscribe = Client.Instance.Events.ListenTo<ServerConnectionAcceptedEvent>(_ =>
//            {
//                this.SetText("Connected!\nReceiving world...");
//            });

//            Client.Instance.Events.ListenTo<ServerConnectionFailedEvent>(_ =>
//            {
//                this.SetText($"No response from {this.Address}");
//                this.AddControls(this.BtnBack);
//            });

//            Client.Instance.Events.ListenTo<ChunksLoadedEvent>(_ =>
//            {
//                this.Hide();
//            });
//            this.Unsubscribe = Client.Instance.Events.ListenTo<ChunksLoadedEvent>(_ =>
//            {
//                this.Hide();
//            });
//        }
//        //internal override void OnGameEvent(GameEvent e)
//        //{
//        //    switch ((Message.Types)e.Type)
//        //    {
//        //        //case Message.Types.ServerResponseReceived:
//        //        //    this.SetText("Connected!\nReceiving session...");
//        //        //    break;

//        //        //case Message.Types.ChunksLoaded:
//        //        //    this.Hide();
//        //        //    break;

//        //        case Message.Types.ServerNoResponse:
//        //            this.SetText($"No response from {this.Address}");
//        //            this.AddControls(this.BtnBack);
//        //            break;

//        //        default:
//        //            break;
//        //    }
//        //}

//        private void SetText(string text)
//        {
//            this.LabelText.Text = text;
//            //this.LabelText.AnchorTo(this.ClientDimensions / 2, Vector2.One / 2);
//        }

//        protected override void OnHidden()
//        {
//            this.Unsubscribe();

//            base.OnHidden();
//        }

//        public static UIConnecting Create(string address)
//        {
//            var ui = new UIConnecting(address);
//            ui.ShowDialog();
//            return ui;
//        }
//    }
//}
