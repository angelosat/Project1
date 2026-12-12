using Project1.Core.Systems.Needs;

namespace Project1.Core.Towns.AI.Needs
{
    public class NeedAdventure : NeedWorker
    {
        protected override void TickExtra(NeedRuntime need)
        {

            //need.Value -= (need.Owner.World.CurrentTick - (need.Owner as Actor).AI.Meta.LastMapTransitionTick) / 100;
        }
    }
}
