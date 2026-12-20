using System.Reflection;

namespace FancyLighting.ModCompatibility;

internal static class BetterZoomCompatibility
{
    internal static bool _useFixes = false;

    internal static void Load()
    {
        if (!ModLoader.HasMod("BetterZoom"))
        {
            return;
        }

        _useFixes = true;
    }
}
