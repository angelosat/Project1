using Project1.Core.AI.MetaRoles.Adventurer;
using Project1.Core.AI.Thought;
using Project1.Core.Systems.Needs;
using Project1.Core.Towns.AI.Needs;
using Project1.Framework;

namespace Project1.Core.AI.MetaRoles;

[EnsureStaticCtorCall]
public static class RoleMetaDefOf
{
    public readonly static RoleMetaDef TownMember = new("TownMember", typeof(RoleTownMemberData), typeof(RoleWorker_TownMember), [NeedDefOf.Work], 
        [
        //typeof(ThoughtProcess_InCombat),
        typeof(ThoughtProcess_ItemEvaluatorTownMember)]); 

    public readonly static RoleMetaDef Adventurer = new("Adventurer", typeof(RoleAdventurerData), typeof(RoleWorker_Adventurer), [
        AdventurerNeedsDefOf.Adventuring],[
        //typeof(ThoughtProcess_InCombat),
        typeof(ThoughtProcess_ItemEvaluatorVisitor),
        //typeof(ThoughtProcess_TownSpellScorer),
        typeof(ThoughtProcess_Adventuring),
        typeof(ThoughtProcess_Quests),
        typeof(ThoughtProcess_UseTownScroll)]);

    public readonly static RoleMetaDef Npc = new("Npc", typeof(RoleNpcData), typeof(RoleWorker_Npc), [], [
        //typeof(ThoughtProcess_InCombat),
        typeof(ThoughtProcess_ItemEvaluatorVisitor)]);

    static RoleMetaDefOf()
    {
        Def.Register(typeof(RoleMetaDefOf));
    }
}
