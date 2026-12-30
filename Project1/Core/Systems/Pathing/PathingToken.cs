using Project1.Core.AI.Behaviors.Pathing;
using System;

namespace Project1.Core.Systems.Pathing;

internal sealed class PathingToken : IDisposable
{
    private readonly Action<Path?> OnDispose;

    public PathingToken(Action<Path?> onDispose)
    {
        this.OnDispose = onDispose;
    }

    internal bool IsDisposed { get; private set; }
    public bool IsReady { get; internal set; }
    public Path? Path { get; internal set; }

    public void Dispose()
    {
        if (this.IsDisposed)
            return;

        this.IsDisposed = true;
        this.OnDispose(this.Path);
        this.Path = null;
    }
}
