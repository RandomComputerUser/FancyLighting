using FancyLighting.Config.Enums;
using FancyLighting.VFX;
using ReLogic.Content;
using Terraria.GameContent;
using Terraria.Graphics;

namespace FancyLighting.Core;

public sealed class PostProcessing
{
    // Update FancyLightingMod.IL_WorldMap_UpdateLighting() if this changes
    internal const float HiDefBrightnessScale = 0.5f;

    internal const float HiDefBackgroundBrightnessMult = 1.5f;
    private const float UnderworldBackgroundBrightnessMult = 1.2f;

    internal const float DefaultGamma = 2.2f;
    private const float HiDefGamma = 2.4f;

    private readonly Texture2D _ditherNoise;

    private readonly SpriteBatchEffect _brightenEffect;
    private readonly FullscreenEffect _combineLayersEffect;
    private readonly FullscreenEffect _overbrightCombineLayersEffect;
    private readonly FullscreenEffect _overbrightCombineLayersDitheredEffect;
    private readonly FullscreenEffect _overbrightEffect;
    private readonly FullscreenEffect _overbrightDitheredEffect;
    private readonly FullscreenEffect _overbrightCombineLayersGammaToLinearEffect;
    private readonly FullscreenEffect _overbrightCombineLayersGammaToLinearColorGradedEffect;
    private readonly FullscreenEffect _overbrightGammaToLinearEffect;
    private readonly FullscreenEffect _overbrightGammaToLinearColorGradedEffect;
    private readonly FullscreenEffect _toneMapNaturalToGammaDitherEffect;
    private readonly FullscreenEffect _toneMapNaturalToGammaNoDitherEffect;
    private readonly FullscreenEffect _toneMapNaturalToSrgbDitherEffect;
    private readonly FullscreenEffect _toneMapNaturalToSrgbNoDitherEffect;
    private readonly FullscreenEffect _toneMapFilmicToGammaDitherEffect;
    private readonly FullscreenEffect _toneMapFilmicToGammaNoDitherEffect;
    private readonly FullscreenEffect _toneMapFilmicToSrgbDitherEffect;
    private readonly FullscreenEffect _toneMapFilmicToSrgbNoDitherEffect;
    private readonly FullscreenEffect _gammaToGammaDitherEffect;
    private readonly FullscreenEffect _gammaToGammaNoDitherEffect;
    private readonly FullscreenEffect _gammaToSrgbDitherEffect;
    private readonly FullscreenEffect _gammaToSrgbNoDitherEffect;
    private readonly FullscreenEffect _bloomCompositeEffect;

    private BlurRenderer _blurRenderer;
    private ObjectShading _objectShading;

    internal PostProcessing()
    {
        _ditherNoise = ModContent
            .Request<Texture2D>(
                "FancyLighting/Effects/DitherNoise",
                AssetRequestMode.ImmediateLoad
            )
            .Value;

        var effect = EffectLoader.Load("PostProcessing");
        _brightenEffect = new(effect, "Brighten");
        _combineLayersEffect = new(effect, "CombineLayers");
        _overbrightCombineLayersEffect = new(effect, "OverbrightCombineLayers");
        _overbrightCombineLayersDitheredEffect = new(
            effect,
            "OverbrightCombineLayersDithered"
        );
        _overbrightEffect = new(effect, "Overbright");
        _overbrightDitheredEffect = new(effect, "OverbrightDithered");
        _overbrightCombineLayersGammaToLinearEffect = new(
            effect,
            "OverbrightCombineLayersGammaToLinear"
        );
        _overbrightCombineLayersGammaToLinearColorGradedEffect = new(
            effect,
            "OverbrightCombineLayersGammaToLinearColorGraded"
        );
        _overbrightGammaToLinearEffect = new(effect, "OverbrightGammaToLinear");
        _overbrightGammaToLinearColorGradedEffect = new(
            effect,
            "OverbrightGammaToLinearColorGraded"
        );
        _toneMapNaturalToGammaDitherEffect = new(effect, "ToneMapNaturalToGammaDither");
        _toneMapNaturalToGammaNoDitherEffect = new(
            effect,
            "ToneMapNaturalToGammaNoDither"
        );
        _toneMapNaturalToSrgbDitherEffect = new(effect, "ToneMapNaturalToSrgbDither");
        _toneMapNaturalToSrgbNoDitherEffect = new(effect, "ToneMapNaturalToSrgbNoDither");
        _toneMapFilmicToGammaDitherEffect = new(effect, "ToneMapFilmicToGammaDither");
        _toneMapFilmicToGammaNoDitherEffect = new(effect, "ToneMapFilmicToGammaNoDither");
        _toneMapFilmicToSrgbDitherEffect = new(effect, "ToneMapFilmicToSrgbDither");
        _toneMapFilmicToSrgbNoDitherEffect = new(effect, "ToneMapFilmicToSrgbNoDither");
        _gammaToGammaDitherEffect = new(effect, "GammaToGammaDither");
        _gammaToGammaNoDitherEffect = new(effect, "GammaToGammaNoDither");
        _gammaToSrgbDitherEffect = new(effect, "GammaToSrgbDither");
        _gammaToSrgbNoDitherEffect = new(effect, "GammaToSrgbNoDither");
        _bloomCompositeEffect = new(effect, "BloomComposite");
    }

    internal void Unload()
    {
        _blurRenderer?.Dispose();
        _objectShading?.Dispose();
    }

    internal static float ContentGamma() =>
        LightingConfig.Instance.HiDefFeaturesEnabled() ? HiDefGamma : DefaultGamma;

    internal static float CalculateHiDefBackgroundBrightness() =>
        HiDefBrightnessScale
        * HiDefBackgroundBrightnessMult
        * (WorldUtils.InUnderworld() ? UnderworldBackgroundBrightnessMult : 1f)
        * (0.95f * Lighting.GlobalBrightness);

    internal SpriteBatchEffect GetBrightenEffect(float brightness) =>
        _brightenEffect.SetParameter("BrightnessMult", brightness);

    internal FullscreenEffect GetGammaEffect(float gamma) =>
        _gammaToGammaNoDitherEffect.SetParameter("GammaRatio", gamma);

    internal void BlitTwo(
        RenderTarget2D foreground,
        RenderTarget2D background,
        RenderTarget2D dst
    )
    {
        MainGraphics.ResetSavedTextures();
        MainGraphics.SetTexture(8, background, SamplerState.PointClamp);
        Blitter.Blit(foreground, dst, _combineLayersEffect);
        MainGraphics.RestoreSavedTextures();
    }

    private static FullscreenEffect SetColorGradeParameters(
        FullscreenEffect effect,
        double vibranceBoost
    )
    {
        vibranceBoost *= 4.0;
        var c1 = (vibranceBoost - 1.0) / (2.0 * vibranceBoost);
        var c2 = 1.0 / (2.0 * vibranceBoost);
        var c3 = (vibranceBoost - 1.0) * (vibranceBoost - 1.0);
        var c4 = 4.0 * vibranceBoost;
        var c5 = -vibranceBoost;
        var c6 = -1.0 - (1.0 / vibranceBoost);

        return effect
            .SetParameter(
                "VibranceBoostParams1",
                new Vector4((float)c1, (float)c2, (float)c3, (float)c4)
            )
            .SetParameter("VibranceBoostParams2", new Vector2((float)c5, (float)c6));
    }

    private static void SetToneMappingParameters(
        FullscreenEffect effect,
        float highlightBoost
    )
    {
        Matrix colorSpaceTransform;
        Matrix inverseColorSpaceTransform;

        if (highlightBoost <= 0f)
        {
            colorSpaceTransform = Matrix.Identity;
            inverseColorSpaceTransform = Matrix.Identity;
        }
        else
        {
            if (highlightBoost == 1f)
            {
                // csharpier-ignore
                colorSpaceTransform = new(
                    0.60f, 0.10f, 0.01f, 0f,
                    0.39f, 0.88f, 0.08f, 0f,
                    0.01f, 0.02f, 0.91f, 0f,
                       0f,    0f,    0f, 1f
                );
            }
            else
            {
                // csharpier-ignore
                var P = new Matrix(
                     0.69804193f, -0.24123395f, -0.17879663f, 0f,
                    -0.71583577f, -0.94133683f, -0.60054648f, 0f,
                     0.01779384f, -0.23598973f,  0.77934311f, 0f,
                              0f,           0f,           0f, 1f
                );
                // csharpier-ignore
                var D = new Matrix(
                    0.4977058f, 0f,         0f, 0f,
                            0f, 1f,         0f, 0f,
                            0f, 0f, 0.8922942f, 0f,
                            0f, 0f,         0f, 1f
                );
                // csharpier-ignore
                var Pinv = new Matrix(
                     1.12769027f, -0.29655920f,  0.03019163f, 0f,
                    -0.70493997f, -0.70493997f, -0.70493997f, 0f,
                    -0.23920726f, -0.20668903f,  1.06898254f, 0f,
                              0f,           0f,           0f, 1f
                );

                D.M11 = MathF.Pow(D.M11, highlightBoost);
                D.M33 = MathF.Pow(D.M33, highlightBoost);
                Matrix.Multiply(ref P, ref D, out colorSpaceTransform);
                Matrix.Multiply(
                    ref colorSpaceTransform,
                    ref Pinv,
                    out colorSpaceTransform
                );
            }

            Matrix.Invert(ref colorSpaceTransform, out inverseColorSpaceTransform);
        }

        effect
            .SetParameter("ColorSpaceTransform", colorSpaceTransform)
            .SetParameter("InverseColorSpaceTransform", inverseColorSpaceTransform);
    }

    internal void ApplyPostProcessing(
        ref RenderTarget2D screenTarget,
        ref RenderTarget2D screenTargetSwap,
        RenderTarget2D backgroundTarget,
        SmoothLighting smoothLightingInstance,
        WaterReflection waterReflectionInstance
    )
    {
        var currTarget = screenTarget;
        var nextTarget = screenTargetSwap;

        var mainMenu = Main.gameMenu;
        var cameraMode = MainGraphics.InCameraMode;
        var doOverbright =
            LightingConfig.Instance.SmoothLightingEnabled()
            && LightingConfig.Instance.DrawOverbright();
        var hiDef = LightingConfig.Instance.HiDefFeaturesEnabled();
        var doBloom = hiDef && PreferencesConfig.Instance.HdrBloom;
        var depthOfField = PreferencesConfig.Instance.DepthOfField;
        var hdrCompatBlending = SettingsSystem.HdrEnhancedAlphaBlendingDisabled();
        var separateBackground =
            backgroundTarget is not null && !hdrCompatBlending && !mainMenu;
        var doWaterReflection =
            !mainMenu
            && !cameraMode
            && LightingConfig.Instance.WaterReflectionsEnabled()
            && waterReflectionInstance.IsDepthValid;
        var tmo = PreferencesConfig.Instance.ToneMappingOperator;
        var doColorGrading = hiDef && PreferencesConfig.Instance.VibranceBoost != 0;
        var customGamma = !cameraMode && PreferencesConfig.Instance.UseCustomGamma();
        var srgb = !cameraMode && PreferencesConfig.Instance.UseSrgb;
        var gamma = ContentGamma();
        var disableDither =
            DeveloperConfig.Instance.DisableDithering || tmo is ToneMappingPreset.Linear;

        var lightMapTexture = TextureAssets.MagicPixel.Value; // fallback that won't brighten anything
        var lightMapTransform = Matrix.Identity;

        if (LightingConfig.Instance.NeedsSeparateBackground())
        {
            smoothLightingInstance.CalculateSmoothLighting(cameraMode);
            if (smoothLightingInstance.CanDrawSmoothLighting)
            {
                var gameViewMatrix = cameraMode
                    ? new SpriteViewMatrix(Main.graphics.GraphicsDevice)
                    : Main.GameViewMatrix;
                TexturePosition
                    .GetScreenPosition(
                        currTarget,
                        gameViewMatrix,
                        MainGraphics.ScreenPosition
                    )
                    .TextureToWorldTransform(out var screenToWorldTransform);
                (lightMapTexture, var lightMapPosition) =
                    smoothLightingInstance.GetLightMapTextureAndPosition();
                lightMapPosition.WorldToTextureTransform(out lightMapTransform);
                MatrixUtils.Multiply2x2Homogeneous(
                    in screenToWorldTransform,
                    in lightMapTransform,
                    out lightMapTransform
                );
            }

            if (
                separateBackground
                && smoothLightingInstance.CanDrawSmoothLighting
                && LightingConfig.Instance.FancySkyLightObjectShadingEnabled()
                && WorldUtils.OnSurface()
            )
            {
                _objectShading ??= new();
                var didShading = _objectShading.RenderObjectShading(
                    currTarget,
                    nextTarget,
                    lightMapTexture,
                    lightMapTransform,
                    PreferencesConfig.Instance.ObjectShadingMultiplier(),
                    zoom: cameraMode ? 1f : Main.GameViewMatrix.Zoom.X,
                    cameraMode: cameraMode
                );

                if (didShading)
                {
                    (currTarget, nextTarget) = (nextTarget, currTarget);
                }
            }

            if (!hiDef)
            {
                if (doOverbright)
                {
                    MainGraphics.ResetSavedTextures();
                    if (separateBackground)
                    {
                        MainGraphics.SetTexture(
                            8,
                            backgroundTarget,
                            SamplerState.PointClamp
                        );
                    }
                    MainGraphics.SetTexture(9, lightMapTexture, SamplerState.LinearClamp);
                    if (!disableDither)
                    {
                        MainGraphics.SetTexture(10, _ditherNoise, SamplerState.PointWrap);
                    }

                    Blitter.Blit(
                        currTarget,
                        nextTarget,
                        (
                            separateBackground
                                ? disableDither
                                    ? _overbrightCombineLayersEffect
                                    : _overbrightCombineLayersDitheredEffect
                                : disableDither
                                    ? _overbrightEffect
                                    : _overbrightDitheredEffect
                        ).SetParameter("MatrixTransform", lightMapTransform)
                    );
                    MainGraphics.RestoreSavedTextures();
                }
                else
                {
                    BlitTwo(currTarget, backgroundTarget, nextTarget);
                }

                (currTarget, nextTarget) = (nextTarget, currTarget);
            }
        }

        if (hiDef)
        {
            var exposure = 1f / HiDefBrightnessScale;
            exposure = MathF.Pow(exposure, gamma);
            exposure *= Math.Max(0f, PreferencesConfig.Instance.ExposureMult());
            var vibrance = Math.Clamp(
                PreferencesConfig.Instance.VibranceIncrease(),
                -0.2,
                0.2
            );

            if (separateBackground)
            {
                // The brightness of the background isn't normally affected by
                // Lighting.GlobalBrightness (which is reduced when the player
                // has the Darkness debuff), but I've decided to change that
                var backgroundExposure =
                    exposure
                    * ColorUtils.GammaToLinear(CalculateHiDefBackgroundBrightness());
                var backgroundGamma = depthOfField ? 1f : gamma;

                MainGraphics.ResetSavedTextures();
                MainGraphics.SetTexture(8, backgroundTarget, SamplerState.PointClamp);
                MainGraphics.SetTexture(9, lightMapTexture, SamplerState.LinearClamp);
                Blitter.Blit(
                    currTarget,
                    nextTarget,
                    (
                        doColorGrading
                            ? SetColorGradeParameters(
                                _overbrightCombineLayersGammaToLinearColorGradedEffect,
                                vibrance
                            )
                            : _overbrightCombineLayersGammaToLinearEffect
                    )
                        .SetParameter("Exposure", exposure)
                        .SetParameter("BackgroundExposure", backgroundExposure)
                        .SetParameter("GammaRatio", gamma)
                        .SetParameter("BackgroundGamma", backgroundGamma)
                        .SetParameter("MatrixTransform", lightMapTransform)
                );
                MainGraphics.RestoreSavedTextures();
            }
            else
            {
                if (mainMenu)
                {
                    exposure *= ColorUtils.GammaToLinear(
                        CalculateHiDefBackgroundBrightness()
                    );

                    if (depthOfField)
                    {
                        gamma = 1f;
                    }
                }

                MainGraphics.ResetSavedTextures();
                MainGraphics.SetTexture(9, lightMapTexture, SamplerState.LinearClamp);
                Blitter.Blit(
                    currTarget,
                    nextTarget,
                    (
                        doColorGrading
                            ? SetColorGradeParameters(
                                _overbrightGammaToLinearColorGradedEffect,
                                vibrance
                            )
                            : _overbrightGammaToLinearEffect
                    )
                        .SetParameter("Exposure", exposure)
                        .SetParameter("GammaRatio", gamma)
                        .SetParameter("MatrixTransform", lightMapTransform)
                );
                MainGraphics.RestoreSavedTextures();
            }

            gamma = 1f;

            (currTarget, nextTarget) = (nextTarget, currTarget);
        }

        if (doWaterReflection)
        {
            waterReflectionInstance.RenderReflections(
                currTarget,
                nextTarget,
                TexturePosition.GetScreenPosition(
                    currTarget,
                    Main.GameViewMatrix,
                    MainGraphics.ScreenPosition
                ),
                Main.GameViewMatrix.TransformationMatrix.M22,
                Main.waterTarget,
                Main.sceneWaterPos
            );

            (currTarget, nextTarget) = (nextTarget, currTarget);
        }

        if (hiDef)
        {
            if (doBloom)
            {
                // https://learnopengl.com/Guest-Articles/2022/Phys.-Based-Bloom

                var bloomStrength = Math.Clamp(
                    PreferencesConfig.Instance.BloomLerp(),
                    0f,
                    1f
                );
                var starburstStrength = Math.Clamp(
                    PreferencesConfig.Instance.StarburstMult(),
                    0f,
                    1f
                );
                var starburstTipMult = Math.Clamp(
                    PreferencesConfig.Instance.StarburstTipMult(),
                    0.0,
                    1e-8
                );

                var doStarburst = PreferencesConfig.Instance.UseStarburstEffect;
                var bloomPassCount = PreferencesConfig.Instance.BloomRadius;
                if (doStarburst)
                {
                    bloomPassCount = Math.Max(bloomPassCount - 1, 1);
                }

                _blurRenderer ??= new();
                var bloomTarget = _blurRenderer.Blur(
                    currTarget,
                    doStarburst ? nextTarget : null,
                    bloomPassCount,
                    zoom: cameraMode ? 1f : Main.BackgroundViewMatrix.Zoom.X,
                    additiveBlend: true,
                    compositeStrength: doStarburst ? bloomStrength : 0f,
                    starburstCount: doStarburst ? 6 : 0,
                    starburstStrength: starburstStrength,
                    starburstTipMult: starburstTipMult
                );
                if (!doStarburst)
                {
                    _bloomCompositeEffect.SetParameter("BloomStrength", bloomStrength);
                    MainGraphics.ResetSavedTextures();
                    MainGraphics.SetTexture(8, bloomTarget, SamplerState.LinearClamp);
                    Blitter.Blit(currTarget, nextTarget, _bloomCompositeEffect);
                    MainGraphics.RestoreSavedTextures();
                }

                (currTarget, nextTarget) = (nextTarget, currTarget);
            }
        }

        if (hiDef || customGamma || srgb)
        {
            var outputGamma = cameraMode
                ? DefaultGamma
                : PreferencesConfig.Instance.OutputGamma();
            if (!srgb)
            {
                gamma /= outputGamma;
            }

            FullscreenEffect effect = null;
            if (hiDef)
            {
                effect = tmo switch
                {
                    ToneMappingPreset.Natural => srgb
                        ? disableDither
                            ? _toneMapNaturalToSrgbNoDitherEffect
                            : _toneMapNaturalToSrgbDitherEffect
                        : disableDither
                            ? _toneMapNaturalToGammaNoDitherEffect
                            : _toneMapNaturalToGammaDitherEffect,
                    ToneMappingPreset.Filmic => srgb
                        ? disableDither
                            ? _toneMapFilmicToSrgbNoDitherEffect
                            : _toneMapFilmicToSrgbDitherEffect
                        : disableDither
                            ? _toneMapFilmicToGammaNoDitherEffect
                            : _toneMapFilmicToGammaDitherEffect,
                    _ => null,
                };
            }

            var doToneMapping = effect is not null;
            if (doToneMapping)
            {
                SetToneMappingParameters(
                    effect,
                    PreferencesConfig.Instance.HighlightBoost / 5f
                );
            }
            else
            {
                effect = srgb
                    ? disableDither
                        ? _gammaToSrgbNoDitherEffect
                        : _gammaToSrgbDitherEffect
                    : disableDither
                        ? _gammaToGammaNoDitherEffect
                        : _gammaToGammaDitherEffect;
            }

            if (!(doToneMapping && srgb))
            {
                effect.SetParameter("GammaRatio", gamma);
            }
            if (!srgb && !disableDither)
            {
                effect.SetParameter("OutputGamma", outputGamma);
            }

            MainGraphics.ResetSavedTextures();
            if (!disableDither)
            {
                MainGraphics.SetTexture(8, _ditherNoise, SamplerState.PointWrap);
            }
            Blitter.Blit(currTarget, nextTarget, effect);
            MainGraphics.RestoreSavedTextures();

            (currTarget, nextTarget) = (nextTarget, currTarget);
        }

        if (ReferenceEquals(currTarget, screenTargetSwap))
        {
            Blitter.BlitOrSwap(ref screenTargetSwap, ref screenTarget);
            // screen targets will be assigned after this method is called in the EndCapture hook
        }
    }
}
