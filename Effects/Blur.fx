// https://community.arm.com/cfs-file/__key/communityserver-blogs-components-weblogfiles/00-00-00-20-66/siggraph2015_2D00_mmg_2D00_marius_2D00_notes.pdf

sampler BlurSampler : register(s0);
sampler BaseTextureSampler : register(s8);

float2 PixelSize;

float Mult;
float Mult1;
float Mult2;
float Mult3;
float Mult4;

/* Helper functions *********************************************************************/

float4 SampleOrBlack(float2 coords)
{
    float4 color = tex2D(BlurSampler, coords);
    if (coords.x < 0 || coords.y < 0 || coords.x > 1 || coords.y > 1)
    {
        color *= 0.0;
    }
    
    return color;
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

/* Pixel shaders ************************************************************************/

float4 BlurDownsample_PS(float2 coords : TEXCOORD0) : COLOR0
{
    float4 sum = tex2D(BlurSampler, coords) * 4.0;
    sum += tex2D(BlurSampler, coords - PixelSize);
    sum += tex2D(BlurSampler, coords + PixelSize);
    sum += tex2D(BlurSampler, coords + float2(PixelSize.x, -PixelSize.y));
    sum += tex2D(BlurSampler, coords - float2(PixelSize.x, -PixelSize.y));
    return (1.0 / 8) * sum;
}

float4 BlurUpsample_PS(float2 coords : TEXCOORD0) : COLOR0
{
    float4 sum = tex2D(BlurSampler, coords + float2(-PixelSize.x * 2.0, 0.0));
    sum += tex2D(BlurSampler, coords + float2(-PixelSize.x, PixelSize.y)) * 2.0;
    sum += tex2D(BlurSampler, coords + float2(0.0, PixelSize.y * 2.0));
    sum += tex2D(BlurSampler, coords + float2(PixelSize.x, PixelSize.y)) * 2.0;
    sum += tex2D(BlurSampler, coords + float2(PixelSize.x * 2.0, 0.0));
    sum += tex2D(BlurSampler, coords + float2(PixelSize.x, -PixelSize.y)) * 2.0;
    sum += tex2D(BlurSampler, coords + float2(0.0, -PixelSize.y * 2.0));
    sum += tex2D(BlurSampler, coords + float2(-PixelSize.x, -PixelSize.y)) * 2.0;
    return (1.0 / 12) * sum;
}

float4 BlurUpsampleComposite_PS(float2 coords : TEXCOORD0) : COLOR0
{
    float3 blur = tex2D(BlurSampler, coords + float2(-PixelSize.x * 2.0, 0.0)).rgb;
    blur += tex2D(BlurSampler, coords + float2(-PixelSize.x, PixelSize.y)).rgb * 2.0;
    blur += tex2D(BlurSampler, coords + float2(0.0, PixelSize.y * 2.0)).rgb;
    blur += tex2D(BlurSampler, coords + float2(PixelSize.x, PixelSize.y)).rgb * 2.0;
    blur += tex2D(BlurSampler, coords + float2(PixelSize.x * 2.0, 0.0)).rgb;
    blur += tex2D(BlurSampler, coords + float2(PixelSize.x, -PixelSize.y)).rgb * 2.0;
    blur += tex2D(BlurSampler, coords + float2(0.0, -PixelSize.y * 2.0)).rgb;
    blur += tex2D(BlurSampler, coords + float2(-PixelSize.x, -PixelSize.y)).rgb * 2.0;
    
    float4 color = tex2D(BaseTextureSampler, coords);
    color.rgb += Mult * blur.rgb;
    return color;
}

float4 BlurDownsampleRed_PS(float2 coords : TEXCOORD0) : COLOR0
{
    float sum = tex2D(BlurSampler, coords).r * 4.0;
    sum += tex2D(BlurSampler, coords - PixelSize).r;
    sum += tex2D(BlurSampler, coords + PixelSize).r;
    sum += tex2D(BlurSampler, coords + float2(PixelSize.x, -PixelSize.y)).r;
    sum += tex2D(BlurSampler, coords - float2(PixelSize.x, -PixelSize.y)).r;
    return float4((1.0 / 8) * sum, 0, 0, 1);
}

float4 BlurUpsampleRed_PS(float2 coords : TEXCOORD0) : COLOR0
{
    float sum = tex2D(BlurSampler, coords + float2(-PixelSize.x * 2.0, 0.0)).r;
    sum += tex2D(BlurSampler, coords + float2(-PixelSize.x, PixelSize.y)).r * 2.0;
    sum += tex2D(BlurSampler, coords + float2(0.0, PixelSize.y * 2.0)).r;
    sum += tex2D(BlurSampler, coords + float2(PixelSize.x, PixelSize.y)).r * 2.0;
    sum += tex2D(BlurSampler, coords + float2(PixelSize.x * 2.0, 0.0)).r;
    sum += tex2D(BlurSampler, coords + float2(PixelSize.x, -PixelSize.y)).r * 2.0;
    sum += tex2D(BlurSampler, coords + float2(0.0, -PixelSize.y * 2.0)).r;
    sum += tex2D(BlurSampler, coords + float2(-PixelSize.x, -PixelSize.y)).r * 2.0;
    return float4((1.0 / 12) * sum, 0, 0, 1);
}

float4 BlurRay4_PS(float2 coords : TEXCOORD0) : COLOR0
{
    return Mult * SampleOrBlack(coords)
        + Mult1 * SampleOrBlack(coords + PixelSize)
        + Mult2 * SampleOrBlack(coords + 2.0 * PixelSize)
        + Mult3 * SampleOrBlack(coords + 3.0 * PixelSize);
}

float4 BlurRay5_PS(float2 coords : TEXCOORD0) : COLOR0
{
    return Mult * SampleOrBlack(coords)
        + Mult1 * SampleOrBlack(coords + PixelSize)
        + Mult2 * SampleOrBlack(coords + 2.0 * PixelSize)
        + Mult3 * SampleOrBlack(coords + 3.0 * PixelSize)
        + Mult4 * SampleOrBlack(coords + 4.0 * PixelSize);
}

/* Techniques ***************************************************************************/

technique BlurDownsample
{
    pass Pass1
    {
        VertexShader = compile vs_3_0 Blit_VS();
        PixelShader = compile ps_3_0 BlurDownsample_PS();
    }
}

technique BlurUpsample
{
    pass Pass1
    {
        VertexShader = compile vs_3_0 Blit_VS();
        PixelShader = compile ps_3_0 BlurUpsample_PS();
    }
}

technique BlurUpsampleComposite
{
    pass Pass1
    {
        VertexShader = compile vs_3_0 Blit_VS();
        PixelShader = compile ps_3_0 BlurUpsampleComposite_PS();
    }
}

technique BlurDownsampleRed
{  
    pass Pass1
    {
        VertexShader = compile vs_3_0 Blit_VS();
        PixelShader = compile ps_3_0 BlurDownsampleRed_PS();
    }
}

technique BlurUpsampleRed
{
    pass Pass1
    {
        VertexShader = compile vs_3_0 Blit_VS();
        PixelShader = compile ps_3_0 BlurUpsampleRed_PS();
    }
}

technique BlurRay4
{
    pass Pass1
    {
        VertexShader = compile vs_3_0 Blit_VS();
        PixelShader = compile ps_3_0 BlurRay4_PS();
    }
}

technique BlurRay5
{
    pass Pass1
    {
        VertexShader = compile vs_3_0 Blit_VS();
        PixelShader = compile ps_3_0 BlurRay5_PS();
    }
}
