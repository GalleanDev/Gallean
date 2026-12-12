namespace Gallean.Engine;

internal partial class BattleEngine
{
    BattleState IBattleEventVisitor<BattleState, BattleState>.Visit(BattleUnitTransformRestoredEvent ev, BattleState state)
    {
        state = BattleTransformationCalculator.Restore(state, Context, ev.UnitId);

        return UnitGroupModifierCalculator.UpdateUnitModifiers(state, Context.Definitions);
    }
}
