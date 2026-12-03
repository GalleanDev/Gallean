using Avalonia;
using Avalonia.Skia;
using SkiaSharp;

namespace Gallean.Client;

internal sealed partial class BattleRenderContentProvider
{
    private static class Snow
    {
        public static BattleSnowShaderProgram BuildShaderProgram(
            AssetSpriteKey.BattleBackground background,
            BattleSnowConfiguration? configuration,
            IAssetProvider assets)
        {
            using AssetCache<Sprite>.Lease lease = assets.GetRequiredSprite(background);

            Sprite sprite = lease;
            AssetSpriteMetadata metadata = sprite.Metadata;
            SKRect scene = SKRect.Create(metadata.OffsetX, metadata.OffsetY, metadata.Width, metadata.Height);
            SKImage normal = GetLayer(sprite.Normal, background, AssetSpriteLayerType.Normal);
            SKImage depth = GetLayer(sprite.Depth, background, AssetSpriteLayerType.Depth);
            Matrix sceneToGround = BattleRenderLayout.SceneToGroundTransform;

            BattleSnowShaderProgram program = new();

            using BattleSnowShaderProgram.Editor editor = program.Edit();

            editor.SetNormals(BuildSceneShader(normal, scene, SKShaderTileMode.Clamp, SKShaderTileMode.Clamp));
            editor.SetHeightField(BuildSceneShader(depth, scene, SKShaderTileMode.Clamp, SKShaderTileMode.Clamp));
            editor.SetGroundNormal(BattleRenderLayout.GroundNormal.ToSKPoint3());
            editor.SetSceneToGround(new SKColorF(
                (float)sceneToGround.M11,
                (float)sceneToGround.M21,
                (float)sceneToGround.M12,
                (float)sceneToGround.M22));
            editor.SetGroundOffset(new SKPoint((float)sceneToGround.M31, (float)sceneToGround.M32));

            if (configuration is not null)
            {
                editor.SetFlakeSpacing(new SKPoint((float)configuration.FlakeSpacing.X, (float)configuration.FlakeSpacing.Y));
                editor.SetFlakeFall((float)configuration.FlakeFall);
                editor.SetFlakeRadius((float)configuration.FlakeRadius);
                editor.SetFlakeStretch((float)configuration.FlakeStretch);
                editor.SetFlakeChance((float)configuration.FlakeChance);
                editor.SetFlakeOpacity((float)configuration.FlakeOpacity);
                editor.SetWindSpeed((float)configuration.WindSpeed);
                editor.SetWindSpread((float)configuration.WindSpread);
                editor.SetGust((float)configuration.Gust);
                editor.SetGustRate((float)configuration.GustRate);
                editor.SetTurbulence((float)configuration.Turbulence);
                editor.SetTurbulenceRate((float)configuration.TurbulenceRate);
                editor.SetDepthSpread((float)configuration.DepthSpread);
                editor.SetDepthFade((float)configuration.DepthFade);
                editor.SetDriftSpacing((float)configuration.DriftSpacing);
                editor.SetDriftStretch((float)configuration.DriftStretch);
                editor.SetDriftSpeed((float)configuration.DriftSpeed);
                editor.SetDriftCoverage((float)configuration.DriftCoverage);
                editor.SetGroundFacing((float)configuration.GroundFacing);
                editor.SetHaze((float)configuration.Haze);
            }

            return program;
        }
    }
}
