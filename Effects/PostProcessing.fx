sampler ScreenSampler : register(s0);
sampler TextureSampler : register(s0);
sampler BackgroundSampler : register(s8);
sampler DitherSampler : register(s8);
sampler BloomBlurSampler : register(s8);
sampler LightMapSampler : register(s9);
sampler OverbrightDitherSampler : register(s10);

#define DITHER_TEXTURE_SIZE 32

float4x4 MatrixTransform;

float BrightnessMult;
float GammaRatio;
float BackgroundGamma;
float OutputGamma;
float Exposure;
float BackgroundExposure;
float BloomStrength;

float4 VibranceBoostParams1;
float2 VibranceBoostParams2;

float3x3 ColorSpaceTransform;
float3x3 InverseColorSpaceTransform;

/* Helper functions *********************************************************************/

// Dithering in sRGB isn't technically correct but the difference is too small to matter (around 10^-5)
// Also dark colors in sRGB are mapped linearly so there is no difference for dark colors
float3 DitherNoise(float2 position)
{
    return (
        (1.0 / 256) * tex2D(DitherSampler, (1.0 / DITHER_TEXTURE_SIZE) * position).r - 0.5 / 255
    ).xxx;
}

// Input color should be in output gamma
float3 Dither(float3 color, float2 position)
{
    float3 lo = (1.0 / 255) * floor(255 * color);
    float3 hi = lo + 1.0 / 255;
    float3 loLinear = pow(lo, OutputGamma);
    float3 hiLinear = pow(hi, OutputGamma);

    float3 t = (pow(color, OutputGamma) - loLinear) / (hiLinear - loLinear);
    float rand = (255.0 / 256) * tex2D(DitherSampler, (1.0 / DITHER_TEXTURE_SIZE) * position).r;
    float3 selector = step(t, rand);

    return lerp(hi, lo, selector);
}

// Not technically correct because it ignores gamma, but cheap and decent quality
float4 OverbrightDither(float2 position, float4 color)
{
    float noise
        = (1.0 / 256) * tex2D(OverbrightDitherSampler, (1.0 / DITHER_TEXTURE_SIZE) * position).r
        - 0.5 / 255;
    
    color.rgb += noise;
    
    return color;
}

float Luminance(float3 color)
{
    return dot(color, float3(0.2126, 0.7152, 0.0722));
}

float3 GammaToLinearColor(float3 color, float exposure, float gamma)
{
    color.rgb = max(color.rgb, 0); // prevent NaN and negative numbers
    color.rgb = pow(color.rgb, gamma);
    color.rgb = min(color.rgb, 10000); // prevent infinity
    color.rgb *= exposure;
    return color;
}

float SaturationCurve(float x)
{
    x = VibranceBoostParams1.x + VibranceBoostParams1.y * sqrt(
        VibranceBoostParams1.z + VibranceBoostParams1.w * x
    );
    return saturate(VibranceBoostParams2.x * x * (VibranceBoostParams2.y + x));
}

float3 ColorGrade(float3 x)
{
    float luminance = Luminance(x);
    if (luminance <= 0)
    {
        return x;
    }

	float minComponent = min(x.r, min(x.g, x.b));
	float saturation = saturate(1 - minComponent / luminance);
	if (saturation <= 0)
	{
	    return x;
	}
	
	float targetSaturation = SaturationCurve(saturation);
	float mult = targetSaturation / saturation;
	return max(lerp(luminance.xxx, x, mult), 0.0);
}

float3 ToneMapNaturalColor(float3 x)
{
    const float c1 = 3.25;
    const float c2 = 9.0;
    x = mul(x, ColorSpaceTransform);
    x = saturate(c1 * (x / (x + c2)));
    return saturate(mul(x, InverseColorSpaceTransform));
}

float3 ToneMapFilmicColor(float3 x)
{
    const float c1 = 2.75;
    const float c2 = 0.363636363636;
    const float c3 = 256.0;
    const float c4 = 2.0;
    const float c5 = 7.0;
    x = mul(x, ColorSpaceTransform);
    x = saturate(
        c1 * (1 - c2 / (c3 * pow(x, c4) + 1)) * (x / (x + c5))
    );
    return saturate(mul(x, InverseColorSpaceTransform));
}

float3 GammaToGammaColor(float3 color)
{
    return pow(color, GammaRatio);
}

float3 GammaToGammaDitherColor(float3 color, float2 position)
{
    return Dither(pow(color, GammaRatio), position);
}

float3 LinearToSrgbColor(float3 color)
{
    float3 lowPart = 12.92 * color;
    float3 highPart = 1.055 * pow(color, 1 / 2.4) - 0.055;
    float3 selector = step(color, 0.0031308);
    return lerp(highPart, lowPart, selector);
}

float3 LinearToSrgbDitherColor(float3 color, float2 position)
{
    return LinearToSrgbColor(color) + DitherNoise(position);
}

float3 GammaToSrgbColor(float3 color)
{
    return LinearToSrgbColor(pow(color, GammaRatio));
}

float3 GammaToSrgbDitherColor(float3 color, float2 position)
{
    return LinearToSrgbColor(pow(color, GammaRatio)) + DitherNoise(position);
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

void Overbright_VS(
    float4 position : POSITION0,
    inout float2 texCoord : TEXCOORD0,
    out float2 lightTexCoord : TEXCOORD1,
    out float4 screenPos : SV_Position
)
{
    screenPos = position;
    lightTexCoord = mul(float4(texCoord, 0, 1), MatrixTransform).xy;
}


void Brighten_VS(
    float4 position : POSITION0,
    inout float2 texCoord : TEXCOORD0,
    inout float4 color : COLOR0,
    out float4 screenPos : SV_Position
)
{
    screenPos = mul(position, MatrixTransform);
    color.rgb *= BrightnessMult;
}

/* Pixel shaders ************************************************************************/

float4 SpriteBatch_PS(float2 coords : TEXCOORD0, float4 color : COLOR0) : COLOR0
{
    return color * tex2D(TextureSampler, coords);
}

float4 CombineLayers_PS(float2 coords : TEXCOORD0) : COLOR0
{
    float4 foregroundColor = tex2D(ScreenSampler, coords);
    float4 backgroundColor = tex2D(BackgroundSampler, coords);
    return (1 - foregroundColor.a) * backgroundColor + foregroundColor;
}

float4 OverbrightCombineLayers_PS(
    float2 coords : TEXCOORD0,
    float2 lightTexCoord : TEXCOORD1
) : COLOR0
{
    float4 foregroundColor = tex2D(ScreenSampler, coords);
    float4 backgroundColor = tex2D(BackgroundSampler, coords);
    float4 lightColor = tex2D(LightMapSampler, lightTexCoord);
    foregroundColor.rgb *= max(lightColor.rgb, 1);
    return (1 - foregroundColor.a) * backgroundColor + foregroundColor;
}

float4 OverbrightCombineLayersDithered_PS(
    float2 coords : TEXCOORD0,
    float2 lightTexCoord : TEXCOORD1,
    float4 position : SV_Position
) : COLOR0
{
    float4 foregroundColor = tex2D(ScreenSampler, coords);
    float4 backgroundColor = tex2D(BackgroundSampler, coords);
    float4 lightColor = tex2D(LightMapSampler, lightTexCoord);
    foregroundColor.rgb *= max(lightColor.rgb, 1);
    return OverbrightDither(
        position,
        saturate((1 - foregroundColor.a) * backgroundColor + foregroundColor)
    );
}

float4 Overbright_PS(
    float2 coords : TEXCOORD0,
    float2 lightTexCoord : TEXCOORD1
) : COLOR0
{
    float4 color = tex2D(ScreenSampler, coords);
    float4 lightColor = tex2D(LightMapSampler, lightTexCoord);
    color.rgb *= max(lightColor.rgb, 1);
    return color;
}

float4 OverbrightDithered_PS(
    float2 coords : TEXCOORD0,
    float2 lightTexCoord : TEXCOORD1,
    float4 position : SV_Position
) : COLOR0
{
    float4 color = tex2D(ScreenSampler, coords);
    float4 lightColor = tex2D(LightMapSampler, lightTexCoord);
    color.rgb *= max(lightColor.rgb, 1);
    return OverbrightDither(position, color);
}

float4 CombineLayersGammaToLinearColor(float4 foregroundColor, float4 backgroundColor)
{
    foregroundColor.rgb = GammaToLinearColor(foregroundColor.rgb, Exposure, GammaRatio);
    backgroundColor.rgb = GammaToLinearColor(backgroundColor.rgb, BackgroundExposure, BackgroundGamma);
    foregroundColor.a = saturate(foregroundColor.a);
    backgroundColor.a = saturate(backgroundColor.a);
    return (1 - foregroundColor.a) * backgroundColor + foregroundColor;
}

float4 OverbrightCombineLayersGammaToLinear_PS(
    float2 coords : TEXCOORD0,
    float2 lightTexCoord : TEXCOORD1
) : COLOR0
{
    float4 foregroundColor = tex2D(ScreenSampler, coords);
    float4 backgroundColor = tex2D(BackgroundSampler, coords);
    float4 lightColor = tex2D(LightMapSampler, lightTexCoord);
    foregroundColor.rgb *= max(lightColor.rgb, 1);
    return CombineLayersGammaToLinearColor(foregroundColor, backgroundColor);
}

float4 OverbrightCombineLayersGammaToLinearColorGraded_PS(
    float2 coords : TEXCOORD0,
    float2 lightTexCoord : TEXCOORD1
) : COLOR0
{
    float4 foregroundColor = tex2D(ScreenSampler, coords);
    float4 backgroundColor = tex2D(BackgroundSampler, coords);
    float4 lightColor = tex2D(LightMapSampler, lightTexCoord);
    foregroundColor.rgb *= max(lightColor.rgb, 1);
    float4 color = CombineLayersGammaToLinearColor(foregroundColor, backgroundColor);
    color.rgb = ColorGrade(color.rgb);
    return color;
}

float4 OverbrightGammaToLinear_PS(
    float2 coords : TEXCOORD0,
    float2 lightTexCoord : TEXCOORD1
) : COLOR0
{
    float4 color = tex2D(ScreenSampler, coords);
    color.a = saturate(color.a);
    float4 lightColor = tex2D(LightMapSampler, lightTexCoord);
    color.rgb *= max(lightColor.rgb, 1);
    color.rgb = GammaToLinearColor(color.rgb, Exposure, GammaRatio);
    return color;
}

float4 OverbrightGammaToLinearColorGraded_PS(
    float2 coords : TEXCOORD0,
    float2 lightTexCoord : TEXCOORD1
) : COLOR0
{
    float4 color = tex2D(ScreenSampler, coords);
    color.a = saturate(color.a);
    float4 lightColor = tex2D(LightMapSampler, lightTexCoord);
    color.rgb *= max(lightColor.rgb, 1);
    color.rgb = ColorGrade(GammaToLinearColor(color.rgb, Exposure, GammaRatio));
    return color;
}

float4 ToneMapNaturalToGammaDither_PS(
    float2 coords : TEXCOORD0, float2 position : SV_Position
) : COLOR0
{
    float4 color = tex2D(ScreenSampler, coords);
    color.rgb = ToneMapNaturalColor(color.rgb);
    color.rgb = GammaToGammaDitherColor(color.rgb, position);
    return color;
}

float4 ToneMapNaturalToGammaNoDither_PS(float2 coords : TEXCOORD0) : COLOR0
{
    float4 color = tex2D(ScreenSampler, coords);
    color.rgb = ToneMapNaturalColor(color.rgb);
    color.rgb = GammaToGammaColor(color.rgb);
    return color;
}

float4 ToneMapNaturalToSrgbDither_PS(
    float2 coords : TEXCOORD0, float2 position : SV_Position
) : COLOR0
{
    float4 color = tex2D(ScreenSampler, coords);
    color.rgb = ToneMapNaturalColor(color.rgb);
    color.rgb = LinearToSrgbDitherColor(color.rgb, position);
    return color;
}

float4 ToneMapNaturalToSrgbNoDither_PS(float2 coords : TEXCOORD0) : COLOR0
{
    float4 color = tex2D(ScreenSampler, coords);
    color.rgb = ToneMapNaturalColor(color.rgb);
    color.rgb = LinearToSrgbColor(color.rgb);
    return color;
}

float4 ToneMapFilmicToGammaDither_PS(
    float2 coords : TEXCOORD0, float2 position : SV_Position
) : COLOR0
{
    float4 color = tex2D(ScreenSampler, coords);
    color.rgb = ToneMapFilmicColor(color.rgb);
    color.rgb = GammaToGammaDitherColor(color.rgb, position);
    return color;
}

float4 ToneMapFilmicToGammaNoDither_PS(float2 coords : TEXCOORD0) : COLOR0
{
    float4 color = tex2D(ScreenSampler, coords);
    color.rgb = ToneMapFilmicColor(color.rgb);
    color.rgb = GammaToGammaColor(color.rgb);
    return color;
}

float4 ToneMapFilmicToSrgbDither_PS(
    float2 coords : TEXCOORD0, float2 position : SV_Position
) : COLOR0
{
    float4 color = tex2D(ScreenSampler, coords);
    color.rgb = ToneMapFilmicColor(color.rgb);
    color.rgb = LinearToSrgbDitherColor(color.rgb, position);
    return color;
}

float4 ToneMapFilmicToSrgbNoDither_PS(float2 coords : TEXCOORD0) : COLOR0
{
    float4 color = tex2D(ScreenSampler, coords);
    color.rgb = ToneMapFilmicColor(color.rgb);
    color.rgb = LinearToSrgbColor(color.rgb);
    return color;
}

float4 GammaToGammaDither_PS(
    float2 coords : TEXCOORD0, float2 position : SV_Position
) : COLOR0
{
    float4 color = tex2D(ScreenSampler, coords);
    color.rgb = GammaToGammaDitherColor(max(color.rgb, 0), position);
    return color;
}

float4 GammaToGammaNoDither_PS(float2 coords : TEXCOORD0) : COLOR0
{
    float4 color = tex2D(ScreenSampler, coords);
    color.rgb = GammaToGammaColor(max(color.rgb, 0));
    return color;
}

float4 GammaToSrgbDither_PS(
    float2 coords : TEXCOORD0, float2 position : SV_Position
) : COLOR0
{
    float4 color = tex2D(ScreenSampler, coords);
    color.rgb = GammaToSrgbDitherColor(max(color.rgb, 0), position);
    return color;
}

float4 GammaToSrgbNoDither_PS(float2 coords : TEXCOORD0) : COLOR0
{
    float4 color = tex2D(ScreenSampler, coords);
    color.rgb = GammaToSrgbColor(max(color.rgb, 0));
    return color;
}

float4 BloomComposite_PS(float2 coords : TEXCOORD0) : COLOR0
{
    float4 color = tex2D(ScreenSampler, coords);
    float3 bloomColor = tex2D(BloomBlurSampler, coords).rgb;
    color.rgb += BloomStrength * bloomColor;
    return color;
}

/* Techniques ***************************************************************************/

technique Brighten
{
    pass Pass1
    {
        VertexShader = compile vs_3_0 Brighten_VS();
        PixelShader = compile ps_3_0 SpriteBatch_PS();
    }
}

technique CombineLayers
{
    pass Pass1
    {
        VertexShader = compile vs_3_0 Blit_VS();
        PixelShader = compile ps_3_0 CombineLayers_PS();
    }
}

technique OverbrightCombineLayers
{
    pass Pass1
    {
        VertexShader = compile vs_3_0 Overbright_VS();
        PixelShader = compile ps_3_0 OverbrightCombineLayers_PS();
    }
}

technique OverbrightCombineLayersDithered
{
    pass Pass1
    {
        VertexShader = compile vs_3_0 Overbright_VS();
        PixelShader = compile ps_3_0 OverbrightCombineLayersDithered_PS();
    }
}

technique Overbright
{
    pass Pass1
    {
        VertexShader = compile vs_3_0 Overbright_VS();
        PixelShader = compile ps_3_0 Overbright_PS();
    }
}

technique OverbrightDithered
{
    pass Pass1
    {
        VertexShader = compile vs_3_0 Overbright_VS();
        PixelShader = compile ps_3_0 OverbrightDithered_PS();
    }
}

technique OverbrightCombineLayersGammaToLinear
{
    pass Pass1
    {
        VertexShader = compile vs_3_0 Overbright_VS();
        PixelShader = compile ps_3_0 OverbrightCombineLayersGammaToLinear_PS();
    }
}

technique OverbrightCombineLayersGammaToLinearColorGraded
{
    pass Pass1
    {
        VertexShader = compile vs_3_0 Overbright_VS();
        PixelShader = compile ps_3_0 OverbrightCombineLayersGammaToLinearColorGraded_PS();
    }
}

technique OverbrightGammaToLinear
{
    pass Pass1
    {
        VertexShader = compile vs_3_0 Overbright_VS();
        PixelShader = compile ps_3_0 OverbrightGammaToLinear_PS();
    }
}

technique OverbrightGammaToLinearColorGraded
{
    pass Pass1
    {
        VertexShader = compile vs_3_0 Overbright_VS();
        PixelShader = compile ps_3_0 OverbrightGammaToLinearColorGraded_PS();
    }
}

technique ToneMapNaturalToGammaDither
{
    pass Pass1
    {
        VertexShader = compile vs_3_0 Blit_VS();
        PixelShader = compile ps_3_0 ToneMapNaturalToGammaDither_PS();
    }
}

technique ToneMapNaturalToGammaNoDither
{
    pass Pass1
    {
        VertexShader = compile vs_3_0 Blit_VS();
        PixelShader = compile ps_3_0 ToneMapNaturalToGammaNoDither_PS();
    }
}

technique ToneMapNaturalToSrgbDither
{    
    pass Pass1
    {
        VertexShader = compile vs_3_0 Blit_VS();
        PixelShader = compile ps_3_0 ToneMapNaturalToSrgbDither_PS();
    }
}

technique ToneMapNaturalToSrgbNoDither
{    
    pass Pass1
    {
        VertexShader = compile vs_3_0 Blit_VS();
        PixelShader = compile ps_3_0 ToneMapNaturalToSrgbNoDither_PS();
    }
}

technique ToneMapFilmicToGammaDither
{
    pass Pass1
    {
        VertexShader = compile vs_3_0 Blit_VS();
        PixelShader = compile ps_3_0 ToneMapFilmicToGammaDither_PS();
    }
}

technique ToneMapFilmicToGammaNoDither
{
    pass Pass1
    {
        VertexShader = compile vs_3_0 Blit_VS();
        PixelShader = compile ps_3_0 ToneMapFilmicToGammaNoDither_PS();
    }
}

technique ToneMapFilmicToSrgbDither
{    
    pass Pass1
    {
        VertexShader = compile vs_3_0 Blit_VS();
        PixelShader = compile ps_3_0 ToneMapFilmicToSrgbDither_PS();
    }
}

technique ToneMapFilmicToSrgbNoDither
{    
    pass Pass1
    {
        VertexShader = compile vs_3_0 Blit_VS();
        PixelShader = compile ps_3_0 ToneMapFilmicToSrgbNoDither_PS();
    }
}

technique GammaToGammaDither
{
    pass Pass1
    {
        VertexShader = compile vs_3_0 Blit_VS();
        PixelShader = compile ps_3_0 GammaToGammaDither_PS();
    }
}

technique GammaToGammaNoDither
{
    pass Pass1
    {
        VertexShader = compile vs_3_0 Blit_VS();
        PixelShader = compile ps_3_0 GammaToGammaNoDither_PS();
    }
}

technique GammaToSrgbDither
{    
    pass Pass1
    {
        VertexShader = compile vs_3_0 Blit_VS();
        PixelShader = compile ps_3_0 GammaToSrgbDither_PS();
    }
}

technique GammaToSrgbNoDither
{    
    pass Pass1
    {
        VertexShader = compile vs_3_0 Blit_VS();
        PixelShader = compile ps_3_0 GammaToSrgbNoDither_PS();
    }
}

technique BloomComposite
{    
    pass Pass1
    {
        VertexShader = compile vs_3_0 Blit_VS();
        PixelShader = compile ps_3_0 BloomComposite_PS();
    }
}
