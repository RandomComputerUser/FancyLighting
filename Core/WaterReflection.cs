using System.Diagnostics;
using Microsoft.Xna.Framework.Graphics.PackedVector;
using ReLogic.Content;
using Terraria.GameContent.Liquid;
using Terraria.Graphics.Light;
using Terraria.ID;

namespace FancyLighting.Core;

public sealed class WaterReflection
{
    private const float FadeHeight = 10 * 16f;
    private const double NoiseWidth = 4.0 * 2.0 * 128;
    private const double NoiseHeight = 2.0 * 128;
    private const double TimeRate1 = 0.05;
    private const double TimeRate2 = 0.025;

    public bool IsDepthValid { get; private set; }

    private Rectangle _depthTileArea;
    private Texture2D _depthTexture;
    private Rgba64[] _depth;

    private readonly Texture2D _perlinNoise;

    private readonly FullscreenEffect _waterReflectionEffect;

    internal WaterReflection()
    {
        // the noise is linearly encoded
        _perlinNoise = ModContent
            .Request<Texture2D>(
                "FancyLighting/Effects/PerlinNoise",
                AssetRequestMode.ImmediateLoad
            )
            .Value;

        var effect = EffectLoader.Load("Water");
        _waterReflectionEffect = new(effect, "WaterReflection", EffectFeatures.HiDef);
    }

    internal void Unload()
    {
        IsDepthValid = false;
        _depthTexture?.Dispose();
        _depth = null;
    }

    internal void GenerateDepth(LiquidRenderer liquidRenderer)
    {
        IsDepthValid = false;

        if (liquidRenderer is null)
        {
            return;
        }

        _depthTileArea = LiquidRendererAccessors._drawArea(liquidRenderer);
        _depthTileArea.X -= 2;
        _depthTileArea.Y -= 3; // not sure why I have to subtract 3 instead of 2
        _depthTileArea.Width += 4;
        _depthTileArea.Height += 5;

        var liquidCache = LiquidRendererAccessors._cache(liquidRenderer);
        if (
            liquidCache.Length < _depthTileArea.Width * (_depthTileArea.Height - 1)
            || _depthTileArea.Width < 1
            || _depthTileArea.Height < 2
        )
        {
            return;
        }

        var width = _depthTileArea.Width;
        var height = _depthTileArea.Height;
        var xmin = _depthTileArea.Left;
        var xmax = _depthTileArea.Right;
        var ymin = _depthTileArea.Top;
        var ymax = _depthTileArea.Bottom - 1;

        var length = width * height;
        TextureUtils.MakeAtLeastSize(
            ref _depthTexture,
            height,
            width,
            SurfaceFormat.Rgba64,
            maxExtraPixels: 2
        );
        ArrayUtils.MakeAtLeastSize(ref _depth, length);

        var depthArray = _depth;

        var lightingEngine = LightingAccessors._activeEngine(null) as LightingEngine;
        var lightMap = lightingEngine is null
            ? null
            : LightingEngineAccessors._activeLightMap(lightingEngine);
        var lightMasks = lightMap is null ? null : LightMapAccessors._mask(lightMap);
        var lightMapArea = lightMap is null
            ? default
            : LightingEngineAccessors._activeProcessedArea(lightingEngine);

        var showInvisibleWalls = Main.ShouldShowInvisibleWalls();
        var surfaceLevel = (int)Main.worldSurface;

        // multithreading did not give me much of a gain here
        var i = 0;
        var j = 0;
        for (var x = xmin; x < xmax; ++x)
        {
            var canCheckColumnLighting =
                lightMasks is not null
                && x >= lightMapArea.Left
                && x < lightMapArea.Right;
            var k =
                (lightMapArea.Height * (x - lightMapArea.X)) + (ymin - lightMapArea.Y);

            var depth = 0;
            var waterFlag = (ushort)0;
            var ceilingHeight = (int)ushort.MaxValue;
            var requestedCeilingHeight = ceilingHeight;
            for (var y = ymin; y < ymax; ++y)
            {
                var isTileSolid =
                    canCheckColumnLighting
                    && y >= lightMapArea.Top
                    && y < lightMapArea.Bottom
                    && lightMasks[k] is LightMaskMode.Solid
                    && TileUtils.IsSolid(x, y);

                if (
                    requestedCeilingHeight != ceilingHeight
                    && !isTileSolid
                    && y <= surfaceLevel
                    && TileUtils.DoesWallLetLightThrough(x, y, showInvisibleWalls)
                )
                {
                    requestedCeilingHeight = ceilingHeight;
                }

                ref var liquid = ref liquidCache[j++];
                var liquidAmount = liquid.VisibleLiquidLevel;
                if (
                    liquidAmount > 0f
                    && liquid.HasVisibleLiquid
                    && liquid.VisibleType == LiquidID.Water
                )
                {
                    waterFlag = ushort.MaxValue;
                    var positiveDepth = depth > 256;

                    if (!positiveDepth && liquid.HasTopEdge && !liquid.IsSolid)
                    {
                        // Adapted from vanilla code
                        // From LiquidEdgeRenderer:
                        // int depthPush = Math.Min((256 - highLiquid) / 16, 12);

                        liquidAmount = Math.Max(255f / 256f * liquidAmount, 4f / 16f);
                        liquidAmount = MathF.Round(16f * liquidAmount);
                        depth = 16 * (int)liquidAmount;

                        ceilingHeight = requestedCeilingHeight;
                        ColorUtils.Assign(
                            ref depthArray[i],
                            depth,
                            ceilingHeight,
                            waterFlag
                        );
                        depth += 256;
                    }
                    else
                    {
                        if (!(positiveDepth || isTileSolid))
                        {
                            ceilingHeight = requestedCeilingHeight;
                        }

                        ColorUtils.Assign(
                            ref depthArray[i],
                            depth,
                            ceilingHeight,
                            waterFlag
                        );

                        if (positiveDepth)
                        {
                            depth += 256;
                        }
                        else
                        {
                            depth = 0;
                        }
                    }
                }
                else
                {
                    if (!isTileSolid)
                    {
                        ceilingHeight = requestedCeilingHeight;
                    }

                    ColorUtils.Assign(ref depthArray[i], depth, ceilingHeight, waterFlag);
                    depth = 0;
                    waterFlag = 0;
                }

                ceilingHeight += 256;
                requestedCeilingHeight = isTileSolid ? 0 : ceilingHeight;

                ++i;
                ++k;
            }

            ColorUtils.Assign(ref depthArray[i++], depth, ceilingHeight, waterFlag);
        }

        _depthTexture.SetData(
            0,
            new Rectangle(0, 0, height, width),
            depthArray,
            0,
            length
        );

        IsDepthValid = true;
    }

    private TexturePosition GetDepthTexturePosition() =>
        new(
            new(16f * _depthTileArea.X, (16f * _depthTileArea.Y) - 8f),
            new(0f, 16f * _depthTexture.Width),
            new(16f * _depthTexture.Height, 0f)
        );

    internal void RenderReflections(
        Texture2D src,
        RenderTarget2D dst,
        TexturePosition screenTexPos,
        float zoom,
        Texture2D waterTarget,
        Vector2 waterPosition
    )
    {
        screenTexPos.TextureToWorldTransform(out var screenToWorldTransform);

        var timestamp = (double)Stopwatch.GetTimestamp() / Stopwatch.Frequency;
        var phase1 = (float)(timestamp * TimeRate1 % 1.0);
        var phase2 = (float)(timestamp * TimeRate2 % 1.0);

        var depthTexPos = GetDepthTexturePosition();
        depthTexPos.WorldToTextureTransform(out var depthTransform);
        MatrixUtils.Multiply2x2Homogeneous(
            in screenToWorldTransform,
            in depthTransform,
            out depthTransform
        );
        depthTransform.M12 *= _depthTexture.Height;
        depthTransform.M22 *= _depthTexture.Height;
        depthTransform.M42 *= _depthTexture.Height;

        var waterTexPos = TexturePosition.GetTileTargetPosition(
            waterTarget,
            waterPosition
        );
        waterTexPos.WorldToTextureTransform(out var waterTransform);
        MatrixUtils.Multiply2x2Homogeneous(
            in screenToWorldTransform,
            in waterTransform,
            out waterTransform
        );

        var noiseTexPos = new TexturePosition(
            new(
                (float)(NoiseWidth * Math.Floor(Main.screenPosition.X / NoiseWidth)),
                (float)(NoiseHeight * Math.Floor(Main.screenPosition.Y / NoiseHeight))
            ),
            new((float)NoiseWidth, 0f),
            new(0f, (float)NoiseHeight)
        );
        noiseTexPos.WorldToTextureTransform(out var noiseTransform);
        MatrixUtils.Multiply2x2Homogeneous(
            in screenToWorldTransform,
            in noiseTransform,
            out noiseTransform
        );
        noiseTransform.M42 += phase2;

        var noisePixelSize = new Vector2(
            (float)((double)noiseTransform.M11 / src.Width),
            (float)((double)noiseTransform.M22 / src.Height)
        );
        var flipped = zoom < 0f;

        _waterReflectionEffect
            .SetParameter("DepthTransform", depthTransform)
            .SetParameter("WaterTransform", waterTransform)
            .SetParameter("NoiseTransform", noiseTransform)
            .SetParameter("InverseDepthTexHeight", 1f / _depthTexture.Height)
            .SetParameter("NoisePixelSize", Math.Abs(zoom) * noisePixelSize)
            .SetParameter("Phase", phase1)
            .SetParameter(
                "FadeBegin",
                (flipped ? src.Height - FadeHeight : FadeHeight) / src.Height
            )
            .SetParameter("FadeEnd", flipped ? 1f : 0f)
            .SetParameter("HeightMult", (float)(16.0 * zoom / src.Height))
            .SetParameter(
                "ReflectionStrength",
                Math.Max(PreferencesConfig.Instance.WaterReflectionMultiplier(), 0f)
            );

        MainGraphics.ResetSavedTextures();
        MainGraphics.SetTexture(8, _depthTexture, SamplerState.LinearClamp);
        MainGraphics.SetTexture(9, waterTarget, SamplerState.PointClamp);
        MainGraphics.SetTexture(10, _perlinNoise, SamplerState.LinearWrap);
        Blitter.Blit(
            src,
            dst,
            _waterReflectionEffect,
            samplerState: SamplerState.LinearClamp
        );
        MainGraphics.RestoreSavedTextures();
    }
}
