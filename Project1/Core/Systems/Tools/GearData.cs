using System;
using System.Collections.Generic;
using System.Text;

namespace Project1.Core.Systems.Tools;

internal abstract class GearData
{
}

internal sealed class GearData_Weapon : GearData
{
    internal int Damage;
    internal int Variance;
    internal float Speed;
}

internal class GearData_Apparel : GearData
{
    internal int Protection;
}

internal sealed class GearData_Footwear : GearData_Apparel
{
    internal float Speed;
}
