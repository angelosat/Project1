using Project1.Core.Systems.Encounters;
using Project1.Framework.Serialization;
using System;

namespace Project1.Core.World.Actions;


internal sealed record WorldActionData_EnterEncounter : WorldActionData
{

    internal required EncounterConfig Config;

    protected override void ReadInt(IDataReader r)
    {
        Config = (EncounterConfig)new EncounterConfig().Read(r);
    }

    protected override void WriteInt(IDataWriter w)
    {
        this.Config.Write(w);
    }

    internal override WorldActionDef Def => WorldActionDefOf.EnterEncounter;
}
