namespace FancyLighting.VFX;

internal record struct ConvolutionSettings(
    int ApertureSideCount,
    float ApertureRadius,
    float AngleOffset
);

internal sealed class Convolver
{
    private static FullscreenEffect _colorFillEffect;
    private static FullscreenEffect _zeroPaddingEffect;
    private static FullscreenEffect _finalPassFFT_Effect;
    private static FullscreenEffect _horizontalFFT_Effect;
    private static FullscreenEffect _verticalFFT_Effect;
    private static FullscreenEffect _multiplyFFTs_Effect;
    private static FullscreenEffect _squareMagnitudeFFT_Effect;
    private static FullscreenEffect _scaleChannelsPSF_Effect;
    private static FullscreenEffect _blurDownsampleEffect;
    private static FullscreenEffect _blurUpsampleAndCompositeEffect;

    private int _fftWidth;
    private int _fftHeight;

    private RenderTarget2D _fftRedTargetIn;
    private RenderTarget2D _fftGreenTargetIn;
    private RenderTarget2D _fftBlueTargetIn;
    private RenderTarget2D _fftRedTargetOut;
    private RenderTarget2D _fftGreenTargetOut;
    private RenderTarget2D _fftBlueTargetOut;

    private RenderTarget2D _fftKernelRedTarget;
    private RenderTarget2D _fftKernelGreenTarget;
    private RenderTarget2D _fftKernelBlueTarget;

    private ConvolutionSettings _convolutionSettings;
    private int _margin;

    private RenderTarget2D _convolutionTarget;

    internal static void Load()
    {
        var effect = EffectLoader.Load("Convolution");
        _colorFillEffect = new(effect, "ColorFill");
        _zeroPaddingEffect = new(effect, "ZeroPadding");
        _finalPassFFT_Effect = new(effect, "FinalPassFFT");
        _horizontalFFT_Effect = new(effect, "HorizontalFFT");
        _verticalFFT_Effect = new(effect, "VerticalFFT");
        _multiplyFFTs_Effect = new(effect, "MultiplyFFTs");
        _squareMagnitudeFFT_Effect = new(effect, "SquareMagnitudeFFT");
        _scaleChannelsPSF_Effect = new(effect, "ScaleChannelsPSF");

        effect = EffectLoader.Load("Blur");
        _blurDownsampleEffect = new(effect, "BlurDownsample");
        _blurUpsampleAndCompositeEffect = new(effect, "BlurUpsampleAndComposite");
    }

    internal static void Unload()
    {
        _colorFillEffect = null;
        _zeroPaddingEffect = null;
        _finalPassFFT_Effect = null;
        _horizontalFFT_Effect = null;
        _verticalFFT_Effect = null;
        _multiplyFFTs_Effect = null;
        _squareMagnitudeFFT_Effect = null;
        _scaleChannelsPSF_Effect = null;
        _blurDownsampleEffect = null;
        _blurUpsampleAndCompositeEffect = null;
    }

    public void Dispose()
    {
        DisposeTargets();
        _fftRedTargetIn = null;
        _fftGreenTargetIn = null;
        _fftBlueTargetIn = null;
        _fftRedTargetOut = null;
        _fftGreenTargetOut = null;
        _fftBlueTargetOut = null;
        _fftKernelRedTarget = null;
        _fftKernelGreenTarget = null;
        _fftKernelBlueTarget = null;
        _convolutionTarget = null;
    }

    private void DisposeTargets()
    {
        _fftRedTargetIn?.Dispose();
        _fftGreenTargetIn?.Dispose();
        _fftBlueTargetIn?.Dispose();
        _fftRedTargetOut?.Dispose();
        _fftGreenTargetOut?.Dispose();
        _fftBlueTargetOut?.Dispose();
        _fftKernelRedTarget?.Dispose();
        _fftKernelGreenTarget?.Dispose();
        _fftKernelBlueTarget?.Dispose();
        _convolutionTarget?.Dispose();

        _fftWidth = 0;
        _fftHeight = 0;
    }

    private void EnsureConvolutionResources(
        int width,
        int height,
        float zoom,
        ConvolutionSettings convolutionSettings
    )
    {
        zoom = Math.Max(zoom, 1f);
        var targetWidth = Math.Max((int)(0.5f * width / zoom), 1);
        var targetHeight = Math.Max((int)(0.5f * height / zoom), 1);
        _margin = 256;

        convolutionSettings.ApertureSideCount = Math.Clamp(
            convolutionSettings.ApertureSideCount,
            3,
            100
        );
        convolutionSettings.ApertureRadius = Math.Clamp(
            convolutionSettings.ApertureRadius,
            0f,
            _margin
        );

        var (fftWidth, fftHeight) = GetPaddedSize(targetWidth, targetHeight, _margin);

        var rebuildKernel =
            _fftWidth != fftWidth
            || _fftHeight != fftHeight
            || !TextureUtils.IsValidTexture(_fftRedTargetIn)
            || !TextureUtils.IsValidTexture(_fftKernelRedTarget)
            || !TextureUtils.IsValidTexture(_convolutionTarget)
            || _convolutionTarget.Width != targetWidth
            || _convolutionTarget.Height != targetHeight
            || _convolutionSettings != convolutionSettings;

        if (!rebuildKernel)
        {
            return;
        }

        _convolutionSettings = convolutionSettings;
        BuildConvolutionKernel(fftWidth, fftHeight);
        _convolutionTarget?.Dispose();
        _convolutionTarget = new(
            Main.graphics.GraphicsDevice,
            targetWidth,
            targetHeight,
            false,
            SurfaceFormat.Vector4,
            DepthFormat.None,
            0,
            RenderTargetUsage.DiscardContents
        );
    }

    private void BuildConvolutionKernel(int fftWidth, int fftHeight)
    {
        var width = 2 * _margin;
        var height = 2 * _margin;
        var sideCount = _convolutionSettings.ApertureSideCount;
        var radius = _convolutionSettings.ApertureRadius;
        var angleOffset = _convolutionSettings.AngleOffset;

        var apertureTarget = new RenderTarget2D(
            Main.graphics.GraphicsDevice,
            2 * width,
            2 * height,
            false,
            SurfaceFormat.Vector4,
            DepthFormat.None,
            0,
            RenderTargetUsage.DiscardContents
        );
        var kernelTarget = new RenderTarget2D(
            Main.graphics.GraphicsDevice,
            width,
            height,
            false,
            SurfaceFormat.Vector4,
            DepthFormat.None,
            0,
            RenderTargetUsage.DiscardContents
        );

        // draw n-sided polygon

        var vertices = new VertexPositionColor[3 * sideCount];
        var scaleX = radius / (0.5f * apertureTarget.Width);
        var scaleY = radius / (0.5f * apertureTarget.Height);
        var vertex = 0;
        for (var side = 0; side < sideCount; ++side)
        {
            vertices[vertex].Color = Color.White;
            vertices[vertex].Position = new(0f, 0f, 0f);
            ++vertex;

            var angle = (MathF.Tau * ((float)side / sideCount)) + angleOffset;
            var (sinAngle, cosAngle) = MathF.SinCos(angle);
            vertices[vertex].Color = Color.White;
            vertices[vertex].Position = new(scaleX * cosAngle, scaleY * sinAngle, 0f);
            ++vertex;

            angle = (MathF.Tau * ((side + 1f) / sideCount)) + angleOffset;
            (sinAngle, cosAngle) = MathF.SinCos(angle);
            vertices[vertex].Color = Color.White;
            vertices[vertex].Position = new(scaleX * cosAngle, scaleY * sinAngle, 0f);
            ++vertex;
        }

        var apertureShape = new VertexBuffer(
            Main.graphics.GraphicsDevice,
            VertexPositionColor.VertexDeclaration,
            vertices.Length,
            BufferUsage.WriteOnly
        );
        apertureShape.SetData(vertices);

        Main.graphics.GraphicsDevice.SetRenderTarget(apertureTarget);
        Main.graphics.GraphicsDevice.Clear(Color.Black);
        Main.graphics.GraphicsDevice.BlendState = BlendState.Opaque;
        Main.graphics.GraphicsDevice.DepthStencilState = DepthStencilState.None;
        Main.graphics.GraphicsDevice.RasterizerState = RasterizerState.CullNone;
        _colorFillEffect.ApplyPass();
        Main.graphics.GraphicsDevice.SetVertexBuffer(apertureShape);
        Main.graphics.GraphicsDevice.DrawPrimitives(
            PrimitiveType.TriangleList,
            0,
            sideCount
        );
        apertureShape.Dispose();

        Downsample(apertureTarget, kernelTarget);
        apertureTarget.Dispose();

        InitTargetsFFT(width, height, initKernelTargets: false);
        PassInputFFT(kernelTarget, doScaling: false);
        RunFFT();

        _squareMagnitudeFFT_Effect
            .SetParameter(
                "Scale",
                2f * new Vector2((float)width / _margin, (float)height / _margin)
            )
            .SetParameter(
                "OutputHalfPixelSize",
                new Vector2(0.5f / width, 0.5f / height)
            );
        MainGraphics.ResetSavedTextures();
        MainGraphics.SetTexture(8, _fftRedTargetOut, SamplerState.PointClamp);
        MainGraphics.SetTexture(9, _fftGreenTargetOut, SamplerState.PointClamp);
        MainGraphics.SetTexture(10, _fftBlueTargetOut, SamplerState.PointClamp);
        Blitter.Blit(null, kernelTarget, _squareMagnitudeFFT_Effect);
        MainGraphics.RestoreSavedTextures();

        var kernelTarget2 = new RenderTarget2D(
            Main.graphics.GraphicsDevice,
            fftWidth,
            fftHeight,
            false,
            SurfaceFormat.Vector4,
            DepthFormat.None,
            0,
            RenderTargetUsage.DiscardContents
        );

        _scaleChannelsPSF_Effect
            .SetParameter(
                "Scale",
                new Vector2((float)fftWidth / width, (float)fftHeight / height)
            )
            .SetParameter("InputHalfPixelSize", new Vector2(0.5f / width, 0.5f / height))
            .SetParameter(
                "OutputHalfPixelSize",
                new Vector2(0.5f / fftWidth, 0.5f / fftHeight)
            );
        Blitter.Blit(
            kernelTarget,
            kernelTarget2,
            _scaleChannelsPSF_Effect,
            samplerState: SamplerState.LinearWrap
        );
        kernelTarget.Dispose();

        InitTargetsFFT(fftWidth, fftHeight, initKernelTargets: true);
        PassInputFFT(kernelTarget2, doScaling: true);
        RunFFT();
        (_fftKernelRedTarget, _fftRedTargetOut) = (_fftRedTargetOut, _fftKernelRedTarget);
        (_fftKernelGreenTarget, _fftGreenTargetOut) = (
            _fftGreenTargetOut,
            _fftKernelGreenTarget
        );
        (_fftKernelBlueTarget, _fftBlueTargetOut) = (
            _fftBlueTargetOut,
            _fftKernelBlueTarget
        );

        kernelTarget2.Dispose();
    }

    private void InitTargetsFFT(int width, int height, bool initKernelTargets)
    {
        DisposeTargets();

        _fftRedTargetIn = CreateVector2Target(width, height);
        _fftGreenTargetIn = CreateVector2Target(width, height);
        _fftBlueTargetIn = CreateVector2Target(width, height);
        _fftRedTargetOut = CreateVector2Target(width, height);
        _fftGreenTargetOut = CreateVector2Target(width, height);
        _fftBlueTargetOut = CreateVector2Target(width, height);
        if (initKernelTargets)
        {
            _fftKernelRedTarget = CreateVector2Target(width, height);
            _fftKernelGreenTarget = CreateVector2Target(width, height);
            _fftKernelBlueTarget = CreateVector2Target(width, height);
        }

        _fftWidth = width;
        _fftHeight = height;
    }

    private static (int Width, int Height) GetPaddedSize(
        int width,
        int height,
        int margin = 0
    )
    {
        width += margin;
        height += margin;

        var paddedWidth = 1;
        while (paddedWidth < width)
        {
            paddedWidth <<= 1;
        }

        var paddedHeight = 1;
        while (paddedHeight < height)
        {
            paddedHeight <<= 1;
        }

        return (paddedWidth, paddedHeight);
    }

    private static RenderTarget2D CreateVector2Target(int width, int height) =>
        new(
            Main.graphics.GraphicsDevice,
            width,
            height,
            false,
            SurfaceFormat.Vector2,
            DepthFormat.None,
            0,
            RenderTargetUsage.DiscardContents
        );

    private void PassInputFFT(RenderTarget2D src, bool doScaling)
    {
        Main.graphics.GraphicsDevice.SetRenderTargets(
            _fftRedTargetIn,
            _fftGreenTargetIn,
            _fftBlueTargetIn
        );
        _zeroPaddingEffect
            .SetParameter(
                "Scale",
                new Vector2((float)_fftWidth / src.Width, (float)_fftHeight / src.Height)
            )
            .SetParameter(
                "InputMult",
                doScaling ? 1f / ((float)_fftWidth * (float)_fftHeight) : 1f
            );
        Blitter.Blit(src, null, _zeroPaddingEffect, setTarget: false);
    }

    private void GetOutputFFT(RenderTarget2D dst)
    {
        _finalPassFFT_Effect.SetParameter(
            "Scale",
            new Vector2((float)dst.Width / _fftWidth, (float)dst.Height / _fftHeight)
        );
        MainGraphics.ResetSavedTextures();
        MainGraphics.SetTexture(8, _fftRedTargetOut, SamplerState.PointClamp);
        MainGraphics.SetTexture(9, _fftGreenTargetOut, SamplerState.PointClamp);
        MainGraphics.SetTexture(10, _fftBlueTargetOut, SamplerState.PointClamp);
        Blitter.Blit(null, dst, _finalPassFFT_Effect);
        MainGraphics.RestoreSavedTextures();
    }

    private void RunFFT()
    {
        var butterflySize = 2;
        while (butterflySize <= _fftWidth)
        {
            _horizontalFFT_Effect
                .SetParameter("ButterflySize", (float)butterflySize)
                .SetParameter("InverseButterflySize", 1f / butterflySize)
                .SetParameter("ButterflyExponentMult", -MathF.Tau / butterflySize);

            DoPassFFT(_horizontalFFT_Effect);
            SwapInputOutputTargetsFFT();

            butterflySize <<= 1;
        }

        butterflySize = 2;
        while (butterflySize <= _fftHeight)
        {
            _verticalFFT_Effect
                .SetParameter("ButterflySize", (float)butterflySize)
                .SetParameter("InverseButterflySize", 1f / butterflySize)
                .SetParameter("ButterflyExponentMult", -MathF.Tau / butterflySize);

            DoPassFFT(_verticalFFT_Effect);
            SwapInputOutputTargetsFFT();

            butterflySize <<= 1;
        }

        SwapInputOutputTargetsFFT();
    }

    private void RunIFFT()
    {
        var butterflySize = 2;
        while (butterflySize <= _fftWidth)
        {
            _horizontalFFT_Effect
                .SetParameter("ButterflySize", (float)butterflySize)
                .SetParameter("InverseButterflySize", 1f / butterflySize)
                .SetParameter("ButterflyExponentMult", MathF.Tau / butterflySize);

            DoPassFFT(_horizontalFFT_Effect);
            SwapInputOutputTargetsFFT();

            butterflySize <<= 1;
        }

        butterflySize = 2;
        while (butterflySize <= _fftHeight)
        {
            _verticalFFT_Effect
                .SetParameter("ButterflySize", (float)butterflySize)
                .SetParameter("InverseButterflySize", 1f / butterflySize)
                .SetParameter("ButterflyExponentMult", MathF.Tau / butterflySize);

            DoPassFFT(_verticalFFT_Effect);
            SwapInputOutputTargetsFFT();

            butterflySize <<= 1;
        }

        SwapInputOutputTargetsFFT();
    }

    private void SwapInputOutputTargetsFFT()
    {
        (_fftRedTargetIn, _fftRedTargetOut) = (_fftRedTargetOut, _fftRedTargetIn);
        (_fftGreenTargetIn, _fftGreenTargetOut) = (_fftGreenTargetOut, _fftGreenTargetIn);
        (_fftBlueTargetIn, _fftBlueTargetOut) = (_fftBlueTargetOut, _fftBlueTargetIn);
    }

    private void DoPassFFT(FullscreenEffect effect)
    {
        Main.graphics.GraphicsDevice.SetRenderTargets(
            _fftRedTargetOut,
            _fftGreenTargetOut,
            _fftBlueTargetOut
        );
        MainGraphics.ResetSavedTextures();
        MainGraphics.SetTexture(8, _fftRedTargetIn, SamplerState.PointClamp);
        MainGraphics.SetTexture(9, _fftGreenTargetIn, SamplerState.PointClamp);
        MainGraphics.SetTexture(10, _fftBlueTargetIn, SamplerState.PointClamp);
        Blitter.Blit(null, null, effect, setTarget: false);
        MainGraphics.RestoreSavedTextures();
    }

    private void MultiplyByKernelFFT()
    {
        Main.graphics.GraphicsDevice.SetRenderTargets(
            _fftRedTargetOut,
            _fftGreenTargetOut,
            _fftBlueTargetOut
        );
        MainGraphics.ResetSavedTextures();
        MainGraphics.SetTexture(8, _fftRedTargetIn, SamplerState.PointClamp);
        MainGraphics.SetTexture(9, _fftGreenTargetIn, SamplerState.PointClamp);
        MainGraphics.SetTexture(10, _fftBlueTargetIn, SamplerState.PointClamp);
        MainGraphics.SetTexture(11, _fftKernelRedTarget, SamplerState.PointClamp);
        MainGraphics.SetTexture(12, _fftKernelGreenTarget, SamplerState.PointClamp);
        MainGraphics.SetTexture(13, _fftKernelBlueTarget, SamplerState.PointClamp);
        Blitter.Blit(null, null, _multiplyFFTs_Effect, setTarget: false);
        MainGraphics.RestoreSavedTextures();
    }

    private void Downsample(RenderTarget2D src, RenderTarget2D dst)
    {
        _blurDownsampleEffect.SetParameter(
            "PixelSize",
            new Vector2(0.5f / dst.Width, 0.5f / dst.Height)
        );
        Blitter.Blit(
            src,
            dst,
            _blurDownsampleEffect,
            samplerState: SamplerState.LinearClamp
        );
    }

    private void UpsampleAndComposite(
        RenderTarget2D src,
        RenderTarget2D dst,
        RenderTarget2D baseImage,
        float strength
    )
    {
        _blurUpsampleAndCompositeEffect
            .SetParameter("PixelSize", new Vector2(0.5f / src.Width, 0.5f / src.Height))
            .SetParameter("Mult0", strength);
        MainGraphics.ResetSavedTextures();
        MainGraphics.SetTexture(8, baseImage, SamplerState.PointClamp);
        Blitter.Blit(
            src,
            dst,
            _blurUpsampleAndCompositeEffect,
            samplerState: SamplerState.LinearClamp
        );
        MainGraphics.RestoreSavedTextures();
    }

    public void Convolve(
        RenderTarget2D src,
        RenderTarget2D dst,
        float zoom,
        ConvolutionSettings settings,
        float strength
    )
    {
        EnsureConvolutionResources(src.Width, src.Height, zoom, settings);
        Downsample(src, _convolutionTarget);
        PassInputFFT(_convolutionTarget, doScaling: true);
        RunFFT();
        SwapInputOutputTargetsFFT();
        MultiplyByKernelFFT();
        SwapInputOutputTargetsFFT();
        RunIFFT();
        GetOutputFFT(_convolutionTarget);
        UpsampleAndComposite(_convolutionTarget, dst, src, strength);
    }
}
