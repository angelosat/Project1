#include "Shaders/Common.fxh"
#include "Shaders/VertexShaders.fxh"
#include "Shaders/BlockPixelShaders.fxh"
#include "Shaders/EntityPixelShaders.fxh"
#include "Shaders/CompositionPixelShaders.fxh"
#include "Shaders/FogWaterPixelShaders.fxh"
#include "Shaders/UtilityPixelShaders.fxh"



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

