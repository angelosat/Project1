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
	
 //   float bx = BorderResolution.x * 15;
 //   float by = BorderResolution.y * 15;
 //   float offset = 16; // / DepthResolution;
 //   float2 dx = float2(BorderResolution.x * offset, 0);
 //   float2 dy = float2(0, BorderResolution.y * offset);

 //   float2 uv = input.TexCoord.xy;
	/////---
 //   float c = depth.r;
 //   float d1 = tex2D(s2, uv + dx).r;
 //   float d2 = tex2D(s2, uv - dx).r;
 //   float d3 = tex2D(s2, uv + dy).r;
 //   float d4 = tex2D(s2, uv - dy).r;
 //   float eps = DepthResolution;
 //   float maxd = max(max(d1, d2), max(d3, d4));
 // //  if (maxd < c + 0.005)
	//	//return float4(maxd, maxd, maxd, 1);
 //   float difff = maxd - c;
 //   float ao;
  
 //       ao = 3 * difff / eps;
 //       ao = saturate(ao);
 //       ao = lerp(0.5, 1, ao);
   
	//---
    //float aoo = ao;
    //float4 aooo = float4(aoo, aoo, aoo, 1);
	

	
	
	//---
//// 1) pixel size in UV space (NO guessing)
//    float2 texelSize = BorderResolution;

//// 2) sampling radius in pixels (tune this)
//    float sampleRadius = 20.0;

//// 3) build offsets (screen-space sampling directions)
//    float2 offsetX = float2(texelSize.x * sampleRadius, 0.0);
//    float2 offsetY = float2(0.0, texelSize.y * sampleRadius);

//// 4) center depth
//    float center = tex2D(s2, uv).r;
//// 5) neighbor depths (4 directions)
//    float dLeft = tex2D(s2, uv - offsetX).r;
//    float dRight = tex2D(s2, uv + offsetX).r;
//    float dUp = tex2D(s2, uv - offsetY).r;
//    float dDown = tex2D(s2, uv + offsetY).r;
//    float ao;
//// 6) cavity signal (your original idea, stabilized)
//    float maxNeighbor = max(max(dLeft, dRight), max(dUp, dDown));
//    float difff = maxNeighbor - center;
//// 7) remove tiny slope noise (IMPORTANT for “flat surface haze” issue)
//    difff = max(difff - 0.002, 0.0);
//    difff = max(difff, 0.0);
//// 8) normalize by depth scale
//    ao = saturate(difff * (2.0 / DepthResolution));
//    ao = lerp(0.5, 1, ao);
	//---
	
    //float4 aooo = float4(ao, ao, ao, 1);
	
    float4 beforeFog = color.a * color * light; // * aooo;
	
    //return float4(depth.r, depth.r, depth.r, 1);
	//	//effect for reducing color depth
	//	float r = round(beforeFog.r * 8) / 8;
	//float g = round(beforeFog.g * 8) / 8;
	//float b = round(beforeFog.b * 8) / 8; //4) / 4;
	//beforeFog = float4(r, g, b, beforeFog.a);
    //return occlusion;
    return beforeFog;
}
