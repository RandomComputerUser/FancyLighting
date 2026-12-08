namespace FancyLighting.ModCompatibility;

internal static class WorldGenPreviewerCompatibility
{
    internal static bool _useFixes = false;

    internal static void Load()
    {
        if (!ModLoader.HasMod("WorldGenPreviewer"))
        {
            return;
        }

        _useFixes = true;
    }
}
