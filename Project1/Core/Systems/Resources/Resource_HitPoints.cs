using Microsoft.Xna.Framework;

namespace Project1.Core.Systems.Resources
{
    class Resource_HitPoints : ResourceWorker
    {
        public Resource_HitPoints(ResourceDef def) : base(def)
        {
            this.AddThreshold("Hit points");
        }

        private const string _description = "Hit Points";
        private const string _format = "##0";
        public override string Format => _format;
        public override string Description => _description;
        public override Color GetBarColor(ResourceRuntime resource)
        {
            return Color.SeaGreen;
        }
    }
}
