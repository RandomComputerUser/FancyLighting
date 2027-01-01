using System.ComponentModel;
using FancyLighting.Config.Enums;
using FancyLighting.ModCompatibility;
using Newtonsoft.Json;
using Terraria.ModLoader.Config;

namespace FancyLighting.Config.Configs;

public sealed class LightingConfig : ModConfig
{
    public override ConfigScope Mode => ConfigScope.ClientSide;

    // Handled automatically by tModLoader
    public static LightingConfig Instance;

    public bool NeedsColorLightMode() =>
        UseSmoothLighting
        || UseAmbientOcclusion
        || UseFancyLightingEngine
        || UseFancySkyRendering
        || UseFancySkyColors
        || UseSkyLightCloudShading
        || (UseSkyLightObjectShading && UseSmoothLighting)
        || UseSkyLightBackgroundShading
        || (UseSkyLightNormalsShading && UseSmoothLighting && SimulateNormalMaps)
        || UseWaterReflections;

    public bool NeedsSeparateBackground() =>
        !Main.gameMenu
        && (
            (SmoothLightingEnabled() && DrawOverbright())
            || FancySkyLightObjectShadingEnabled()
        );

    // Smooth Lighting

    public bool SmoothLightingEnabled() =>
        UseSmoothLighting
        && Lighting.UsingNewLighting
        && !SettingsSystem.SmoothLightingDisabled();

    public bool UseBicubicScaling() => LightMapRenderMode is not RenderMode.Bilinear;

    public bool UseLightMapToneMapping() =>
        LightMapRenderMode is RenderMode.BicubicOverbright;

    public bool DrawOverbright() =>
        LightMapRenderMode is RenderMode.BicubicOverbright or RenderMode.EnhancedHdr;

    public bool HiDefFeaturesEnabled() =>
        SmoothLightingEnabled() && LightMapRenderMode is RenderMode.EnhancedHdr;

    public bool TileEntityNormalsEnabled() =>
        SimulateTileEntityNormals && !SpiritReforgedCompatibility._useFixes;

    public bool TileEntitySmoothLightingEnabled() =>
        UseTileEntitySmoothLighting && !SpiritReforgedCompatibility._useFixes;

    // Ambient Occlusion

    public bool AmbientOcclusionEnabled() =>
        UseAmbientOcclusion && Lighting.UsingNewLighting;

    // Fancy Lighting Engine

    public bool FancyLightingEngineEnabled() =>
        UseFancyLightingEngine && Lighting.UsingNewLighting;

    // Fancy Sky

    public bool FancySkyRenderingEnabled() =>
        UseFancySkyRendering && Lighting.UsingNewLighting;

    public bool FancySkyColorsEnabled() => UseFancySkyColors && Lighting.UsingNewLighting;

    public bool FancySkyLightCloudShadingEnabled() =>
        UseSkyLightCloudShading && Lighting.UsingNewLighting;

    public bool FancySkyLightObjectShadingEnabled() =>
        UseSkyLightObjectShading && SmoothLightingEnabled();

    public bool FancySkyLightBackgroundShadingEnabled() =>
        UseSkyLightBackgroundShading && Lighting.UsingNewLighting;

    public bool FancySkyLightNormalsShadingEnabled() =>
        UseSkyLightNormalsShading && SmoothLightingEnabled() && SimulateNormalMaps;

    // Liquid Rendering

    public bool WaterReflectionsEnabled() =>
        UseWaterReflections && Lighting.UsingNewLighting;

    public override void OnChanged()
    {
        ModContent.GetInstance<SettingsSystem>()?.OnConfigChange();
    }

    private void CopyFrom(PresetOptions options)
    {
        _useSmoothLighting = options.UseSmoothLighting;
        _lightMapRenderMode = options.LightMapRenderMode;
        _useLightMapBlurring = options.UseLightMapBlurring;
        _useEnhancedBlurring = options.UseEnhancedBlurring;
        _simulateNormalMaps = options.SimulateNormalMaps;
        _simulateNonSolidNormals = options.SimulateNonSolidNormals;
        _simulateTileEntityNormals = options.SimulateTileEntityNormals;
        _useTileEntitySmoothLighting = options.UseTileEntitySmoothLighting;

        _useAmbientOcclusion = options.UseAmbientOcclusion;
        _doNonSolidAmbientOcclusion = options.DoNonSolidAmbientOcclusion;
        _doTileEntityAmbientOcclusion = options.DoTileEntityAmbientOcclusion;

        _useFancyLightingEngine = options.UseFancyLightingEngine;
        _fancyLightingEngineMode = options.FancyLightingEngineMode;
        _fancyLightingEngineUseTemporal = options.FancyLightingEngineUseTemporal;
        _simulateGlobalIllumination = options.SimulateGlobalIllumination;

        _useFancySkyRendering = options.UseFancySkyRendering;
        _useFancySkyColors = options.UseFancySkyColors;
        _useSkyLightCloudShading = options.UseSkyLightCloudShading;
        _useSkyLightObjectShading = options.UseSkyLightObjectShading;
        _useSkyLightBackgroundShading = options.UseSkyLightBackgroundShading;
        _useSkyLightNormalsShading = options.UseSkyLightNormalsShading;

        _useWaterReflections = options.UseWaterReflections;
    }

    public void UpdatePreset()
    {
        var currentOptions = new PresetOptions(this);
        var isPreset = PresetOptions.PresetLookup.TryGetValue(
            currentOptions,
            out var preset
        );
        _qualityPreset = isPreset ? preset : SettingsPreset.CustomPreset;
    }

    // Serialize this last
    [JsonProperty(Order = 1000)]
    [DefaultValue(DefaultOptions.QualityPreset)]
    [Slider]
    [DrawTicks]
    public SettingsPreset QualityPreset
    {
        get => _qualityPreset;
        set
        {
            if (value is SettingsPreset.CustomPreset)
            {
                UpdatePreset();
            }
            else
            {
                var isPresetOptions = PresetOptions.PresetOptionsLookup.TryGetValue(
                    value,
                    out var presetOptions
                );
                if (isPresetOptions)
                {
                    CopyFrom(presetOptions);
                    _qualityPreset = value;
                }
                else
                {
                    _qualityPreset = SettingsPreset.CustomPreset;
                }
            }
        }
    }

    private SettingsPreset _qualityPreset;

    // Smooth Lighting

    [Header("SmoothLighting")]
    [DefaultValue(DefaultOptions.UseSmoothLighting)]
    public bool UseSmoothLighting
    {
        get => _useSmoothLighting;
        set
        {
            _useSmoothLighting = value;
            UpdatePreset();
        }
    }

    private bool _useSmoothLighting;

    [DefaultValue(DefaultOptions.LightMapRenderMode)]
    [Slider]
    [DrawTicks]
    public RenderMode LightMapRenderMode
    {
        get => _lightMapRenderMode;
        set
        {
            _lightMapRenderMode = value;
            UpdatePreset();
        }
    }

    private RenderMode _lightMapRenderMode;

    [DefaultValue(DefaultOptions.UseLightMapBlurring)]
    public bool UseLightMapBlurring
    {
        get => _useLightMapBlurring;
        set
        {
            _useLightMapBlurring = value;
            UpdatePreset();
        }
    }

    private bool _useLightMapBlurring;

    [DefaultValue(DefaultOptions.UseEnhancedBlurring)]
    public bool UseEnhancedBlurring
    {
        get => _useEnhancedBlurring;
        set
        {
            _useEnhancedBlurring = value;
            UpdatePreset();
        }
    }

    private bool _useEnhancedBlurring;

    [DefaultValue(DefaultOptions.SimulateNormalMaps)]
    public bool SimulateNormalMaps
    {
        get => _simulateNormalMaps;
        set
        {
            _simulateNormalMaps = value;
            UpdatePreset();
        }
    }

    private bool _simulateNormalMaps;

    [DefaultValue(DefaultOptions.SimulateNonSolidNormals)]
    public bool SimulateNonSolidNormals
    {
        get => _simulateNonSolidNormals;
        set
        {
            _simulateNonSolidNormals = value;
            UpdatePreset();
        }
    }

    private bool _simulateNonSolidNormals;

    [DefaultValue(DefaultOptions.SimulateTileEntityNormals)]
    public bool SimulateTileEntityNormals
    {
        get => _simulateTileEntityNormals;
        set
        {
            _simulateTileEntityNormals = value;
            UpdatePreset();
        }
    }

    private bool _simulateTileEntityNormals;

    [DefaultValue(DefaultOptions.UseTileEntitySmoothLighting)]
    public bool UseTileEntitySmoothLighting
    {
        get => _useTileEntitySmoothLighting;
        set
        {
            _useTileEntitySmoothLighting = value;
            UpdatePreset();
        }
    }

    private bool _useTileEntitySmoothLighting;

    // Ambient Occlusion

    [Header("AmbientOcclusion")]
    [DefaultValue(DefaultOptions.UseAmbientOcclusion)]
    public bool UseAmbientOcclusion
    {
        get => _useAmbientOcclusion;
        set
        {
            _useAmbientOcclusion = value;
            UpdatePreset();
        }
    }

    private bool _useAmbientOcclusion;

    [DefaultValue(DefaultOptions.DoNonSolidAmbientOcclusion)]
    public bool DoNonSolidAmbientOcclusion
    {
        get => _doNonSolidAmbientOcclusion;
        set
        {
            _doNonSolidAmbientOcclusion = value;
            UpdatePreset();
        }
    }

    private bool _doNonSolidAmbientOcclusion;

    [DefaultValue(DefaultOptions.DoTileEntityAmbientOcclusion)]
    public bool DoTileEntityAmbientOcclusion
    {
        get => _doTileEntityAmbientOcclusion;
        set
        {
            _doTileEntityAmbientOcclusion = value;
            UpdatePreset();
        }
    }

    private bool _doTileEntityAmbientOcclusion;

    // Fancy Lighting Engine

    [Header("FancyLightingEngine")]
    [DefaultValue(DefaultOptions.UseFancyLightingEngine)]
    public bool UseFancyLightingEngine
    {
        get => _useFancyLightingEngine;
        set
        {
            _useFancyLightingEngine = value;
            UpdatePreset();
        }
    }

    private bool _useFancyLightingEngine;

    [DefaultValue(DefaultOptions.FancyLightingEngineMode)]
    [Slider]
    [DrawTicks]
    public LightingEngineMode FancyLightingEngineMode
    {
        get => _fancyLightingEngineMode;
        set
        {
            _fancyLightingEngineMode = value;
            UpdatePreset();
        }
    }

    private LightingEngineMode _fancyLightingEngineMode;

    [DefaultValue(DefaultOptions.FancyLightingEngineUseTemporal)]
    public bool FancyLightingEngineUseTemporal
    {
        get => _fancyLightingEngineUseTemporal;
        set
        {
            _fancyLightingEngineUseTemporal = value;
            UpdatePreset();
        }
    }

    private bool _fancyLightingEngineUseTemporal;

    [DefaultValue(DefaultOptions.SimulateGlobalIllumination)]
    public bool SimulateGlobalIllumination
    {
        get => _simulateGlobalIllumination;
        set
        {
            _simulateGlobalIllumination = value;
            UpdatePreset();
        }
    }

    private bool _simulateGlobalIllumination;

    // Fancy Sky

    [Header("FancySky")]
    [DefaultValue(DefaultOptions.UseFancySkyRendering)]
    public bool UseFancySkyRendering
    {
        get => _useFancySkyRendering;
        set
        {
            _useFancySkyRendering = value;
            UpdatePreset();
        }
    }

    private bool _useFancySkyRendering;

    [DefaultValue(DefaultOptions.UseFancySkyColors)]
    public bool UseFancySkyColors
    {
        get => _useFancySkyColors;
        set
        {
            _useFancySkyColors = value;
            UpdatePreset();
        }
    }

    private bool _useFancySkyColors;

    [DefaultValue(DefaultOptions.UseSkyLightCloudShading)]
    public bool UseSkyLightCloudShading
    {
        get => _useSkyLightCloudShading;
        set
        {
            _useSkyLightCloudShading = value;
            UpdatePreset();
        }
    }

    private bool _useSkyLightCloudShading;

    [DefaultValue(DefaultOptions.UseSkyLightObjectShading)]
    public bool UseSkyLightObjectShading
    {
        get => _useSkyLightObjectShading;
        set
        {
            _useSkyLightObjectShading = value;
            UpdatePreset();
        }
    }

    private bool _useSkyLightObjectShading;

    [DefaultValue(DefaultOptions.UseSkyLightBackgroundShading)]
    public bool UseSkyLightBackgroundShading
    {
        get => _useSkyLightBackgroundShading;
        set
        {
            _useSkyLightBackgroundShading = value;
            UpdatePreset();
        }
    }

    private bool _useSkyLightBackgroundShading;

    [DefaultValue(DefaultOptions.UseSkyLightNormalsShading)]
    public bool UseSkyLightNormalsShading
    {
        get => _useSkyLightNormalsShading;
        set
        {
            _useSkyLightNormalsShading = value;
            UpdatePreset();
        }
    }

    private bool _useSkyLightNormalsShading;

    // Liquid Rendering

    [Header("LiquidRendering")]
    [DefaultValue(DefaultOptions.UseWaterReflections)]
    public bool UseWaterReflections
    {
        get => _useWaterReflections;
        set
        {
            _useWaterReflections = value;
            UpdatePreset();
        }
    }

    private bool _useWaterReflections;
}
