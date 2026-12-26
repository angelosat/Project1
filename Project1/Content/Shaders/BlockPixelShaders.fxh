//float4 mixWithMaterial(float4 color, float4 material);

MyPixelOutput MyChunkPixelShaderInternal(MyVertexOutput input, float4 tint)
{
    MyPixelOutput output;
    float4 color = tex2D(s, input.TexCoord.xy);
    clip(color.a == 0 ? -1 : 1);
    clip(color.r == 1 && color.g == 0 && color.b == 0 ? -1 : 1);
    float fog = input.Fog.a;
    clip(fog == 1 ? -1 : 1); // no difference in performance???!?!?!?

    if (HideWalls && PlayerOcclusion)
        if (input.BlockCoords.z >= PlayerGlobal.z)
        {
            if (input.BlockCoords.x + input.BlockCoords.y > PlayerRotXY) //the good one
            {
                float2 positionNormalised = input.ScreenPosition.xy / ViewportW;
                positionNormalised += float2(-PlayerCenterOffset.x, PlayerCenterOffset.y);

                float l = pow(positionNormalised.x, 2) + pow(positionNormalised.y, 2);
                if (l < OcclusionRadius)
                    clip(-1);
            }
        }
	// TODO: pack flags instead of color in vertex for lit face (FASTER!)

    float4 face = tex2D(s2, input.TexCoord.xy);
    float sunlight = 0;
    float blocklight;
	
	// which is faster???
    sunlight = input.Light.b * face.r + input.Light.g * face.g + input.Light.r * face.b;
    blocklight = input.BlockLight.b * face.r + input.BlockLight.g * face.g + input.BlockLight.r * face.b;
	
	// prevent total blackness for unlit cells
    sunlight = lerp(0.1, 1, sunlight);
    blocklight = lerp(0.1, 1, blocklight);

    float a = input.Color.a;
    float4 d = tex2D(s3, input.TexCoord.xy);
    float depthToWrite = GetDepth(d.r, input.Depth.x);
    output.Fog = float4(fog, 0, input.Water.r, 1);

	//output.Color = input.Color * color.a * mixWithMaterial(color, input.Material);
    output.Color = input.Color * color.a * mixWithMaterial(color, input.Material) * tint;
    output.Depth = depthToWrite + float4(0, 0, 0, 1);
    output.DepthBuffer = depthToWrite;

    float4 finalSkyLight = sunlight * AmbientLight;
    float4 finalBlockLight = float4(blocklight, blocklight, blocklight, 1);
    float4 finalLight = float4(max(finalSkyLight.r, finalBlockLight.r), max(finalSkyLight.g, finalBlockLight.g), max(finalSkyLight.b, finalBlockLight.b), 1);
	
	//float4 lightcolor = sunlight * AmbientLight + float4(blocklight, blocklight, blocklight, 1);
    float4 lightcolor = finalLight; // sunlight * AmbientLight + float4(blocklight, blocklight, blocklight, 1);
    output.Light = lightcolor;
    output.Normal = face;
    return output;
}
MyPixelOutput MyChunkPixelShader(MyVertexOutput input)
{
    return MyChunkPixelShaderInternal(input, float4(1, 1, 1, 1));
}
MyPixelOutput MyZonePixelShader(MyVertexOutput input)
{
    return MyChunkPixelShaderInternal(input, ZoneTint);
}
MyPixelOutput MyWaterShader(MyVertexOutput input)
{
    MyPixelOutput output;
    float4 color = tex2D(s, input.TexCoord.xy);
    clip(color.a == 0 ? -1 : 1);
    clip(color.r == 1 && color.g == 0 && color.b == 0 ? -1 : 1);

	// TODO: pack flags instead of color in vertex for lit face (FASTER!)

    float4 face = tex2D(s2, input.TexCoord.xy);
    float sunlight = 0;
    float blocklight;
    float waterfx = 0; // draw water texture later only on the top face
    if (face.r > 0)
    {
        sunlight = input.Light.b;
        blocklight = input.BlockLight.b;
        waterfx = 1; // draw water texture later only on the top face
    }
    else if (face.g > 0)
    {
        sunlight = input.Light.g;
        blocklight = input.BlockLight.g;
    }
    else if (face.b > 0)
    {
        sunlight = input.Light.r;
        blocklight = input.BlockLight.r;
    }
    float a = input.Color.a;
    float4 d = tex2D(s3, input.TexCoord.xy);
	
    float fog = input.Fog.a;
    output.Fog = float4(fog, 0, input.Water.r, 1); // draw water texture later only on the top face

    if (input.Water.r == 1)
        color.rgb = face.rgb; // i added this so i can draw individual water faces differently later in the water texture shader
    else // if we aren't drawing water, mix color with input material
        color = mixWithMaterial(color, input.Material);

    output.Color = d.a * ((1 - a) * color + float4(a * color.rgb * input.Color.rgb, color.a));
    output.Color *= input.Color.a;

    float depthToWrite = GetDepth(d.r, input.Depth.x);
    output.Depth = depthToWrite + float4(0, 0, 0, 1);
    output.DepthBuffer = depthToWrite;

    float4 lightcolor = sunlight * AmbientLight + float4(blocklight, blocklight, blocklight, 1);
    output.Light = lightcolor;

    return output;
}
MyPixelOutput MyPixelShaderWithNormals(MyVertexOutput input)
{
    MyPixelOutput output;
    float4 color = tex2D(s, input.TexCoord.xy);
    clip(color.a == 0 ? -1 : 1);
    clip(color.r == 1 && color.g == 0 && color.b == 0 ? -1 : 1);

	// TODO: pack flags instead of color in vertex for lit face (FASTER!)

    float4 face = tex2D(s2, input.TexCoord.xy);
    float sunlight = 0;
    float blocklight;
    if (face.r > 0)
    {
        sunlight = input.Light.b;
        blocklight = input.BlockLight.b;
    }
    else if (face.g > 0)
    {
        sunlight = input.Light.g;
        blocklight = input.BlockLight.g;
    }
    else if (face.b > 0)
    {
        sunlight = input.Light.r;
        blocklight = input.BlockLight.r;
    }
    float a = input.Color.a;
    float4 d = tex2D(s3, input.TexCoord.xy);
    float fog = input.Fog.a;

    output.Fog = float4(fog, 0, input.Water.r, 1);

    output.Color = mixWithMaterial(color, input.Material);
    output.Color *= input.Color;
    output.Color *= color.a;
    float depthToWrite = GetDepth(d.r, input.Depth.x);
    output.Depth = depthToWrite + float4(0, 0, 0, 1);
    output.DepthBuffer = depthToWrite;
    float4 lightcolor = sunlight * AmbientLight + float4(blocklight, blocklight, blocklight, 1);
    output.Light = lightcolor;
    output.Normal = float4(0, 1, 1, 1);
    return output;
}
float4 BlockHighlightShader(MyVertexOutput input, out float depthBuffer : DEPTH0) : COLOR0
{
    float4 color = tex2D(s, input.TexCoord.xy);
    clip(color.a == 0 ? -1 : 1);
    float4 d = tex2D(s1, input.TexCoord.xy);
	//float adjustedD = d.r * 0.9 - 0.45f;
	//float dd = adjustedD * DepthResolution + input.Depth.x - DepthResolution / 10; // GetDepth(d.r, input.Depth.x) - DepthResolution / 12;
    float dd = GetDepth(d.r, input.Depth.x); // replaced above two lines with this and fixed the small depth glitch that block highlights had
    depthBuffer = dd;
    float a = input.Color.a;
	
    color = mixWithMaterial(color, input.Material);
    color *= input.Color;
    return color;
}