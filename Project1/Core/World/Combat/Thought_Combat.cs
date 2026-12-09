using Project1.Core.Entities.Actors;
using Project1.Core.Systems.Encounters;
using Project1.Core.Systems.Magic;
using Project1.Core.Systems.Thoughts;
using Project1.Core.World.Actions;
using System;

namespace Project1.Core.World.Combat;

sealed class Thought_CombatEnd : ThoughtSource<EncounterSetCombatEvent>
{
    internal override void Handle(EncounterSetCombatEvent e)
    {
        //if (e.Value)
        //    return;
        foreach(var actor in EncounterSystem.GetActors(e.World, e.EncounterId))
        {
            actor.AI.State.Log.Write(e.Value ? $"My combat started" : $"My combat finished");
        }
    }
}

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

        actor.AI.State.Log.Write(sourcetext  + damagetext);

        var targettext = $"[{actor.Name}] {result.Type} me";
        target.AI.State.Log.Write(targettext + damagetext);
    }
}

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

sealed class Thought_Flee : ThoughtSource<WorldCombatFleeEvent>
{
    internal override void Handle(WorldCombatFleeEvent e)
    {
        //foreach(var actor in WorldActionSystem.WhereTarget(e.Actor))
        foreach(var actor in EncounterSystem.GetCurrentEnemiesOf(e.Actor))
                actor.Log.Write(e.Success ? $"My target has fled" : $"My target attempted to flee but was unsuccessful");
        e.Actor.Log.Write(e.Success ? $"I have successfully fled" : $"My flee attempt was unsuccessful");
    }
}

sealed class Thought_KillingBlow : ThoughtSource<KillingBlowEvent>
{
    internal override void Handle(KillingBlowEvent e)
    {
        if(e.World.Resolve(e.SourceId) is Actor actor)
            actor.Log.Write($"I defeated [{e.World.ResolveOrNull<Actor>(e.TargetId)}] !");
    }
}

sealed class Thought_ResourceDeltaApplication : ThoughtSource<EffectResourceDeltaAppliedEvent>
{
    internal override void Handle(EffectResourceDeltaAppliedEvent e)
    {
        var world = e.World;

        if (e.Spell is not SpellDef spell)
            return;

        var source = world.ResolveOrNull<Actor>(e.SourceId);
        var target = world.Resolve<Actor>(e.TargetId);
        var dmgType = spell.School.DamageType;
        var delta = e.Delta;
        var udelta = Math.Abs(e.Delta);
        var spellLbl = spell.LabelReadable;
        var dmgLbl = dmgType.LabelReadable;

        if (source is not null)
        {
            var sourceText = $"My [{spellLbl}] {GetText(delta, e.ApplicationType)} [{target.Name}] {udelta} {dmgLbl}";
            source.AI.State.Log.Write(sourceText);

            //if(target.Biology.IsIncapacitated)
            //    source.AI.State.Log.Write($"I have incapacitated {target.Name}");
        }

        var targetText = $"[{spellLbl}] {GetText(delta, e.ApplicationType)} me {udelta} {dmgLbl}";
        if(source is not null)
            targetText = string.Join(' ',[$"[{ source.Name}]'s ", targetText]);
        target.AI.State.Log.Write(targetText);
        //if (target.Biology.IsIncapacitated)
        //{
        //    var incapText = $"I was incapacitated";
        //    if (source is not null)
        //        incapText = string.Join(' ', [incapText, $"by {source.Name}"]);
        //    target.AI.State.Log.Write(incapText);
        //}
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


