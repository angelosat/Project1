using Project1.Core.Entities.Actors;
using Project1.Core.Events;
using Project1.Core.Helpers;
using Project1.Core.Simulation;
using Project1.Core.Systems.Thoughts;
using Project1.Core.UI;
using Project1.Framework;
using Project1.Framework.Serialization;

namespace Project1.Core.Systems.Skills;

sealed class Thought_SkillUp : ThoughtSource<ActorSkillUpEvent>
{
    internal override void Handle(ActorSkillUpEvent e)
    {
        var actor = e.World.Resolve<Actor>(e.ActorId);
        actor.AI.State.Log.Write($"+{e.Xp} {e.Skill.LabelReadable}");
    }
}

[EnsureStaticCtorCall]
internal static class SkillSystem
{
    static SkillSystem()
    {
        Registry.RegisterActorTab("Skills", typeof(Skills_Gui));
        Registry.WorldRegister<ActorSkillUpEvent>(OnActorSkillUp);
    }

    static void OnActorSkillUp(ActorSkillUpEvent e)
    {
        var world = e.World;
        var actor = world.Resolve<Actor>(e.ActorId);
        var skill = e.Skill;
        var xp = e.Xp;
        var result = actor.Skills.ApplyXpInt(skill, xp);
        if (result == SkillRuntime.SkillXpAwardResult.LevelUp)
            actor.World.Events.Post(new SkillLevelUpEvent(actor, skill));
    }

    internal static void SkillUp(Actor actor, SkillDef skill, int xp)
        => actor.World.Events.Post(new ActorSkillUpEvent((StaticWorld)actor.World, actor.RefId, skill, xp));

    extension(Actor actor)
    {
        public int this[SkillDef skill] => actor.Skills.GetLevel(skill);
    }
}

[NetworkReplicate]
internal record struct ActorSkillUpEvent(StaticWorld World, EntityRefId ActorId, SkillDef Skill, int Xp)
    : IWorldEvent, ISerializableNewNew<ActorSkillUpEvent>
{
    #region ISerializableNewNew implementations
    public static ActorSkillUpEvent Create(IDataReader r)
        => new ActorSkillUpEvent()
        {
            ActorId = r.ReadEntityRefId(),
            Skill = r.ReadDef<SkillDef>(),
            Xp = r.ReadInt32()
        };

    public readonly IDataWriter Write(IDataWriter w)
        => w.Write(this.ActorId)
            .Write(this.Skill)
            .Write(this.Xp);
    #endregion
}
