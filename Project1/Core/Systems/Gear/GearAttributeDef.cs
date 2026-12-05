using Project1.Core.Animations;
using Project1.Core.Entities;
using Project1.Core.Systems.Materials;
using Project1.Core.Systems.Quality;
using Project1.Core.Systems.Tools;
using Project1.Framework;
using System;
using System.Collections.Generic;
using System.Security.Principal;

namespace Project1.Core.Systems.Gear;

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

[EnsureStaticCtorCall]
public static class GearAttributeDefOf
{
    public static readonly GearAttributeDef Damage = new("Damage", typeof(GearAttributeWorker_Damage));
    public static readonly GearAttributeDef Armor = new("Armor", typeof(GearAttributeWorker_Armor));
    public static readonly GearAttributeDef Speed = new("Speed", typeof(GearAttributeWorker_Speed));
    public static readonly GearAttributeDef MoveSpeed = new("MoveSpeed", typeof(GearAttributeWorker_MoveSpeed));

    static GearAttributeDefOf()
    {
        Def.Register(typeof(GearAttributeDefOf));
    }
}

internal abstract class GearAttributeWorker
{
    internal abstract float Resolve(Entity item);
}

internal sealed class GearAttributeWorker_Armor : GearAttributeWorker
{
    internal override float Resolve(Entity item)
    {
        var bodyMaterial = item.Body.Material;
        var density = bodyMaterial.Density;
        return density;
    }
}

internal sealed class GearAttributeWorker_Damage : GearAttributeWorker
{
    internal override float Resolve(Entity item)
    {
        var material = item.GetMaterial(BoneDefOf.ToolHead);
        if (material is null)
            return 1; // is it ever possible for this to be null?
        return material.Density * item.QualityComp.Tier.Multiplier;
    }
}

internal sealed class GearAttributeWorker_Speed : GearAttributeWorker
{
    internal override float Resolve(Entity item)
    {
        var tool = item;
        var material = tool?.GetMaterial(BoneDefOf.ToolHandle);
        if (material is null)
            return 1;
        //var aa = 20f; // what is this?
        //var density = Math.Max(aa, material.Density); // in case for some reason the material is air
        //                                              //var total = density / 100f; // density should add ticks between each tool hit (NOT POSSIBLE THE WAY I HAVE ANIMATIONS SET UP)
        //var total = aa / density;

        var baseline = (float)MaterialDefOf.LightWood.Density;
        var baseSpeed = (item.Profile as GearProfileDef).BaseSpeed.Value;
        var matModifier = 1 + .2f * material.Density / baseline;
        var total = baseSpeed * matModifier;
        total /= item.QualityComp.Tier.Multiplier;
        return total;
        //return MathF.Round(total, MidpointRounding.AwayFromZero);
    }
}

internal sealed class GearAttributeWorker_MoveSpeed : GearAttributeWorker
{
    const float
       DensityMultiplier = .1f,
       DensityReference = 20f,
       DexterityMultiplier = .01f;

    internal override float Resolve(Entity item)
    {
        var material = item.PrimaryMaterial;
        var densityMod = 1 + DensityMultiplier * (1 - material.Density / DensityReference);
        var craftsmanshipBonus = item.ToolComponent.Craftsmanship.Tier;
        var final = densityMod + craftsmanshipBonus;
        return final;
    }
}

internal sealed class GearAttributeRuntime(GearAttributeDef def)
{
    internal readonly GearAttributeDef Def = def;

    bool Dirty = true;

    float Value;

    internal float GetResolved(Entity item)
    {
        if(this.Dirty)
        {
            this.Value = this.Def.Worker.Resolve(item);
            this.Dirty = false;
        }
        return this.Value;
    }
}
