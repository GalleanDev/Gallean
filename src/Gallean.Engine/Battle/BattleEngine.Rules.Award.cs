using System.Collections.Immutable;

namespace Gallean.Engine;

internal partial class BattleEngine
{
    private sealed class AwardRule(IEngineContext context, IBattleUnitUpgradeResolver upgradeResolver) : BattleEventRule(context)
    {
        public override EventRuleResult<BattleEvent> Visit(BattleEndedEvent ev, BattleState state)
        {
            return EventRuleResult<BattleEvent>.Append(
            [
                .. ProcessSide(state, BattleSide.Attacker),
                .. ProcessSide(state, BattleSide.Defender)
            ]);
        }

        private IEnumerable<BattleEvent> ProcessSide(BattleState state, BattleSide side)
        {
            UnitGrid<BattleUnit> grid = state.GetGrid(side);
            int sideBonusPercent = state.Modifiers.GetModifiers(side).ExperiencePercent;
            int leaderBonusPercent = GetExperienceBonusPercent(state, grid);

            foreach ((BattleUnit unit, _) in grid.GetUnits())
            {
                UnitExperience unitExperience = Context.UnitStats.GetBattleUnitExperience(state, unit.Id);

                if (unit.SummonerId is null &&
                    unit.IsAlive &&
                    !unitExperience.IsMaxLevel)
                {
                    int experience = GetExperienceGained(unit, leaderBonusPercent, sideBonusPercent);

                    yield return CreateExperienceGainedEvent(state, unit, unitExperience, experience);
                }
                else if (unit.ExperienceGained > 0)
                {
                    yield return new BattleUnitExperienceGainedEvent(unit.Id, 0);
                }
            }
        }

        private int GetExperienceGained(BattleUnit unit, int leaderBonusPercent, int sideBonusPercent)
        {
            UnitDefinition definition = Context.Definitions.GetUnit(unit.DefinitionId);
            ImmutableArray<UnitModifierEffects> effects = UnitModifierCalculator.GetEffects(
                unit.Modifiers,
                definition,
                unit.Level,
                unit.Hitpoints,
                Context.Definitions,
                Context.Globals);

            int experience = unit.ExperienceGained;
            experience += experience * effects.Sum(modifierEffects => modifierEffects.ExperienceGainedPercent) / 100;
            experience += experience * leaderBonusPercent / 100;
            experience += experience * sideBonusPercent / 100;

            return Math.Max(1, experience);
        }

        private BattleEvent CreateExperienceGainedEvent(
            BattleState state,
            BattleUnit unit,
            UnitExperience unitExperience,
            int experience)
        {
            if (unitExperience.NextLevel > 0 && unitExperience.Current + experience >= unitExperience.NextLevel)
            {
                if (unit.IsActive() || Context.Globals.AllowRetreatedUnitsToUpgrade)
                {
                    BattleUnitUpgrade? upgrade = upgradeResolver.UpgradeUnit(unit);

                    if (upgrade is not null)
                    {
                        if (Context.Globals.KeepExperienceAfterUpgrade)
                        {
                            UnitDefinition upgradedDefinition = Context.Definitions.GetUnit(upgrade.DefinitionId);
                            BattleUnit upgradedUnit = unit with
                            {
                                DefinitionId = upgrade.DefinitionId,
                                Level = upgrade.Level,
                                Modifiers = UnitNativeModifierCalculator.GetModifiers(upgradedDefinition, unit.Modifiers)
                            };
                            UnitExperience upgradedExperience = Context.UnitStats.GetBattleUnitExperience(state.WithUnit(upgradedUnit), unit.Id);
                            int overflow = unitExperience.Current + experience - unitExperience.NextLevel;
                            int newExperience = Math.Clamp(overflow, 0, Math.Max(0, upgradedExperience.NextLevel - 1));

                            return new BattleUnitUpgradedEvent(unit.Id, unit.DefinitionId, upgrade.DefinitionId, upgrade.Level, upgrade.Hitpoints, upgrade.MaxHitpoints, newExperience);
                        }
                        else
                        {
                            return new BattleUnitUpgradedEvent(unit.Id, unit.DefinitionId, upgrade.DefinitionId, upgrade.Level, upgrade.Hitpoints, upgrade.MaxHitpoints, 0);
                        }
                    }
                }

                experience = Math.Max(0, Math.Min(experience, unitExperience.NextLevel - 1 - unitExperience.Current));
            }

            return new BattleUnitExperienceGainedEvent(unit.Id, experience);
        }

        private int GetExperienceBonusPercent(BattleState state, UnitGrid<BattleUnit> grid)
        {
            foreach ((BattleUnit unit, _) in grid.GetUnits())
            {
                UnitDefinition definition = Context.Definitions.GetUnit(unit.DefinitionId);

                if (definition.Leadership is > 0 &&
                    Context.UnitStats.GetBattleUnitAbilities(state, unit.Id).HasFlag(LeaderAbility.WeaponMaster))
                {
                    return Context.Globals.ExperienceBonusWeaponMaster;
                }
            }

            return 0;
        }
    }
}
