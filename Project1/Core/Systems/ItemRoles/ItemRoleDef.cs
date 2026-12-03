using System;

namespace Project1.Core.Systems.ItemRoles;

public sealed class ItemRoleDef(string name, Type workerType) : Def(name)
{
    public Type WorkerType = workerType;

    internal ItemRoleWorker Worker => field ??= (ItemRoleWorker)Activator.CreateInstance(this.WorkerType);
}
