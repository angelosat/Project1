using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Project1.Framework;
using Project1.Core.Blocks;

namespace Project1.Core.Graphics
{
    public struct MyVertex : IVertexType
    {
        //public static readonly VertexDeclaration VertexDeclaration = new(
        //       new VertexElement(0, VertexElementFormat.Vector3, VertexElementUsage.Position, 0), //position
        //       new VertexElement(sizeof(float) * 3, VertexElementFormat.Color, VertexElementUsage.Color, 0), //fog
        //       new VertexElement(sizeof(float) * 3 + 4, VertexElementFormat.Color, VertexElementUsage.Color, 1), //tint
        //       new VertexElement(sizeof(float) * 3 + 4 + 4, VertexElementFormat.Color, VertexElementUsage.Color, 2), //sunlight
        //       new VertexElement(sizeof(float) * 3 + 4 + 4 + 4, VertexElementFormat.Color, VertexElementUsage.Color, 3), //blocklight
        //       new VertexElement(sizeof(float) * 3 + 4 + 4 + 4 + 4, VertexElementFormat.Vector2, VertexElementUsage.TextureCoordinate, 0), //texcoord
        //       new VertexElement(sizeof(float) * 3 + 4 + 4 + 4 + 4 + sizeof(float) * 2, VertexElementFormat.Color, VertexElementUsage.Color, 4), //water
        //       new VertexElement(sizeof(float) * 3 + 4 + 4 + 4 + 4 + sizeof(float) * 2 + 4, VertexElementFormat.Color, VertexElementUsage.Color, 5), //material
        //       new VertexElement(sizeof(float) * 3 + 4 + 4 + 4 + 4 + sizeof(float) * 2 + 4 + 4, VertexElementFormat.Vector3, VertexElementUsage.TextureCoordinate, 3)//, //local(?) block coordinates
        //       //new VertexElement(sizeof(float) * 3 + 4 + 4 + 4 + 4 + sizeof(float) * 2 + 4 + 4 + sizeof(float) * 3, VertexElementFormat.Vector3, VertexElementUsage.TextureCoordinate, 4)// it was working until now without having this here
        //       );

        public static readonly VertexDeclaration VertexDeclaration = new(
        new VertexElement(0, VertexElementFormat.Vector3, VertexElementUsage.Position, 0), //position
        new VertexElement(sizeof(float) * 3, VertexElementFormat.Color, VertexElementUsage.Color, 0), //fog
        new VertexElement(sizeof(float) * 3 + 4, VertexElementFormat.Color, VertexElementUsage.Color, 1), //tint
        new VertexElement(sizeof(float) * 3 + 4 + 4, VertexElementFormat.Vector4, VertexElementUsage.TextureCoordinate, 1), //sunlight
        new VertexElement(sizeof(float) * 3 + 4 + 4 + 16, VertexElementFormat.Vector4, VertexElementUsage.TextureCoordinate, 2), //blocklight
        new VertexElement(sizeof(float) * 3 + 4 + 4 + 16 + 16, VertexElementFormat.Vector2, VertexElementUsage.TextureCoordinate, 0), //texcoord
        new VertexElement(sizeof(float) * 3 + 4 + 4 + 16 + 16 + sizeof(float) * 2, VertexElementFormat.Color, VertexElementUsage.Color, 4), //water
        new VertexElement(sizeof(float) * 3 + 4 + 4 + 16 + 16 + sizeof(float) * 2 + 4, VertexElementFormat.Color, VertexElementUsage.Color, 5), //material
        new VertexElement(sizeof(float) * 3 + 4 + 4 + 16 + 16 + sizeof(float) * 2 + 4 + 4, VertexElementFormat.Vector3, VertexElementUsage.TextureCoordinate, 3)//, //local(?) block coordinates
                                                                                                                                                              //new VertexElement(sizeof(float) * 3 + 4 + 4 + 4 + 4 + sizeof(float) * 2 + 4 + 4 + sizeof(float) * 3, VertexElementFormat.Vector3, VertexElementUsage.TextureCoordinate, 4)// it was working until now without having this here
        );

        VertexDeclaration IVertexType.VertexDeclaration => VertexDeclaration;

        public Vector3 Position;
        public Color Fog;
        public Color Color;
        public Vector4 SunLight;
        public Vector4 BlockLight;
        public Vector2 TexCoord;
        public Color Water;
        public Color Material;
        public Vector3 BlockCoords;
        
        public MyVertex(Vector3 pos, Color color, Vector4 sunlight, Vector4 blocklight, Vector2 texCoord)
        {
            this.Position = pos;
            this.Fog = Color.Transparent;
            this.Color = color;
            this.SunLight = sunlight;
            this.BlockLight = blocklight;// new Color(blocklight);
            this.TexCoord = texCoord;
            this.Water = Color.Transparent;
            this.Material = new Color(Vector4.One);
            this.BlockCoords = Vector3.Zero;
        }
        public MyVertex(Vector3 pos, Color fog, Color tint, Vector4 sunlight, Vector4 blocklight, Vector2 texCoord)
        {
            this.Position = pos;
            this.Fog = fog;
            this.Color = tint;
            this.SunLight = sunlight;
            this.BlockLight = blocklight;// new Color(blocklight);
            this.TexCoord = texCoord;
            this.Water = Color.Transparent;
            this.Material = new Color(Vector4.One);
            this.BlockCoords = Vector3.Zero;
        }
        public MyVertex(Vector3 pos, Color fog, Color tint, Color material, Vector4 sunlight, Vector4 blocklight, Vector4 water, Vector2 texCoord)
        {
            this.Position = pos;
            this.Fog = fog;
            this.Color = tint;
            this.SunLight = sunlight;
            this.BlockLight = blocklight;// new Color(blocklight);
            this.TexCoord = texCoord;
            this.Water = new Color(water);
            this.Material = material;//.ToVector4();
            this.BlockCoords = Vector3.Zero;
        }
        public MyVertex(Vector3 pos, Color fog, Color tint, Vector4 material, Vector4 sunlight, Vector4 blocklight, Vector4 water, Vector2 texCoord, Block block, IntVec3 blockGlobalCoords)
        {
            this.Position = pos;
            this.Fog = fog;
            this.Color = tint;
            this.SunLight = sunlight;
            this.BlockLight = blocklight;// new Color(blocklight);
            this.TexCoord = texCoord;
            this.Water = new Color(water);
            this.Material = new Color(material);
            this.BlockCoords = blockGlobalCoords;
        }
        public MyVertex(
            Vector3 pos,
            Color fog,
            Color tint,
            Color material,
            Vector4 sunlight,
            Vector4 blocklight,
            Color water,
            Vector2 texCoord,
            Block block,
            IntVec3 blockGlobalCoords)
        {
            this.Position = pos;
            this.Fog = fog;
            this.Color = tint;
            this.SunLight = sunlight;
            this.BlockLight = blocklight;
            this.TexCoord = texCoord;
            this.Water = water;
            this.Material = material;
            this.BlockCoords = blockGlobalCoords;
        }
        public MyVertex(
            Vector3 pos,
            Color fog,
            Color tint,
            Color material,
            Vector4 sunlight,
            Vector4 blocklight,
            Color water,
            Vector2 texCoord,
            Block block,
            Vector3 blockGlobalCoords)
        {
            this.Position = pos;
            this.Fog = fog;
            this.Color = tint;
            this.SunLight = sunlight;
            this.BlockLight = blocklight;
            this.TexCoord = texCoord;
            this.Water = water;
            this.Material = material;
            this.BlockCoords = blockGlobalCoords;
        }
    }
}
