using Project1.Core.Helpers;
using Project1.Core.UI;
using Project1.Framework;
using Project1.Framework.Interfaces;
using Project1.Framework.Serialization;
using Project1.Framework.UI;
using System.Runtime.CompilerServices;

namespace Project1.Core.Systems.Personality;

public sealed class TraitRuntime : Inspectable, ISaveableNewNew<TraitRuntime>, IDefWrapper<TraitDef>, ISerializableNew<TraitRuntime>, IProgressBar, INamed, IListable
{
    public const float 
        MaxDefault = 1f,
        MinDefault = -1f,
        ValueRange = 1f;

    public TraitDef TraitDef;

    internal float Value { get; set; }

    public TraitRuntime()
    {

    }

    public TraitRuntime(TraitDef def)
    {
        this.TraitDef = def;
    }

    public TraitRuntime Load(SaveTag tag)
    {
        this.Value = tag.LoadSingle("Value");
        return this;
    }

    public override string ToString()
    {
        return $"{this.TraitDef.Name}: {this.Value}";
    }

    //public float Normalized => this.Value / ValueRange;  //unsigned. do i want this?

    public TraitDef Def => this.TraitDef;

    public override string LabelReadable => this.Value >= 0 ? this.TraitDef.NamePositive : this.TraitDef.NameNegative;

    public Control GetListControlGui()
    {
        var box = new Panel() { AutoSize = true, BackgroundStyle = BackgroundStyle.TickBox };
        var bar = new BarSigned()
        {
            Object = this,
            TextFunc = () => this.LabelReadable,
            HoverFunc = () => $"{this.TraitDef.Name}: {this.Value} ({this.LabelReadable})\n{this.TraitDef.Description.Wrap(TooltipManager.Width)}"

        };
        box.AddControls(bar);
        return bar;
    }

    public string Name => this.TraitDef.Name;

    public float Percentage
    {
        get => this.Value / MaxDefault;
        set => this.Value = (MaxDefault - MinDefault) * value;
    }

    public SaveTag Save(string name = "")
    {
        var tag = new SaveTag(SaveTag.Types.Compound, this.TraitDef.Name);
        tag.SaveDef("Def", this.TraitDef);
        tag.Add(this.Value.Save("Value"));
        return tag;
    }

    public static TraitRuntime Create(SaveTag tag)
    {
        var trait = new TraitRuntime
        {
            TraitDef = tag.LoadDef<TraitDef>("Def")
        };
        if (tag.TryGetTagValueOrDefault("Value", out float val))
            trait.Value = val;
        return trait;
    }

    public void Write(IDataWriter w)
    {
        w.Write(this.TraitDef);
        w.Write(this.Value);
    }

    public TraitRuntime Read(IDataReader r)
    {
        this.TraitDef = r.ReadDef<TraitDef>();
        this.Value = r.ReadSingle();
        return this;
    }

    public static TraitRuntime Create(IDataReader r)
    {
        return new TraitRuntime().Read(r);
    }
}
