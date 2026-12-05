using Project1.Core.Entities.Actors;
using Project1.Core.Helpers;
using Project1.Core.Simulation;
using Project1.Core.Systems.Magic;
using Project1.Core.World.Actions;
using Project1.Framework.Serialization;
using System;

namespace Project1.Core.World.Combat;

//internal sealed record WorldActionData_CastSpell(Actor Actor) : WorldActionData(Actor)
internal sealed record WorldActionData_CastSpell : WorldActionData
{
    internal override WorldActionDef Def => WorldActionDefOf.CastSpell;

    internal required EntityRefId TargetId;

    internal required SpellDef SpellDef;

    protected override void ReadInt(IDataReader r)
    {
        this.TargetId = r.ReadEntityRefId();
        this.SpellDef = r.ReadDef<SpellDef>();
    }

    protected override void WriteInt(IDataWriter w)
    => w.Write(this.TargetId)
        .Write(this.SpellDef);
}

internal sealed class WorldActionWorker_CastSpell : WorldActionWorker
{
    internal override Type DataType => typeof(WorldActionData_CastSpell);

    static WorldActionData_CastSpell Typed(WorldActionData actionData) => (WorldActionData_CastSpell)actionData;

    internal override void Resolve(Actor actor, WorldActionData data)
    {
        var typed = (WorldActionData_CastSpell)data;
        var spell = typed.SpellDef;
        actor.World.Events.Post(new ActorCastSpellEvent((StaticWorld)actor.World, actor.RefId, typed.TargetId, spell));
    }

    internal override string GetStatusText(WorldActionRuntime runtime)
        => $"Casting: {Typed(runtime.Data).SpellDef.LabelReadable}";

    public static (WorldActionDef def, WorldActionData data) Create(Actor actor, Actor target, SpellDef spell)
        => (WorldActionDefOf.CastSpell, new WorldActionData_CastSpell//(actor)
        {
            TargetId = target.RefId,
            SpellDef = spell
        });

    internal static void Begin(Actor actor, Actor other, SpellDef spell)
    {
        var data = new WorldActionData_CastSpell
        {
            TargetId = other.RefId,
            SpellDef = spell
        };
        //(actor.World as StaticWorld).Actions.Begin(actor, data);
        WorldActionSystem.Begin(actor, data);
    }
}
