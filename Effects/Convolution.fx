sampler TextureSampler : register(s0);

sampler RedSampler : register(s8);
sampler GreenSampler : register(s9);
sampler BlueSampler : register(s10);
sampler KernelRedSampler : register(s11);
sampler KernelGreenSampler : register(s12);
sampler KernelBlueSampler : register(s13);

float2 Scale;
float2 InputHalfPixelSize;
float2 OutputHalfPixelSize;
float InputMult;

float ButterflySize;
float InverseButterflySize;
float ButterflyExponentMult;

struct FFT_Output
{
    float4 Red : SV_Target0;
    float4 Green : SV_Target1;
    float4 Blue : SV_Target2;
};

/* Helper functions *********************************************************************/

float2 MultiplyComplex(float2 a, float2 b)
{
    return float2(a.x * b.x - a.y * b.y, a.x * b.y + a.y * b.x);
}

float SquaredMagnitude(float2 x)
{
    return dot(x, x);
}

float2 ExpImaginary(float imaginaryPart)
{
    float2 result;
    sincos(imaginaryPart, result.y, result.x);
    return result;
}

float3 SampleOrBlack(float2 texCoord)
{
    float3 color = tex2D(TextureSampler, texCoord).rgb;
    if (texCoord.x < 0 || texCoord.y < 0 || texCoord.x > 1 || texCoord.y > 1)
    {
        color *= 0.0;
    }
    
    return color;
}

float4 SampleBaseLOD(sampler2D tex, float2 texCoord)
{
    return tex2Dlod(tex, float4(texCoord, 0, 0));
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

void Padding_VS(
    float4 position : POSITION0,
    inout float2 texCoord : TEXCOORD0,
    out float4 screenPos : SV_Position
)
{
    texCoord = Scale * (texCoord - 0.5) + 0.5;
    screenPos = position;
}

/* Pixel shaders ************************************************************************/

FFT_Output ZeroPadding_PS(float2 texCoord : TEXCOORD0)
{
    FFT_Output result = (FFT_Output)0;

    float3 color = InputMult * SampleOrBlack(texCoord);
    result.Red.x = color.r;
    result.Green.x = color.g;
    result.Blue.x = color.b;

    return result;
}

float4 FinalPassFFT_PS(float2 texCoord : TEXCOORD0) : SV_Target
{
    return float4(
        tex2D(RedSampler, texCoord).x,
        tex2D(GreenSampler, texCoord).x,
        tex2D(BlueSampler, texCoord).x,
        1.0
    );
}

// https://en.wikipedia.org/wiki/Cooley%E2%80%93Tukey_FFT_algorithm

FFT_Output HorizontalFFT_PS(float2 texCoord : TEXCOORD0)
{
    FFT_Output result = (FFT_Output)0;

    bool isSecond = texCoord.x > 0.5;
    float offset = InverseButterflySize * frac(ButterflySize * texCoord.x);
    float2 coord1 = float2(
        2.0 * (texCoord.x - (isSecond ? 0.5 : 0.0) - offset) + offset,
        texCoord.y
    );
    float2 coord2 = float2(coord1.x + InverseButterflySize, texCoord.y);
    
    float2 pRed = tex2D(RedSampler, coord1).xy;
    float2 pGreen = tex2D(GreenSampler, coord1).xy;
    float2 pBlue = tex2D(BlueSampler, coord1).xy;

    float k = floor(0.5 * ButterflySize * frac(2.0 * texCoord.x));
    float2 mult = ExpImaginary(ButterflyExponentMult * k);
    float2 qRed = MultiplyComplex(mult, tex2D(RedSampler, coord2).xy);
    float2 qGreen = MultiplyComplex(mult, tex2D(GreenSampler, coord2).xy);
    float2 qBlue = MultiplyComplex(mult, tex2D(BlueSampler, coord2).xy);
    
    result.Red.xy = pRed + (isSecond ? -qRed : qRed);
    result.Green.xy = pGreen + (isSecond ? -qGreen : qGreen);
    result.Blue.xy = pBlue + (isSecond ? -qBlue : qBlue);
    
    return result;
}

FFT_Output VerticalFFT_PS(float2 texCoord : TEXCOORD0)
{
    FFT_Output result = (FFT_Output)0;

    bool isSecond = texCoord.y > 0.5;
    float offset = InverseButterflySize * frac(ButterflySize * texCoord.y);
    float2 coord1 = float2(
        texCoord.x,
        2.0 * (texCoord.y - (isSecond ? 0.5 : 0.0) - offset) + offset
    );
    float2 coord2 = float2(texCoord.x, coord1.y + InverseButterflySize);
    
    float2 pRed = tex2D(RedSampler, coord1).xy;
    float2 pGreen = tex2D(GreenSampler, coord1).xy;
    float2 pBlue = tex2D(BlueSampler, coord1).xy;

    float k = floor(0.5 * ButterflySize * frac(2.0 * texCoord.y));
    float2 mult = ExpImaginary(ButterflyExponentMult * k);
    float2 qRed = MultiplyComplex(mult, tex2D(RedSampler, coord2).xy);
    float2 qGreen = MultiplyComplex(mult, tex2D(GreenSampler, coord2).xy);
    float2 qBlue = MultiplyComplex(mult, tex2D(BlueSampler, coord2).xy);
    
    result.Red.xy = pRed + (isSecond ? -qRed : qRed);
    result.Green.xy = pGreen + (isSecond ? -qGreen : qGreen);
    result.Blue.xy = pBlue + (isSecond ? -qBlue : qBlue);
    
    return result;
}

FFT_Output MultiplyFFTs_PS(float2 texCoord : TEXCOORD0)
{
    FFT_Output result = (FFT_Output)0;
    result.Red.xy = MultiplyComplex(
        tex2D(RedSampler, texCoord).xy,
        tex2D(KernelRedSampler, texCoord).xy
    );
    result.Green.xy = MultiplyComplex(
        tex2D(GreenSampler, texCoord).xy,
        tex2D(KernelGreenSampler, texCoord).xy
    );
    result.Blue.xy = MultiplyComplex(
        tex2D(BlueSampler, texCoord).xy,
        tex2D(KernelBlueSampler, texCoord).xy
    );
    return result;
}

float4 SquareMagnitudeFFT_PS(float2 texCoord : TEXCOORD0) : SV_Target
{
    float2 distanceCoord = Scale * (frac(texCoord - OutputHalfPixelSize + 0.5) - 0.5);
    // need to stop at 75% of the margin because the red channel will scale it outward again
    float mult = 1 - smoothstep(0.75 * 0.75, 0.75, length(distanceCoord));
    return float4(
        mult * float3(
            SquaredMagnitude(tex2D(RedSampler, texCoord).xy),
            SquaredMagnitude(tex2D(GreenSampler, texCoord).xy),
            SquaredMagnitude(tex2D(BlueSampler, texCoord).xy)
        ),
        1
    );
}

float4 DimCenterPSF_PS(float2 texCoord : TEXCOORD0) : SV_Target
{
    float2 pixelSize = 2.0 * InputHalfPixelSize;
    float3 color;
    [branch]
    if (texCoord.x < pixelSize.x && texCoord.y < pixelSize.y)
    {
        // dim the center pixel because the convolved image will be added to the original image later
        color = max(
            max(
                max(
                    SampleBaseLOD(TextureSampler, texCoord + float2(-pixelSize.x, -pixelSize.y)).rgb,
                    SampleBaseLOD(TextureSampler, texCoord + float2(0, -pixelSize.y)).rgb
                ),
                max(
                    SampleBaseLOD(TextureSampler, texCoord + float2(pixelSize.x, -pixelSize.y)).rgb,
                    SampleBaseLOD(TextureSampler, texCoord + float2(-pixelSize.x, 0)).rgb
                )
            ),
            max(
                max(
                    SampleBaseLOD(TextureSampler, texCoord + float2(pixelSize.x, 0)).rgb,
                    SampleBaseLOD(TextureSampler, texCoord + float2(-pixelSize.x, pixelSize.y)).rgb
                ),
                max(
                    SampleBaseLOD(TextureSampler, texCoord + float2(0, pixelSize.y)).rgb,
                    SampleBaseLOD(TextureSampler, texCoord + float2(pixelSize.x, pixelSize.y)).rgb
                )
            )
        );
    }
    else
    {
        color = SampleBaseLOD(TextureSampler, texCoord);
    }

    return float4(color, 1);
}

float4 ScaleChannelsPSF_PS(float2 texCoord : TEXCOORD0) : SV_Target
{
    texCoord = Scale * (frac(texCoord - OutputHalfPixelSize + 0.5) - 0.5);
    return float4(
        tex2D(
            TextureSampler, 
            clamp((465.0 / 610.0) * texCoord + InputHalfPixelSize, -0.5, 0.5)
        ).r,
        tex2D(
            TextureSampler,
            clamp((465.0 / 555.0) * texCoord + InputHalfPixelSize, -0.5, 0.5)
        ).g,
        tex2D(
            TextureSampler,
            clamp(texCoord + InputHalfPixelSize, -0.5, 0.5)
        ).b,
        1
    );
}

/* Techniques ***************************************************************************/

technique ZeroPadding
{
    pass Pass1
    {
        VertexShader = compile vs_3_0 Padding_VS();
        PixelShader = compile ps_3_0 ZeroPadding_PS();
    }
}

technique FinalPassFFT
{
    pass Pass1
    {
        VertexShader = compile vs_3_0 Padding_VS();
        PixelShader = compile ps_3_0 FinalPassFFT_PS();
    }
}

technique HorizontalFFT
{
    pass Pass1
    {
        VertexShader = compile vs_3_0 Blit_VS();
        PixelShader = compile ps_3_0 HorizontalFFT_PS();
    }
}

technique VerticalFFT
{
    pass Pass1
    {
        VertexShader = compile vs_3_0 Blit_VS();
        PixelShader = compile ps_3_0 VerticalFFT_PS();
    }
}

technique MultiplyFFTs
{
    pass Pass1
    {
        VertexShader = compile vs_3_0 Blit_VS();
        PixelShader = compile ps_3_0 MultiplyFFTs_PS();
    }
}

technique SquareMagnitudeFFT
{
    pass Pass1
    {
        VertexShader = compile vs_3_0 Blit_VS();
        PixelShader = compile ps_3_0 SquareMagnitudeFFT_PS();
    }
}

technique DimCenterPSF
{
    pass Pass1
    {
        VertexShader = compile vs_3_0 Blit_VS();
        PixelShader = compile ps_3_0 DimCenterPSF_PS();
    }
}

technique ScaleChannelsPSF
{
    pass Pass1
    {
        VertexShader = compile vs_3_0 Blit_VS();
        PixelShader = compile ps_3_0 ScaleChannelsPSF_PS();
    }
}
