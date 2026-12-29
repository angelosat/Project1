using Project1.Core.AI;
using Project1.Core.AI.Behaviors;
using Project1.Core.AI.Planners;
using Project1.Core.Animations;
using Project1.Core.Interactions;
using Project1.Framework;
using Project1.Framework.Helpers;
using System;

namespace Project1.Core.Systems.Quests;

public class QuestDef(string name, Type runtimeType, Type resolverType) : Def(name)
{
    public readonly Type RuntimeType = runtimeType;
    public readonly QuestResolver Resolver = ActivatorSafe<QuestResolver>.CreateInstance(resolverType);
}
