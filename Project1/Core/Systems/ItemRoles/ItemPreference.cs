using Project1.Core.Entities;
using Project1.Core.Helpers;
using Project1.Framework;
using Project1.Framework.Serialization;
using System;

namespace Project1.Core.Systems.ItemRoles;

internal record struct ItemPrefNew(ItemRoleKey Key, EntityRefId ItemId, float InventoryScore) : ISerializable
{
    public ISerializable Read(IDataReader r)
    {
        this.Key = ItemRoleKey.Create(r);
        this.ItemId = r.ReadEntityRefId();
        this.InventoryScore = r.ReadSingle();
        return this;
    }

    public readonly void Write(IDataWriter w)
    {
        w.Write(this.Key);
        w.Write(this.ItemId);
        w.Write(this.InventoryScore);
    }
}

public record struct ItemPreference : ISaveable, ISaveableNewNew<ItemPreference>, IDictionarySyncable<ItemRoleDef, ItemPreference>
{
    internal ItemRoleDef Role;
    int _itemRefId;
    public EntityRefId ItemRefId
    {
        get => /*this.Item?.RefId ?? */this._itemRefId;
        private set { this._itemRefId = value; }
    }
    //public Entity Item;
    public int InventoryScore;

    public ItemPreference()
    {

    }
    internal ItemPreference(ItemRoleDef role)
    {
        this.Role = role;
    }

    public ItemPreference(ItemRoleDef role, EntityRefId itemId, int score) : this(role)
    {
        this.ItemRefId = itemId;
        this.InventoryScore = score;
    }

    internal ItemPreference(ItemRoleDef role, Entity item, int score) : this(role)
    {
        //this.Item = item;
        this.ItemRefId = item.RefId;
        this.InventoryScore = score;
    }
    internal void Update(Entity item, int score)
    {
        //this.Item = item;
        this.ItemRefId = item.RefId;

        this.InventoryScore = score;
    }
    public ItemPreference CopyFrom(ItemPreference source)
    {
        if (this.Role != source.Role)
            throw new Exception();
        //this.Item = source.Item;
        this.ItemRefId = source.ItemRefId;
        this.InventoryScore = source.InventoryScore;
        return this;
    }
    //public override string ToString()
    //{
    //    return $"{Role}" + (this.Item is not null ? $":{this.Item.DebugName}:{InventoryScore}" : "");
    //}

    public void Write(IDataWriter w)
    {
        w.Write(this.Role.ToString());
        w.Write(this.ItemRefId);
        w.Write(this.InventoryScore);
    }

    public ItemPreference Read(IDataReader r)
    {
        this.Role = r.ReadDef<ItemRoleDef>();// RegistryByName[r.ReadString()];
        this.ItemRefId = r.ReadInt32();
        this.InventoryScore = r.ReadInt32();
        return this;
    }

    public SaveTag Save(string name = "")
    {
        var tag = new SaveTag(SaveTag.Types.Compound, name);
        this.Role.ToString().Save(tag, "Role");
        //this.ItemRefId.Save(tag, "ItemRefId");
        tag.Save("ItemRefId", this.ItemRefId);
        this.InventoryScore.Save(tag, "Score");
        return tag;
    }

    public ISaveable Load(SaveTag tag)
    {
        //this.Role = RegistryByName[(string)tag["Role"].Value];
        this.Role = tag.LoadDef<ItemRoleDef>("Role");
        //this.ItemRefId = (int)tag["ItemRefId"].Value;
        this.ItemRefId = tag.LoadEntityRefId("ItemRefId");
        this.InventoryScore = (int)tag["Score"].Value;
        return this;
    }
    static public ItemPreference Create(SaveTag tag) => (ItemPreference)new ItemPreference().Load(tag);

    internal void Clear()
    {
        //this.Item = null;
        this.ItemRefId = EntityRefId.Null;// 0;
        this.InventoryScore = 0;
    }

    //internal void ResolveReferences(Actor actor)
    //{
    //    this.Item = actor.World.Get<Entity>(this.ItemRefId);
    //    this.Refresh(actor);
    //}

    //void Refresh(Actor actor)
    //{
    //    if (actor.Net is Client)
    //        return;
    //    this.InventoryScore = this.Role.Worker.GetInventoryScore(actor, this.Item, this.Role);
    //}

    public static ItemPreference Create(IDataReader r) => new ItemPreference().Read(r);
    //public void Set(Entity entity, int score)
    //{
    //    this.Item = entity;
    //    this.InventoryScore = score;
    //}

    public readonly ItemRoleDef Key => this.Role;
    //public bool ShouldCopy() => this.Item is not null;
    public bool ShouldCopy() => this.ItemRefId != EntityRefId.Null;
}
//}
