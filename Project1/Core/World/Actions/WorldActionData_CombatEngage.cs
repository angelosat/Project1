using Project1.Core.Helpers;
using Project1.Framework.Serialization;
using System;

namespace Project1.Core.World.Actions;

internal sealed record WorldActionData_CombatEngage : WorldActionData
{

    internal required EntityRefId TargetId;

    protected override void ReadInt(IDataReader r)
    {
        TargetId = r.ReadEntityRefId();
    }

    protected override void WriteInt(IDataWriter w)
    {
        w.Write(TargetId);
    }

    internal override WorldActionDef Def => WorldActionDefOf.Combat;
}
