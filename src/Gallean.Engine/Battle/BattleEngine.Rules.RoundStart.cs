using System.Collections.Immutable;

namespace Gallean.Engine;

internal partial class BattleEngine
{
    private sealed class RoundStartRule(IEngineContext context) : BattleEventRule(context)
    {
        public override EventRuleResult<BattleEvent> Visit(BattleRoundStartedEvent ev, BattleState state)
        {
            if (state.Outcome is not null)
            {
                return EventRuleResult<BattleEvent>.Empty;
            }

            List<BattleEvent> events = [];

            foreach (BattleUnitId unitId in state.GetAllUnitIds())
            {
                BattleUnit unit = state.GetUnit(unitId);

                if (unit.IsAlive)
                {
                    events.AddRange(RollModifierPicks(unitId, unit));
                }
            }

            if (events.Count > 0)
            {
                return EventRuleResult<BattleEvent>.Append([.. events]);
            }
            else
            {
                return EventRuleResult<BattleEvent>.Empty;
            }
        }

        private List<BattleEvent> RollModifierPicks(BattleUnitId unitId, BattleUnit unit)
        {
            UnitDefinition definition = Context.Definitions.GetUnit(unit.DefinitionId);
            ImmutableArray<UnitModifierEffects> effects = UnitModifierCalculator.GetEffects(
                unit.Modifiers,
                definition,
                unit.Level,
                unit.Hitpoints,
                Context.Definitions,
                Context.Globals);

            List<BattleEvent> events = [];

            foreach (UnitModifierEffects modifierEffects in effects)
            {
                if (!modifierEffects.PickModifierIds.IsEmpty)
                {
                    int index = Context.Random.Next(modifierEffects.PickModifierIds.Length);
                    UnitModifierDefinitionId modifierId = modifierEffects.PickModifierIds[index];

                    events.Add(new BattleUnitModifierAppliedEvent(unitId, UnitModifier.FromPick(modifierId)));
                }
            }

            return events;
        }
    }
}
