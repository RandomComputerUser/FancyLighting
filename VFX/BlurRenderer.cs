namespace FancyLighting.VFX;

internal sealed class BlurRenderer
{
    private static FullscreenEffect _blurDownsampleEffect;
    private static FullscreenEffect _blurUpsampleEffect;
    private static FullscreenEffect _blurUpsampleCompositeEffect;
    private static FullscreenEffect _blurDownsampleRedEffect;
    private static FullscreenEffect _blurUpsampleRedEffect;
    private static FullscreenEffect _blurRay4Effect;
    private static FullscreenEffect _blurRay5Effect;

    private RenderTarget2D[] _blurTargets;
    private int _baseWidth;
    private int _baseHeight;
    private int _additiveBlendMinLevel = -1;

    private RenderTarget2D _starburstTarget0;
    private RenderTarget2D _starburstTarget1;
    private RenderTarget2D _starburstTarget2;

    internal static void Load()
    {
        var effect = EffectLoader.Load("Blur");
        _blurDownsampleEffect = new(effect, "BlurDownsample");
        _blurUpsampleEffect = new(effect, "BlurUpsample");
        _blurUpsampleCompositeEffect = new(effect, "BlurUpsampleComposite");
        _blurDownsampleRedEffect = new(effect, "BlurDownsampleRed");
        _blurUpsampleRedEffect = new(effect, "BlurUpsampleRed");
        _blurRay4Effect = new(effect, "BlurRay4");
        _blurRay5Effect = new(effect, "BlurRay5");
    }

    internal static void Unload()
    {
        _blurDownsampleEffect = null;
        _blurUpsampleEffect = null;
        _blurUpsampleCompositeEffect = null;
        _blurDownsampleRedEffect = null;
        _blurUpsampleRedEffect = null;
        _blurRay4Effect = null;
        _blurRay5Effect = null;
    }

    public void Dispose()
    {
        DisposeTargets();
        _blurTargets = null;
        _starburstTarget0 = null;
        _starburstTarget1 = null;
        _starburstTarget2 = null;
        _baseWidth = 0;
        _baseHeight = 0;
    }

    private void DisposeTargets()
    {
        _starburstTarget0?.Dispose();
        _starburstTarget1?.Dispose();
        _starburstTarget2?.Dispose();

        if (_blurTargets is null)
        {
            return;
        }

        foreach (var target in _blurTargets)
        {
            target?.Dispose();
        }
    }

    private void EnsureBlurTargets(
        int width,
        int height,
        int targetCount,
        SurfaceFormat format,
        bool additiveBlend,
        int additiveBlendMinLevel
    )
    {
        if (
            _blurTargets is not null
            && _blurTargets.Length >= targetCount
            && _baseWidth == width
            && _baseHeight == height
            && _blurTargets[0]?.Format == format
            && (
                !additiveBlend
                || (
                    _additiveBlendMinLevel >= 0
                    && _additiveBlendMinLevel <= additiveBlendMinLevel
                )
            )
        )
        {
            return;
        }

        DisposeTargets();

        _blurTargets = new RenderTarget2D[targetCount];
        var scale = 1f;
        for (var i = 0; i < targetCount; ++i)
        {
            scale *= 0.5f;
            var currWidth = Math.Max((int)(width * scale), 1);
            var currHeight = Math.Max((int)(height * scale), 1);
            var usage =
                additiveBlend && i + 1 >= additiveBlendMinLevel && i + 1 < targetCount
                    ? RenderTargetUsage.PreserveContents
                    : RenderTargetUsage.DiscardContents;

            _blurTargets[i] = new(
                Main.graphics.GraphicsDevice,
                currWidth,
                currHeight,
                false,
                format,
                DepthFormat.None,
                0,
                usage
            );
        }

        _baseWidth = width;
        _baseHeight = height;
        _additiveBlendMinLevel = additiveBlend ? additiveBlendMinLevel : -1;
    }

    private bool EnsureStarburstTargets(int pass)
    {
        if (_blurTargets is null || _blurTargets.Length < pass + 1)
        {
            return false;
        }

        var target = _blurTargets[pass];
        TextureUtils.MatchSizeAndFormat(ref _starburstTarget0, target);
        TextureUtils.MatchSizeAndFormat(ref _starburstTarget1, target);
        TextureUtils.MatchSizeAndFormat(ref _starburstTarget2, target);
        return true;
    }

    public RenderTarget2D Blur(
        RenderTarget2D src,
        RenderTarget2D dst,
        int passCount,
        float zoom = 1f,
        SurfaceFormat? format = null,
        SamplerState samplerState = null,
        bool redOnly = false,
        bool additiveBlend = false,
        int additiveBlendMinLevel = 1,
        float compositeStrength = 0f,
        int starburstCount = 0,
        float starburstStrength = 0f,
        double starburstTipMult = 0.0
    )
    {
        passCount = Math.Clamp(passCount, 1, 5);
        zoom = Math.Max(zoom, 1f);
        format ??= (redOnly ? SurfaceFormat.HalfSingle : TextureUtils.ScreenFormat);
        samplerState ??= SamplerState.LinearClamp;
        additiveBlendMinLevel = Math.Max(additiveBlendMinLevel, 0);

        EnsureBlurTargets(
            (int)(src.Width / zoom),
            (int)(src.Height / zoom),
            passCount,
            format.Value,
            additiveBlend,
            Math.Max(additiveBlendMinLevel, 1)
        );

        var upsampleBlend = additiveBlend
            ? CustomBlendStates.TrueAdditive
            : BlendState.Opaque;
        var skipFinalUpsample = dst is null;
        var downsampleEffect = redOnly ? _blurDownsampleRedEffect : _blurDownsampleEffect;
        var upsampleEffect = redOnly ? _blurUpsampleRedEffect : _blurUpsampleEffect;

        var doComposite = compositeStrength != 0f && !skipFinalUpsample && !redOnly;

        var starburstPass = 0;
        var doStarbursts =
            starburstCount > 0
            && starburstStrength > 0f
            && additiveBlend
            && EnsureStarburstTargets(starburstPass);

        for (var i = 0; i < passCount; ++i)
        {
            var currBlurTarget = i == 0 ? src : _blurTargets[i - 1];
            var nextBlurTarget = _blurTargets[i];

            downsampleEffect.SetParameter(
                "PixelSize",
                new Vector2(0.5f / nextBlurTarget.Width, 0.5f / nextBlurTarget.Height)
            );
            Blitter.Blit(
                currBlurTarget,
                nextBlurTarget,
                downsampleEffect,
                samplerState: samplerState
            );
        }

        if (doStarbursts)
        {
            var target = _blurTargets[starburstPass];
            Blitter.Blit(target, _starburstTarget0);
            RenderStarbursts(
                _starburstTarget0,
                target,
                _starburstTarget1,
                _starburstTarget2,
                starburstCount,
                starburstStrength,
                starburstTipMult
            );
        }

        var finalIndex = skipFinalUpsample ? 1 : 0;
        for (var i = passCount - 1; i >= finalIndex; --i)
        {
            var isFinalUpsample = i == 0;

            var currBlurTarget = _blurTargets[i];
            var nextBlurTarget = isFinalUpsample ? dst! : _blurTargets[i - 1];

            FullscreenEffect effect;
            BlendState blendState;
            if (isFinalUpsample && doComposite)
            {
                effect = _blurUpsampleCompositeEffect.SetParameter(
                    "Mult",
                    compositeStrength / 12f
                );
                blendState = BlendState.Opaque;

                MainGraphics.ResetSavedTextures();
                MainGraphics.SetTexture(8, src, SamplerState.LinearClamp);
            }
            else
            {
                effect = upsampleEffect;
                blendState =
                    i < additiveBlendMinLevel ? BlendState.Opaque : upsampleBlend;
            }
            effect.SetParameter(
                "PixelSize",
                new Vector2(0.5f / currBlurTarget.Width, 0.5f / currBlurTarget.Height)
            );

            Blitter.Blit(
                currBlurTarget,
                nextBlurTarget,
                effect,
                blendState: blendState,
                samplerState: samplerState
            );

            if (isFinalUpsample && doComposite)
            {
                MainGraphics.RestoreSavedTextures();
            }
        }

        return skipFinalUpsample ? _blurTargets[0] : dst;
    }

    private void RenderStarbursts(
        RenderTarget2D src,
        RenderTarget2D dst,
        RenderTarget2D tmp1,
        RenderTarget2D tmp2,
        int count,
        float strength,
        double tipMult
    )
    {
        int tapCount;
        int passCount;
        FullscreenEffect effect;
        if (Math.Pow(tipMult, 125.0 / 256.0) <= 1e-9)
        {
            tapCount = 5;
            passCount = 3;
            effect = _blurRay5Effect;
        }
        else
        {
            tapCount = 4;
            passCount = 4;
            effect = _blurRay4Effect;
        }

        var decay = Math.Pow(tipMult, 1.0 / 256.0);
        var angleMult = (float)(Math.Tau / count);

        for (var spike = 0; spike < count; ++spike)
        {
            var angle = angleMult * (spike - 0.25f);
            var (sinAngle, cosAngle) = MathF.SinCos(angle);
            var offset = new Vector2(cosAngle / dst.Width, sinAngle / dst.Height);
            var mult = decay;
            for (var pass = 0; pass < passCount; ++pass)
            {
                var isLastPass = pass + 1 == passCount;

                var baseMult = isLastPass ? strength : 1f;
                effect.SetParameter("PixelSize", offset).SetParameter("Mult", baseMult);

                var multParam = mult * baseMult;
                effect.SetParameter("Mult1", (float)multParam);
                multParam *= mult;
                effect.SetParameter("Mult2", (float)multParam);
                multParam *= mult;
                effect.SetParameter("Mult3", (float)multParam);
                if (tapCount >= 5)
                {
                    multParam *= mult;
                    effect.SetParameter("Mult4", (float)multParam);
                }

                Blitter.Blit(
                    pass == 0 ? src : tmp1,
                    isLastPass ? dst : tmp2,
                    samplerState: SamplerState.LinearClamp,
                    blendState: isLastPass
                        ? CustomBlendStates.TrueAdditive
                        : BlendState.Opaque,
                    effect: effect
                );
                (tmp1, tmp2) = (tmp2, tmp1);

                offset *= tapCount;
                mult *= multParam;
            }
        }
    }
}
