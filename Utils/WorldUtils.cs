namespace FancyLighting.Utils;

internal class WorldUtils
{
    public static bool OnSurface() =>
        MainGraphics.ScreenPosition.Y < 16.0 * Main.worldSurface;

    // This code is adapted from vanilla (Main.DrawUnderworldBackground())
    public static bool InUnderworld() =>
        MainGraphics.ScreenPosition.Y + MainGraphics.ScreenHeight
        >= (Main.maxTilesY - 220) * 16f;
}
