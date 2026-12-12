using System;

namespace Project1.Core.Events;

internal enum NetworkReplicationMode
{
    Simulation,
    Immediate
}

[AttributeUsage(AttributeTargets.Struct | AttributeTargets.Class, Inherited = false)]
internal sealed class NetworkReplicateAttribute(
    NetworkReplicationMode mode = NetworkReplicationMode.Simulation) : Attribute
{
    public NetworkReplicationMode Mode { get; } = mode;
}

internal interface INetworkReplicate
{
    NetworkReplicationMode ReplicationMode { get; }
}
