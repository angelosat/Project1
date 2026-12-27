using Project1.Core.Entities;
using Project1.Core.Entities.Actors;
using Project1.Core.Helpers;
using Project1.Framework;
using Project1.Framework.Helpers;
using Project1.Framework.Serialization;
using Project1.Framework.UI;
using System.Collections.Generic;
using System.Linq;

namespace Project1.Core.Systems.Attributes;

class AttributesComp : EntityComp<AttributesComp.Spec>, IGuiNew
{
    public override EntityCompDef CompDef => EntityCompDefOf.Attributes;

    public override string Name { get; } = "Attributes";

    public Dictionary<AttributeDef, AttributeRuntime> Attributes = [];

    public AttributeRuntime this[AttributeDef def] => this.GetAttribute(def);

    public AttributesComp() { }

    internal override void CopyFrom(EntityComp source)
    {
        var atts = ((AttributesComp)source).Attributes.Values;
        this.Attributes.Clear();
        foreach (var a in atts)
            this.Attributes.Add(a.AttributeDef, new AttributeRuntime(a.AttributeDef, (int)a.Progress.Value));
        this.Randomize();
    }

    public void Add(AttributeDef def)
    {
        this.Attributes.Add(def, new AttributeRuntime(def));
    }

    void AddNull(AttributeDef def)
    {
        this.Attributes.Add(def, null);
    }

    public override void Tick()
    {
        foreach (var a in this.Attributes.Values)
            a.Update(this.Owner as Actor);
    }

    public AttributeRuntime GetAttribute(AttributeDef def)
        => this.Attributes[def];

    public int Get(AttributeDef def)
        => this.Attributes[def].Level;

    public int GetLevel(AttributeDef def)   
        => this.Attributes[def].Level;

    public Control CreateControl()
    {
        var list = new ListBoxNoScroll();
        list.AddItems(this.Attributes.Values);
        return list;
    }

    TableScrollableCompact<AttributeRuntime> GUITableAttributes = new TableScrollableCompact<AttributeRuntime>()
            .AddColumn("name", "", 64, a => new Label(a.AttributeDef.LabelReadable)
            {
                TooltipTargetFunc = () => a
                //TooltipFunc = (t) =>
                //{
                //    t.AddControlsBottomLeft(
                //        new Label(a.AttributeDef.Description),
                //        a.GetProgressControl());
                //}
            })
            .AddColumn("value", "", (int) UIManager.Font.MeasureString("###").X, a => new Label(() => a.Level.ToString()));

    public override GroupBox GetGUI()
    {
        GUITableAttributes.ClearItems();
        GUITableAttributes.AddItems(this.Attributes.Values);
        return GUITableAttributes;
    }

    internal override void GetInterface(GameObject gameObject, Control box)
    {
        GUITableAttributes.ClearItems();
        GUITableAttributes.AddItems(this.Attributes.Values);
        box.AddControlsBottomLeft(GUITableAttributes);
    }
    
    internal Control GetCreationGui()
    {
        var table = new TableScrollableCompact<AttributeRuntime>()
           .AddColumn(null, "name", 80, s => new Label(s.AttributeDef.LabelReadable), 0)
           .AddColumn(null, "value", 16, s => new Label() { TextFunc = () => s.Level.ToString() }, 0);

        table.AddItems(this.Attributes.Values);
        return table;
    }

    static readonly ListBoxNoScroll GuiList = new();

    public Control GetGui()
    {
        GuiList.Clear();
        GuiList.AddItems(this.Attributes.Values);
        GuiList.Validate(true);
        return GuiList;
    }

    public AttributesComp Randomize()
    {
        var range = 20;
        var average = range / 2;
        var snapshot = this.Attributes.Values.ToList();
        var values = RandomHelperAI.NextNormalsBalanced(snapshot.Count);
        for (int i = 0; i < snapshot.Count; i++)
        {
            var item = snapshot[i];
            item.Level = (int)(average * (1 + values[i]));
        }
        return this;
    }

    internal override void SaveExtra(SaveTag tag)
    {
        tag.SaveDefWrappers("Attributes", this.Attributes);
    }

    internal override void LoadExtra(SaveTag tag)
    {
        foreach (var attDef in (this.Owner.Profile as ActorDnaDef).Attributes)
            this.AddNull(attDef);
        var saved = tag.LoadDefWrappers<AttributeDef, AttributeRuntime>("Attributes");
        foreach (var s in saved)
            if (this.Attributes.ContainsKey(s.Key))
                this.Attributes[s.Key] = s.Value;
        foreach (var def in this.Attributes.Keys)
            if (this.Attributes[def] is null)
                this.Attributes[def] = new(def);
    }

    public override void Write(IDataWriter w)
    {
        w.WriteValues(this.Attributes);
    }

    public override void Read(IDataReader r)
    {
        r.ReadDefWrappers(this.Attributes);
    }

    internal void ApplyDelta(AttributeDef def, float energyConsumption)
    {
        this.GetAttribute(def).Award(this.Owner as Actor, energyConsumption);
    }
    internal void SetValue(AttributeDef def, float value)
    {
        this.GetAttribute(def).SetValue(value);
    }

    public new class Spec : Spec<AttributesComp>
    {
        public AttributeDef[] Items;
        public Spec(params AttributeDef[] defs)
        {
            this.Items = defs;
        }
        protected override void ApplyDefaultsTo(AttributesComp comp)
        {
            if (this.Items != null)
            {
                foreach (var a in this.Items)
                    comp.Add(a);
            }
        }
    }
}
