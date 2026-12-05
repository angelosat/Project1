using Project1.Core.Animations;
using Project1.Core.Entities;
using Project1.Core.Entities.Stats;
using Project1.Core.Graphics;
using Project1.Core.Legacy;
using Project1.Core.Legacy.Storage.New;
using Project1.Core.Systems.Gear;
using Project1.Core.Systems.Skills;
using System.Collections.Generic;

#nullable enable

namespace Project1.Core.Systems.Tools;

public class GearProfileDef(string name, GearRoleDef role) : Def(name), IItemDefVariator
{
    public GearRoleDef Role = role;
    public ToolUseDef? ToolUse;
    public ToolUseDef[] ToolUses = [];
    public Dictionary<ToolUseDef, float> ToolUsesModifiers = [];
    public DamageDef? Damage;
    public float? ArmorModifier;
    public Sprite? SpriteHandle, SpriteHead;
    public readonly Dictionary<BoneDef, Sprite> BoneSprites = [];
    public BoneMaterialSet? BoneMaterials;
    public SkillDef? WeaponSkill;
    public string? Description;
    public BoneDef? ExampleBone;

    public float? BaseSpeed;
   
    public StorageFilterNewNew GetFilter()
    {
        return new(this.LabelReadable, ItemDefOf.Gear, this);
    }
}
