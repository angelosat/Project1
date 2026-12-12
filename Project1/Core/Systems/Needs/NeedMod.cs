using Project1.Core.Helpers;
using Project1.Core.Systems.Effects;
using Project1.Framework;
using Project1.Framework.Serialization;

namespace Project1.Core.Systems.Needs
{
    public class NeedMod : ISerializableNew<NeedMod>, ISaveable
    {
        public EffectDef EffectDef;
        public float RateMod;
        public float ValueMod;
        //public float? TotalBudget;
        public NeedMod()
        {

        }
        
        /// <summary>
        /// Creates a modifier that adjusts the associated metric each tick.
        /// The Rate is applied per tick; duration is managed by the effect that uses this modifier.
        /// </summary>
        /// <param name="valuePerTick">Signed value to apply per tick.</param>
        public NeedMod(EffectDef needLetDef, float valuePerTick)
        {
            this.EffectDef = needLetDef;
            this.RateMod = valuePerTick;
        }

        public override string ToString()
        {
            return $"{this.EffectDef.Name}: ValueMod: {this.ValueMod:+#;-#;0} RateMod: 1 every {1 / (Ticks.PerSecond * this.RateMod)} seconds";//:+#;-#;0}";
        }

        public SaveTag Save(string name = "")
        {
            var tag = new SaveTag(SaveTag.Types.Compound, name);
            tag.Add(this.EffectDef.Name.Save("Def"));
            tag.Add(this.RateMod.Save("RateMod"));
            tag.Add(this.ValueMod.Save("ValueMod"));

            return tag;
        }

        public ISaveable Load(SaveTag tag)
        {
            tag.LoadDef<EffectDef>("Def");
            tag.TryGetTagValueOrDefault<float>("RateMod", out this.RateMod);
            tag.TryGetTagValueOrDefault<float>("ValueMod", out this.ValueMod);

            return this;
        }

        public void Write(IDataWriter w)
        {
            w.Write(this.EffectDef.Name);
            w.Write(this.RateMod);
            w.Write(this.ValueMod);
        }

        public NeedMod Read(IDataReader r)
        {
            this.EffectDef = r.ReadDef<EffectDef>();
            this.RateMod = r.ReadSingle();
            this.ValueMod = r.ReadSingle();
            return this;
        }

        public static NeedMod Create(IDataReader r) => new NeedMod().Read(r);
        
    }
}
