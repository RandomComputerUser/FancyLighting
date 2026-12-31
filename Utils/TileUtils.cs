using System.Runtime.CompilerServices;
using Terraria.ID;

namespace FancyLighting.Utils;

internal static class TileUtils
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsSolid(int x, int y)
    {
        if (x < 0 || y < 0 || x >= Main.tile.Width || y >= Main.tile.Height)
        {
            return false;
        }

        var tile = Main.tile[x, y];
        if (!tile.HasTile)
        {
            return false;
        }

        var tileType = tile.TileType;
        return Main.tileSolid[tileType];
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool DoesWallLetLightThrough(int x, int y, bool showInvisibleWalls)
    {
        // this code is adapted from vanilla TileLightScanner.ApplySurfaceLight()

        if (x < 0 || y < 0 || x >= Main.tile.Width || y >= Main.tile.Height)
        {
            return true;
        }

        var tile = Main.tile[x, y];
        var wall = tile.WallType;
        return Main.wallLight[wall]
            || wall is WallID.Cloud or WallID.SnowFall
            || (tile.IsWallInvisible && !showInvisibleWalls);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool HasWater(int x, int y)
    {
        if (x < 0 || y < 0 || x >= Main.tile.Width || y >= Main.tile.Height)
        {
            return true;
        }

        var tile = Main.tile[x, y];
        return tile is { LiquidAmount: > 0, LiquidType: LiquidID.Water };
    }
}
