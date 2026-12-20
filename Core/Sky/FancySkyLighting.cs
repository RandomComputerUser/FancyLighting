using Terraria.Graphics.Light;

namespace FancyLighting.Core.Sky;

public static class FancySkyLighting
{
    internal static Rectangle _lightMapArea;
    internal static float[] _skyLightLuma;

    private static float _baseSkyLightLuma;
    private static float _lumaScaleFactor;

    /// <summary>
    /// Modify the strength of Fancy Sky Light Shading.
    /// </summary>
    /// <param name="weatherMultiplier">The shading strength multiplier due to the weather.</param>
    public delegate void FancySkyLightShadingStrengthModifier(
        ref float weatherMultiplier
    );

    /// <summary>
    /// This event is invoked when the strength of Fancy Sky Light Shading is calculated.
    /// </summary>
    /// <remarks>
    /// This event is invoked both while on the main menu and while in a world.
    /// This event may not be invoked at times during dawn and dusk.
    /// This event is invoked after the shading strength is modified due to vanilla weather such as rain.
    /// </remarks>
    public static event FancySkyLightShadingStrengthModifier ModifyFancySkyLightShadingStrength;

    internal static void Unload()
    {
        ModifyFancySkyLightShadingStrength = null;

        _skyLightLuma = null;
    }

    internal static void SetLightMapArea(Rectangle area)
    {
        _lightMapArea = area;
        var length = area.Width * area.Height;
        ArrayUtils.MakeAtLeastSize(ref _skyLightLuma, length);

        _baseSkyLightLuma = ColorUtils.Luma(Main.tileColor.ToVector3());
        _lumaScaleFactor = _baseSkyLightLuma > 0f ? 1f / _baseSkyLightLuma : 1f;
    }

    internal static void SetSkyLightLuma(int x, int y, float luma)
    {
        var row = y - _lightMapArea.Y;
        var col = x - _lightMapArea.X;

        if (
            row < 0
            || row >= _lightMapArea.Height
            || col < 0
            || col >= _lightMapArea.Width
        )
        {
            return;
        }

        var index = (_lightMapArea.Height * col) + row;
        _skyLightLuma[index] = _lumaScaleFactor * luma;
    }

    public static (
        double angle,
        double mult,
        double amountVisible
    ) CalculateSkyLightAngleAndMultiplier(double hour)
    {
        hour = MathUtils.EuclideanRemainder(hour, 24.0);

        var diffFromNoon = hour - 12.0;
        var diffFromMidnight = hour < 12.0 ? hour : hour - 24.0;

        const double SunsetOffset = 7.25;
        const double MoonsetOffset = 4.5;

        double progress;
        double amountVisible;
        if (Math.Abs(diffFromNoon) < SunsetOffset)
        {
            // sun is out
            progress = (diffFromNoon + SunsetOffset) / (2.0 * SunsetOffset);
            amountVisible = (SunsetOffset - Math.Abs(diffFromNoon)) / (24.0 / 60.0);
        }
        else if (Math.Abs(diffFromMidnight) < MoonsetOffset)
        {
            // moon is out
            progress = (diffFromMidnight + MoonsetOffset) / (2.0 * MoonsetOffset);
            amountVisible = (MoonsetOffset - Math.Abs(diffFromMidnight)) / (13.5 / 60.0);
        }
        else
        {
            return (angle: 0.0, mult: 0.0, amountVisible: 0.0);
        }

        var airDecayMult = (double)0.91f;
        if (!Main.gameMenu)
        {
            var activeEngine = LightingAccessors._activeEngine(null);
            if (activeEngine is LightingEngine lightingEngine)
            {
                var lightMap = LightingEngineAccessors._activeLightMap(lightingEngine);
                if (lightMap is not null)
                {
                    airDecayMult = lightMap.LightDecayThroughAir;
                }
            }
        }

        var baseMult = -Math.Log(airDecayMult) * Lighting.GlobalBrightness;
        if (_baseSkyLightLuma > 0f)
        {
            baseMult *= _baseSkyLightLuma;
        }

        if (LightingConfig.Instance.HiDefFeaturesEnabled())
        {
            baseMult *= PostProcessing.HiDefBackgroundBrightnessMult;
        }

        var angle = Math.PI * progress;
        amountVisible = MathUtils.Smoothstep(0.0, 1.0, amountVisible);

        var weatherMultiplier = Main.gameMenu
            ? 1f
            : CalculateSkyLightShadingMultiplierDueToWeather();
        ModifyFancySkyLightShadingStrength?.Invoke(ref weatherMultiplier);
        amountVisible *= Math.Clamp(weatherMultiplier, 0f, 1f);

        var mult = baseMult * amountVisible;
        return (angle, mult, amountVisible);
    }

    public static float CalculateSkyLightShadingMultiplierDueToWeather() =>
        (Main.IsItRaining ? 1f - Math.Clamp(Main.atmo * Main.maxRaining, 0f, 1f) : 1f)
        * (1f - Math.Clamp(Main.GraveyardVisualIntensity, 0f, 1f));
}
