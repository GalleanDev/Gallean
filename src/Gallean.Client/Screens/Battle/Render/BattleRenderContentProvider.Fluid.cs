using Avalonia;
using Avalonia.Skia;
using SkiaSharp;

namespace Gallean.Client;

internal sealed partial class BattleRenderContentProvider
{
    private static class Fluid
    {
        private const int StillWidth = 288;
        private const int StillHeight = 120;
        private const int HazeEnvironmentWidth = 96;
        private const int HazeEnvironmentHeight = 40;
        private const float HazeEnvironmentBlur = 5.0f;

        public static IReadOnlyList<BattleFluidShaderProgram> BuildShaderPrograms(
            AssetSpriteKey.BattleBackground background,
            IReadOnlyList<BattleFluidConfiguration> configurations,
            IAssetProvider assets)
        {
            using AssetCache<Sprite>.Lease lease = assets.GetRequiredSprite(background);

            Sprite sprite = lease;
            AssetSpriteMetadata metadata = sprite.Metadata;
            SKRect scene = SKRect.Create(metadata.OffsetX, metadata.OffsetY, metadata.Width, metadata.Height);
            SKImage depth = GetLayer(sprite.Depth, background, AssetSpriteLayerType.Depth);
            List<BattleFluidShaderProgram> programs = [];

            foreach (BattleFluidConfiguration configuration in configurations)
            {
                BattleFluidShaderProgram program = new();

                using BattleFluidShaderProgram.Editor editor = program.Edit();

                editor.SetHeightField(BuildSceneShader(depth, scene, SKShaderTileMode.Clamp, SKShaderTileMode.Clamp));
                editor.SetGain((float)configuration.Gain);
                editor.SetExtinction((float)configuration.Extinction);
                editor.SetPowder((float)configuration.Powder);
                editor.SetPowderFloor((float)configuration.PowderFloor);
                editor.SetBodyRamp((float)configuration.BodyRamp);
                editor.SetPeakRamp((float)configuration.PeakRamp);
                editor.SetPeakOffset((float)configuration.PeakOffset);
                editor.SetDeepColor(configuration.DeepColor.ToSKColorF());
                editor.SetBodyColor(configuration.BodyColor.ToSKColorF());
                editor.SetPeakColor(configuration.PeakColor.ToSKColorF());
                editor.SetScatterColor(configuration.ScatterColor.ToSKColorF());

                programs.Add(program);
            }

            return programs;
        }

        public static IReadOnlyList<SKImage?> BuildThicknesses(
            AssetSpriteKey.BattleBackground background,
            IReadOnlyList<BattleFluidConfiguration> configurations,
            IAssetProvider assets)
        {
            List<SKImage?> thicknesses = [];

            for (int layer = 0; layer < configurations.Count; layer++)
            {
                AssetAnimationKey.BattleBackgroundOverlay overlayKey = new(background.Location, background.Variant, layer) { ModId = background.ModId };
                using AssetCache<Animation>.Lease? overlay = assets.GetOptionalAnimation(overlayKey);

                if (overlay is not null)
                {
                    thicknesses.Add(BuildThickness(overlay));
                }
                else
                {
                    thicknesses.Add(null);
                }
            }

            return thicknesses;
        }

        public static SKImage BuildStill(
            AssetSpriteKey.BattleBackground background,
            IReadOnlyList<BattleFluidConfiguration> configurations,
            IReadOnlyList<BattleFluidShaderProgram> programs,
            IReadOnlyList<SKImage?> thicknesses,
            IAssetProvider assets)
        {
            SKImageInfo info = new(StillWidth, StillHeight, SKColorType.RgbaF16, SKAlphaType.Premul);

            using SKSurface surface = SKSurface.Create(info);

            surface.Canvas.Clear(SKColors.Transparent);

            for (int layer = 0; layer < configurations.Count; layer++)
            {
                AssetAnimationKey.BattleBackgroundOverlay overlayKey = new(background.Location, background.Variant, layer) { ModId = background.ModId };
                using AssetCache<Animation>.Lease? overlay = assets.GetOptionalAnimation(overlayKey);
                SKImage? thickness = thicknesses[layer];

                if (overlay is not null && thickness is not null)
                {
                    DrawStill(surface.Canvas, programs[layer], overlay, thickness);
                }
            }

            return surface.Snapshot();
        }

        public static IReadOnlyList<BattleFluidHazeShaderProgram?> BuildHazeShaderPrograms(
            AssetSpriteKey.BattleBackground background,
            IReadOnlyList<BattleFluidConfiguration> configurations,
            IReadOnlyList<SKImage?> thicknesses,
            IAssetProvider assets)
        {
            List<BattleFluidHazeShaderProgram?> programs = [];

            using AssetCache<Sprite>.Lease lease = assets.GetRequiredSprite(background);

            Sprite sprite = lease;
            AssetSpriteMetadata metadata = sprite.Metadata;
            SKRect scene = SKRect.Create(metadata.OffsetX, metadata.OffsetY, metadata.Width, metadata.Height);
            SKImage depth = GetLayer(sprite.Depth, background, AssetSpriteLayerType.Depth);
            using SKImage environment = BuildHazeEnvironment(sprite.Image);
            Matrix sceneToGround = BattleRenderLayout.SceneToGroundTransform;

            for (int layer = 0; layer < configurations.Count; layer++)
            {
                BattleFluidConfiguration configuration = configurations[layer];
                BattleFluidHazeConfiguration? haze = configuration.Haze;
                AssetAnimationKey.BattleBackgroundOverlay overlayKey = new(background.Location, background.Variant, layer) { ModId = background.ModId };
                using AssetCache<Animation>.Lease? overlay = assets.GetOptionalAnimation(overlayKey);
                SKImage? thickness = thicknesses[layer];

                if (haze is not null && overlay is not null && thickness is not null)
                {
                    Animation animation = overlay;
                    AssetAnimationMetadata overlayMetadata = animation.Metadata;
                    SKRect overlayScene = SKRect.Create(overlayMetadata.OffsetX, overlayMetadata.OffsetY, overlayMetadata.Width, overlayMetadata.Height);
                    using SKImage envelope = BuildHazeEnvelope(thickness, overlayMetadata, haze.Reach);

                    BattleFluidHazeShaderProgram program = new();

                    using BattleFluidHazeShaderProgram.Editor editor = program.Edit();

                    editor.SetEnvelope(BuildSceneShader(envelope, overlayScene, SKShaderTileMode.Clamp, SKShaderTileMode.Clamp));
                    editor.SetHeightField(BuildSceneShader(depth, scene, SKShaderTileMode.Clamp, SKShaderTileMode.Clamp));
                    editor.SetEnvironment(BuildSceneShader(environment, scene, SKShaderTileMode.Clamp, SKShaderTileMode.Clamp));
                    editor.SetSceneToGround(new SKColorF(
                        (float)sceneToGround.M11,
                        (float)sceneToGround.M21,
                        (float)sceneToGround.M12,
                        (float)sceneToGround.M22));
                    editor.SetBattlefieldCenter(BattleRenderLayout.BattlefieldCenter.ToSKPoint());
                    editor.SetPerspectiveScalePerPixel((float)BattleRenderLayout.PerspectiveScalePerPixel);
                    editor.SetGain((float)configuration.Gain);
                    editor.SetExtinction((float)configuration.Extinction);
                    editor.SetVeil((float)haze.Veil);
                    editor.SetDensity((float)haze.Density);
                    editor.SetFeatureSize((float)haze.FeatureSize);
                    editor.SetWind(new SKPoint((float)haze.Wind.X, (float)haze.Wind.Y));
                    editor.SetDistanceGain((float)haze.DistanceGain);
                    editor.SetTint(haze.Color.ToSKColorF());

                    programs.Add(program);
                }
                else
                {
                    programs.Add(null);
                }
            }

            return programs;
        }

        private static void DrawStill(SKCanvas canvas, BattleFluidShaderProgram program, Animation animation, SKImage thickness)
        {
            AssetAnimationMetadata metadata = animation.Metadata;
            SKRect scene = SKRect.Create(metadata.OffsetX, metadata.OffsetY, metadata.Width, metadata.Height);

            using SKAutoCanvasRestore restore = new(canvas);

            canvas.Scale(StillWidth / (float)metadata.Width, StillHeight / (float)metadata.Height);
            canvas.Translate(-metadata.OffsetX, -metadata.OffsetY);

            using SKShader thicknessShader = BuildSceneShader(thickness, scene, SKShaderTileMode.Clamp, SKShaderTileMode.Clamp);
            using BattleFluidShaderProgram.Editor editor = program.Edit();

            editor.SetThickness(thicknessShader);

            using SKShader shader = editor.Build();
            using SKPaint paint = new() { Shader = shader };

            canvas.DrawRect(scene, paint);
        }

        private static SKImage BuildThickness(Animation animation)
        {
            int frameCount = animation.Metadata.FrameCount;
            SKImageInfo info = new(StillWidth, StillHeight, SKColorType.RgbaF16, SKAlphaType.Premul);
            SKRect bounds = SKRect.Create(StillWidth, StillHeight);

            using SKSurface surface = SKSurface.Create(info);
            using SKPaint paint = new() { BlendMode = SKBlendMode.Plus };

            paint.ColorF = new SKColorF(1, 1, 1, 1.0f / frameCount);
            surface.Canvas.Clear(SKColors.Transparent);

            for (int index = 0; index < frameCount; index++)
            {
                surface.Canvas.DrawImage(animation[index].Image, bounds, RenderSamplingOptions.Linear, paint);
            }

            return surface.Snapshot();
        }

        private static SKImage BuildHazeEnvironment(SKImage background)
        {
            SKImageInfo info = new(HazeEnvironmentWidth, HazeEnvironmentHeight, SKColorType.Rgba8888, SKAlphaType.Premul);
            SKRect bounds = SKRect.Create(HazeEnvironmentWidth, HazeEnvironmentHeight);

            using SKSurface reduceSurface = SKSurface.Create(info);
            reduceSurface.Canvas.DrawImage(background, bounds, new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));

            using SKImage reduceImage = reduceSurface.Snapshot();

            using SKSurface blurSurface = SKSurface.Create(info);
            using SKImageFilter blurFilter = SKImageFilter.CreateBlur(HazeEnvironmentBlur, HazeEnvironmentBlur, SKShaderTileMode.Clamp);
            using SKPaint blurPaint = new() { ImageFilter = blurFilter };
            blurSurface.Canvas.DrawImage(reduceImage, bounds, RenderSamplingOptions.Linear, blurPaint);

            return blurSurface.CreateRasterImage();
        }

        private static SKImage BuildHazeEnvelope(SKImage thickness, AssetAnimationMetadata metadata, double reach)
        {
            float blur = (float)(reach * thickness.Width / metadata.Width);
            SKImageInfo info = new(thickness.Width, thickness.Height, SKColorType.RgbaF16, SKAlphaType.Premul);
            SKRect bounds = SKRect.Create(thickness.Width, thickness.Height);

            using SKSurface surface = SKSurface.Create(info);
            using SKImageFilter blurFilter = SKImageFilter.CreateBlur(blur, blur, SKShaderTileMode.Clamp);
            using SKPaint paint = new() { ImageFilter = blurFilter };

            surface.Canvas.Clear(SKColors.Transparent);
            surface.Canvas.DrawImage(thickness, bounds, RenderSamplingOptions.Linear, paint);

            return surface.CreateRasterImage();
        }
    }
}
