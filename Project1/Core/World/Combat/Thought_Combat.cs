using Project1.Core.Entities.Actors;
using Project1.Core.Systems;
using Project1.Core.Systems.Thoughts;

namespace Project1.Core.World.Combat;

sealed class Thought_Combat : ThoughtSource<WorldMeleeAttackEvent>
{
    internal override void Handle(WorldMeleeAttackEvent e)
    {
        var world = e.World;
        var actor = world.Resolve<Actor>(e.AttackerId);
        //var combat = world.Combat.Get(actorId);
        var target = world.Resolve<Actor>(e.TargetId);// combat.GetOther(actor);
        var result = e.Result;
        var sourcetext = $"{result.Type} [{target.Name}]";
        string damagetext =
            result.Damage.Value > 0
            ? $" for {result.Damage.Value} {result.Damage.Type.LabelReadable} damage"
            : string.Empty;

        actor.AI.State.Log.Write(sourcetext + damagetext);

        var targettext = $"[{actor.Name}] {result.Type} me";
        target.AI.State.Log.Write(targettext + damagetext);
    }
}

sealed class Thought_Loot : ThoughtSource<ActorLootedItemEvent>
{
    internal override void Handle(ActorLootedItemEvent e)
    {
        var actor = e.World.Resolve<Actor>(e.ActorId);
        var item = e.World.Resolve(e.ItemId);
        actor.AI.State.Log.Write($"Looted [{item.Name}]");
    }
}
