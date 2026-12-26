float4 EntityShaderWithDepthColored(MyVertexOutput input, out float depthBuffer : DEPTH0) : COLOR0 //, out float depth : DEPTH0
{
    float4 grayscalecolor, depth;

	// we're either sampling grayscale textures of sprites, and tint them accordingly via the input color
	// , or samping colored textures and tint them via the input color which should generally be white
    grayscalecolor = tex2D(s, input.TexCoord.xy);
    float4 d = tex2D(s1, input.TexCoord.xy); // sample depth map at uv coords
    clip(grayscalecolor.a == 0 ? -1 : 1);

    float depthToWrite = GetDepth(d.r, input.Depth.x);
    depthBuffer = depthToWrite;

    float4 outcol = grayscalecolor * input.Color;

	// add lighting
    float4 maxlight = float4(max(input.Light.r, input.BlockLight.r), max(input.Light.g, input.BlockLight.g), max(input.Light.b, input.BlockLight.b), 1);
    outcol *= maxlight;

	// TODO: draw entities before compositing final scene so i can sample the fog texture at the correct screen coordinates
    float fogValue = input.Fog.a;
    float4 fog = FogColor * fogValue;
    outcol += fog;

    return outcol;
}
float4 ParticleShader(MyVertexOutput input, out float depthBuffer : DEPTH0, out float4 fog : COLOR1, out float4 depthmap : COLOR2) : COLOR0 //, out float depth : DEPTH0
{
    float4 grayscalecolor, depth;

	// we're either sampling grayscale textures of sprites, and tint them accordingly via the input color
	// , or samping colored textures and tint them via the input color which should generally be white
    grayscalecolor = tex2D(s, input.TexCoord.xy);
    float4 d = tex2D(s1, input.TexCoord.xy); // sample entity's depth map at uv coords
    clip(grayscalecolor.a == 0 ? -1 : 1);

    float depthToWrite = input.Depth.x;
    depthBuffer = depthToWrite;
    depthmap = float4(depthToWrite, depthToWrite, depthToWrite, 1);

	// TODO: pass shininess to shader
    float shininess = input.Color.a;
    float shine = grayscalecolor.r * shininess;
    shine = pow(shine, 3);
    float4 outcol = grayscalecolor * shine + (grayscalecolor * input.Color) * (1 - shine);
    outcol.a = 1; // make output alpha 1 again because i'm passing shininess factor through the input color's alpha channel
    outcol = input.Color * grayscalecolor;

	// add lighting
    float4 maxlight = float4(max(input.Light.r, input.BlockLight.r), max(input.Light.g, input.BlockLight.g), max(input.Light.b, input.BlockLight.b), 1);
    outcol *= maxlight;

	// TODO: draw entities before compositing final scene so i can sample the fog texture at the correct screen coordinates
    float fogValue = input.Fog.a;
    fog = float4(fogValue, 0, 0, 1);
    return outcol;
}

float4 EntitiesFogShader(MyVertexOutput input, out float depthBuffer : DEPTH0, out float4 fog : COLOR1, out float4 depthmap : COLOR2) : COLOR0 //, out float depth : DEPTH0
{
    float4 grayscalecolor, depth;

	// we're either sampling grayscale textures of sprites, and tint them accordingly via the input color
	// , or samping colored textures and tint them via the input color which should generally be white
    grayscalecolor = tex2D(s, input.TexCoord.xy);
    float4 d = tex2D(s1, input.TexCoord.xy); // sample entity's depth map at uv coords
    clip(grayscalecolor.a == 0 ? -1 : 1);

    float depthToWrite = GetDepth(d.r, input.Depth.x);
    depthBuffer = depthToWrite;
    depthmap = float4(depthToWrite, depthToWrite, depthToWrite, 1);
	
    float4 outcol = mixWithMaterial(grayscalecolor, input.Material);
    outcol *= input.Color;

	// add lighting
    float4 maxlight = float4(max(input.Light.r, input.BlockLight.r), max(input.Light.g, input.BlockLight.g), max(input.Light.b, input.BlockLight.b), 1);
    outcol *= maxlight;

	// TODO: draw entities before compositing final scene so i can sample the fog texture at the correct screen coordinates
    float fogValue = input.Fog.a;
    fog = float4(fogValue, 0, 0, 1);
    return outcol;
}
float4 EntitiesUIShader(MyVertexOutput input, out float depthBuffer : DEPTH0) : COLOR0
{
    depthBuffer = 0;
    return float4(1, 0, 0, 1);
}
float4 EntityShadowShader(MyVertexOutput input, out float depthBuffer : DEPTH0) : COLOR0
{
    float4 color = tex2D(s, input.TexCoord.xy);
    clip(color.a == 0 ? -1 : 1);

	// TODO: pack flags instead of color in vertex for lit face (FASTER!)
	// get local UV
    float v = ((input.TexCoord.y * AtlasHeight) % 16) / 16;

    float adjustedD = (1 - v - 0.5f); // bring sampled depth within range of (-0.4f,0.4) to account for depth origin being at the center of the block //(-0.5f,0.5f)

    depthBuffer = adjustedD * DepthResolution + input.Depth.x - DepthResolution / 6; // to bring it a bit out from the ground plane
	
	///NEW
	///draw shadow transparency according to the passed color's alpha
    color *= input.Color.a;
	
    return color;
}
float4 EntityMouseoverPixelShaderFunction(MyVertexOutput input, out float zBuffer : DEPTH0) : COLOR0
{
    float4 color = tex2D(s, input.TexCoord.xy);
    float d = 1 - input.Depth.x;
    clip(color.a == 0 ? -1 : 1);
    zBuffer = d;
    float4 mix = mixWithMaterial(color, input.Material);
    return mix * input.Color;
}