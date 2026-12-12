namespace Gallean.Engine;

internal partial class BattleEngine
{
    BattleState IBattleEventVisitor<BattleState, BattleState>.Visit(BattleUnitTransformAppliedEvent ev, BattleState state)
    {
        state = BattleTransformationCalculator.Transform(
            state,
            Context,
            ev.TargetId,
            ev.Type,
            ev.DefinitionId,
            ev.Level,
            ev.HitpointsAfter,
            ev.RemainingTurns);

        return UnitGroupModifierCalculator.UpdateUnitModifiers(state, Context.Definitions);
    }
}
