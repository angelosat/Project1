sampler s;
sampler s1 : register(s1);
sampler s2 : register(s2);
sampler s3 : register(s3);
sampler s4 : register(s4);
sampler s5 : register(s5);
//sampler s6 : register(s6);
//sampler s7 : register(s7);

float4x4 World;
float4x4 View;
float4x4 Projection;
float2 Viewport;
float2 ViewportW;

float BlockWidth;
float BlockHeight;
float AtlasWidth;
float AtlasHeight;

float NearDepth;
float FarDepth;

float DepthResolution;
float BorderThicknessPx = 1;
float BorderThickness = 0.0005;
float2 BorderResolution;
float OutlineThreshold = 0.02; // if depth difference between target and surrounding pixels is larger than this, shade the pixel as part of the sprite's outline
float Zoom = 1;
float2 OutlineTolerance;

bool PlayerOcclusion;
float3 PlayerGlobal;
float4 PlayerBoundingBox;
float PlayerDepth;
float PlayerRotXY;
float2 PlayerCenterOffset;
float RotCos;
float RotSin;
bool HideWalls;
float OcclusionRadius;
float MaxDrawLevel;
bool FogEnabled;
float FogLevel;
float4 AmbientLight;
float4 FogColor;
float FogZ;
int FogDistance;
float2 FogOffset;
float2 FogTextureSize;
float2 WaterTextureSize;
float2 WaterOffset;
float2 WaterOffset2;

float TileVertEnsureDraw; //for irregular blocks that extend upwards outside the cube and into the transparent area
// TODO: add effect parameters here.

float4 ZoneTint = float4(1, 1, 1, 1);
float Opacity = 1.0f;

float2 GetBorderThickness()
{
    return float2(BorderThicknessPx / Viewport.x, BorderThickness / Viewport.y) * Zoom;
}

float4 GetFogColor(float z)
{
    if (!FogEnabled)
        return float4(0, 0, 0, 0);
    if (FogZ > 1)
        if (z < FogZ + FogLevel)
        {
            float d = abs(z - FogZ + 1 - FogLevel); // the problem with that glitchy fog layer when jumping seems to be here, but i floor the player z now as a workaround anyway
            d = clamp(d, 0, FogDistance) / FogDistance;
            float4 finalFogColor = float4(d, d, d, d);
            return finalFogColor;
        }
    return float4(0, 0, 0, 0);
}
float4 GetFogColorFromPlayer(float z)
{
    if (!FogEnabled)
        return float4(0, 0, 0, 0);
    float playerz = floor(PlayerGlobal.z);
    if (playerz > 1)
        if (z < playerz + FogLevel)
        {
            float d = abs(z - playerz + 1 - FogLevel); // the problem with that glitchy fog layer when jumping seems to be here, but i floor the player z now as a workaround anyway
            float fogDistance = 8;
            d = clamp(d, 0, fogDistance) / fogDistance;
            float4 finalFogColor = float4(d, d, d, d);
            return finalFogColor;
        }
    return float4(0, 0, 0, 0);
}
float GetDepth(float depthMap, float inputDepth)
{
    float adjustedDepth = (depthMap - 0.5f);
    return adjustedDepth * DepthResolution + inputDepth;
}
float4 mixWithMaterial(float4 color, float4 material, float shininess)
{
    float grayscale = (color.r + color.g + color.b) / 3.0f;
    float shine = grayscale * shininess;
    shine = pow(shine, 3);
	//float4 outcol = shininess; // COOL EFFECT FOR GHOSTS (because of the alpha)
    float4 outcol = color * shine + (color * material) * (1 - shine);
    outcol.a = 1;
    return outcol;
}
float4 mixWithMaterial(float4 color, float4 material)
{
    float shininess = material.a;
    float grayscale = (color.r + color.g + color.b) / 3.0f;
    float pixelshine = grayscale * shininess;
    pixelshine = pow(pixelshine, 3);
    float blend = 1;
    float4 targetcolor = color * (1 - blend) + blend * color * float4(material.rgb, 1);
    float4 outcol = color * pixelshine + (targetcolor) * (1 - pixelshine);
    outcol.a = 1;
    return outcol;
}
struct MyVertexInput
{
    float4 Position : SV_Position0;
    float4 TexCoord : TEXCOORD0;
    float4 Fog : COLOR0;
    float4 Color : COLOR1;
	//float4 Light : COLOR2;
	//float4 BlockLight : COLOR3;// COLOR2;
    float4 Light : TEXCOORD1;
    float4 BlockLight : TEXCOORD2; // COLOR2;
    float4 Water : COLOR4;
    float4 Material : COLOR5;
    float3 BlockCoords : TEXCOORD3;
	//float2 BlockRotXY : TEXCOORD4;
};
struct MyVertexOutput
{
    float4 TexCoord : TEXCOORD0;
    float4 Position : SV_Position0; // POSITION0;
    float4 Fog : TEXCOORD5;
    float4 Color : COLOR0;
	//float4 Light : COLOR1;
	//float4 BlockLight : TEXCOORD2;// COLOR2;
	//float Depth : TEXCOORD1;
	//float4 ScreenPosition : TEXCOORD3;
	//float4 Water : TEXCOORD5;
	//float4 Material : TEXCOORD6;
	//float3 BlockCoords : TEXCOORD7;
    float4 Light : TEXCOORD2;
    float4 BlockLight : TEXCOORD3; // COLOR2;
    float Depth : TEXCOORD1;
    float4 ScreenPosition : TEXCOORD4;
    float4 Water : TEXCOORD6;
    float4 Material : TEXCOORD7;
    float3 BlockCoords : TEXCOORD8;
	
	
	
	//float2 BlockRotXY : TEXCOORD8;

	// TODO: add vertex shader outputs such as colors and texture
	// coordinates here. These values will automatically be interpolated
	// over the triangle, and provided as input to your pixel shader.
};
struct VertexShaderInput
{
    float4 Position : SV_Position0;
    float4 TexCoord : TEXCOORD0;
    float4 Color : COLOR0;
    // TODO: add input channels such as texture
    // coordinates and vertex colors here.
};
struct VertexShaderOutput
{
    float4 TexCoord : TEXCOORD0;
    float4 Position : SV_Position0; // POSITION0;
    float4 Color : COLOR0;
    float Depth : TEXCOORD1;
    // TODO: add vertex shader outputs such as colors and texture
    // coordinates here. These values will automatically be interpolated
    // over the triangle, and provided as input to your pixel shader.
};
struct MyPixelOutput
{
    float4 Color : COLOR0;
    float4 Light : COLOR1;
    float4 Depth : COLOR2;
    float4 Fog : COLOR3;
    float4 Normal : COLOR4;
    float DepthBuffer : DEPTH0;
};