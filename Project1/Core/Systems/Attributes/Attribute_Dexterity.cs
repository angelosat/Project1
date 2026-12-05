using Project1.Core.Entities;

namespace Project1.Core.Systems.Attributes;

sealed class Attribute_Dexterity : AttributeWorker
{
    public override void Tick(Entity obj, AttributeRuntime attributeStat)
    {
    }

    //internal override float GetStatMod(StatDef stat, int level)
    //{
    //    if (stat == StatDefOf.MoveSpeed ||
    //        stat == StatDefOf.MeleeHitChance)
    //        return level;
    //    return 0f;
    //}
}
