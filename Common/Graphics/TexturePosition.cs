using Terraria.Graphics;

namespace FancyLighting.Common.Graphics;

internal record struct TexturePosition(
    Vector2 TopLeftWorldCoords,
    Vector2 LeftToRightLength,
    Vector2 TopToBottomLength
)
{
    public static TexturePosition GetScreenPosition(Texture2D screenTarget) =>
        GetScreenPosition(screenTarget, Main.GameViewMatrix, Main.screenPosition);

    public static TexturePosition GetScreenPosition(
        Texture2D screenTarget,
        SpriteViewMatrix gameViewMatrix,
        Vector2 screenPosition
    )
    {
        var viewport = Main.graphics.GraphicsDevice.Viewport;
        var overrideViewport =
            screenTarget.Width != viewport.Width
            || screenTarget.Height != viewport.Height;
        if (overrideViewport)
        {
            viewport = new Viewport(0, 0, screenTarget.Width, screenTarget.Height);
            gameViewMatrix.SetViewportOverride(viewport);
        }
        else
        {
            gameViewMatrix.ClearViewportOverride();
        }

        SpriteViewMatrixAccessors.Rebuild(gameViewMatrix);
        var transform = gameViewMatrix.TransformationMatrix;

        if (overrideViewport)
        {
            gameViewMatrix.ClearViewportOverride();
            SpriteViewMatrixAccessors.Rebuild(gameViewMatrix);
        }

        MatrixUtils.Invert2x2Homogeneous(ref transform);
        return new(
            new Vector2(transform.M41, transform.M42) + screenPosition,
            screenTarget.Width * new Vector2(transform.M11, transform.M12),
            screenTarget.Height * new Vector2(transform.M21, transform.M22)
        );
    }

    public static TexturePosition GetTileTargetPosition(Texture2D tileTarget) =>
        new(
            Main.screenPosition - new Vector2(Main.offScreenRange),
            new Vector2(tileTarget.Width, 0f),
            new Vector2(0f, tileTarget.Height)
        );

    public static TexturePosition GetTileTargetPosition(
        Texture2D tileTarget,
        Vector2 tilesPosition
    ) =>
        new(
            tilesPosition,
            new Vector2(tileTarget.Width, 0f),
            new Vector2(0f, tileTarget.Height)
        );

    public static TexturePosition FromTextureTileCoords(
        Texture2D texture,
        int topLeftTileX,
        int topLeftTileY,
        float pixelSizeInTiles = 1f,
        bool swapAxes = false
    )
    {
        var topLeft = 16f * new Vector2(topLeftTileX, topLeftTileY);
        var scale = 16f * pixelSizeInTiles;

        Vector2 leftToRight;
        Vector2 topToBottom;
        if (swapAxes)
        {
            leftToRight = scale * new Vector2(0f, texture.Width);
            topToBottom = scale * new Vector2(texture.Height, 0f);
        }
        else
        {
            leftToRight = scale * new Vector2(texture.Width, 0f);
            topToBottom = scale * new Vector2(0f, texture.Height);
        }

        return new(topLeft, leftToRight, topToBottom);
    }

    public void WorldToTextureTransform(out Matrix transform)
    {
        TextureToWorldTransform(out transform);
        MatrixUtils.Invert2x2Homogeneous(ref transform);
    }

    public void TextureToWorldTransform(out Matrix transform)
    {
        transform = default;

        transform.M11 = LeftToRightLength.X;
        transform.M12 = LeftToRightLength.Y;

        transform.M21 = TopToBottomLength.X;
        transform.M22 = TopToBottomLength.Y;

        transform.M33 = 1f;

        transform.M41 = TopLeftWorldCoords.X;
        transform.M42 = TopLeftWorldCoords.Y;
        transform.M44 = 1f;
    }

    public void WorldToVertexTransform(out Matrix transform)
    {
        VertexToWorldTransform(out transform);
        MatrixUtils.Invert2x2Homogeneous(ref transform);
    }

    public void VertexToWorldTransform(out Matrix transform)
    {
        transform = default;

        transform.M11 = 0.5f * LeftToRightLength.X;
        transform.M12 = 0.5f * LeftToRightLength.Y;

        transform.M21 = -0.5f * TopToBottomLength.X;
        transform.M22 = -0.5f * TopToBottomLength.Y;

        transform.M33 = 1f;

        transform.M41 =
            TopLeftWorldCoords.X + (0.5f * (LeftToRightLength.X + TopToBottomLength.X));
        transform.M42 =
            TopLeftWorldCoords.Y + (0.5f * (LeftToRightLength.Y + TopToBottomLength.Y));
        transform.M44 = 1f;
    }
}
