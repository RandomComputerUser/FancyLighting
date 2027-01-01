using FancyLighting.Config;
using FancyLighting.Core.Sky;
using FancyLighting.ModCompatibility;
using Terraria.Graphics;
using Terraria.Graphics.Effects;
using Terraria.Graphics.Light;

namespace FancyLighting;

internal sealed class SettingsSystem : ModSystem
{
    internal static ParallelOptions _parallelOptions = new()
    {
        MaxDegreeOfParallelism = DefaultOptions.ThreadCount,
    };

    internal static bool _optimizeRendering;
    internal static bool _hiDef;
    internal static bool _lightOnly;
    internal static bool _useSkyLightLuma;
    internal static float _fancyAtmosphereBackgroundZoom;

    internal static bool _doDrawILHookFailed;

    private bool _prevNeedsPostProcessing;
    private bool _prevSmoothLightingDisabled;
    private bool _changedConfig;

    public override void Unload()
    {
        _parallelOptions = null;
        Filters.Scene.OnPostDraw -= DoNothing;
    }

    public override void ModifyTransformMatrix(ref SpriteViewMatrix gameViewMatrix)
    {
        if (CompatibilityConfig.Instance.UltrawideZoomOverrideDisabled())
        {
            return;
        }

        // This code is adapted from vanilla
        Main.ForcedMinimumZoom = Math.Min(
            Main.ForcedMinimumZoom,
            (
                Math.Min((float)Main.screenWidth / Main.screenHeight, 16f / 9f)
                * Main.screenHeight
            ) / Main.MinimumZoomComparerX
        );

        Main.BackgroundViewMatrix.Zoom = new(Main.ForcedMinimumZoom);

        if (!BetterZoomCompatibility._useFixes)
        {
            gameViewMatrix.Zoom = Vector2.Min(
                gameViewMatrix.Zoom,
                new(Main.ForcedMinimumZoom * Math.Clamp(Main.GameZoomTarget, 1f, 2f))
            );
        }
    }

    public override void OnLocalizationsLoaded()
    {
        FancySkyClouds.Dispose();
        FancySkyBackgrounds.Dispose();
    }

    internal void OnConfigChange() => _changedConfig = true;

    internal void SettingsUpdate(bool startup = false)
    {
        if (
            LightingConfig.Instance.NeedsColorLightMode()
            || PreferencesConfig.Instance.NeedsColorLightMode()
        )
        {
            if (Lighting.Mode is not LightMode.Color)
            {
                Lighting.Mode = LightMode.Color;
            }
        }

        _parallelOptions.MaxDegreeOfParallelism = Math.Max(
            PreferencesConfig.Instance.ThreadCount,
            1
        );

        _optimizeRendering =
            !CompatibilityConfig.Instance.RenderingOptimizationsDisabled();
        _hiDef = LightingConfig.Instance.HiDefFeaturesEnabled();
        _lightOnly =
            LightingConfig.Instance.SmoothLightingEnabled()
            && DeveloperConfig.Instance.RenderOnlyLight;
        _useSkyLightLuma = LightingConfig.Instance.FancySkyLightNormalsShadingEnabled();
        _fancyAtmosphereBackgroundZoom =
            LightingConfig.Instance.FancySkyRenderingEnabled()
                ? Main.BackgroundViewMatrix.Zoom.Y
                : 1f;

        ColorUtils._gamma = PostProcessing.ContentGamma();
        ColorUtils._reciprocalGamma = 1f / ColorUtils._gamma;
        PerformanceTracker.Enabled = DeveloperConfig.Instance.MonitorPerformance;

        var needsPostProcessing =
            NeedsPostProcessing(Main.gameMenu, cameraModeOverride: true)
            || (Main.gameMenu ? NeedsMainMenuCapture() : NeedsCapture());
        if (needsPostProcessing && !_prevNeedsPostProcessing)
        {
            Filters.Scene.OnPostDraw += DoNothing;
            _prevNeedsPostProcessing = true;
        }
        else if (!needsPostProcessing && _prevNeedsPostProcessing)
        {
            Filters.Scene.OnPostDraw -= DoNothing;
            _prevNeedsPostProcessing = false;
        }

        if (startup)
        {
            return;
        }

        EnsureRenderTargets();

        var smoothLightingDisabled = SmoothLightingDisabled();
        if (
            _changedConfig
            || (
                smoothLightingDisabled != _prevSmoothLightingDisabled
                && LightingConfig.Instance.UseSmoothLighting
            )
        )
        {
            ModContent.GetInstance<FancyLightingMod>()?.OnConfigChange(!_changedConfig);
        }
        _prevSmoothLightingDisabled = smoothLightingDisabled;
        _changedConfig = false;

        ConfigState.Update();
    }

    internal static void EnsureRenderTargets(bool reset = false)
    {
        var format = reset ? SurfaceFormat.Color : TextureUtils.ScreenFormat;

        TextureUtils.EnsureFormat(ref Main.waterTarget, format);
        TextureUtils.EnsureFormat(ref Main.instance.backWaterTarget, format);
        TextureUtils.EnsureFormat(ref Main.instance.blackTarget, format);
        TextureUtils.EnsureFormat(ref Main.instance.tileTarget, format);
        TextureUtils.EnsureFormat(ref Main.instance.tile2Target, format);
        TextureUtils.EnsureFormat(ref Main.instance.wallTarget, format);
        TextureUtils.EnsureFormat(ref Main.instance.backgroundTarget, format);
        TextureUtils.EnsureFormat(ref Main.screenTarget, format);
        TextureUtils.EnsureFormat(ref Main.screenTargetSwap, format);
    }

    private static bool IsBossFightOccurring() =>
        BigProgressBarSystemAccessors._currentBar(Main.BigBossProgressBar) is not null;

    private static bool IsEventOccurring() => Main.invasionProgressNearInvasion;

    internal static bool NeedsPostProcessing(
        bool mainMenu,
        bool cameraModeOverride = false,
        bool unloadCheck = false
    ) =>
        (
            (cameraModeOverride || !MainGraphics.InCameraMode)
            && (
                PreferencesConfig.Instance.UseCustomGamma()
                || PreferencesConfig.Instance.UseSrgb
            )
        )
        || (
            (
                unloadCheck
                    ? LightingConfig.Instance.UseSmoothLighting
                    : LightingConfig.Instance.SmoothLightingEnabled()
            )
            && (
                LightingConfig.Instance.DrawOverbright()
                || LightingConfig.Instance.UseSkyLightObjectShading
            )
            && (!mainMenu || unloadCheck)
        )
        || LightingConfig.Instance.HiDefFeaturesEnabled()
        || (
            unloadCheck
                ? LightingConfig.Instance.UseWaterReflections
                : (
                    LightingConfig.Instance.WaterReflectionsEnabled()
                    && !mainMenu
                    && (cameraModeOverride || !MainGraphics.InCameraMode)
                )
        );

    private static bool NeedsCapture() =>
        (
            LightingConfig.Instance.SmoothLightingEnabled()
            && (
                (
                    LightingConfig.Instance.SimulateNormalMaps
                    && LightingConfig.Instance.TileEntityNormalsEnabled()
                ) || LightingConfig.Instance.TileEntitySmoothLightingEnabled()
            )
        )
        || LightingConfig.Instance.FancySkyLightCloudShadingEnabled()
        || LightingConfig.Instance.FancySkyLightBackgroundShadingEnabled()
        || PreferencesConfig.Instance.DepthOfFieldEnabled();

    internal static bool NeedsMainMenuCapture() =>
        (
            NeedsPostProcessing(mainMenu: true)
            || LightingConfig.Instance.FancySkyLightCloudShadingEnabled()
            || LightingConfig.Instance.FancySkyLightBackgroundShadingEnabled()
            || PreferencesConfig.Instance.DepthOfFieldEnabled()
        )
        && !(WorldGenPreviewerCompatibility._useFixes && WorldGen.generatingWorld)
        && (
            TextureUtils.IsValidTexture(Main.screenTarget)
            && TextureUtils.IsValidTexture(Main.screenTargetSwap)
        );

    internal static bool NeedsProcessBackground() =>
        LightingConfig.Instance.NeedsSeparateBackground()
        || PreferencesConfig.Instance.DepthOfFieldEnabled();

    internal static bool HdrEnhancedAlphaBlendingDisabled() =>
        CompatibilityConfig.Instance.HdrEnhancedAlphaBlendingDisabled()
        && LightingConfig.Instance.HiDefFeaturesEnabled()
        && !Main.gameMenu;

    internal static bool SmoothLightingDisabled() =>
        CompatibilityConfig.Instance.SmoothLightingDuringBossFightsDisabled()
        && (IsBossFightOccurring() || IsEventOccurring());

    private static void DoNothing() { }
}
