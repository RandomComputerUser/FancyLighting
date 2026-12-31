using System.Runtime.CompilerServices;
using Terraria.Graphics;

namespace FancyLighting.Utils.Accessors;

public static class SpriteViewMatrixAccessors
{
    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "Rebuild")]
    public static extern void Rebuild(SpriteViewMatrix obj);
}
