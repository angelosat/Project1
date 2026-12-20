using Microsoft.Xna.Framework;
using Project1.Core.Helpers;
using Project1.Core.Simulation;
using Project1.Framework;
using Project1.Framework.Serialization;
using Project1.Framework.UI;
using System;
using System.Collections.Generic;

namespace Project1.Core.Systems.WorldGen;

public abstract class Terraformer : ISaveable, ISerializable
{
    public static List<TerraformerDef> Defaults = [
        TerraformerDefOf.Normal,
        //TerraformerDefOf.Sea,
        TerraformerDefOf.PerlinWorms, // caves after sea because we dont want underwater caves filled with water
        TerraformerDefOf.Minerals,
        TerraformerDefOf.Grass,
        TerraformerDefOf.Flowers,
        TerraformerDefOf.Trees
    ];

    public static readonly Table<TerraformerProperty> GuiTable = new Table<TerraformerProperty>() { RowColor = Color.Black * .5f }// { Spacing = 0 }
        .AddColumn("name", 128, m => new Label(m.Name + ": "), 1)
        .AddColumn("slider", 196, m => new SliderNew(() => m.Value, v => m.Value = v, 200, m.Min, m.Max, m.Step, m.Format))
        .AddColumn("value", 32, m => new Label(() => m.Value.ToString(m.Format)) { Anchor = new(.5f, 0) }, .5f)
        .AddColumn("reset", 16, m => IconButton.CreateSmall(Icon.Replace, m.ResetValue).ShowOnParentFocus(true).SetHoverText("Reset to default"));

    public TerraformerDef Def;
    internal virtual bool HasCellInitialization => false;
    static Terraformer() { }

    //protected static int GetRandom(int seed, int min, int max)
    //{
    //    var random = new Random(seed);
    //    var r = random.NextDouble();
    //    var val = min + (int)Math.Floor((max - min) * r);
    //    return val;
    //}

    //protected static int GetRandom(byte[] seedArray, int x, int y, int z, int min, int max)
    //{
    //    var seed = Generator.Perlin3D(x, y, z, 16, seedArray);
    //    var random = new Random(seed.GetHashCode());
    //    var r = random.NextDouble();
    //    var val = min + (int)Math.Floor((max - min) * r);
    //    return val;
    //}

    protected virtual void LoadExtra(SaveTag tag) { }

    protected virtual void ReadExtra(IDataReader r) { }

    protected virtual void SaveExtra(SaveTag tag) { }

    protected virtual void WriteExtra(IDataWriter w) { }

    internal virtual void Finally(MapGenerationContext context, Chunk chunk) { }

    public virtual void Generate(MapGenerationContext context, MapBase map) { }

    public virtual IEnumerable<TerraformerProperty> GetAdjustableParameters() { yield break; }

    public GroupBox GetUI()
    {
        var box = new GroupBox();
        var props = this.GetAdjustableParameters();
        GuiTable.ClearControls();
        GuiTable.AddItems(props);

        box.AddControlsVertically(GuiTable);
        return box;
    }
    public virtual void Initialize(MapGenerationContext context, Chunk chunk, int cell, double g) { }

    public virtual void PrepareContext(MapGenerationContext context) { }

    public virtual Terraformer SetWorld(WorldBase w) { return this; }

    public override string ToString()
    {
        return this.Def.LabelReadable;
    }

    #region ISaveable implementations
    public SaveTag Save(string name = "")
    {
        var tag = new SaveTag(SaveTag.Types.Compound, name);
        this.Def.Save(tag, "Def");
        this.SaveExtra(tag);
        return tag;
    }

    public ISaveable Load(SaveTag tag)
    {
        this.Def = tag.LoadDef<TerraformerDef>("Def");
        if (this.Def == null)
            throw new Exception();
        this.LoadExtra(tag);
        return this;
    }
    #endregion
    #region ISerializable implementations
    public void Write(IDataWriter w)
    {
        this.Def.Write(w);
        this.WriteExtra(w);
    }

    public ISerializable Read(IDataReader r)
    {
        this.Def = r.ReadDef<TerraformerDef>();
        this.ReadExtra(r);
        return this;
    }
    #endregion
}
