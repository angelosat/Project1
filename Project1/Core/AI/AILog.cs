using Project1.Core.Entities.Actors;
using Project1.Core.Simulation;
using System;
using System.Collections.ObjectModel;

namespace Project1.Core.AI;

public sealed class AILog
{
    const int Capacity = 64;
    public readonly ObservableCollection<Entry> Inner = [];
    private readonly Actor Owner;

    public AILog(Actor owner)
    {
        this.Owner = owner;
    }
  
    public Entry Write(string text)
    {
        var entry = new Entry(this.Owner.World.CurrentTick, DateTime.Now, text);
        this.Inner.Add(entry);
        if (this.Inner.Count > Capacity)
            this.Inner.RemoveAt(0);
        this.Owner.World?.Events.Post(new AILogEntryEvent(this.Owner, text));
        return entry;
    }
 
    public readonly record struct Entry(SimulationTick SimulationTimeStamp, DateTime RealTimeStamp, string Text)
    {
        public override string ToString()
            => this.RealTimeStamp.ToString("HH:mm:ss") + ": " + this.Text;
    }
}
