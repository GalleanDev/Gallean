using System.Collections.Immutable;

namespace Gallean.Client;

internal sealed class AssetPackFeaturesPromptViewModel(ImmutableArray<AssetPackFeatureType> missingFeatures) : AbstractScreenViewModel
{
    public ImmutableArray<string> MissingFeatures { get; } = FormatFeatures(missingFeatures);

    public Uri GetPackUri { get; } = new("https://gallean.org/go/5");

    protected override bool TryClose()
    {
        CloseSelf();

        return true;
    }

    private static ImmutableArray<string> FormatFeatures(ImmutableArray<AssetPackFeatureType> types)
    {
        ImmutableArray<string>.Builder features = ImmutableArray.CreateBuilder<string>(types.Length);

        foreach (AssetPackFeatureType type in types)
        {
            features.Add(FormatFeature(type));
        }

        return features.MoveToImmutable();
    }

    private static string FormatFeature(AssetPackFeatureType type)
    {
        return type switch
        {
            AssetPackFeatureType.CapitalBackgrounds => Tr("New capital backgrounds"),
            AssetPackFeatureType.CapitalMusic => Tr("New capital music"),
            AssetPackFeatureType.BattleMusic => Tr("New battle music"),
            AssetPackFeatureType.BriefingVideos => Tr("Campaign briefing videos"),
            AssetPackFeatureType.VictoryVideos => Tr("Campaign ending videos"),
            AssetPackFeatureType.VoiceOver => Tr("Full campaign voice-over")
        };
    }
}
