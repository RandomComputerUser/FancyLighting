using FancyLighting.Core.Sky;
using Terraria.Graphics;

namespace FancyLighting.VFX;

internal sealed class ObjectShading
{
    private static FullscreenEffect _extractLuminanceEffect;
    private static FullscreenEffect _generateShadingEffect;
    private static FullscreenEffect _applyShadingEffect;

    private BlurRenderer _blurRenderer = new();

    private RenderTarget2D _luminanceTarget;
    private RenderTarget2D _shadingTarget;

    internal static void Load()
    {
        var effect = EffectLoader.Load("ObjectShading");
        _extractLuminanceEffect = new(effect, "ExtractLuminance");
        _generateShadingEffect = new(effect, "GenerateShading");
        _applyShadingEffect = new(effect, "ApplyShading");
    }

    internal static void Unload()
    {
        _extractLuminanceEffect = null;
        _generateShadingEffect = null;
        _applyShadingEffect = null;
    }

    public void Dispose()
    {
        _luminanceTarget?.Dispose();
        _luminanceTarget = null;
        _shadingTarget?.Dispose();
        _shadingTarget = null;

        _blurRenderer?.Dispose();
    }

    public bool RenderObjectShading(
        RenderTarget2D src,
        RenderTarget2D dst,
        Texture2D lightMapTexture,
        Matrix lightMapTransform,
        float zoom = 1f,
        bool cameraMode = false
    )
    {
        if (!PostProcessing.OnSurface())
        {
            return false;
        }

        zoom = Math.Max(zoom, 1f);
        var width = Math.Max((int)(src.Width / zoom), 1);
        var height = Math.Max((int)(src.Height / zoom), 1);

        TextureUtils.MakeSize(ref _luminanceTarget, width, height, SurfaceFormat.Single);
        TextureUtils.MakeSize(ref _shadingTarget, width, height, SurfaceFormat.Single);

        Blitter.Blit(src, _luminanceTarget, _extractLuminanceEffect);

        _blurRenderer.Blur(
            _luminanceTarget,
            _luminanceTarget,
            4,
            format: SurfaceFormat.Single,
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
        var hour = GameTimeUtils.CalculateCurrentHour();
        var (skyLightAngle, _, skyLightMult) =
            FancySkyLighting.CalculateSkyLightAngleAndMultiplier(hour);

        if (skyLightMult <= 0f)
        {
            return false;
        }

        _generateShadingEffect
            .SetParameter(
                "ShadingStrength",
                15f
                    * (float)skyLightMult
                    * PreferencesConfig.Instance.ObjectShadingMultiplier()
            )
            .SetParameter(
                "LightGradient",
                -screenFlipping * VectorUtils.CosSin(skyLightAngle)
            );

        Blitter.Blit(_luminanceTarget, _shadingTarget, _generateShadingEffect);
        _blurRenderer.Blur(
            _shadingTarget,
            _shadingTarget,
            1,
            format: SurfaceFormat.Single,
            redOnly: true
        );

        _applyShadingEffect
            .SetParameter("LightMapTransform", lightMapTransform)
            .SetParameter(
                "LightLuminance",
                ColorUtils.Luma(ColorUtils.GammaToLinear(Main.tileColor.ToVector3()))
            );

        MainGraphics.ResetSavedTextures();
        MainGraphics.SetTexture(8, lightMapTexture, SamplerState.LinearClamp);
        MainGraphics.SetTexture(9, _shadingTarget, SamplerState.LinearClamp);
        Blitter.Blit(src, dst, _applyShadingEffect);
        MainGraphics.RestoreSavedTextures();

        return true;
    }
}
