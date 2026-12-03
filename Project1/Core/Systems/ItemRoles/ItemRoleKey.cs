using Project1.Core.Helpers;
using Project1.Framework.Serialization;

namespace Project1.Core.Systems.ItemRoles;

internal abstract record ItemRoleKey(ItemRoleDef RoleDef) : ISerializable//NewNew<ItemRoleKey>
{
    ////public abstract ISerializable Read(IDataReader r);

    ////public abstract void Write(IDataWriter w);
    //public static ItemRoleKey Create(IDataReader r);

    //public abstract IDataWriter Write(IDataWriter w);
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
}