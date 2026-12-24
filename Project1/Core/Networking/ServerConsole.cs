using Project1.Core.Networking;
using Project1.Framework.UI;

namespace Project1.Core.Networking
{
    class ServerConsole : GroupBox
    {
        static ServerConsole _Instance;
        static public ServerConsole Instance => _Instance ??= new ServerConsole();
        
        ServerConsole()
        {
            Panel console = new Panel() { AutoSize = true };
            console.AddControls(Server.Instance.ConsoleBox);

            Panel input = new Panel() { Location = console.BottomLeft, AutoSize = true };
            TextBox txtbox = new TextBox()
            {
                Width = Server.Instance.ConsoleBox.Width,
                EnterFunc = (text) =>
                {
                    if (text.Length > 0)
                        Server.Command(text);
                }
            };
            input.AddControls(txtbox);
            this.AddControls(console, input);
        }
    }
}
