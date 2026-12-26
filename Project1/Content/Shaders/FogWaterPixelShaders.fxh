float4 MapDump(VertexShaderOutput input, out float depthBuffer : DEPTH0, out float4 fogoutput : COLOR1) : COLOR0
{
    float4 color = tex2D(s, input.TexCoord.xy);
    float4 fog = tex2D(s1, input.TexCoord.xy);
	//sample depth from depth texture and write it to render target
    float4 depth = tex2D(s3, input.TexCoord.xy);
    float d = depth.r;
    depthBuffer = d;
    fogoutput = float4(fog.r, 0, 0, 1);
    return color;
}
float4 ApplyFogShader(VertexShaderOutput input, out float depthBuffer : DEPTH0) : COLOR0
{
    float4 color = tex2D(s, input.TexCoord.xy);
    float4 fog = tex2D(s1, input.TexCoord.xy);
	
	//sample depth from depth texture and write it to render target
    float4 depth = tex2D(s3, input.TexCoord.xy);
    float d = depth.r;
    depthBuffer = d;

    float2 foguv = Viewport / (FogTextureSize * Zoom);

    foguv *= (0.5f - input.TexCoord.xy);
    float4 fogTex = tex2D(s2, float2(foguv.x, foguv.y) + FogOffset);

    float value = fog.r;
    value = max(fog.r, 1 - color.a);
    float4 fogFinal = fogTex * (1 - value); // +FogColor * fog.r; // comment to make fog color white
    float4 afterFog = color * (1 - value) + fogFinal * value;

	//	 //effect for reducing color depth
	//	 float r = round(afterFog.r * 16) / 16;// 8) / 8;
	//float g = round(afterFog.g * 16) / 16;//8) / 8;
	//float b = round(afterFog.b * 16) / 16;//8) / 8; //4) / 4;
	//	afterFog = float4(r, g, b, afterFog.a);

    return afterFog;
}
float4 FogShader(VertexShaderOutput input, out float depthBuffer : DEPTH0) : COLOR0
{
    float4 color = tex2D(s, input.TexCoord.xy);
    float4 fog = tex2D(s1, input.TexCoord.xy);

	//sample depth from depth texture and write it to render target
    float4 depth = tex2D(s3, input.TexCoord.xy);
    float d = depth.r;
    depthBuffer = d;
    float2 foguv = Viewport / (FogTextureSize * Zoom);
    foguv *= (0.5f - input.TexCoord.xy);
    float4 fogTex = tex2D(s2, float2(foguv.x, foguv.y) + FogOffset);

    float value = fog.r;
    value = max(fog.r, 1 - color.a);
    float4 fogFinal = fogTex * (1 - value); // +FogColor * fog.r; // comment to make fog color white
    float4 afterFog = color * (1 - value) + fogFinal * value;

		// effect for reducing color depth
		//	float r = round(afterFog.r * 8) / 8;
		//float g = round(afterFog.g * 8) / 8;
		//float b = round(afterFog.b * 4) / 4;
		//afterFog = float4(r, g, b, afterFog.a);

    return afterFog;
}
float4 FinalWaterShader(VertexShaderOutput input, out float depthBuffer : DEPTH0, out float4 fogoutput : COLOR1) : COLOR0
{
    float4 color = tex2D(s, input.TexCoord.xy);
    float4 fog = tex2D(s1, input.TexCoord.xy);

	//sample depth from depth texture and write it to render target
    float4 depth = tex2D(s3, input.TexCoord.xy);
    float d = depth.r;
    depthBuffer = d;
    clip(fog.r == 1 ? -1 : 1);
    fogoutput = float4(fog.r, 0, 0, 1);
    return color; // *0.5f; // i set the alpha in the compositewater technique because its value depends on block face

    float fogvalue = fog.r;
    fogvalue = max(fog.r, 1 - color.a);
    color *= (1 - fogvalue);
    color *= 0.5f; // uncomment to make water transparent

    return color;
}
float4 FogWaterShader(VertexShaderOutput input, out float depthBuffer : DEPTH0) : COLOR0
{
    float4 color = tex2D(s, input.TexCoord.xy);
    float4 fog = tex2D(s1, input.TexCoord.xy);

	//sample depth from depth texture and write it to render target
    float4 depth = tex2D(s3, input.TexCoord.xy);
    float d = depth.r;
    depthBuffer = d;

	//water here
    float2 wateruv = Viewport / (WaterTextureSize * Zoom);
    wateruv *= (0.5f - input.TexCoord.xy);
    float4 water = tex2D(s4, float2(wateruv.x, wateruv.y) + WaterOffset);
    float wateramount = fog.b * 0.5f;
    color = color * (1 - wateramount) + water * wateramount;
    float2 foguv = Viewport / (FogTextureSize * Zoom);

    foguv *= (0.5f - input.TexCoord.xy);
    float4 fogTex = tex2D(s2, float2(foguv.x, foguv.y) + FogOffset);

    float value = fog.r;
    value = max(fog.r, 1 - color.a);
    float4 fogFinal = fogTex * (1 - value); // +FogColor * fog.r; // comment to make fog color white
    float4 afterFog = color * (1 - value) + fogFinal * value;

	// effect for reducing color depth
	/*	float r = round(afterFog.r * 8) / 8;
		float g = round(afterFog.g * 8) / 8;
		float b = round(afterFog.b * 4) / 4;
		afterFog = float4(r, g, b, afterFog.a);*/

    return afterFog;
}
float4 CompositeWaterShader(VertexShaderOutput input, out float depthBuffer : DEPTH0) : COLOR0
{
    float4 color = tex2D(s, input.TexCoord.xy);
    float4 light = tex2D(s1, input.TexCoord.xy);
    float depth = tex2D(s2, input.TexCoord.xy);
    depthBuffer = depth;
	// DONT DRAW WATER HERE, DRAW IT INSIDE FOG SHADER INSTEAD
    float4 watermap = tex2D(s3, input.TexCoord.xy);
    float2 wateruv = Viewport / (WaterTextureSize * Zoom); // TODO: cache this as a parameter!
    wateruv *= (0.5f - input.TexCoord.xy);
		
    float4 water = tex2D(s4, float2(wateruv.x, wateruv.y) + WaterOffset);
    water += tex2D(s4, float2(wateruv.x, wateruv.y) + WaterOffset2);

    float4 outcolor;
    if (watermap.b == 1) // if the blue component of the watermaptexture is 1, it means we are drawing water
    {
        outcolor = water;

        outcolor.a = .5f;
        if (color.g == 1)
        {
            outcolor.rgb *= .5f;
            outcolor.a = .75f;
        }
        if (color.b == 1)
        {
            outcolor.rgb *= .25f;
            outcolor.a = .9f;
        }
    }
    else //otherwise, we are drawing a regular block, so make it transparent (here? or pass the alpha value through the vertex?)
    {
        outcolor = float4(color.rgb, .5f);
    }
    float dtop = tex2D(s2, input.TexCoord.xy + float2(0, -BorderResolution.y));
    float dbottom = tex2D(s2, input.TexCoord.xy + float2(0, BorderResolution.y));
    float dleft = tex2D(s2, input.TexCoord.xy + float2(-BorderResolution.x, 0));
    float dright = tex2D(s2, input.TexCoord.xy + float2(BorderResolution.x, 0));
    float diff;

    diff = dtop.r - depth.r;
    diff = max(diff, dbottom.r - depth.r);
    diff = max(diff, dleft.r - depth.r);
    diff = max(diff, dright.r - depth.r);

    if (diff > OutlineThreshold)
    {
        float b = 0.5f;
        float4 outline = ((1 - b) * float4(0, 0, 0, 1) + (b) * outcolor * light) * AmbientLight;
        return outline;
    }

    float4 beforeFog = outcolor.a * outcolor * light;

    return beforeFog;
}
