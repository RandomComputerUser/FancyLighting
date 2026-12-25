using System.Reflection;
using System.Runtime.CompilerServices;
using FancyLighting.VFX;
using ReLogic.Content;

namespace FancyLighting.Core.Sky;

public static class FancySkyBackgrounds
{
    private static Effect _prevCustomEffect;

    private static Texture2D _blackPixel;

    private static FullscreenEffect _paddingEffect;
    private static SpriteBatchEffect _backgroundShadingEffect;

    private static ObjectShading _objectShading;

    private static Dictionary<Texture2D, Texture2D> _backgroundGradientTextures;
    private static List<Texture2D> _gradientsTextureRequestQueue = new();
    private static bool _useBackgroundShading;
    private static bool _overrideBackgroundTextures;

    private static bool _loaded;

    private delegate void orig_SurfaceBackgroundStylesLoaderMethod(
        SurfaceBackgroundStylesLoader self
    );

    private delegate void orig_SurfaceBackgroundStylesLoaderMethod_int(
        SurfaceBackgroundStylesLoader self,
        int style
    );

    internal static void Load()
    {
        _blackPixel = ModContent
            .Request<Texture2D>(
                "FancyLighting/Effects/BlackPixel",
                AssetRequestMode.ImmediateLoad
            )
            .Value;

        var effect = EffectLoader.Load("BackgroundShading");
        _paddingEffect = new(effect, "Padding");
        _backgroundShadingEffect = new(effect, "BackgroundShading");

        AddHooks();

        _loaded = true;
    }

    internal static void Unload()
    {
        _useBackgroundShading = false;
        _overrideBackgroundTextures = false;
        _loaded = false;

        Dispose();

        _prevCustomEffect = null;
        _blackPixel = null;
        _paddingEffect = null;
        _backgroundShadingEffect = null;

        _objectShading = null;
    }

    internal static void Dispose()
    {
        _useBackgroundShading = false;
        _overrideBackgroundTextures = false;

        _objectShading?.Dispose();

        _gradientsTextureRequestQueue = null;

        if (_backgroundGradientTextures is null)
        {
            return;
        }

        foreach (var texture in _backgroundGradientTextures.Values)
        {
            texture?.Dispose();
        }

        _backgroundGradientTextures = null;
    }

    private static void AddHooks()
    {
        var detourMethod = typeof(SpriteBatch).GetMethod(
            "DrawPrimitives",
            BindingFlags.NonPublic | BindingFlags.Instance
        );
        if (detourMethod is not null)
        {
            try
            {
                MonoModHooks.Add(detourMethod, _SpriteBatch_DrawPrimitives);
            }
            catch (Exception)
            {
                // Unable to add the hook
            }
        }

        On_Main.DrawSurfaceBG += _Main_DrawSurfaceBG;

        On_Main.DrawSurfaceBG_DrawBackMountainsLayer += (orig, self, bgTextureIndex) =>
        {
            Begin();
            orig(self, bgTextureIndex);
            End();
        };

        On_Main.DrawSurfaceBG_Forest += (
            orig,
            self,
            backgroundTopMagicNumber,
            bgGlobalScaleMultiplier,
            pushBGTopHack,
            bgTexIndexes
        ) =>
        {
            Begin();
            orig(
                self,
                backgroundTopMagicNumber,
                bgGlobalScaleMultiplier,
                pushBGTopHack,
                bgTexIndexes
            );
            End();
        };

        On_Main.DrawSurfaceBG_Corrupt += (
            orig,
            self,
            backgroundTopMagicNumber,
            bgGlobalScaleMultiplier,
            pushBGTopHack,
            bgTexIndexes
        ) =>
        {
            Begin();
            orig(
                self,
                backgroundTopMagicNumber,
                bgGlobalScaleMultiplier,
                pushBGTopHack,
                bgTexIndexes
            );
            End();
        };

        On_Main.DrawSurfaceBG_Desert += (
            orig,
            self,
            backgroundTopMagicNumber,
            bgGlobalScaleMultiplier,
            pushBGTopHack,
            bgTexIndexes
        ) =>
        {
            Begin();
            orig(
                self,
                backgroundTopMagicNumber,
                bgGlobalScaleMultiplier,
                pushBGTopHack,
                bgTexIndexes
            );
            End();
        };

        On_Main.DrawSurfaceBG_Jungle += (
            orig,
            self,
            backgroundTopMagicNumber,
            bgGlobalScaleMultiplier,
            pushBGTopHack,
            bgTexIndexes
        ) =>
        {
            Begin();
            orig(
                self,
                backgroundTopMagicNumber,
                bgGlobalScaleMultiplier,
                pushBGTopHack,
                bgTexIndexes
            );
            End();
        };

        On_Main.DrawSurfaceBG_GoodEvilDesert += (
            orig,
            self,
            backgroundTopMagicNumber,
            bgGlobalScaleMultiplier,
            pushBGTopHack
        ) =>
        {
            Begin();
            orig(self, backgroundTopMagicNumber, bgGlobalScaleMultiplier, pushBGTopHack);
            End();
        };

        On_Main.DrawSurfaceBG_Hallow += (
            orig,
            self,
            backgroundTopMagicNumber,
            bgGlobalScaleMultiplier,
            pushBGTopHack,
            bgTexIndexes
        ) =>
        {
            Begin();
            orig(
                self,
                backgroundTopMagicNumber,
                bgGlobalScaleMultiplier,
                pushBGTopHack,
                bgTexIndexes
            );
            End();
        };

        On_Main.DrawSurfaceBG_Snow += (
            orig,
            self,
            backgroundTopMagicNumber,
            bgGlobalScaleMultiplier,
            pushBGTopHack,
            bgTexIndexes
        ) =>
        {
            Begin();
            orig(
                self,
                backgroundTopMagicNumber,
                bgGlobalScaleMultiplier,
                pushBGTopHack,
                bgTexIndexes
            );
            End();
        };

        On_Main.DrawSurfaceBG_Crimson += (
            orig,
            self,
            backgroundTopMagicNumber,
            bgGlobalScaleMultiplier,
            pushBGTopHack,
            bgTexIndexes
        ) =>
        {
            Begin();
            orig(
                self,
                backgroundTopMagicNumber,
                bgGlobalScaleMultiplier,
                pushBGTopHack,
                bgTexIndexes
            );
            End();
        };

        On_Main.DrawSurfaceBG_Mushroom += (
            orig,
            self,
            backgroundTopMagicNumber,
            bgGlobalScaleMultiplier,
            pushBGTopHack,
            bgTexIndexes
        ) =>
        {
            Begin();
            orig(
                self,
                backgroundTopMagicNumber,
                bgGlobalScaleMultiplier,
                pushBGTopHack,
                bgTexIndexes
            );
            End();
        };

        detourMethod = typeof(SurfaceBackgroundStylesLoader).GetMethod(
            nameof(SurfaceBackgroundStylesLoader.DrawFarTexture),
            BindingFlags.Public | BindingFlags.Instance
        );
        if (detourMethod is not null)
        {
            try
            {
                MonoModHooks.Add(
                    detourMethod,
                    (
                        orig_SurfaceBackgroundStylesLoaderMethod orig,
                        SurfaceBackgroundStylesLoader self
                    ) =>
                    {
                        BeginModded();
                        orig(self);
                        End();
                    }
                );
            }
            catch (Exception)
            {
                // Unable to add the hook
            }
        }

        detourMethod = typeof(SurfaceBackgroundStylesLoader).GetMethod(
            nameof(SurfaceBackgroundStylesLoader.DrawMiddleTexture),
            BindingFlags.Public | BindingFlags.Instance
        );
        if (detourMethod is not null)
        {
            try
            {
                MonoModHooks.Add(
                    detourMethod,
                    (
                        orig_SurfaceBackgroundStylesLoaderMethod orig,
                        SurfaceBackgroundStylesLoader self
                    ) =>
                    {
                        BeginModded();
                        orig(self);
                        End();
                    }
                );
            }
            catch (Exception)
            {
                // Unable to add the hook
            }
        }

        detourMethod = typeof(SurfaceBackgroundStylesLoader).GetMethod(
            nameof(SurfaceBackgroundStylesLoader.DrawCloseBackground),
            BindingFlags.Public | BindingFlags.Instance
        );
        if (detourMethod is not null)
        {
            try
            {
                MonoModHooks.Add(
                    detourMethod,
                    (
                        orig_SurfaceBackgroundStylesLoaderMethod_int orig,
                        SurfaceBackgroundStylesLoader self,
                        int style
                    ) =>
                    {
                        BeginModded();
                        orig(self, style);
                        End();
                    }
                );
            }
            catch (Exception)
            {
                // Unable to add the hook
            }
        }
    }

    private static void _Main_DrawSurfaceBG(On_Main.orig_DrawSurfaceBG orig, Main self)
    {
        if (
            !LightingConfig.Instance.FancySkyLightBackgroundShadingEnabled()
            || !MainGraphics.DoingCapture
            || !_loaded
            || !WorldUtils.OnSurface()
        )
        {
            _useBackgroundShading = false;
            _overrideBackgroundTextures = false;
            orig(self);
            return;
        }

        var hour = GameTimeUtils.CalculateCurrentHour();
        var (skyLightAngle, _, skyLightMult) =
            FancySkyLighting.CalculateSkyLightAngleAndMultiplier(hour);
        skyLightMult *=
            0.5
            + (
                0.5
                * MathUtils.Smoothstep(
                    0.1 * Math.PI,
                    0.4 * Math.PI,
                    Math.Abs(skyLightAngle - (0.5 * Math.PI))
                )
            );

        if (skyLightMult <= 0.0)
        {
            _useBackgroundShading = false;
            _overrideBackgroundTextures = false;
            orig(self);
            return;
        }

        _backgroundGradientTextures ??= new(ReferenceEqualityComparer.Instance);
        _gradientsTextureRequestQueue ??= new();

        var gamma = PostProcessing.ContentGamma();

        var screenFlipping = MainGraphics.InCameraMode
            ? Vector2.One
            : new Vector2(
                Math.Sign(Main.GameViewMatrix.TransformationMatrix.M11),
                Math.Sign(Main.GameViewMatrix.TransformationMatrix.M22)
            );
        var shadingStrength =
            10f
            * (float)skyLightMult
            * Math.Clamp(
                PreferencesConfig.Instance.BackgroundShadingMultiplier(),
                0f,
                1f
            );

        _backgroundShadingEffect
            .SetParameter(
                "SkyLightGradient",
                -screenFlipping * shadingStrength * VectorUtils.CosSin(skyLightAngle)
            )
            .SetParameter("InverseGamma", 1f / gamma);

        _useBackgroundShading = true;
        try
        {
            orig(self);
        }
        finally
        {
            _useBackgroundShading = false;
            _overrideBackgroundTextures = false;
        }

        if (_gradientsTextureRequestQueue.Count == 0)
        {
            return;
        }

        var sbParams = Main.spriteBatch.GetParameters();
        Main.spriteBatch.End();

        foreach (var backgroundTexture in _gradientsTextureRequestQueue)
        {
            if (
                _backgroundGradientTextures.TryGetValue(
                    backgroundTexture,
                    out var existingGradientsTexture
                ) && TextureUtils.IsValidTexture(existingGradientsTexture)
            )
            {
                continue;
            }

            _backgroundGradientTextures[backgroundTexture] = GenerateBackgroundGradients(
                backgroundTexture
            );
        }

        _gradientsTextureRequestQueue.Clear();
        _objectShading?.Dispose();

        Blitter.BlitOrSwap(
            ref MainGraphics.ScreenTarget,
            ref MainGraphics.ScreenTargetSwap
        );
        MainGraphics.AssignScreenTargets();
        Blitter.Blit(MainGraphics.ScreenTargetSwap, MainGraphics.ScreenTarget);

        Main.spriteBatch.Begin(sbParams);
    }

    private delegate void orig_SpriteBatch_DrawPrimitives(
        SpriteBatch self,
        Texture texture,
        int baseSprite,
        int batchSize
    );

    private static void _SpriteBatch_DrawPrimitives(
        orig_SpriteBatch_DrawPrimitives orig,
        SpriteBatch self,
        Texture texture,
        int baseSprite,
        int batchSize
    )
    {
        if (
            !_overrideBackgroundTextures
            || !ReferenceEquals(self, Main.spriteBatch)
            || texture is not Texture2D backgroundTexture
            || !TextureUtils.IsValidTexture(texture)
        )
        {
            orig(self, texture, baseSprite, batchSize);
            return;
        }

        var foundGradients = _backgroundGradientTextures.TryGetValue(
            backgroundTexture,
            out var gradientsTexture
        );
        if (foundGradients && !TextureUtils.IsValidTexture(gradientsTexture))
        {
            foundGradients = false;
        }

        if (!foundGradients)
        {
            _gradientsTextureRequestQueue.Add(backgroundTexture);
            gradientsTexture = _blackPixel;
        }

        MainGraphics.ResetSavedTextures();
        MainGraphics.SetTexture(
            8,
            gradientsTexture,
            CustomSamplerStates.LinearWrapUClampV
        );
        orig(self, texture, baseSprite, batchSize);
        MainGraphics.RestoreSavedTextures();
    }

    private static Texture2D GenerateBackgroundGradients(Texture2D backgroundTexture)
    {
        const int Padding = 128;

        var paddedTarget = new RenderTarget2D(
            Main.graphics.GraphicsDevice,
            backgroundTexture.Width,
            backgroundTexture.Height + (2 * Padding)
        );

        Blitter.Blit(
            backgroundTexture,
            paddedTarget,
            _paddingEffect.SetParameter(
                "Scale",
                (float)paddedTarget.Height / backgroundTexture.Height
            )
        );

        var paddedGradientsTarget = new RenderTarget2D(
            Main.graphics.GraphicsDevice,
            paddedTarget.Width,
            paddedTarget.Height,
            false,
            SurfaceFormat.HalfVector2,
            DepthFormat.None
        );

        _objectShading ??= new();
        _objectShading.GenerateGradients(
            paddedTarget,
            paddedGradientsTarget,
            format: SurfaceFormat.Single,
            samplerState: CustomSamplerStates.LinearWrapUClampV
        );
        paddedTarget.Dispose();

        var gradientsTarget = new RenderTarget2D(
            Main.graphics.GraphicsDevice,
            backgroundTexture.Width,
            backgroundTexture.Height,
            false,
            SurfaceFormat.HalfVector2,
            DepthFormat.None
        );

        Blitter.Blit(
            paddedGradientsTarget,
            gradientsTarget,
            _paddingEffect.SetParameter(
                "Scale",
                (float)gradientsTarget.Height / paddedGradientsTarget.Height
            )
        );
        paddedGradientsTarget.Dispose();

        return gradientsTarget;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void Begin()
    {
        if (!_useBackgroundShading)
        {
            return;
        }

        BeginInner();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void BeginModded()
    {
        if (
            !_useBackgroundShading
            || CompatibilityConfig.Instance.ModdedBackgroundShadingDisabled()
        )
        {
            return;
        }

        BeginInner();
    }

    private static void BeginInner()
    {
        var sbParams = Main.spriteBatch.GetParameters();
        _prevCustomEffect = sbParams.customEffect;
        Main.spriteBatch.End();
        SpriteBatchEffectLoader.Apply(_backgroundShadingEffect);
        Main.spriteBatch.Begin(sbParams);

        _overrideBackgroundTextures = true;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void End()
    {
        if (!_overrideBackgroundTextures)
        {
            return;
        }

        EndInner();
    }

    private static void EndInner()
    {
        var sbParams = Main.spriteBatch.GetParameters();
        Main.spriteBatch.End();

        _overrideBackgroundTextures = false;
        SpriteBatchEffectLoader.Reset();

        Main.spriteBatch.Begin(sbParams with { customEffect = _prevCustomEffect });
        _prevCustomEffect = null;
    }
}
