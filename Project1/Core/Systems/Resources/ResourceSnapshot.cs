namespace Project1.Core.Systems.Resources;

public readonly record struct ResourceSnapshot(ResourceDef Def, float Value, float Max)
{
    public float Percentage => this.Value / this.Max;
}
