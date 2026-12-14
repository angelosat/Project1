using Project1.Core.Input;
using Project1.Framework.Helpers;
using Project1.Framework.UI;
using System.Xml.Linq;

namespace Project1.Core.UI.Settings
{
    abstract class GameSettings
    {
        internal abstract GroupBox Gui { get; }
        internal abstract void Apply();
        internal abstract void Cancel();
        internal void ResetToDefaults()
        {
            this.SetDefaults();
            this.MarkDirty();
        }

        protected abstract void SetDefaults();
        internal abstract string Name { get; }
        internal bool IsDirty { get; private set; }

        protected void MarkDirty()
        {
            this.IsDirty = true;
        }

        internal void MarkClean()
        {
            this.IsDirty = false;
        }
        static XElement _xmlNodeSettings;
        public static XElement XmlNodeSettings => _xmlNodeSettings ??= Engine.XmlNodeSettings.GetOrCreateElement("Settings");

        internal static void Init()
        {
            HotkeyManager.Import();
        }
    }
}
