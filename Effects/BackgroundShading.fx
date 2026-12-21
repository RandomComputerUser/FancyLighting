sampler TextureSampler : register(s0);

sampler GradientsSampler : register(s8);

float4x4 MatrixTransform;

float Scale;

float2 SkyLightGradient;
float InverseGamma;

/* Vertex shaders ***********************************************************************/

void SpriteBatch_VS(
    float4 position : POSITION0,
    inout float2 texCoord : TEXCOORD0,
    inout float4 color : COLOR0,
    out float4 screenPos : SV_Position
)
{
    screenPos = mul(position, MatrixTransform);
}

void Padding_VS(
    float4 position : POSITION0,
    inout float2 texCoord : TEXCOORD0,
    out float4 screenPos : SV_Position
)
{
    screenPos = position;
    texCoord.y = Scale * (texCoord.y - 0.5) + 0.5;
}

/* Pixel shaders ************************************************************************/

float4 Padding_PS(float2 texCoord : TEXCOORD0) : COLOR0
{
    float4 texColor = tex2D(TextureSampler, texCoord);
    if (texCoord.y < 0.0)
    {
        texColor *= 0.0;
    }
    
    return texColor;
}

float4 BackgroundShading_PS(float2 texCoord : TEXCOORD0, float4 color : COLOR0) : COLOR0
{
    float4 backgroundColor = color * tex2D(TextureSampler, texCoord);
    float2 gradient = tex2D(GradientsSampler, texCoord).xy;
    
    gradient *= float2(
        sign(ddx(texCoord.x)),
        sign(ddy(texCoord.y))
    );
    
    float shadingMult = dot(gradient, SkyLightGradient) + 1.0;
    
    backgroundColor.rgb *= pow(max(shadingMult, 0.25), InverseGamma);
    return backgroundColor;
}

/* Techniques ***************************************************************************/

technique Padding
{
    pass Pass1
    {
        VertexShader = compile vs_3_0 Padding_VS();
        PixelShader = compile ps_3_0 Padding_PS();
    }
}

technique BackgroundShading
{
    pass Pass1
    {
        VertexShader = compile vs_3_0 SpriteBatch_VS();
        PixelShader = compile ps_3_0 BackgroundShading_PS();
    }
}
