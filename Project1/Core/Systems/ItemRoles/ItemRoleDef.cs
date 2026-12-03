using System;

namespace Project1.Core.Systems.ItemRoles;

public sealed class ItemRoleDef : Def
{
    public ItemRoleDef()
    {
        
    }
    public ItemRoleDef(string name, Type workerType) : base(name)
    {
        this.WorkerType = workerType;
        this.Worker = (ItemRoleWorker)Activator.CreateInstance(this.WorkerType);
    }
    public Type WorkerType;
    //public ItemRoleWorker WorkerNew => field ??= (ItemRoleWorker)Activator.CreateInstance(this.WorkerType);
    internal ItemRoleWorker Worker;
    internal readonly ItemRoleContextDef Context;
    public ItemRoleDef(string name, ItemRoleContextDef context)
        : base(name)
    {
        Context = context;
    }
}
