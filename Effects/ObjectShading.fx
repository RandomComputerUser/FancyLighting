sampler TextureSampler : register(s0);
sampler LightMapSampler : register(s8);
sampler LuminanceSampler : register(s9);

float4x4 LightMapTransform;

float2 HalfPixelSize;
float2 LightGradient;
float LightLuminance;

/* Helper functions *********************************************************************/

float Luma(float3 color)
{
    return dot(max(color, 0.0), float3(0.2126, 0.7152, 0.0722));
}

float2 CalculateGradient(float2 texCoord)
{
    return float2(
        tex2D(LuminanceSampler, texCoord + float2(HalfPixelSize.x, 0)).r
          - tex2D(LuminanceSampler, texCoord - float2(HalfPixelSize.x, 0)).r,
        tex2D(LuminanceSampler, texCoord + float2(0, HalfPixelSize.y)).r
          - tex2D(LuminanceSampler, texCoord - float2(0, HalfPixelSize.y)).r
    );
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

void BlitWithLightMap_VS(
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

float4 ApplyShading_PS(
    float2 texCoord : TEXCOORD0, float2 lightTexCoord : TEXCOORD1
) : COLOR0
{
    float2 gradient = CalculateGradient(texCoord);
    float shadingMult = dot(gradient, LightGradient) + 1.0;
    
    float4 screenColor = tex2D(TextureSampler, texCoord);
    float3 lightColor = tex2D(LightMapSampler, lightTexCoord).rgb;
    float3 overbrightColor = screenColor.rgb * max(lightColor, 1.0);
    
    float shadingStrength =
        screenColor.a
        * (max(overbrightColor.r, max(overbrightColor.g, overbrightColor.b)) < 1.0 ? 1.0 : 0.0)
        * (LightLuminance / max(LightLuminance, Luma(pow(max(lightColor, 0), 2.2))));
    screenColor.rgb *= pow(max(lerp(1.0, shadingMult, shadingStrength), 0.25), 1.0 / 2.2);
    return screenColor;
}

float4 ApplyShadingHiDef_PS(
    float2 texCoord : TEXCOORD0, float2 lightTexCoord : TEXCOORD1
) : COLOR0
{
    const float brightThreshold = 0.5 * 1.2 * 1.5;
    
    float2 gradient = CalculateGradient(texCoord);
    float shadingMult = dot(gradient, LightGradient) + 1.0;
    
    float4 screenColor = tex2D(TextureSampler, texCoord);
    float3 lightColor = tex2D(LightMapSampler, lightTexCoord).rgb;
    float3 overbrightColor = screenColor.rgb * max(lightColor, 1.0);
    
    float shadingStrength =
        saturate(screenColor.a)
        * min(
            1.0 - smoothstep(
                brightThreshold,
                1.1 * brightThreshold,
                max(overbrightColor.r, max(overbrightColor.g, overbrightColor.b))
            ),
            LightLuminance / max(LightLuminance, Luma(pow(max(lightColor, 0), 2.4)))
        );
    screenColor.rgb *= pow(max(lerp(1.0, shadingMult, shadingStrength), 0.25), 1.0 / 2.4);
    return screenColor;
}

float4 GenerateGradients_PS(float2 texCoord : TEXCOORD0) : COLOR0
{
    return float4(
        tex2D(TextureSampler, texCoord + float2(HalfPixelSize.x, 0)).r
          - tex2D(TextureSampler, texCoord - float2(HalfPixelSize.x, 0)).r,
        tex2D(TextureSampler, texCoord + float2(0, HalfPixelSize.y)).r
          - tex2D(TextureSampler, texCoord - float2(0, HalfPixelSize.y)).r,
        0,
        0
    );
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

technique ApplyShading
{
    pass Pass1
    {
        VertexShader = compile vs_3_0 BlitWithLightMap_VS();
        PixelShader = compile ps_3_0 ApplyShading_PS();
    }
}

technique ApplyShadingHiDef
{
    pass Pass1
    {
        VertexShader = compile vs_3_0 BlitWithLightMap_VS();
        PixelShader = compile ps_3_0 ApplyShadingHiDef_PS();
    }
}

technique GenerateGradients
{
    pass Pass1
    {
        VertexShader = compile vs_3_0 Blit_VS();
        PixelShader = compile ps_3_0 GenerateGradients_PS();
    }
}
