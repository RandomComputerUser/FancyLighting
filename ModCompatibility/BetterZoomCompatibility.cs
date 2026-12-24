namespace FancyLighting.ModCompatibility;

internal static class BetterZoomCompatibility
{
    internal static bool _useFixes;

    internal static void Load()
    {
        if (!ModLoader.HasMod("BetterZoom"))
        {
            return;
        }

        _useFixes = true;
    }
}
