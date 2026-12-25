//#include "Common.fxh"

MyVertexOutput MyChunkVertexShader(MyVertexInput input)
{
    MyVertexOutput output;
	//output.ScreenPosition = float4((input.Position.xy - 0.5f) / Viewport, 0, 0); //-0.5f created problems in monogame
    output.ScreenPosition = float4(input.Position.xy / Viewport, 0, 0);

    bool visible = input.BlockCoords.z <= MaxDrawLevel;

    if (visible)
    {
        float4 worldPosition = mul(input.Position, World);
        float4 viewPosition = mul(worldPosition, View);
        output.Position = mul(viewPosition, Projection);
    }
    else
        output.Position = float4(0, 0, 0, 0);

    output.TexCoord = input.TexCoord;
	
    output.Fog = (FogEnabled && visible) ? GetFogColor(input.BlockCoords.z) : float4(0, 0, 0, 0);
    if (output.Fog.r == 1)
        output.Position = float4(0, 0, 0, 0); // no difference in performance???

    output.Color = input.Color;
    output.Light = input.Light;
    output.BlockLight = input.BlockLight;
    output.Depth.x = 1 - output.Position.z / output.Position.w; // w is 1 anyway
    output.BlockCoords = input.BlockCoords;
    output.Water = input.Water;
    output.Material = input.Material;
    output.ScreenPosition = output.Position;
    return output;
}
MyVertexOutput MyVertexShader(MyVertexInput input)
{
    MyVertexOutput output;
	//output.ScreenPosition = float4((input.Position.xy - 0.5f) / Viewport, 0, 0); //-0.5f created problems in monogame
    output.ScreenPosition = float4(input.Position.xy / Viewport, 0, 0);

	// these 4 lines is basically a projection matrix multiplication
	//input.Position.xy -= 0.5f;//this created problems in monogame
    input.Position.xy /= Viewport;
    input.Position.xy *= float2(2, -2);
    input.Position.xy -= float2(1, -1);
	
    output.Position = input.Position;
    output.Position.z = (output.Position.z - FarDepth) / (NearDepth - FarDepth);
    output.TexCoord = input.TexCoord;
    output.Fog = input.Fog;
    output.Color = input.Color;
    output.Light = input.Light;
    output.BlockLight = input.BlockLight;
    output.Depth.x = 1 - output.Position.z / output.Position.w;
    output.BlockCoords = input.BlockCoords;
    output.Water = input.Water;
    output.Material = input.Material;
    return output;
}
MyVertexOutput EntityMouseoverVertexShaderFunction(MyVertexInput input)
{
    MyVertexOutput output;
	//output.ScreenPosition = float4((input.Position.xy - 0.5f) / Viewport, 0, 0);//-0.5f created problems in monogame
    output.ScreenPosition = float4(input.Position.xy / Viewport, 0, 0);
	//input.Position.xy -= 0.5f;//this created problems in monogame
    input.Position.xy /= Viewport;
    input.Position.xy *= float2(2, -2);
    input.Position.xy -= float2(1, -1);

    output.Position = input.Position;
    output.TexCoord = input.TexCoord;
    output.Fog = input.Fog;
    output.Color = input.Color;
    output.Light = input.Light;
    output.BlockLight = input.BlockLight;
    output.Depth.x = output.Position.z / output.Position.w;
    output.BlockCoords = input.BlockCoords;
    output.Water = input.Water;
    output.Material = input.Material;
    return output;
}
VertexShaderOutput VertexShaderFunction(VertexShaderInput input)
{
    VertexShaderOutput output;

	//input.Position.xy -= 0.5f; //this created problems in monogame
    input.Position.xy /= Viewport;
    input.Position.xy *= float2(2, -2);
    input.Position.xy -= float2(1, -1);
    output.Position = input.Position; // mul(viewPosition, Projection);
    output.TexCoord = input.TexCoord;
    output.Color = input.Color;
    output.Depth.x = input.Position.z / input.Position.w;
    return output;
}