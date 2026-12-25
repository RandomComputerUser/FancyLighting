using FancyLighting.Core.Sky;

namespace FancyLighting.VFX;

internal sealed class ObjectShading
{
    private static FullscreenEffect _extractLuminanceEffect;
    private static FullscreenEffect _applyShadingEffect;
    private static FullscreenEffect _generateGradientsEffect;

    private BlurRenderer _blurRenderer = new();

    private RenderTarget2D _luminanceTarget;

    internal static void Load()
    {
        var effect = EffectLoader.Load("ObjectShading");
        _extractLuminanceEffect = new(effect, "ExtractLuminance");
        _applyShadingEffect = new(effect, "ApplyShading", EffectFeatures.HiDef);
        _generateGradientsEffect = new(effect, "GenerateGradients");
    }

    internal static void Unload()
    {
        _extractLuminanceEffect = null;
        _applyShadingEffect = null;
        _generateGradientsEffect = null;
    }

    public void Dispose()
    {
        _luminanceTarget?.Dispose();
        _luminanceTarget = null;

        _blurRenderer?.Dispose();
    }

    public bool RenderObjectShading(
        RenderTarget2D src,
        RenderTarget2D dst,
        Texture2D lightMapTexture,
        Matrix lightMapTransform,
        float strength,
        float zoom = 1f,
        bool cameraMode = false
    )
    {
        var hour = GameTimeUtils.CalculateCurrentHour();
        var (skyLightAngle, _, skyLightMult) =
            FancySkyLighting.CalculateSkyLightAngleAndMultiplier(hour);
        var lightLuminance = ColorUtils.Luma(
            ColorUtils.GammaToLinear(Main.tileColor.ToVector3())
        );
        if (skyLightMult <= 0.0 || lightLuminance <= 0f)
        {
            return false;
        }

        zoom = Math.Max(zoom, 1f);
        var width = Math.Max((int)(src.Width / zoom), 1);
        var height = Math.Max((int)(src.Height / zoom), 1);
        strength = Math.Clamp(strength, 0f, 1f);

        TextureUtils.MakeSize(
            ref _luminanceTarget,
            width,
            height,
            SurfaceFormat.HalfSingle
        );

        Blitter.Blit(src, _luminanceTarget, _extractLuminanceEffect);

        _blurRenderer.Blur(
            _luminanceTarget,
            _luminanceTarget,
            4,
            redOnly: true,
            additiveBlend: true,
            additiveBlendMinLevel: 3
        );

        var screenFlipping = cameraMode
            ? Vector2.One
            : new Vector2(
                Math.Sign(Main.GameViewMatrix.TransformationMatrix.M11),
                Math.Sign(Main.GameViewMatrix.TransformationMatrix.M22)
            );
        var shadingStrength =
            15f
            * (float)skyLightMult
            * PreferencesConfig.Instance.ObjectShadingMultiplier();

        _applyShadingEffect
            .SetParameter("LightMapTransform", lightMapTransform)
            .SetParameter("HalfPixelSize", new Vector2(0.5f / width, 0.5f / height))
            .SetParameter("ShadingStrength", 15f * (float)skyLightMult * strength)
            .SetParameter(
                "LightGradient",
                -screenFlipping * shadingStrength * VectorUtils.CosSin(skyLightAngle)
            )
            .SetParameter("LightLuminance", lightLuminance);

        MainGraphics.ResetSavedTextures();
        MainGraphics.SetTexture(8, lightMapTexture, SamplerState.LinearClamp);
        MainGraphics.SetTexture(9, _luminanceTarget, SamplerState.LinearClamp);
        Blitter.Blit(src, dst, _applyShadingEffect);
        MainGraphics.RestoreSavedTextures();

        return true;
    }

    public void GenerateGradients(
        RenderTarget2D src,
        RenderTarget2D dst,
        SurfaceFormat format = SurfaceFormat.HalfSingle,
        SamplerState samplerState = null
    )
    {
        samplerState ??= SamplerState.LinearClamp;

        var width = src.Width;
        var height = src.Height;

        TextureUtils.MakeSize(ref _luminanceTarget, width, height, format);

        Blitter.Blit(src, _luminanceTarget, _extractLuminanceEffect);

        _blurRenderer.Blur(
            _luminanceTarget,
            _luminanceTarget,
            5,
            format: format,
            samplerState: samplerState,
            redOnly: true,
            additiveBlend: true,
            additiveBlendMinLevel: 3
        );

        _generateGradientsEffect.SetParameter(
            "HalfPixelSize",
            new Vector2(0.5f / width, 0.5f / height)
        );

        Blitter.Blit(
            _luminanceTarget,
            dst,
            _generateGradientsEffect,
            samplerState: samplerState
        );
    }
}
