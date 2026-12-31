using System.Runtime.CompilerServices;
using Terraria.GameContent.Liquid;

namespace FancyLighting.Utils.Accessors;

public static class LiquidRendererAccessors
{
    [UnsafeAccessor(UnsafeAccessorKind.Field, Name = "_cache")]
    public static extern ref LiquidRenderer.LiquidCache[] _cache(LiquidRenderer obj);

    [UnsafeAccessor(UnsafeAccessorKind.Field, Name = "_drawArea")]
    public static extern ref Rectangle _drawArea(LiquidRenderer obj);
}
