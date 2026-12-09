using Project1.Core.Systems.Thoughts;

namespace Project1.Core.World.Combat;

sealed class Thought_CombatSpell : ThoughtSource<WorldSpellAttackEvent>
{
    internal override void Handle(WorldSpellAttackEvent e)
    {
        var world = e.World;
        var result = e.Result;
        if (result == AttackResultTypes.Hit)
            return;
        //var actor = world.Resolve<Actor>(e.AttackerId);
        //var target = world.Resolve<Actor>(e.TargetId);
        //var text = $"{result.Type} [{combat.GetOther(actor).Name}]";
        //if (result.Damage.Value > 0)
        //    text += $" for {result.Damage.Value} {result.Damage.Type.LabelReadable} damage";
        //actor.AI.State.Log.Write(text);
    }
}
