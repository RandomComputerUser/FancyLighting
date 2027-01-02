sampler ScreenSampler : register(s0);

sampler DepthSampler : register(s8);
sampler WaterSampler : register(s9);
sampler NoiseSampler : register(s10);

float4x4 DepthTransform;
float4x4 WaterTransform;
float4x4 NoiseTransform;

float InverseDepthTexHeight;
float2 NoisePixelSize;
float Phase;
float FadeBegin;
float FadeEnd;
float HeightMult;

float ReflectionStrength;

#define DEPTH_MULT (65535.0 / 256.0)
#define DEPTH_BASE (-1.0)
// use 256.5 instead of 256.0 so that values of 256 definitely are <= this value
#define ZERO_DEPTH (256.5 / 65535.0)

#define MAX_DEPTH 10.0
#define DEPTH_DECAY_RATE 0.5
#define CEILING_DECAY_RATE 1.0

#define TAU 6.2831853071
#define NOISE_AMPLITUDE 1.0
#define RIPPLE_FREQUENCY 8.0
#define RIPPLE_AMPLITUDE 0.333
#define RIPPLE_SHADING_STRENGTH 1.0

/* Helper functions *********************************************************************/

float Linearstep(float a, float b, float x)
{
    return saturate((x - a) / (b - a));
}

struct DepthInfo
{
    float Depth;
    float Mult;
    float2 Ceiling;
    float CeilingLerp;
};

DepthInfo GetDepthInfo(float2 depthTexCoord)
{
    DepthInfo result = (DepthInfo)0;
    
    float floorY = floor(depthTexCoord.y);
    float fracY = depthTexCoord.y - floorY;
    depthTexCoord.y = InverseDepthTexHeight * (floorY + 0.5);
    float2 left = tex2Dlod(
        DepthSampler, 
        float4(depthTexCoord - float2(0, InverseDepthTexHeight), 0, 0)
    ).rg;
    float4 mid = tex2Dlod(
        DepthSampler,
        float4(depthTexCoord, 0, 0)
    );
    float2 right = tex2Dlod(
        DepthSampler,
        float4(depthTexCoord + float2(0, InverseDepthTexHeight), 0, 0)
    ).rg;
    
    [branch]
    if (mid.a < 0.999)
    {
        return result;
    }
    
    if (mid.x > ZERO_DEPTH)
    {
        result.Depth = mid.x;
        result.Mult = 1.0;
        result.Ceiling.x = mid.y;
        
        if (fracY < 0.5 && left.x > ZERO_DEPTH)
        {
            result.Ceiling.y = left.y;
            result.CeilingLerp = 0.5 - fracY;
        }
        else if (fracY > 0.5 && right.x > ZERO_DEPTH)
        {
            result.Ceiling.y = right.y;
            result.CeilingLerp = fracY - 0.5;
        }
    }
    else if (left.x > ZERO_DEPTH && right.x > ZERO_DEPTH)
    {
        if (fracY < 0.5)
        {
            result.Depth = left.x;
            result.Mult = 1.0 - smoothstep(0.0, 0.5, fracY);
            result.Ceiling.x = left.y;
        }
        else if (fracY > 0.5)
        {
            result.Depth = right.x;
            result.Mult = smoothstep(0.5, 1.0, fracY);
            result.Ceiling.x = right.y;
        }
    }
    else if (left.x > ZERO_DEPTH)
    {
        result.Depth = left.x;
        result.Mult = 1.0 - smoothstep(0.0, 1.0, fracY);
        result.Ceiling.x = left.y;
    }
    else if (right.x > ZERO_DEPTH)
    {
        result.Depth = right.x;
        result.Mult = smoothstep(0.0, 1.0, fracY);
        result.Ceiling.x = right.y;
    }
    
    result.Depth = DEPTH_MULT * result.Depth + DEPTH_BASE;
    result.Ceiling *= DEPTH_MULT;
    return result;
}

struct RippleInfo
{
    float Offset;
    float Mult;
};

RippleInfo GetRipple(float2 texCoord)
{
    RippleInfo result;
    
    float up = tex2Dlod(
        NoiseSampler,
        float4(texCoord + float2(0, -0.5 * NoisePixelSize.y), 0, 0)
    ).r;
    float down = tex2Dlod(
        NoiseSampler,
        float4(texCoord + float2(0, 0.5 * NoisePixelSize.y), 0, 0)
    ).r;
    float phase = NOISE_AMPLITUDE * TAU * (0.5 * (up + down) - 0.5);
    float phaseDerivative = NOISE_AMPLITUDE * TAU * (down - up);
    
    phase += RIPPLE_FREQUENCY * TAU * (texCoord.y + Phase);
    phaseDerivative += RIPPLE_FREQUENCY * TAU * NoisePixelSize.y;

    float wave;
    float waveDerivative;
    sincos(phase, wave, waveDerivative);
    wave = RIPPLE_AMPLITUDE * exp2(wave + 1.0);
    waveDerivative *= log(2.0) * wave * phaseDerivative;
    wave -= RIPPLE_AMPLITUDE;
    
    result.Offset = wave;
    result.Mult = 1.0 / max(1.0 - RIPPLE_SHADING_STRENGTH * waveDerivative, 0.5);
    result.Mult = clamp(result.Mult, 0.1, 2.0);
    return result;
}

/* Vertex shaders ***********************************************************************/

void WaterReflection_VS(
    float4 position : POSITION0,
    inout float2 texCoord : TEXCOORD0,
    out float2 depthTexCoord : TEXCOORD1,
    out float2 waterTexCoord : TEXCOORD2,
    out float2 noiseTexCoord : TEXCOORD3,
    out float4 screenPos : SV_Position
)
{
    screenPos = position;
    depthTexCoord = mul(float4(texCoord, 0, 1), DepthTransform).xy;
    waterTexCoord = mul(float4(texCoord, 0, 1), WaterTransform).xy;
    noiseTexCoord = mul(float4(texCoord, 0, 1), NoiseTransform).xy;
}

/* Pixel shaders ************************************************************************/

float4 WaterReflection_PS(
    float2 texCoord : TEXCOORD0,
    float2 depthTexCoord : TEXCOORD1,
    float2 waterTexCoord : TEXCOORD2,
    float2 noiseTexCoord : TEXCOORD3
) : COLOR0
{
    float4 screenColor = saturate(tex2D(ScreenSampler, texCoord));
    float4 waterColor = saturate(tex2D(WaterSampler, waterTexCoord));
    
    [branch]
    if (waterColor.a < 0.001)
    {
        return screenColor;
    }
    
    DepthInfo depthInfo = GetDepthInfo(depthTexCoord);
    
    [branch]
    if (depthInfo.Depth <= 0.0)
    {
        return screenColor;
    }
    
    RippleInfo ripple = GetRipple(noiseTexCoord);
    float height = 2.0 * depthInfo.Depth + ripple.Offset;
    float2 reflectionTexCoord = float2(texCoord.x, texCoord.y - HeightMult * height);
    
    float reflectionMult = ReflectionStrength * waterColor.a * depthInfo.Mult * ripple.Mult;
    reflectionMult *= Linearstep(FadeEnd, FadeBegin, reflectionTexCoord.y);
    reflectionMult *= exp2(-DEPTH_DECAY_RATE * depthInfo.Depth);
    reflectionMult *= lerp(
        exp2(min(CEILING_DECAY_RATE * (depthInfo.Ceiling.x - height), 0.0)),
        exp2(min(CEILING_DECAY_RATE * (depthInfo.Ceiling.y - height), 0.0)),
        depthInfo.CeilingLerp
    );
    
    screenColor.rgb = pow(screenColor.rgb, 2.2);
    screenColor.rgb += 
        reflectionMult
        * pow(saturate(tex2Dlod(ScreenSampler, float4(reflectionTexCoord, 0, 0))), 2.2);
    screenColor.rgb = pow(max(screenColor.rgb, 0), 1.0 / 2.2);
    return screenColor;
}

float4 WaterReflectionHiDef_PS(
    float2 texCoord : TEXCOORD0,
    float2 depthTexCoord : TEXCOORD1,
    float2 waterTexCoord : TEXCOORD2,
    float2 noiseTexCoord : TEXCOORD3
) : COLOR0
{
    float4 screenColor = max(tex2D(ScreenSampler, texCoord), 0);
    float4 waterColor = saturate(tex2D(WaterSampler, waterTexCoord));
    
    [branch]
    if (waterColor.a < 0.001)
    {
        return screenColor;
    }
    
    DepthInfo depthInfo = GetDepthInfo(depthTexCoord);
    
    [branch]
    if (depthInfo.Depth <= 0.0)
    {
        return screenColor;
    }
    
    RippleInfo ripple = GetRipple(noiseTexCoord);
    float height = 2.0 * depthInfo.Depth + ripple.Offset;
    float2 reflectionTexCoord = float2(texCoord.x, texCoord.y - HeightMult * height);
    
    float reflectionMult = ReflectionStrength * waterColor.a * depthInfo.Mult * ripple.Mult;
    reflectionMult *= Linearstep(FadeEnd, FadeBegin, reflectionTexCoord.y);
    reflectionMult *= exp2(-DEPTH_DECAY_RATE * depthInfo.Depth);
    reflectionMult *= lerp(
        exp2(min(CEILING_DECAY_RATE * (depthInfo.Ceiling.x - height), 0.0)),
        exp2(min(CEILING_DECAY_RATE * (depthInfo.Ceiling.y - height), 0.0)),
        depthInfo.CeilingLerp
    );
    
    screenColor.rgb +=
        reflectionMult
        * tex2Dlod(ScreenSampler, float4(reflectionTexCoord, 0, 0));
    return screenColor;
}

/* Techniques ***************************************************************************/

technique WaterReflection
{
    pass Pass1
    {
        VertexShader = compile vs_3_0 WaterReflection_VS();
        PixelShader = compile ps_3_0 WaterReflection_PS();
    }
}

technique WaterReflectionHiDef
{
    pass Pass1
    {
        VertexShader = compile vs_3_0 WaterReflection_VS();
        PixelShader = compile ps_3_0 WaterReflectionHiDef_PS();
    }
}
