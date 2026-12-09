using Project1.Core.Events;
using Project1.Core.Simulation;

namespace Project1.Core.Systems.Magic;

public record struct EffectResourceDeltaAppliedEvent(StaticWorld World,
                                                     EntityRefId SourceId,
                                                     EntityRefId TargetId,
                                                     float Delta,
                                                     SpellDef? Spell,
                                                     EffectApplicationType ApplicationType) : IWorldEvent;
