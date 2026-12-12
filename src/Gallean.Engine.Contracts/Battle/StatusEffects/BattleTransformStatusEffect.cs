namespace Gallean.Engine.Contracts;

public sealed record BattleTransformStatusEffect(
    BattleTransformType Type,
    UnitDefinitionId RestoreDefinitionId,
    int RestoreLevel,
    int? RemainingTurns) : BattleAbstractStatusEffect;
