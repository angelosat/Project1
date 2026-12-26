#include "Shaders/Common.fxh"
#include "Shaders/VertexShaders.fxh"
#include "Shaders/BlockPixelShaders.fxh"

float4 PixelShaderFunction(VertexShaderOutput input, out float depth : DEPTH0) : COLOR0
{
	float4 color;
	color = tex2D(s, input.TexCoord.xy);
	clip(color.a == 0 ? -1 : 1);
	depth = input.Depth.r;
	float a = input.Color.a;
	return (1 - a)*color + float4(a*color.rgb*input.Color.rgb, color.a);
}

float4 BlurMore(VertexShaderOutput input) : COLOR0
{
	float4 color;
	color = tex2D(s, input.TexCoord.xy);
	color += tex2D(s, input.TexCoord.xy + float2(0.02, 0));
	color += tex2D(s, input.TexCoord.xy - float2(0.02, 0));
	color += tex2D(s, input.TexCoord.xy + float2(0, 0.02));
	color += tex2D(s, input.TexCoord.xy - float2(0, 0.02));
	color /= 5;
	return float4(input.Color.r, input.Color.g, input.Color.b, color.a);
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


float4 EntityShaderWithDepth(MyVertexOutput input, out float depthBuffer : DEPTH0) : COLOR0
{
	float4 color, depth;
	color = tex2D(s, input.TexCoord.xy);
	float4 d = tex2D(s1, input.TexCoord.xy); // sample depth map at uv coords
	clip(color.a == 0 ? -1 : 1);

	float depthToWrite = GetDepth(d.r, input.Depth.x);
	depthBuffer = depthToWrite;
	return color * AmbientLight * input.Color;
}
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
float4 EntityShader(VertexShaderOutput input, out float depth : DEPTH0) : COLOR0
{
	float4 color;
	color = tex2D(s, input.TexCoord.xy);
	clip(color.a == 0 ? -1 : 1);
	depth = input.Depth.x;
	return color * AmbientLight;
}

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
	return color;// *0.5f; // i set the alpha in the compositewater technique because its value depends on block face

	float fogvalue = fog.r;
	fogvalue = max(fog.r, 1 - color.a);
	color *= (1-fogvalue);
	color *= 0.5f; // uncomment to make water transparent

	return color;
}


float4 FinalInsideBordersFunction(VertexShaderOutput input, out float depthBuffer : DEPTH0) : COLOR0
{
	float4 color = tex2D(s, input.TexCoord.xy);
	float4 light = tex2D(s1, input.TexCoord.xy);
	float depth = tex2D(s2, input.TexCoord.xy);
	float4 fog = tex2D(s3, input.TexCoord.xy);
	float4 fogTex = tex2D(s4, float2(input.TexCoord.x, input.TexCoord.y) + FogOffset);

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
		float b = 0.5f;
		float4 outline = ((1 - b) * float4(0, 0, 0, 1) + (b) * color * light) * AmbientLight;
		return outline * (1 - fog.r) + FogColor * fog.r;
		return ((1 - b) * float4(0, 0, 0, 1) + (b) * color * light) * AmbientLight;
	}

	float4 beforeFog = color.a * color * light;
	// DONT ADD FOG HERE, ADD LATER AFTER DRAWING ENTITIES
	float4 fogFinal = fogTex * (1 - fog.r); // +FogColor * fog.r; // comment to make fog color white
	float4 afterFog = beforeFog * (1 - fog.r) + fogFinal * fog.r;
	return afterFog;

	return color.a * color * light;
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
float4 DefaultShader(MyVertexOutput input) : COLOR0
{
	float4 color = tex2D(s, input.TexCoord.xy);
	return color * input.Color;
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
float4 DefaultShaderWithDepth(VertexShaderOutput input, out float zBuffer : DEPTH0) : COLOR0
{
	float4 color = tex2D(s, input.TexCoord.xy);
	float d = 1 - input.Depth.x;
	clip(color.a == 0 ? -1 : 1);
	zBuffer = d;
	return color * input.Color;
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
//float4 BlockHighlightShaderLastWorking(MyVertexOutput input, out float depthBuffer : DEPTH0) : COLOR0
//{
//	float4 color = tex2D(s, input.TexCoord.xy);
//	clip(color.a == 0 ? -1 : 1);
//	float4 d = tex2D(s1, input.TexCoord.xy);
//	float adjustedD = d.r*0.9 - 0.45f;
//	float dd = adjustedD * DepthResolution + input.Depth.x - DepthResolution / 10;// GetDepth(d.r, input.Depth.x) - DepthResolution / 12;
//	depthBuffer = dd;// dd;
//	return color * input.Color;
//}
//float4 BlockHighlightShader2(MyVertexOutput input, out float depthBuffer : DEPTH0) : COLOR0
//{
//	float4 color = tex2D(s, input.TexCoord.xy);
//	clip(color.a == 0 ? -1 : 1);
//	float4 d = tex2D(s1, input.TexCoord.xy);
//	float adjustedD = d.r*0.8 - 0.4f;// (1 - v - 0.5f);
//	float dd = adjustedD * DepthResolution + input.Depth.x -DepthResolution / 12; // to bring it a bit out from the ground plane
//	depthBuffer = dd;
//	return color * input.Color;
//}


technique Technique1
{
    pass Pass1
    {
        VertexShader = compile vs_4_0 VertexShaderFunction();
		PixelShader = compile ps_4_0 SolidBorder();
    }
}

technique Technique2
{
	pass Pass1
	{
		VertexShader = compile vs_4_0 VertexShaderFunction();
		PixelShader = compile ps_4_0 ColorKey();
	}
}
technique Solid
{
	pass Pass1
	{
		VertexShader = compile vs_4_0 VertexShaderFunction();
		PixelShader = compile ps_4_0 SolidColor();
	}
}
technique Normal
{
	pass Pass1
	{
		VertexShader = compile vs_4_0 VertexShaderFunction();
		PixelShader = compile ps_4_0 PixelShaderFunction();
	}
}

technique Entities
{
	pass Pass1
	{
		VertexShader = compile vs_4_0 MyVertexShader();
		PixelShader = compile ps_4_0 EntityShaderWithDepthColored();
	}
}

technique Light
{
	pass Pass1
	{
		VertexShader = compile vs_4_0 VertexShaderFunction();
		PixelShader = compile ps_4_0 LightFunction();
	}
}

technique Final
{
	pass Pass1
	{
		VertexShader = compile vs_4_0 VertexShaderFunction();
		PixelShader = compile ps_4_0 FinalOutsideBorders();
	}
}

technique CompositeWater
{
	pass Pass1
	{
		VertexShader = compile vs_4_0 VertexShaderFunction();
		PixelShader = compile ps_4_0 CompositeWaterShader();
	}
};

technique FinalInsideBorders
{
	pass Pass1
	{
		VertexShader = compile vs_4_0 VertexShaderFunction();
		PixelShader = compile ps_4_0 FinalInsideBordersFunctionNoFog();

	}
}
technique Chunks{
	pass Pass1
	{
		VertexShader = compile vs_4_0 MyChunkVertexShader();
		PixelShader = compile ps_4_0 MyChunkPixelShader();
	}
};
technique Combined{
	pass Pass1
	{
		VertexShader = compile vs_4_0 MyVertexShader();
		PixelShader = compile ps_4_0 MyPixelShaderWithNormals();
	}
};
technique CombinedWater{
	pass Pass1
	{
		VertexShader = compile vs_4_0 MyChunkVertexShader();
		PixelShader = compile ps_4_0 MyWaterShader();
	}
};

technique EntityShadows{
	pass Pass1
	{
		VertexShader = compile vs_4_0 MyVertexShader();
		PixelShader = compile ps_4_0 EntityShadowShader();
	}
};

technique BlockHighlight
{
	pass Pass1
	{
		VertexShader = compile vs_4_0 MyVertexShader();
		PixelShader = compile ps_4_0 BlockHighlightShader();
	}
};

technique SpriteDepthTexture
{
	pass Pass1
	{
		VertexShader = compile vs_4_0 VertexShaderFunction();
		PixelShader = compile ps_4_0 SpriteDepthTextureShader();
	}
};

technique Default
{
	pass Pass1
	{
		ZEnable = true;
		ZWriteEnable = true;
		VertexShader = compile vs_4_0 VertexShaderFunction();
		PixelShader = compile ps_4_0 DefaultShaderWithDepth();
	}
};

technique EntityMouseover
{
	pass Pass1
	{
		ZEnable = true;
		ZWriteEnable = true;
		VertexShader = compile vs_4_0 EntityMouseoverVertexShaderFunction();
		PixelShader = compile ps_4_0 EntityMouseoverPixelShaderFunction();
	}
};

technique RenderMapWithoutFog
{
	pass Pass1
	{
		VertexShader = compile vs_4_0 MyVertexShader();
		PixelShader = compile ps_4_0 MapDump();
	}
};
technique ApplyFog
{
	pass Pass1
	{
		VertexShader = compile vs_4_0 MyVertexShader();
		PixelShader = compile ps_4_0 ApplyFogShader();
	}
};
technique Fog
{
	pass Pass1
	{
		VertexShader = compile vs_4_0 MyVertexShader();
		PixelShader = compile ps_4_0 FogShader();
	}
};
technique Water
{
	pass Pass1
	{
		VertexShader = compile vs_4_0 MyVertexShader();
		PixelShader = compile ps_4_0 FinalWaterShader();
	}
};
technique FogWater
{
	pass Pass1
	{
		VertexShader = compile vs_4_0 MyVertexShader();
		PixelShader = compile ps_4_0 FogWaterShader();
	}
};
technique Particles
{
	pass Pass1
	{
		VertexShader = compile vs_4_0 MyVertexShader();
		PixelShader = compile ps_4_0 ParticleShader();
	}
};
technique EntitiesFog
{
	pass Pass1
	{
		VertexShader = compile vs_4_0 MyVertexShader();
		PixelShader = compile ps_4_0 EntitiesFogShader();
	}
};

technique EntitiesUI
{
	pass Pass1
	{
		VertexShader = compile vs_4_0 MyVertexShader();
		PixelShader = compile ps_4_0 EntitiesUIShader();
	}
};
technique ZoneOverlay
{
    pass Pass1
    {
        VertexShader = compile vs_4_0 MyChunkVertexShader();
        PixelShader = compile ps_4_0 MyZonePixelShader();
    }
};

