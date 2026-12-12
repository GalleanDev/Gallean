using System.Collections.Immutable;
using Gallean.Common;
using Gallean.Engine;

namespace Gallean.Client;

internal sealed record ScenarioEventPopupMessage(
    ImmutableArray<ScenarioTextSpan> Spans,
    string PortraitName,
    AssetSpriteKey? PortraitKey,
    bool IsPortraitLeft,
    AssetSoundKey Voice)
{
    public static ScenarioEventPopupMessage Create(
        IGameTextProvider texts,
        IGameDefinitionProvider definitions,
        ScenarioTextFormatter formatter,
        ScenarioId scenarioId,
        WorldScenarioMessage message)
    {
        string scenarioText = texts.GetScenarioText(message.TextId);
        ScenarioPopupText popupText = ScenarioPopupText.Parse(scenarioText);
        ImmutableArray<ScenarioTextSpan> speech = formatter.Format(popupText.Speech);
        ImmutableArray<ScenarioTextSpan> spans;

        if (popupText.Direction is not null)
        {
            spans = [new ScenarioTextSpan(popupText.Direction + "\n", ScenarioTextSpanType.Direction), .. speech];
        }
        else
        {
            spans = speech;
        }

        AssetSoundKey voice = new AssetSoundKey.ScenarioEventVoice(scenarioId, message.TextId) { ModId = definitions.ModId };

        if (message.PortraitId is not null)
        {
            string speakerName;

            if (popupText.Speaker is not null)
            {
                speakerName = popupText.Speaker;
            }
            else if (message.PortraitName is not null)
            {
                speakerName = texts.GetUnitName(message.PortraitName);
            }
            else
            {
                speakerName = ResolveUnitName(message.PortraitId.Value, definitions, texts);
            }

            return new ScenarioEventPopupMessage(spans, speakerName, new AssetSpriteKey.UnitEventPortrait(message.PortraitId.Value) { ModId = definitions.ModId }, message.IsPortraitLeft, voice);
        }
        else
        {
            return new ScenarioEventPopupMessage(spans, popupText.Speaker ?? string.Empty, PortraitKey: null, message.IsPortraitLeft, voice);
        }
    }

    public bool Equals(ScenarioEventPopupMessage? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return Spans.SequenceEqual(other.Spans) &&
               PortraitName == other.PortraitName &&
               PortraitKey == other.PortraitKey &&
               IsPortraitLeft == other.IsPortraitLeft &&
               Voice == other.Voice;
    }

    public override int GetHashCode()
    {
        HashCode hash = new();

        hash.AddSequence(Spans);
        hash.Add(PortraitName);
        hash.Add(PortraitKey);
        hash.Add(IsPortraitLeft);
        hash.Add(Voice);

        return hash.ToHashCode();
    }

    private static string ResolveUnitName(
        ScenarioEventPortraitId portraitId,
        IGameDefinitionProvider definitions,
        IGameTextProvider texts)
    {
        UnitDefinition? definition = definitions.TryGetUnit(new UnitDefinitionId(portraitId.Value));

        if (definition is null)
        {
            return string.Empty;
        }

        return texts.GetGlobalText(definition.NameTextId).Text;
    }
}
