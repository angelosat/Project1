using Project1.Core.Entities.Actors;
using Project1.Core.Systems.Magic;
using Project1.Core.Systems.Thoughts;

namespace Project1.Core.World.Combat;

sealed class Thought_Combat : ThoughtSource<WorldCombatAttackEvent>
{
    internal override void Handle(WorldCombatAttackEvent e)
    {
        var world = e.World;
        var actorId = e.AttackerId;
        var actor = world.Resolve<Actor>(actorId);
        var combat = world.Combat.Get(actorId);
        var result = e.Result;
        var text = $"{result.Type} [{combat.GetOther(actor).Name}]";
        if (result.Damage.Value > 0)
            text += $" for {result.Damage.Value} {result.Damage.Type.LabelReadable} damage";
        actor.AI.State.Log.Write(text);
    }
}

sealed class Thought_ResourceDeltaApplication : ThoughtSource<ResourceDeltaApplicationEvent>
{
    internal override void Handle(ResourceDeltaApplicationEvent e)
    {
        var world = e.World;
        if (e.Spell is not SpellDef spell)
            return;
        var caster = world.Resolve<Actor>(e.Source);
        var target = world.Resolve<Actor>(e.Target);
        var casterText = $"My [{spell}] {GetText(e.Delta, e.ApplicationType)} [{target.Name}] {e.Delta} {spell.School.DamageType}";
        var targetText = $"[{caster.Name}]'s [{spell}] {GetText(e.Delta, e.ApplicationType)} me {e.Delta} {spell.School.DamageType}";
        caster.AI.State.Log.Write(casterText);
        target.AI.State.Log.Write(targetText);
    }

    static string GetText(float delta, EffectApplicationType effectApplicationType)
    {
        if (delta < 0)
            return effectApplicationType switch
            {
                EffectApplicationType.Direct => "hit",
                EffectApplicationType.Periodic => "damaged",
                _ => throw new System.NotImplementedException()
            };
        return "healed";  
    }
}
