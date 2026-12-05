using Project1.Core.Helpers;
using Project1.Framework.Serialization;
using System.Security.Cryptography.X509Certificates;

namespace Project1.Core.World.Actions;

//internal abstract record WorldActionData(Actor Actor) : ISerializable
internal abstract record WorldActionData : ISerializable
{
    internal abstract WorldActionDef Def { get; }

    //internal FrontierRuntime Frontier => field ??= this.Actor.Frontier;

    //internal StaticWorld World => field ??= (StaticWorld)this.Actor.World;

    //internal void Resolve()
    //    => this.Def.Worker.Resolve(TODO, this);

    internal static WorldActionData Create(IDataReader r)
    {
        var def = r.ReadDef<WorldActionDef>();
        var data = WorldActionSystem.CreateData(def);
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
        this.WriteInt(w);
    }
    protected virtual void WriteInt(IDataWriter w) { }
}

//internal record WorldActionData_Default(Actor Actor, WorldActionDef ActionDef) : WorldActionData(Actor)
internal record WorldActionData_Default(WorldActionDef ActionDef) : WorldActionData
{
    internal override WorldActionDef Def => this.ActionDef;
}
