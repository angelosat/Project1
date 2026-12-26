float4 PixelShaderFunction(VertexShaderOutput input, out float depth : DEPTH0) : COLOR0
{
    float4 color;
    color = tex2D(s, input.TexCoord.xy);
    clip(color.a == 0 ? -1 : 1);
    depth = input.Depth.r;
    float a = input.Color.a;
    return (1 - a) * color + float4(a * color.rgb * input.Color.rgb, color.a);
}
float4 SolidBorder(VertexShaderOutput input) : COLOR0
{
    float4 color;
    color = tex2D(s, input.TexCoord.xy);
    clip(color.a == 0 ? -1 : 1);
    return float4(1, 0, 0, color.a);
}

float4 ColorKey(VertexShaderOutput input) : COLOR0
{
    float4 color;
    color = tex2D(s, input.TexCoord.xy);
    if (color.g == 1 && !any(color.rba))
        return float4(0, 0, 0, 0);
    clip(color.a == 0 ? -1 : 1);
    return color;
}

float4 LightFunction(VertexShaderOutput input, out float depth : DEPTH0) : COLOR0
{
    float4 color;
    color = tex2D(s, input.TexCoord.xy);
    clip(color.a == 0 ? -1 : 1);
    clip(color.r == 1 && color.g == 0 && color.b == 0 ? -1 : 1);
    depth = input.Depth.x;

	// get local UV
    float u = ((input.TexCoord.x * AtlasWidth) % BlockWidth) / BlockWidth;
    float v = ((input.TexCoord.y * AtlasHeight) % BlockHeight) / BlockHeight;
    float2 uv = float2(u, v);

		// find current block face
    float4 face = tex2D(s2, uv);
    float l = 0;

    if (v < TileVertEnsureDraw || face.r > 0)
        l = input.Color.b;
    else if (face.g > 0)
        l = input.Color.g;
    else if (face.b > 0)
        l = input.Color.r;
    return float4(l, l, l, 1);
}
float4 SolidColor(VertexShaderOutput input) : COLOR0 //(MyVertexOutput input) : COLOR0
{
    clip(tex2D(s, input.TexCoord.xy).a == 0 ? -1 : 1);
    return input.Color;
}
float4 SpriteDepthTextureShader(MyVertexOutput input) : COLOR0
{
    clip(tex2D(s, input.TexCoord.xy).a == 0 ? -1 : 1);
    return tex2D(s1, input.TexCoord.xy);
}
float4 DefaultShaderWithDepth(VertexShaderOutput input, out float zBuffer : DEPTH0) : COLOR0
{
    float4 color = tex2D(s, input.TexCoord.xy);
    float d = 1 - input.Depth.x;
    clip(color.a == 0 ? -1 : 1);
    zBuffer = d;
    return color * input.Color;
}