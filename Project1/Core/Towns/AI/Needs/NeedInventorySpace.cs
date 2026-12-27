using Project1.Core.Entities.Actors;
using Project1.Core.Systems.Inventory;
using Project1.Core.Systems.Needs;

namespace Project1.Core.Towns.AI.Needs
{
    class NeedInventorySpace : NeedWorker 
    {
        protected override void TickExtra(NeedRuntime need)
        {
            var actor = (Actor)need.Owner;
            var inv = actor.Inventory;
            var p = inv.PercentageFull;
            need.Value = (int)(need.Max * (1 - p * p));
            //need.Value *= 100;
        }
    }
    //class NeedInventorySpace : Need
    //{
    //    public NeedInventorySpace(Actor parent) : base(parent)
    //    {
    //    }
    //    // TODO Move this to the def
    //    public override void Tick(GameObject actor)
    //    {
    //        //var actor = need.Parent;
    //        var inv = actor.Inventory;
    //        var p = inv.PercentageFull;
    //        this.Value = 1 - p * p;
    //        this.Value *= 100;
    //    }
    //}
}
