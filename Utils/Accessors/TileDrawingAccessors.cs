using System.Runtime.CompilerServices;
using Terraria.GameContent.Drawing;

namespace FancyLighting.Utils.Accessors;

internal static class TileDrawingAccessors
{
    [UnsafeAccessor(UnsafeAccessorKind.Field, Name = "_highQualityLightingRequirement")]
    public static extern ref Color _highQualityLightingRequirement(TileDrawing obj);

    [UnsafeAccessor(UnsafeAccessorKind.Field, Name = "_mediumQualityLightingRequirement")]
    public static extern ref Color _mediumQualityLightingRequirement(TileDrawing obj);
}
