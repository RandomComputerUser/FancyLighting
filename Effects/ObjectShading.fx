sampler TextureSampler : register(s0);
sampler LightMapSampler : register(s8);
sampler ShadingSampler : register(s8);

float4x4 LightMapTransform;

float2 LightGradient;

/* Helper functions *********************************************************************/

// not really luminance but it matches what we do for the light luminance
float Luminance(float3 color)
{
    return dot(max(color, 0.0), float3(0.2126, 0.7152, 0.0722));
}

/* Vertex shaders ***********************************************************************/

void Blit_VS(
    float4 position : POSITION0,
    inout float2 texCoord : TEXCOORD0,
    out float4 screenPos : SV_Position
)
{
    screenPos = position;
}

void GenerateShading_VS(
    float4 position : POSITION0,
    inout float2 texCoord : TEXCOORD0,
    out float2 lightTexCoord : TEXCOORD1,
    out float4 screenPos : SV_Position
)
{
    screenPos = position;
    lightTexCoord = mul(float4(texCoord, 0, 1), LightMapTransform).xy;
}

/* Pixel shaders ************************************************************************/

float4 ExtractLuminance_PS(float2 texCoord : TEXCOORD0) : COLOR0
{
    float luminance = saturate(1.0 - tex2D(TextureSampler, texCoord).a);
    return float4(luminance, 0, 0, 0);
}

float4 GenerateShading_PS(
    float2 texCoord : TEXCOORD0, float2 lightTexCoord : TEXCOORD1
) : COLOR0
{
    float blurredLuminance = tex2D(TextureSampler, texCoord).r;
    float4 lightColor = tex2D(LightMapSampler, lightTexCoord);
    float mainLuminance = pow(max(lightColor.a, 0.0), 2.4);
    float otherLuminance = pow(Luminance(lightColor.rgb), 2.4);
    float shadingStrength = 1.0 - smoothstep(
        1.1 * mainLuminance,
        1.2 * mainLuminance, 
        otherLuminance
    );
    
    float2 gradient = float2(ddx(blurredLuminance), ddy(blurredLuminance));
    float shading = 400.0 * /*shadingStrength * */ dot(gradient, LightGradient) + 1.0;
    return float4(shading, 0, 0, 0);
}

float4 ApplyShading_PS(float2 texCoord : TEXCOORD0) : COLOR0
{
    const float brightThreshold = 0.9; // backgroundBrightnessMult * globalBrightness * hiDefBrightnessScale = 1.5 * 1.2 * 0.5

    float4 screenColor = tex2D(TextureSampler, texCoord);
    float shadingMult = tex2D(ShadingSampler, texCoord).r;
    // return float4(0.5 * shadingMult.xxx, 1);
    float shadingStrength =
        saturate(screenColor.a)
        * (1.0 - smoothstep(
            brightThreshold,
            brightThreshold + 0.1,
            max(screenColor.r, max(screenColor.g, screenColor.b))
        ));
    screenColor.rgb *= pow(max(lerp(1.0, shadingMult, shadingStrength), 0.0), 1.0 / 2.4);
    return screenColor;
}

/* Techniques ***************************************************************************/

technique ExtractLuminance
{
    pass Pass1
    {
        VertexShader = compile vs_3_0 Blit_VS();
        PixelShader = compile ps_3_0 ExtractLuminance_PS();
    }
}

technique GenerateShading
{
    pass Pass1
    {
        VertexShader = compile vs_3_0 GenerateShading_VS();
        PixelShader = compile ps_3_0 GenerateShading_PS();
    }
}

technique ApplyShading
{
    pass Pass1
    {
        VertexShader = compile vs_3_0 Blit_VS();
        PixelShader = compile ps_3_0 ApplyShading_PS();
    }
}
