using System;
using System.Collections.Generic;
using System.Linq;

namespace Project1.Framework.Helpers;

public sealed class MyPriorityQueue<P, V>
{
    int count;
    private readonly SortedDictionary<P, Queue<V>> list = new();
    public int Count => this.count;
   
    public bool IsEmpty
    {
        get { return list.Count == 0; }
    }

    public bool Any(Func<V, bool> predicate)
    {
        foreach (var queue in list.Values)
            if (queue.Any(predicate))
                return true;
        return false;
    }
    public void Clear()
    {
        this.list.Clear();
        this.count = 0;
    }
    public bool Contains(V item)
    {
        foreach (var queue in list.Values)
            if (queue.Contains(item))
                return true;
        return false;
    }
    public V Dequeue()
    {
        // will throw if there isn’t any first element!
        var pair = list.First();
        var v = pair.Value.Dequeue();
        if (pair.Value.Count == 0) // nothing left of the top priority.
            list.Remove(pair.Key);
        count--;
        return v;
    }
    public void Enqueue(P priority, V value)
    {
        if (!list.TryGetValue(priority, out var q))
        {
            q = new Queue<V>();
            list.Add(priority, q);
        }
        q.Enqueue(value);
        count++;
    }
    public V Peek()
    {
        var pair = list.First();
        var v = pair.Value.Peek();
        return v;
    }
    public bool Remove(V item)
    {
        P priority = default;
        bool found = false;

        foreach (var pair in this.list)
        {
            var queue = pair.Value;
            int queueCount = queue.Count;

            for (int i = 0; i < queueCount; i++)
            {
                var value = queue.Dequeue();

                if (!found && EqualityComparer<V>.Default.Equals(value, item))
                {
                    found = true;
                    priority = pair.Key;
                    continue;
                }

                queue.Enqueue(value);
            }

            if (found)
                break;
        }

        if (!found)
            return false;

        if (this.list[priority].Count == 0)
            this.list.Remove(priority);

        this.count--;
        return true;
    }
    public bool TryDequeue(out V found)
    {
        // will throw if there isn’t any first element!
        if (list.Count == 0)
        {
            found = default;
            return false;
        }
        var pair = list.First();
        var v = pair.Value.Dequeue();
        if (pair.Value.Count == 0) // nothing left of the top priority.
            list.Remove(pair.Key);
        found = v;
        count--;
        return true;
    }
}
