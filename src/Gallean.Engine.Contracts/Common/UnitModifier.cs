using System.Text.Json.Serialization;

namespace Gallean.Engine.Contracts;

public sealed record UnitModifier(UnitModifierDefinitionId DefinitionId, int? RemainingTurns)
{
    [JsonRequired]
    public UnitModifierSource Source { get; init; } = UnitModifierSource.Unit;

    public WorldPlayerId? CasterId { get; init; }

    public int? Multiplier { get; init; }

    public static UnitModifier Permanent(UnitModifierDefinitionId definitionId)
    {
        return new UnitModifier(definitionId, RemainingTurns: null);
    }

    public static UnitModifier Native(UnitModifierDefinitionId definitionId)
    {
        return new UnitModifier(definitionId, RemainingTurns: null) { Source = UnitModifierSource.Native };
    }

    public static UnitModifier FromEquipment(UnitModifierDefinitionId definitionId)
    {
        return new UnitModifier(definitionId, RemainingTurns: null) { Source = UnitModifierSource.Equipment };
    }

    public static UnitModifier FromScenario(UnitModifierDefinitionId definitionId)
    {
        return new UnitModifier(definitionId, RemainingTurns: null) { Source = UnitModifierSource.Scenario };
    }

    public static UnitModifier FromFortification(UnitModifierDefinitionId definitionId)
    {
        return new UnitModifier(definitionId, RemainingTurns: null) { Source = UnitModifierSource.Fortification };
    }

    public static UnitModifier FromPotion(UnitModifierDefinitionId definitionId, int remainingTurns)
    {
        return new UnitModifier(definitionId, remainingTurns) { Source = UnitModifierSource.Potion };
    }

    public static UnitModifier FromAttack(UnitModifierDefinitionId definitionId)
    {
        return new UnitModifier(definitionId, RemainingTurns: null) { Source = UnitModifierSource.Attack };
    }

    public static UnitModifier FromGroup(UnitModifierDefinitionId definitionId)
    {
        return new UnitModifier(definitionId, RemainingTurns: null) { Source = UnitModifierSource.Group };
    }

    public static UnitModifier FromWorld(UnitModifierDefinitionId definitionId)
    {
        return new UnitModifier(definitionId, RemainingTurns: null) { Source = UnitModifierSource.World };
    }

    public static UnitModifier FromChance(UnitModifierDefinitionId definitionId)
    {
        return new UnitModifier(definitionId, RemainingTurns: null) { Source = UnitModifierSource.Chance };
    }

    public static UnitModifier FromPick(UnitModifierDefinitionId definitionId)
    {
        return new UnitModifier(definitionId, RemainingTurns: null) { Source = UnitModifierSource.Pick };
    }

    public static UnitModifier FromSpell(UnitModifierDefinitionId definitionId, int remainingTurns, WorldPlayerId? casterId)
    {
        return new UnitModifier(definitionId, remainingTurns) { Source = UnitModifierSource.Spell, CasterId = casterId };
    }

    public static UnitModifier FromWeakenSpell(UnitModifierDefinitionId definitionId, int remainingTurns, WorldPlayerId? casterId)
    {
        return new UnitModifier(definitionId, remainingTurns) { Source = UnitModifierSource.WeakenSpell, CasterId = casterId };
    }
}
