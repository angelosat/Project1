using Project1.Core.Entities.Actors;
using Project1.Framework;

namespace Project1.Core.Systems.Skills;

[EnsureStaticCtorCall]
internal static class SkillsSystem
{
    extension(Actor actor)
    {
        public int this[SkillDef skill] => actor.Skills.GetLevel(skill);
    }
}
