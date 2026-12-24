using Microsoft.Xna.Framework;
using Project1.Core.Entities;
using Project1.Core.Systems.Gear;
using Project1.Core.Systems.Resources;
using Project1.Framework.Serialization;
using Project1.Framework.UI;
using System.Collections.Generic;

namespace Project1.Core.Systems.Equipment;

class EquipmentComp : EntityComp
{
    internal int Armor;
    public ResourceRuntime Durability;
    public GearSlotDef Type;

    public EquipmentComp()
    {
        this.Type = null;
        this.Durability = new ResourceRuntime(ResourceDefOf.Durability);
    }

    public override EntityCompDef CompDef => EntityCompDefOf.Equip;
    public override string Name { get; } = "Equippable";

    public EquipmentComp Initialize(GearSlotDef slot)
    {
        this.Type = slot;
        return this;
    }
    public override void OnTooltipCreated(Control tooltip)
    {
        tooltip.AddControls(new Label(this.Durability.ToString())
        {
            Location = tooltip.BottomLeft,
            Font = UIManager.FontBold,
            TextColorFunc = () =>
            {
                if (this.Durability.Percentage > 0.5)
                    return Color.Lerp(Color.Yellow, Color.Lime, (this.Durability.Percentage - 0.5f) * 2);
                else
                    return Color.Lerp(Color.Red, Color.Yellow, this.Durability.Percentage * 2);
            }
        });
    }
    public override void Read(IDataReader r)
    {
        this.Armor = r.ReadInt32();
    }
    public override void Write(IDataWriter w)
    {
        w.Write(this.Armor);
    }

    internal override IEnumerable<Control> GetTooltipControls()
    {
        yield return new LabelNew(() => $"Armor: {this.Armor}");
    }
    internal override void Validate()
    {
        EquipmentSystem.Validate(this);
    }
}
