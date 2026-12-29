using Project1.Core.Interactions;
using Project1.Core.Systems.Magic;

namespace Project1.Core.Towns.Services.Spells;

sealed class Interaction_Spell_Cast : InteractionWorker
{
    internal override IInteractionController Controller => InteractionControllers.Timed;
    internal override string GetLabel(Interaction i)
        => Spell(i.Context).LabelReadable;
    internal override bool HasSucceeded(Interaction i)
        => i.Progress.IsFinished;
    internal override void OnSuccess(Interaction i)
    {
        var spell = Spell(i.Context);
        i.Actor.Cast(spell, i.Target);
        i.Actor.Map!.Events.Post(new SpellCastEvent(i.Actor, i.Target, spell));
    }
    internal override void OnStart(Interaction i)
    {
        var spell = Spell(i.Context);
        i.Progress.SetMax((int)Ticks.FromSeconds(spell.CastTimeSeconds));
    }

    static SpellDef Spell(InteractionContext ctx) => ctx.Actor.CurrentPlan.Spell;
}
