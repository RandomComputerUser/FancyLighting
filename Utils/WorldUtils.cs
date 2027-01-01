namespace FancyLighting.Utils;

internal class WorldUtils
{
    public static bool OnSurface() =>
        MainGraphics.ScreenPosition.Y < 16.0 * Main.worldSurface;

    // This code is adapted from vanilla Main.DrawUnderworldBackground()
    public static bool InUnderworld() =>
        MainGraphics.ScreenPosition.Y + MainGraphics.ScreenHeight
        >= (Main.maxTilesY - 220) * 16f;

    // This code is adapted from vanilla Main.DrawBackground()
    public static float CaveBackgroundBrightnessMult() =>
        MathUtils.Lerp(
            Lighting.GlobalBrightness,
            1f,
            Math.Clamp(
                (Main.screenPosition.Y - ((float)Main.worldSurface * 16f)) / 300f,
                0f,
                1f
            )
        ) / Lighting.GlobalBrightness;
}
