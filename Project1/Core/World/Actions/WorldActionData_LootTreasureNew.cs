using System;

namespace Project1.Core.World.Actions;

internal sealed record WorldActionData_LootTreasureNew : WorldActionData
{
    internal override WorldActionDef Def => WorldActionDefOf.LootTreasureNew;
}
