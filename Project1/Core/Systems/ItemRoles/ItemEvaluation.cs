using System;
using System.Linq;

namespace Project1.Core.Systems.ItemRoles;


internal record struct ItemEvalNew(EntityRefId Item, (ItemRoleKey Key, float Score)[] Roles)
{
    public readonly float MaxScore => Roles.Length > 0 ? Roles.Max(r => r.Score) : 0;
    public readonly float SumScore => Roles.Length > 0 ? Roles.Sum(r => r.Score) : 0;
}

[Obsolete]
public record struct ItemEvaluation(EntityRefId Item, (ItemRoleDef Role, int Score)[] Roles)
{
    public readonly int MaxScore => Roles.Length > 0 ? Roles.Max(r => r.Score) : 0;
    public readonly int SumScore => Roles.Length > 0 ? Roles.Sum(r => r.Score) : 0;
}
