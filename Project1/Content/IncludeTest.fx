#include "IncludeTest.fxh"

float4 MainPS() : COLOR0
{
    return IncludeTest(float4(1, 0, 0, 1));
}

technique Test
{
    pass Pass1
    {
        PixelShader = compile ps_4_0 MainPS();
    }
}