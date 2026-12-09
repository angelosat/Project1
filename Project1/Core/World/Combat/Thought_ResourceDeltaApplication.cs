using Project1.Core.Entities.Actors;
using Project1.Core.Systems.Magic;
using Project1.Core.Systems.Thoughts;
using System;

namespace Project1.Core.World.Combat;

sealed class Thought_ResourceDeltaApplication : ThoughtSource<EffectResourceDeltaAppliedEvent>
{

    static string GetText(float delta, EffectApplicationType effectApplicationType)
    {
        if (delta < 0)
            return effectApplicationType switch
            {
                EffectApplicationType.Direct => "hit",
                EffectApplicationType.Periodic => "damaged",
                _ => throw new NotImplementedException()
            };
        return "healed";
    }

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
        if (source is not null)
            targetText = string.Join(' ', [$"[{source.Name}]'s ", targetText]);
        target.AI.State.Log.Write(targetText);
        //if (target.Biology.IsIncapacitated)
        //{
        //    var incapText = $"I was incapacitated";
        //    if (source is not null)
        //        incapText = string.Join(' ', [incapText, $"by {source.Name}"]);
        //    target.AI.State.Log.Write(incapText);
        //}
    }
}
