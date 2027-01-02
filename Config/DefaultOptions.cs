using FancyLighting.Config.Enums;

namespace FancyLighting.Config;

public static class DefaultOptions
{
    public const SettingsPreset QualityPreset = SettingsPreset.MediumPreset;

    // Compatibility Settings
    public const bool DisableRenderingOptimizations = false;
    public const bool DisableMainMenuCapture = false;
    public const bool DisableUltrawideZoomOverride = false;
    public const bool DisableSmoothLightingDuringBossFights = false;
    public const bool UseAccurateGlowRendering = false;
    public const bool DisableHdrEnhancedAlphaBlending = false;
    public const bool DisableHdrLightingSync = false;
    public const bool DisableFrameTimingOptimizations = false;
    public const bool DisableSunAndMoonShaders = false;
    public const bool DisableModdedBackgroundShading = false;

    // Developer Settings
    public const bool MonitorPerformance = false;
    public const bool DisableDithering = false;
    public const bool RenderOnlyLight = false;
    public const bool ShowFancySkyColorGradients = false;

    // General Preferences
    public const int ThreadCount = -1; // Used for the DefaultValue attribute in PreferencesConfig
    public const int MinThreadCount = 1;
    public const int MaxThreadCount = 32;
    public const int MaxDefaultThreadCount = 16;
    public static int RuntimeDefaultThreadCount =>
        Math.Clamp(Environment.ProcessorCount, MinThreadCount, MaxDefaultThreadCount);

    // Color Management Preferences
    public const int OutputImageGamma = 220;
    public const bool UseSrgb = false;

    // Smooth Lighting
    public const bool UseSmoothLighting = true;
    public const RenderMode LightMapRenderMode = RenderMode.Bicubic;
    public const bool UseLightMapBlurring = true;
    public const bool UseEnhancedBlurring = true;
    public const bool SimulateNormalMaps = false;
    public const bool SimulateNonSolidNormals = false;
    public const bool SimulateTileEntityNormals = false;
    public const bool UseTileEntitySmoothLighting = false;

    // Smooth Lighting Preferences
    public const int NormalMapsIntensity = 4;
    public const bool FineNormalMaps = false;
    public const bool UseGrayscaleLighting = false;

    // Full HDR Rendering Preferences
    public const ToneMappingPreset ToneMappingOperator = ToneMappingPreset.Natural;
    public const int Exposure = 0;
    public const int VibranceBoost = 0;
    public const int HighlightBoost = 6;
    public const bool HdrBloom = true;
    public const int BloomRadius = 5;
    public const int BloomStrength = 3;
    public const bool UseStarburstEffect = true;
    public const int StarburstLength = 5;
    public const int StarburstStrength = 8;

    // Ambient Occlusion
    public const bool UseAmbientOcclusion = true;
    public const bool DoNonSolidAmbientOcclusion = true;
    public const bool DoTileEntityAmbientOcclusion = false;

    // Ambient Occlusion Preferences
    public const int AmbientOcclusionRadius = 4;
    public const int AmbientOcclusionIntensity = 200;
    public const int AmbientLightProportion = 75;

    // Fancy Lighting Engine
    public const bool UseFancyLightingEngine = true;
    public const LightingEngineMode FancyLightingEngineMode = LightingEngineMode.Low;
    public const bool FancyLightingEngineUseTemporal = true;
    public const bool SimulateGlobalIllumination = true;

    // Fancy Lighting Engine Preferences
    public const int FancyLightingEngineLightLoss = 50;
    public const int FancyLightingEngineLightAbsorption = 100;
    public const int FancyLightingEngineGlobalIlluminationMult = 50;
    public const bool FancyLightingEngineNonSolidOpaque = false;

    // Fancy Sky
    public const bool UseFancySkyRendering = true;
    public const bool UseFancySkyColors = true;
    public const bool UseSkyLightCloudShading = true;
    public const bool UseSkyLightObjectShading = false;
    public const bool UseSkyLightBackgroundShading = false;
    public const bool UseSkyLightNormalsShading = false;

    // Fancy Sky Preferences
    public const SkyColorGradientsPreset FancySkyColorGradientsPreset =
        SkyColorGradientsPreset.Natural;
    public const int CloudShadingStrength = 6;
    public const int BackgroundShadingStrength = 7;
    public const int ObjectShadingStrength = 6;

    // Liquid Rendering
    public const bool UseWaterReflections = false;

    // Liquid Rendering Preferences
    public const int WaterReflectionStrength = 5;

    // Miscellaneous Preferences
    public const bool DepthOfField = false;
    public const int DepthOfFieldRadius = 2;
}
