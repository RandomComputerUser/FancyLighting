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

    public void RenderObjectShading(
        RenderTarget2D src,
        RenderTarget2D dst,
        SmoothLighting smoothLightingInstance,
        float zoom = 1f,
        bool cameraMode = false
    )
    {
        var width = Math.Max((int)(zoom * src.Width), 1);
        var height = Math.Max((int)(zoom * src.Height), 1);

        TextureUtils.MakeSize(ref _luminanceTarget, width, height, SurfaceFormat.Single);
        TextureUtils.MakeSize(ref _shadingTarget, width, height, SurfaceFormat.Single);

        var gameViewMatrix = cameraMode
            ? new SpriteViewMatrix(Main.graphics.GraphicsDevice)
            : Main.GameViewMatrix;
        var screenPosition = cameraMode
            ? new(16 * MainGraphics.CameraModeArea.X, 16 * MainGraphics.CameraModeArea.Y)
            : Main.screenPosition;
        TexturePosition
            .GetScreenPosition(src, gameViewMatrix, screenPosition)
            .TextureToWorldTransform(out var tileToWorldTransform);
        var (lightMapTexture, lightMapPosition) =
            smoothLightingInstance.GetLightMapTextureAndPosition();
        lightMapPosition.WorldToTextureTransform(out var lightMapTransform);
        MatrixUtils.Multiply2x2Homogeneous(
            ref tileToWorldTransform,
            ref lightMapTransform,
            out lightMapTransform
        );

        Blitter.Blit(src, _luminanceTarget, _extractLuminanceEffect);

        _blurRenderer.Blur(
            _luminanceTarget,
            _luminanceTarget,
            5,
            format: SurfaceFormat.Single,
            redOnly: true
        );

        var screenFlipping = cameraMode
            ? Vector2.One
            : new Vector2(
                Math.Sign(Main.GameViewMatrix.TransformationMatrix.M11),
                Math.Sign(Main.GameViewMatrix.TransformationMatrix.M22)
            );
        var hour = GameTimeUtils.CalculateCurrentHour();
        var (skyLightAngle, skyLightMult, _) =
            FancySkyLighting.CalculateSkyLightAngleAndMultiplier(hour);
        var lightGradientMult = (float)skyLightMult * screenFlipping;
        _generateShadingEffect.SetParameter(
            "LightGradient",
            -lightGradientMult * VectorUtils.CosSin(skyLightAngle)
        );

        MainGraphics.ResetSavedTextures();
        MainGraphics.SetTexture(8, lightMapTexture, SamplerState.LinearClamp);
        Blitter.Blit(
            _luminanceTarget,
            _shadingTarget,
            _generateShadingEffect.SetParameter("LightMapTransform", lightMapTransform)
        );
        MainGraphics.RestoreSavedTextures();

        _blurRenderer.Blur(
            _shadingTarget,
            _shadingTarget,
            1,
            format: SurfaceFormat.Single,
            redOnly: true
        );

        MainGraphics.ResetSavedTextures();
        MainGraphics.SetTexture(8, _shadingTarget, SamplerState.LinearClamp);
        Blitter.Blit(src, dst, _applyShadingEffect);
        MainGraphics.RestoreSavedTextures();
    }
}
