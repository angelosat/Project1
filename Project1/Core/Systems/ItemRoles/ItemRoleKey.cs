using Project1.Core.Entities;
using Project1.Core.Entities.Actors;
using Project1.Core.Helpers;
using Project1.Framework.Serialization;

namespace Project1.Core.Systems.ItemRoles;

internal abstract record ItemRoleKey(ItemRoleDef RoleDef) : ISerializable//NewNew<ItemRoleKey>
{
    internal float GetSituationalScore(Actor actor, Entity item)
        => this.RoleDef.Worker.GetSituationalScore(actor, this, item);

    public ISerializable Read(IDataReader r)
    {
        return this;
    }

    public void Write(IDataWriter w)
    {
        w.Write(this.RoleDef);
        this.WriteInt(w);
    }
    protected abstract void WriteInt(IDataWriter w);
    public override string ToString()
        => $"{this.RoleDef.LabelReadable}";

    static internal ItemRoleKey Create(IDataReader r)
    {
        return r.ReadDef<ItemRoleDef>().Worker.CreateKey(r);
    }
}