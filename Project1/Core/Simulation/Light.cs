using Project1.Framework.Serialization;

namespace Project1.Core.Simulation;

public record struct Light() : ISerializable
{
    public byte Block;
    public byte Sky = 15;

    #region ISerializable implementations
    public ISerializable Read(IDataReader r)
    {
        this.Sky = r.ReadByte();
        this.Block = r.ReadByte();
        return this;
    }

    public readonly void Write(IDataWriter w)
    {
        w.Write(this.Sky);
        w.Write(this.Block);
    }
    #endregion
}
