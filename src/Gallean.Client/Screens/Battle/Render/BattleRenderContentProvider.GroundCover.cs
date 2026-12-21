using SkiaSharp;

namespace Gallean.Client;

internal sealed partial class BattleRenderContentProvider
{
    private static class GroundCover
    {
        public static BattleGroundCoverShaderProgram BuildShaderProgram(AssetSpriteKey.BattleBackground background, IAssetProvider assets)
        {
            using AssetCache<Sprite>.Lease lease = assets.GetRequiredSprite(background);

            Sprite sprite = lease;
            AssetSpriteMetadata metadata = sprite.Metadata;
            SKRect scene = SKRect.Create(metadata.OffsetX, metadata.OffsetY, metadata.Width, metadata.Height);
            SKImage normal = GetLayer(sprite.Normal, background, AssetSpriteLayerType.Normal);

            BattleGroundCoverShaderProgram program = new();

            using BattleGroundCoverShaderProgram.Editor editor = program.Edit();

            editor.SetBackground(BuildSceneShader(sprite.Image, scene, SKShaderTileMode.Mirror, SKShaderTileMode.Clamp));
            editor.SetNormals(BuildSceneShader(normal, scene, SKShaderTileMode.Clamp, SKShaderTileMode.Clamp));
            editor.SetGroundNormal(BattleRenderLayout.GroundNormal.ToSKPoint3());

            return program;
        }
    }
}
