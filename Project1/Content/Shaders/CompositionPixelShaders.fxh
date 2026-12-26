float4 FinalOutsideBorders(VertexShaderOutput input, out float depthBuffer : DEPTH0) : COLOR0
{
    float4 color = tex2D(s, input.TexCoord.xy);
    float4 light = tex2D(s1, input.TexCoord.xy);
    float depth = tex2D(s2, input.TexCoord.xy);
    depthBuffer = depth;
    float borderThreshold = 0.02;
    float dtop = tex2D(s2, input.TexCoord.xy + float2(0, -BorderThickness));
    float dbottom = tex2D(s2, input.TexCoord.xy + float2(0, BorderThickness));
    float dleft = tex2D(s2, input.TexCoord.xy + float2(-BorderThickness, 0));
    float dright = tex2D(s2, input.TexCoord.xy + float2(BorderThickness, 0));
    float4 border;
    float diff;

    diff = depth.r - dtop.r;
    diff = max(diff, depth.r - dbottom.r);
    diff = max(diff, depth.r - dleft.r);
    diff = max(diff, depth.r - dright.r);

    if (diff > borderThreshold)
    {
        float distance = diff - borderThreshold;
        float b = 1 - distance / DepthResolution;
        return ((1 - b) * float4(0, 0, 0, 1) + (b) * color * light);
    }
    return color.a * color * light * AmbientLight;

    if (depth.r > dtop.r + BorderThickness ||
		depth.r > dbottom.r + BorderThickness ||
		depth.r > dleft.r + BorderThickness ||
		depth.r > dright.r + BorderThickness)
    {
        depthBuffer = depth - borderThreshold;
        return float4(0, 0, 0, 1);

        depthBuffer = depth - borderThreshold;
        float factor = dright.r - borderThreshold;
        border = (1 - factor) * color + factor * float4(0, 0, 0, 1);
        return color.a * border;
    }

    return color.a * color * light * AmbientLight;
}

float4 FinalInsideBordersFunctionNoFog(VertexShaderOutput input, out float depthBuffer : DEPTH0) : COLOR0
{
    float4 color = tex2D(s, input.TexCoord.xy);
    float4 light = tex2D(s1, input.TexCoord.xy);
    float depth = tex2D(s2, input.TexCoord.xy);
    depthBuffer = depth;
    
    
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
        float b = 0; // 0.5f; //outline transparency
        float4 outline = ((1 - b) * float4(0, 0, 0, 1) + (b) * color * light) * AmbientLight;
        return outline;
    }

    return color.a * color * light;
}


float4 FinalInsideBordersFunctionNoFogAOTests(
    VertexShaderOutput input,
    out float depthBuffer : DEPTH0
) : COLOR0
{
    float4 color = tex2D(s, input.TexCoord.xy);
    float4 light = tex2D(s1, input.TexCoord.xy);
    float4 depth = tex2D(s2, input.TexCoord.xy);
    depthBuffer = depth;

    // Existing outline detection
    float dtop = tex2D(s2, input.TexCoord.xy +
        float2(0, -BorderResolution.y));

    float dbottom = tex2D(s2, input.TexCoord.xy +
        float2(0, BorderResolution.y));

    float dleft = tex2D(s2, input.TexCoord.xy +
        float2(-BorderResolution.x, 0));

    float dright = tex2D(s2, input.TexCoord.xy +
        float2(BorderResolution.x, 0));

    float diff;

    diff = dtop.r - depth.r;
    diff = max(diff, dbottom.r - depth.r);
    diff = max(diff, dleft.r - depth.r);
    diff = max(diff, dright.r - depth.r);

    if (diff > OutlineThreshold)
    {
        float b = 0;
        float4 outline =
            ((1 - b) * float4(0, 0, 0, 1) +
            b * color * light) * AmbientLight;

        return outline;
    }

    // AO sampling setup
    float2 uv = input.TexCoord.xy;
    float centerDepth = depth.r;
    float2 px = BorderResolution * 8.0;

    // Neighbor depth samples
    float d0 = tex2D(s2, uv + float2(-px.x, 0)).r;
    float d1 = tex2D(s2, uv + float2(px.x, 0)).r;
    float d2 = tex2D(s2, uv + float2(0, -px.y)).r;
    float d3 = tex2D(s2, uv + float2(0, px.y)).r;
    float d4 = tex2D(s2, uv + float2(-px.x, -px.y)).r;
    float d5 = tex2D(s2, uv + float2(px.x, -px.y)).r;
    float d6 = tex2D(s2, uv + float2(-px.x, px.y)).r;
    float d7 = tex2D(s2, uv + float2(px.x, px.y)).r;

    // Neighbor alpha samples
    float4 c0 = tex2D(s, uv + float2(-px.x, 0));
    float4 c1 = tex2D(s, uv + float2(px.x, 0));
    float4 c2 = tex2D(s, uv + float2(0, -px.y));
    float4 c3 = tex2D(s, uv + float2(0, px.y));
    float4 c4 = tex2D(s, uv + float2(-px.x, -px.y));
    float4 c5 = tex2D(s, uv + float2(px.x, -px.y));
    float4 c6 = tex2D(s, uv + float2(-px.x, px.y));
    float4 c7 = tex2D(s, uv + float2(px.x, px.y));

    // AO parameters
    float bias = DepthResolution * 0.1;
    float maxDifference = DepthResolution * 2.0;

    float occlusion = 0.0;

    float totalWeight =
        c0.a + c1.a + c2.a + c3.a +
        c4.a + c5.a + c6.a + c7.a;

    // Accumulate occlusion using the opposite depth comparison
    occlusion += c0.a *
        saturate((d0 - centerDepth - bias) / maxDifference);

    occlusion += c1.a *
        saturate((d1 - centerDepth - bias) / maxDifference);

    occlusion += c2.a *
        saturate((d2 - centerDepth - bias) / maxDifference);

    occlusion += c3.a *
        saturate((d3 - centerDepth - bias) / maxDifference);

    occlusion += c4.a *
        saturate((d4 - centerDepth - bias) / maxDifference);

    occlusion += c5.a *
        saturate((d5 - centerDepth - bias) / maxDifference);

    occlusion += c6.a *
        saturate((d6 - centerDepth - bias) / maxDifference);

    occlusion += c7.a *
        saturate((d7 - centerDepth - bias) / maxDifference);

    occlusion = totalWeight > 0.0
        ? saturate(occlusion / totalWeight)
        : 0.0;

    // Grayscale AO diagnostic
    float ao = 1.0 - saturate(occlusion * 3.0);

    float4 result = color.a * color * light;
    result.rgb *= ao;

    return result;
}