using Project1.Core.Animations;
using Project1.Core.Entities;
using Project1.Core.Systems.Quality;
using System;
using System.Collections.Generic;

namespace Project1.Core.Gear;

public sealed class GearAttributeDef(string name, Type workerType) : Def(name)
{
    readonly Type WorkerType = workerType;

    internal GearAttributeWorker Worker => field ??= (GearAttributeWorker)Activator.CreateInstance(this.WorkerType);

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (var error in base.ConfigErrors())
            yield return error;

        if (!typeof(GearAttributeWorker).IsAssignableFrom(this.WorkerType))
            yield return $"{this.WorkerType} is not a {nameof(GearAttributeWorker)}";
    }
}

public static class GearAttributeDefOf
{
    public static readonly GearAttributeDef Damage = new("Damage", typeof(GearAttributeWorker_Damage));
    public static readonly GearAttributeDef Armor = new("Armor", typeof(GearAttributeWorker_Armor));

    static GearAttributeDefOf()
    {
        Def.Register(typeof(GearAttributeDefOf));
    }
}

internal abstract class GearAttributeWorker
{
    internal abstract int Resolve(Entity item);
}

internal sealed class GearAttributeWorker_Armor : GearAttributeWorker
{
    internal override int Resolve(Entity item)
    {
        var bodyMaterial = item.Body.Material;
        var density = bodyMaterial.Density;
        return density;
    }
}

internal sealed class GearAttributeWorker_Damage : GearAttributeWorker
{
    internal override int Resolve(Entity item)
    {
        var material = item.GetMaterial(BoneDefOf.ToolHead);
        if (material is null)
            return 1; // is it ever possible for this to be null?
        return (int)(material.Density * item.QualityComp.Tier.Multiplier);
    }
}

internal sealed class GearAttributeRuntime(GearAttributeDef def)
{
    internal readonly GearAttributeDef Def = def;

    bool Dirty = true;

    int Value;

    internal int GetResolved(Entity item)
    {
        if(this.Dirty)
        {
            this.Value = this.Def.Worker.Resolve(item);
            this.Dirty = false;
        }
        return this.Value;
    }
}
