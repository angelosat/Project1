using Project1.Core.Helpers;

namespace Project1.Core.Systems.Resources
{
    public abstract class MetricWorker
    {
        public virtual void Tick(MetricWrapper wrapper) { }
    }
}
