using Microsoft.Xna.Framework;

namespace Project1.Core.Simulation.Lighting;

public class LightToken(Vector4 sun, Vector4 block)
{
    public Vector4 Sun = sun, Block = block;
}
