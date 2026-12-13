using System.Collections.Immutable;

namespace Gallean.Engine;

internal partial class BattleEngine
{
    private sealed class TurnStartRule(IEngineContext context) : BattleEventRule(context)
    {
        private const int PercentMax = 100;

        public override EventRuleResult<BattleEvent> Visit(BattleUnitTurnStartedEvent ev, BattleState state)
        {
            if (state.Outcome is not null)
            {
                return EventRuleResult<BattleEvent>.Empty;
            }

            List<BattleEvent> events = [];

            BattleUnit unit = state.GetUnit(ev.UnitId);

            bool expiresModifiers = ev.Turn.Type switch
            {
                BattleUnitTurnType.Normal => true,
                BattleUnitTurnType.SecondAttack => false,
                BattleUnitTurnType.GrantedAttack => false,
                BattleUnitTurnType.Resumed => false,
                BattleUnitTurnType.Doppelganger => false
            };

            if (expiresModifiers)
            {
                foreach (BattleUnitId unitId in state.GetAllUnitIds())
                {
                    BattleUnit target = state.GetUnit(unitId);

                    foreach (BattleUnitWardModifier wardModifier in target.WardModifiers)
                    {
                        if (wardModifier.CasterId == ev.UnitId)
                        {
                            events.Add(new BattleUnitWardExpiredEvent(unitId, wardModifier));
                        }
                    }
                }
            }

            bool expiresEffects = ev.Turn.Type switch
            {
                BattleUnitTurnType.Normal => true,
                BattleUnitTurnType.SecondAttack => false,
                BattleUnitTurnType.GrantedAttack => false,
                BattleUnitTurnType.Resumed => false,
                BattleUnitTurnType.Doppelganger => false
            };

            if (expiresEffects)
            {
                int hitpoints = unit.Hitpoints;

                foreach (BattleAbstractStatusEffect effect in unit.StatusEffects)
                {
                    int damage = GetDamageOverTime(effect);

                    if (damage > 0)
                    {
                        hitpoints = Math.Max(0, hitpoints - damage);
                        events.Add(new BattleUnitDamagedByEffectEvent(ev.UnitId, effect, damage, hitpoints));

                        if (hitpoints <= 0)
                        {
                            events.Add(new BattleUnitDiedEvent(ev.UnitId));

                            return EventRuleResult<BattleEvent>.Append([.. events]);
                        }
                    }
                }

                BattleTransformStatusEffect? transformEffect = BattleTransformationCalculator.GetTransformEffect(unit);
                if (transformEffect is { RemainingTurns: <= 1 })
                {
                    events.Add(BattleTransformationCalculator.GetRestoreEvent(state, Context, ev.UnitId, transformEffect));
                }

                if (unit.StatusEffects.Any(HasTurnDuration))
                {
                    events.Add(new BattleUnitEffectDurationDecreasedEvent(ev.UnitId));
                }
            }

            if (unit.IsDisabled())
            {
                events.Add(new BattleUnitTurnSkippedEvent(ev.UnitId));
                events.Add(new BattleUnitTurnEndingEvent(ev.UnitId));

                return EventRuleResult<BattleEvent>.Append([.. events]);
            }

            bool resolvesRetreat = ev.Turn.Type switch
            {
                BattleUnitTurnType.Normal => true,
                BattleUnitTurnType.SecondAttack => true,
                BattleUnitTurnType.GrantedAttack => Context.Globals.EnableGiveAdditionalAttackToRetreating,
                BattleUnitTurnType.Resumed => true,
                BattleUnitTurnType.Doppelganger => true
            };

            if (resolvesRetreat && unit.IsRetreating())
            {
                if (unit.StatusEffects.Any(effect => effect is BattleRetreatStatusEffect { RemainingTurns: > 1 }))
                {
                    events.Add(new BattleUnitTurnSkippedEvent(ev.UnitId));
                }
                else if (unit.SummonerId is not null)
                {
                    events.Add(new BattleUnitUnsummonedEvent(ev.UnitId));
                }
                else
                {
                    events.Add(new BattleUnitRetreatedEvent(ev.UnitId));
                }

                events.Add(new BattleUnitTurnEndingEvent(ev.UnitId));

                return EventRuleResult<BattleEvent>.Append([.. events]);
            }

            events.AddRange(RollModifierChances(ev.UnitId, unit));

            if (events.Count > 0)
            {
                return EventRuleResult<BattleEvent>.Append([.. events]);
            }
            else
            {
                return EventRuleResult<BattleEvent>.Empty;
            }
        }

        private List<BattleEvent> RollModifierChances(BattleUnitId unitId, BattleUnit unit)
        {
            List<BattleEvent> events = [];

            foreach (UnitModifierChance modifierChance in GetModifierChances(unit))
            {
                if (modifierChance.Percent > 0 && Context.Random.Next(PercentMax) < modifierChance.Percent)
                {
                    events.Add(new BattleUnitModifierAppliedEvent(unitId, UnitModifier.FromChance(modifierChance.ModifierId)));
                }
            }

            return events;
        }

        private List<UnitModifierChance> GetModifierChances(BattleUnit unit)
        {
            UnitDefinition definition = Context.Definitions.GetUnit(unit.DefinitionId);
            ImmutableArray<UnitModifierEffects> effects = UnitModifierCalculator.GetEffects(
                unit.Modifiers,
                definition,
                unit.Level,
                unit.Hitpoints,
                Context.Definitions,
                Context.Globals);

            List<UnitModifierChance> modifierChances = [];

            foreach (UnitModifierEffects modifierEffects in effects)
            {
                foreach (UnitModifierChance modifierChance in modifierEffects.ModifierChances)
                {
                    int index = modifierChances.FindIndex(other => other.ModifierId == modifierChance.ModifierId);

                    if (index >= 0)
                    {
                        UnitModifierChance other = modifierChances[index];
                        modifierChances[index] = other with { Percent = other.Percent + modifierChance.Percent };
                    }
                    else
                    {
                        modifierChances.Add(modifierChance);
                    }
                }
            }

            return modifierChances;
        }

        private static int GetDamageOverTime(BattleAbstractStatusEffect effect)
        {
            return effect switch
            {
                BattleDefendStatusEffect => 0,
                BattleParalyzeStatusEffect => 0,
                BattlePetrifyStatusEffect => 0,
                BattlePoisonStatusEffect poison => poison.Damage,
                BattleFrostbiteStatusEffect frostbite => frostbite.Damage,
                BattleBlisterStatusEffect blister => blister.Damage,
                BattleRetreatStatusEffect => 0,
                BattleRetreatedStatusEffect => 0,
                BattleFortificationStatusEffect => 0,
                BattleIncreaseDamageStatusEffect => 0,
                BattleReduceDamageStatusEffect => 0,
                BattleReduceInitiativeStatusEffect => 0,
                BattleShatterArmorStatusEffect => 0,
                BattleCureStatusEffect => 0,
                BattleTransformStatusEffect => 0
            };
        }

        private static bool HasTurnDuration(BattleAbstractStatusEffect effect)
        {
            return effect switch
            {
                BattleDefendStatusEffect => false,
                BattleParalyzeStatusEffect => true,
                BattlePetrifyStatusEffect => true,
                BattlePoisonStatusEffect => true,
                BattleFrostbiteStatusEffect => true,
                BattleBlisterStatusEffect => true,
                BattleRetreatStatusEffect retreat => retreat.RemainingTurns > 1,
                BattleRetreatedStatusEffect => false,
                BattleFortificationStatusEffect => false,
                BattleIncreaseDamageStatusEffect => false,
                BattleReduceDamageStatusEffect => false,
                BattleReduceInitiativeStatusEffect => false,
                BattleShatterArmorStatusEffect => false,
                BattleCureStatusEffect => false,
                BattleTransformStatusEffect transform => transform.RemainingTurns is not null
            };
        }
    }
}
