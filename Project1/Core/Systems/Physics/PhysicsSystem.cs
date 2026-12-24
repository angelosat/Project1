using Project1.Core.Entities;
using Project1.Framework;
using System;
using System.Collections.Generic;
using System.Text;

namespace Project1.Core.Systems.Physics;

[EnsureStaticCtorCall]
internal static class PhysicsSystem
{
    extension(Entity entity)
    {
        public bool AtRest => !entity.Physics.Enabled;
    }
}
