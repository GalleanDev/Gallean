using SkiaSharp;

namespace Gallean.Client;

internal sealed partial class BattleRenderContentProvider
{
    private IAssetProvider? previousAssets;
    private int imageRevision;
    private Scene? scene;

    public BattleRenderContent Get(BattleRenderState state, IAssetProvider assets)
    {
        int revision = assets.ImageRevision;
        if (scene is null || !ReferenceEquals(assets, previousAssets) || revision != imageRevision)
        {
            // The component caches are keyed by background, so a provider or
            // pixel scale change must also invalidate all those components.
            scene = new Scene();
            previousAssets = assets;
            imageRevision = revision;
        }

        return scene.Get(state, assets);
    }

    private sealed class Scene
    {
        private readonly Part<BattleRenderState, AssetSpriteKey.BattleBackground, BattleGround> groundPart = new(static state => state.Background);
        private readonly Part<BattleRenderState, AssetSpriteKey.BattleBackground, BattleUnitShaderProgram> unitShaderPart = new(static state => state.Background);
        private readonly Part<BattleRenderState, AssetSpriteKey.BattleBackground, BattleBackgroundShaderProgram> backgroundShaderPart = new(static state => state.Background);
        private readonly Part<BattleRenderState, AssetSpriteKey.BattleBackground, IReadOnlyList<BattleFluidShaderProgram>> fluidShaderPart = new(static state => state.Background);
        private readonly Part<BattleRenderState, AssetSpriteKey.BattleBackground, BattleRainShaderProgram> rainShaderPart = new(static state => state.Background);
        private readonly Part<BattleRenderState, (AssetSpriteKey.BattleBackground, BattleSnowConfiguration?), BattleSnowShaderProgram> snowShaderPart = new(static state => (state.Background, state.SnowConfiguration));
        private readonly Part<BattleRenderState, AssetSpriteKey.BattleBackground, SKImage> fluidStillPart = new(static state => state.Background);
        private readonly Part<BattleRenderState, (AssetSpriteKey.BattleBackground, BattleLightConfiguration), BattleShadowShaderProgram> shadowShaderPart = new(static state => (state.Background, state.LightConfiguration));
        private readonly ColorTableShaderProgram colorTableShaderProgram = new();
        private readonly BattleFluidCoverShaderProgram fluidCoverShaderProgram = new();
        private readonly BattleWorldTransitionShaderProgram transitionShaderProgram = new();
        private readonly BattleSideSwitchShaderProgram sideSwitchShaderProgram = new();

        private BattleRenderState? previousState;
        private BattleRenderContent? previousContent;

        public BattleRenderContent Get(BattleRenderState state, IAssetProvider assets)
        {
            if (previousContent is not null && ReferenceEquals(previousState, state))
            {
                return previousContent;
            }

            BattleRenderContent content = Build(state, assets);
            previousState = state;
            previousContent = content;
            return content;
        }

        private BattleRenderContent Build(BattleRenderState state, IAssetProvider assets)
        {
            BattleGround ground = groundPart.Resolve(state, current => Ground.Build(current.Background, assets));
            BattleBackgroundShaderProgram backgroundShaderProgram = backgroundShaderPart.Resolve(state, current => Background.BuildShaderProgram(current.Background, assets));
            IReadOnlyList<BattleFluidShaderProgram> fluidShaderPrograms = fluidShaderPart.Resolve(state, current => Fluid.BuildShaderPrograms(current.Background, current.FluidConfigurations, assets));
            SKImage fluidStill = fluidStillPart.Resolve(state, current => Fluid.BuildStill(current.Background, current.FluidConfigurations, fluidShaderPrograms, assets));
            BattleUnitShaderProgram unitShaderProgram = unitShaderPart.Resolve(state, current => Unit.BuildShaderProgram(current.Background, fluidStill, assets));
            BattleRainShaderProgram rainShaderProgram = rainShaderPart.Resolve(state, current => Rain.BuildShaderProgram(current.Background, current.RainConfiguration, assets));
            BattleSnowShaderProgram snowShaderProgram = snowShaderPart.Resolve(state, current => Snow.BuildShaderProgram(current.Background, current.SnowConfiguration, assets));

            BattleShadowShaderProgram shadowShaderProgram = shadowShaderPart.Resolve(state, current => Shadow.BuildShaderProgram(current.LightConfiguration, ground));
            double shadowStrength = Shadow.GetStrength(state.LightConfiguration, ground);

            return new BattleRenderContent(ground, unitShaderProgram, colorTableShaderProgram, backgroundShaderProgram, fluidShaderPrograms, fluidCoverShaderProgram, rainShaderProgram, snowShaderProgram, shadowShaderProgram, transitionShaderProgram, sideSwitchShaderProgram, shadowStrength);
        }
    }

    private static SKShader BuildSceneShader(SKImage image, SKRect scene, SKShaderTileMode tileX, SKShaderTileMode tileY)
    {
        SKMatrix imageToScene = SKMatrix.CreateScaleTranslation(
            scene.Width / image.Width,
            scene.Height / image.Height,
            scene.Left,
            scene.Top);

        return image.ToShader(tileX, tileY, RenderSamplingOptions.Linear, imageToScene);
    }

    private static SKImage GetLayer(SKImage? layer, AssetSpriteKey.BattleBackground background, AssetSpriteLayerType type)
    {
        if (layer is null)
        {
            throw new InvalidOperationException($"The background '{background.CanonicalId}' has no layer '{type}'.");
        }

        return layer;
    }
}
