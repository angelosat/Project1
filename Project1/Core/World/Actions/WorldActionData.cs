using Project1.Core.Helpers;
using Project1.Framework.Serialization;

namespace Project1.Core.World.Actions;

internal interface IEntityTargetedWorldActionData
{
    EntityRefId TargetId { get; }
}

internal abstract record WorldActionTarget;

internal record WorldActionTarget_Entity(EntityRefId EntityId) : WorldActionTarget
{

}

internal abstract record WorldActionData : ISerializable
{
    internal abstract WorldActionDef Def { get; }

    internal WorldActionTarget Target { get; }
    //internal EntityRefId TargetEntity;

    internal static WorldActionData Create(IDataReader r)
    {
        var def = r.ReadDef<WorldActionDef>();
        var target = r.ReadEntityRefId();
        var data = WorldActionSystem.CreateData(def);
        //data.TargetEntity = target;
        data.Read(r);
        return data;
    }

    public ISerializable Read(IDataReader r)
    {
        this.ReadInt(r);
        return this;
    }

    protected virtual void ReadInt(IDataReader r) { }

    public void Write(IDataWriter w)
    {
        w.Write(this.Def);
        //w.Write(this.TargetEntity);
        this.WriteInt(w);
    }
    protected virtual void WriteInt(IDataWriter w) { }
}

internal record WorldActionData_Default(WorldActionDef ActionDef) : WorldActionData
{
    internal override WorldActionDef Def => this.ActionDef;
}
