using Project1.Core.World.Combat;
using Project1.Framework;

namespace Project1.Core.World.Actions;

[EnsureStaticCtorCall]
static public class WorldActionDefOf
{
    static public readonly WorldActionDef Attack = new("Attacking",
                                                       workerType: typeof(WorldActionWorker_Attack),
                                                       duration: Ticks.FromSeconds(20));

    static public readonly WorldActionDef AvoidInjury = new("AvoidInjury", typeof(WorldActionWorker_AvoidInjury), duration: Ticks.FromMinutes(10));

    static public readonly WorldActionDef CastSpell = new("CastSpell",
                                             workerType: typeof(WorldActionWorker_CastSpell),
                                             duration: Ticks.FromMinutes(1));

    static public readonly WorldActionDef Combat = new("Combat",
                                                       workerType: typeof(WorldActionWorker_CombatEngage));

    static public readonly WorldActionDef EnterEncounter = new("EnterEncounter",
                                                   workerType: typeof(WorldActionWorker_EnterEncounter));

    static public readonly WorldActionDef LootTreasureNew = new("LootTreasureNew",
                                                                workerType: typeof(WorldActionWorker_LootTreasureNew),
                                                                duration: Ticks.FromMinutes(3));

    static public readonly WorldActionDef Consume = new("Consume",
                                                 workerType: typeof(WorldActionWorker_Consume),
                                                 duration: Ticks.FromMinutes(2));

    static public readonly WorldActionDef EnterPoI = new("EnterPoI",
                                                         workerType: typeof(WorldActionWorker_PoIEnter),
                                                         duration: Ticks.FromMinutes(5));

    static public readonly WorldActionDef Equip = new("Equip",
                                                      workerType: typeof(WorldActionWorker_Equip),
                                                      duration: Ticks.FromMinutes(1));

    static public readonly WorldActionDef ExitPoI = new("ExitPoI",
                                                         workerType: typeof(WorldActionWorker_PoIExit),
                                                         //dataType: typeof(WorldActionData_PoI),
                                                         duration: Ticks.FromMinutes(5));

    static public readonly WorldActionDef Explore = new("Exploring", typeof(WorldActionWorker_Exploration), duration: Ticks.FromMinutes(10));

    static public readonly WorldActionDef Flee = new("Flee",
                                                     workerType: typeof(WorldActionWorker_Flee),
                                                     duration: Ticks.FromMinutes(1));

    static public readonly WorldActionDef HarvestResource = new("HarvestResource",
                                                                workerType: typeof(WorldActionWorker_HarvestResource),
                                                                duration: Ticks.FromMinutes(5));

    static public readonly WorldActionDef Loot = new("Looting",
                                                     workerType: typeof(WorldActionWorker_Loot),
                                                     duration: Ticks.FromMinutes(1));

    static public readonly WorldActionDef LootTreasure = new("LootTreasure", typeof(WorldActionWorker_LootTreasure), duration: Ticks.FromMinutes(10));

    static public readonly WorldActionDef Rest = new("Resting", typeof(WorldActionWorker_Resting), duration: Ticks.FromMinutes(30));


    static WorldActionDefOf()
    {
        Def.Register(typeof(WorldActionDefOf));
    }
}
