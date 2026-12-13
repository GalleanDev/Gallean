using System.Collections.Immutable;

namespace Gallean.Engine;

internal static class UnitAttacksCalculator
{
    private const int PercentMax = 100;

    public static UnitAttacks Convert(
        UnitAttacks attacks,
        ImmutableArray<UnitModifierEffects> effects,
        ImmutableArray<UnitModifierEffects> secondaryAttackEffects,
        UnitDefinition definition,
        int level,
        int hitpoints,
        IGameDefinitionProvider definitions,
        GlobalVariables globals)
    {
        UnitAttackDefinition attack = attacks.Attack;
        UnitAttackDefinition? secondaryAttack = attacks.SecondaryAttack;

        foreach (UnitModifierEffects modifierEffects in effects)
        {
            if (modifierEffects.AttackType is not null)
            {
                attack = ConvertToType(attack, modifierEffects.AttackType.Value, definition, level, hitpoints, definitions, globals);
            }
        }

        foreach (UnitModifierEffects modifierEffects in secondaryAttackEffects)
        {
            if (modifierEffects.AttackType is not null && secondaryAttack is not null)
            {
                secondaryAttack = ConvertToType(secondaryAttack, modifierEffects.AttackType.Value, definition, level, hitpoints, definitions, globals);
            }
        }

        UnitAttacks result = new(attack, secondaryAttack);

        foreach (UnitModifierEffects modifierEffects in effects)
        {
            if (modifierEffects.AttackConversion is { } conversion)
            {
                result = conversion switch
                {
                    UnitAttackConversionType.Damage => ConvertToDamage(result, UnitAttackType.Damage, definition, level, hitpoints, definitions, globals),
                    UnitAttackConversionType.DrainLife => ConvertToDamage(result, UnitAttackType.DrainLife, definition, level, hitpoints, definitions, globals),
                    UnitAttackConversionType.DrainLifeOverflow => ConvertToDamage(result, UnitAttackType.DrainLifeOverflow, definition, level, hitpoints, definitions, globals),
                    UnitAttackConversionType.Heal => ConvertToHeal(result, definition, level, hitpoints, definitions, globals),
                    UnitAttackConversionType.Curse => ConvertToCurse(result, definition, level, hitpoints, definitions, globals)
                };
            }
        }

        return result;
    }

    private static UnitAttackDefinition ConvertToType(
        UnitAttackDefinition attack,
        UnitAttackType type,
        UnitDefinition definition,
        int level,
        int hitpoints,
        IGameDefinitionProvider definitions,
        GlobalVariables globals)
    {
        if (attack.Type == type)
        {
            return attack;
        }
        else
        {
            UnitAttackDefinition upgradedAttack = GetUpgradedAttack(attack, definition, level, hitpoints, definitions, globals);

            return upgradedAttack with { Type = type };
        }
    }

    private static UnitAttacks ConvertToDamage(
        UnitAttacks attacks,
        UnitAttackType type,
        UnitDefinition definition,
        int level,
        int hitpoints,
        IGameDefinitionProvider definitions,
        GlobalVariables globals)
    {
        (UnitAttackDefinition attack, bool isGenerated) =
            ConvertToDamage(attacks.Attack, type, false, definition, level, hitpoints, definitions, globals);

        if (attacks.SecondaryAttack is null)
        {
            if (attack.Damage <= 0)
            {
                (attack, _) = ConvertToDamage(attacks.Attack, type, true, definition, level, hitpoints, definitions, globals);
            }

            return new UnitAttacks(attack, null);
        }
        else
        {
            (UnitAttackDefinition secondaryAttack, bool isSecondaryGenerated) =
                ConvertToDamage(attacks.SecondaryAttack, type, false, definition, level, hitpoints, definitions, globals);

            if (attack.Damage <= 0 && secondaryAttack.Damage <= 0)
            {
                (attack, isGenerated) = ConvertToDamage(attacks.Attack, type, true, definition, level, hitpoints, definitions, globals);
            }

            if (attack.Damage > 0 && secondaryAttack.Damage > 0)
            {
                if (isSecondaryGenerated)
                {
                    secondaryAttack = secondaryAttack with { Damage = Scale(secondaryAttack.Damage, globals.AttackConversionSecondaryAttackPercent) };
                }
                else if (isGenerated)
                {
                    attack = attack with { Damage = Scale(attack.Damage, globals.AttackConversionSecondaryAttackPercent) };
                }
            }

            return new UnitAttacks(attack, secondaryAttack);
        }
    }

    private static (UnitAttackDefinition Attack, bool IsGenerated) ConvertToDamage(
        UnitAttackDefinition attack,
        UnitAttackType type,
        bool isForced,
        UnitDefinition definition,
        int level,
        int hitpoints,
        IGameDefinitionProvider definitions,
        GlobalVariables globals)
    {
        UnitAttackDefinition upgradedAttack = GetUpgradedAttack(attack, definition, level, hitpoints, definitions, globals);

        return attack.Type switch
        {
            UnitAttackType.Damage => (ConvertDamage(attack, upgradedAttack, type), false),
            UnitAttackType.DrainLife => (ConvertDrainLife(attack, upgradedAttack, type), false),
            UnitAttackType.DrainLifeOverflow => (attack, false),
            UnitAttackType.Poison => (ConvertDamageOverTime(attack, upgradedAttack, type), false),
            UnitAttackType.Frostbite => (ConvertDamageOverTime(attack, upgradedAttack, type), false),
            UnitAttackType.Blister => (ConvertDamageOverTime(attack, upgradedAttack, type), false),
            UnitAttackType.ReduceArmor => (attack, false),
            UnitAttackType.Heal => (ConvertHealToDamage(upgradedAttack, type, PercentMax, definition, level, globals), false),
            UnitAttackType.Paralyze => ConvertStatusToDamage(attack, upgradedAttack, type, isForced, definition, level, globals),
            UnitAttackType.Petrify => ConvertStatusToDamage(attack, upgradedAttack, type, isForced, definition, level, globals),
            UnitAttackType.TransformEnemy => ConvertStatusToDamage(attack, upgradedAttack, type, isForced, definition, level, globals),
            UnitAttackType.Fear => ConvertStatusToDamage(attack, upgradedAttack, type, isForced, definition, level, globals),
            UnitAttackType.ReduceDamage => ConvertStatusToDamage(attack, upgradedAttack, type, isForced, definition, level, globals),
            UnitAttackType.ReduceInitiative => ConvertStatusToDamage(attack, upgradedAttack, type, isForced, definition, level, globals),
            UnitAttackType.ReduceLevel => ConvertStatusToDamage(attack, upgradedAttack, type, isForced, definition, level, globals),
            UnitAttackType.IncreaseDamage => (GenerateDamage(upgradedAttack, type, definition, level, globals), true),
            UnitAttackType.Revive => (GenerateDamage(upgradedAttack, type, definition, level, globals), true),
            UnitAttackType.Cure => (GenerateDamage(upgradedAttack, type, definition, level, globals), true),
            UnitAttackType.GiveAdditionalAttack => (GenerateDamage(upgradedAttack, type, definition, level, globals), true),
            UnitAttackType.Summon => (GenerateDamage(upgradedAttack, type, definition, level, globals), true),
            UnitAttackType.GiveProtection => ConvertGiveProtectionToDamage(upgradedAttack, type, definition, level, globals),
            UnitAttackType.Doppelganger => (attack, false),
            UnitAttackType.TransformSelf => (attack, false)
        };
    }

    private static UnitAttackDefinition ConvertDamage(UnitAttackDefinition attack, UnitAttackDefinition upgradedAttack, UnitAttackType type)
    {
        if (type is UnitAttackType.Damage)
        {
            return attack;
        }
        else
        {
            return upgradedAttack with { Type = type };
        }
    }

    private static UnitAttackDefinition ConvertDrainLife(UnitAttackDefinition attack, UnitAttackDefinition upgradedAttack, UnitAttackType type)
    {
        if (type is UnitAttackType.DrainLifeOverflow)
        {
            return upgradedAttack with { Type = type };
        }
        else
        {
            return attack;
        }
    }

    private static UnitAttackDefinition ConvertDamageOverTime(UnitAttackDefinition attack, UnitAttackDefinition upgradedAttack, UnitAttackType type)
    {
        if (type is UnitAttackType.Damage)
        {
            return attack;
        }
        else
        {
            return upgradedAttack with { Type = type };
        }
    }

    private static (UnitAttackDefinition Attack, bool IsGenerated) ConvertStatusToDamage(
        UnitAttackDefinition attack,
        UnitAttackDefinition upgradedAttack,
        UnitAttackType type,
        bool isForced,
        UnitDefinition definition,
        int level,
        GlobalVariables globals)
    {
        if (isForced)
        {
            return (GenerateDamage(upgradedAttack, type, definition, level, globals), true);
        }
        else
        {
            return (attack, false);
        }
    }

    private static (UnitAttackDefinition Attack, bool IsGenerated) ConvertGiveProtectionToDamage(
        UnitAttackDefinition upgradedAttack,
        UnitAttackType type,
        UnitDefinition definition,
        int level,
        GlobalVariables globals)
    {
        if (upgradedAttack.Heal > 0)
        {
            return (ConvertHealToDamage(upgradedAttack, type, globals.AttackConversionGiveProtectionPercent, definition, level, globals), false);
        }
        else
        {
            return (GenerateDamage(upgradedAttack, type, definition, level, globals), true);
        }
    }

    private static UnitAttackDefinition ConvertHealToDamage(
        UnitAttackDefinition upgradedAttack,
        UnitAttackType type,
        int percent,
        UnitDefinition definition,
        int level,
        GlobalVariables globals)
    {
        return upgradedAttack with
        {
            Type = type,
            Accuracy = GetGeneratedAccuracy(definition, level, globals),
            Damage = Scale(upgradedAttack.Heal, percent),
            Heal = 0
        };
    }

    private static UnitAttackDefinition GenerateDamage(
        UnitAttackDefinition upgradedAttack,
        UnitAttackType type,
        UnitDefinition definition,
        int level,
        GlobalVariables globals)
    {
        double damage = globals.AttackConversionDamage + (definition.ExperienceNextLevel * globals.AttackConversionDamageExperiencePercent / 100.0);

        return upgradedAttack with
        {
            Type = type,
            Accuracy = GetGeneratedAccuracy(definition, level, globals),
            Damage = GetGeneratedValue(damage, upgradedAttack, definition, level, globals),
            Heal = 0,
            DamageRatio = new UnitAttackDamageRatio.Split()
        };
    }

    private static UnitAttacks ConvertToHeal(
        UnitAttacks attacks,
        UnitDefinition definition,
        int level,
        int hitpoints,
        IGameDefinitionProvider definitions,
        GlobalVariables globals)
    {
        (UnitAttackDefinition attack, bool isGenerated) =
            ConvertToHeal(attacks.Attack, false, definition, level, hitpoints, definitions, globals);

        if (attacks.SecondaryAttack is null)
        {
            if (attack.Heal <= 0)
            {
                (attack, _) = ConvertToHeal(attacks.Attack, true, definition, level, hitpoints, definitions, globals);
            }

            return new UnitAttacks(attack, null);
        }
        else
        {
            (UnitAttackDefinition secondaryAttack, bool isSecondaryGenerated) =
                ConvertToHeal(attacks.SecondaryAttack, false, definition, level, hitpoints, definitions, globals);

            if (attack.Heal <= 0 && secondaryAttack.Heal <= 0)
            {
                (attack, isGenerated) = ConvertToHeal(attacks.Attack, true, definition, level, hitpoints, definitions, globals);
            }

            if (attack.Heal > 0 && secondaryAttack.Heal > 0)
            {
                if (isSecondaryGenerated)
                {
                    secondaryAttack = secondaryAttack with { Heal = Scale(secondaryAttack.Heal, globals.AttackConversionSecondaryAttackPercent) };
                }
                else if (isGenerated)
                {
                    attack = attack with { Heal = Scale(attack.Heal, globals.AttackConversionSecondaryAttackPercent) };
                }
            }

            return new UnitAttacks(attack, secondaryAttack);
        }
    }

    private static (UnitAttackDefinition Attack, bool IsGenerated) ConvertToHeal(
        UnitAttackDefinition attack,
        bool isForced,
        UnitDefinition definition,
        int level,
        int hitpoints,
        IGameDefinitionProvider definitions,
        GlobalVariables globals)
    {
        UnitAttackDefinition upgradedAttack = GetUpgradedAttack(attack, definition, level, hitpoints, definitions, globals);

        return attack.Type switch
        {
            UnitAttackType.Damage => (ConvertDamageToHeal(upgradedAttack), false),
            UnitAttackType.DrainLife => (ConvertDamageToHeal(upgradedAttack), false),
            UnitAttackType.DrainLifeOverflow => (ConvertDamageToHeal(upgradedAttack), false),
            UnitAttackType.Poison => (ConvertDamageToHeal(upgradedAttack), false),
            UnitAttackType.Frostbite => (ConvertDamageToHeal(upgradedAttack), false),
            UnitAttackType.Blister => (ConvertDamageToHeal(upgradedAttack), false),
            UnitAttackType.ReduceArmor => (ConvertDamageToHeal(upgradedAttack), false),
            UnitAttackType.Heal => (attack, false),
            UnitAttackType.Paralyze => (GenerateHeal(upgradedAttack, definition, level, globals), true),
            UnitAttackType.Petrify => (GenerateHeal(upgradedAttack, definition, level, globals), true),
            UnitAttackType.TransformEnemy => (GenerateHeal(upgradedAttack, definition, level, globals), true),
            UnitAttackType.Fear => (GenerateHeal(upgradedAttack, definition, level, globals), true),
            UnitAttackType.ReduceDamage => (GenerateHeal(upgradedAttack, definition, level, globals), true),
            UnitAttackType.ReduceInitiative => (GenerateHeal(upgradedAttack, definition, level, globals), true),
            UnitAttackType.ReduceLevel => (GenerateHeal(upgradedAttack, definition, level, globals), true),
            UnitAttackType.Summon => (GenerateHeal(upgradedAttack, definition, level, globals), true),
            UnitAttackType.IncreaseDamage => ConvertSupportToHeal(attack, upgradedAttack, isForced, definition, level, globals),
            UnitAttackType.Revive => ConvertSupportToHeal(attack, upgradedAttack, isForced, definition, level, globals),
            UnitAttackType.Cure => ConvertSupportToHeal(attack, upgradedAttack, isForced, definition, level, globals),
            UnitAttackType.GiveProtection => ConvertSupportToHeal(attack, upgradedAttack, isForced, definition, level, globals),
            UnitAttackType.GiveAdditionalAttack => ConvertSupportToHeal(attack, upgradedAttack, isForced, definition, level, globals),
            UnitAttackType.Doppelganger => (attack, false),
            UnitAttackType.TransformSelf => (attack, false)
        };
    }

    private static UnitAttackDefinition ConvertDamageToHeal(UnitAttackDefinition upgradedAttack)
    {
        return upgradedAttack with
        {
            Type = UnitAttackType.Heal,
            Source = UnitAttackSource.Life,
            Accuracy = PercentMax,
            Damage = 0,
            Heal = Scale(upgradedAttack.Damage, upgradedAttack.Accuracy)
        };
    }

    private static (UnitAttackDefinition Attack, bool IsGenerated) ConvertSupportToHeal(
        UnitAttackDefinition attack,
        UnitAttackDefinition upgradedAttack,
        bool isForced,
        UnitDefinition definition,
        int level,
        GlobalVariables globals)
    {
        if (isForced)
        {
            return (GenerateHeal(upgradedAttack, definition, level, globals), true);
        }
        else
        {
            return (attack, false);
        }
    }

    private static UnitAttackDefinition GenerateHeal(
        UnitAttackDefinition upgradedAttack,
        UnitDefinition definition,
        int level,
        GlobalVariables globals)
    {
        double heal = globals.AttackConversionHeal + (definition.ExperienceNextLevel * globals.AttackConversionHealExperiencePercent / 100.0);

        return upgradedAttack with
        {
            Type = UnitAttackType.Heal,
            Source = UnitAttackSource.Life,
            Accuracy = PercentMax,
            Damage = 0,
            Heal = GetGeneratedValue(heal, upgradedAttack, definition, level, globals)
        };
    }

    private static UnitAttacks ConvertToCurse(
        UnitAttacks attacks,
        UnitDefinition definition,
        int level,
        int hitpoints,
        IGameDefinitionProvider definitions,
        GlobalVariables globals)
    {
        if (attacks.HasAnyAttackType(UnitAttackType.Summon, UnitAttackType.TransformSelf))
        {
            return attacks;
        }
        else
        {
            UnitAttackDefinition attack = ConvertToCurse(attacks.Attack, definition, level, hitpoints, definitions, globals);
            UnitAttackDefinition? secondaryAttack;

            if (attacks.SecondaryAttack is null)
            {
                secondaryAttack = null;
            }
            else
            {
                secondaryAttack = ConvertToCurse(attacks.SecondaryAttack, definition, level, hitpoints, definitions, globals);
            }

            if (attack.Type is
                    UnitAttackType.Paralyze or
                    UnitAttackType.Petrify &&
                secondaryAttack?.Type is
                    UnitAttackType.ReduceDamage or
                    UnitAttackType.ReduceInitiative or
                    UnitAttackType.Fear or
                    UnitAttackType.Paralyze or
                    UnitAttackType.Petrify)
            {
                UnitAttackDefinition upgradedAttack = GetUpgradedAttack(attack, definition, level, hitpoints, definitions, globals);
                UnitAttackDefinition singleAttack = upgradedAttack with
                {
                    Accuracy = upgradedAttack.Accuracy + globals.AttackConversionCurseSingleAttackAccuracy
                };

                return new UnitAttacks(singleAttack, null);
            }
            else
            {
                return new UnitAttacks(attack, secondaryAttack);
            }
        }
    }

    private static UnitAttackDefinition ConvertToCurse(
        UnitAttackDefinition attack,
        UnitDefinition definition,
        int level,
        int hitpoints,
        IGameDefinitionProvider definitions,
        GlobalVariables globals)
    {
        UnitAttackDefinition upgradedAttack = GetUpgradedAttack(attack, definition, level, hitpoints, definitions, globals);

        return attack.Type switch
        {
            UnitAttackType.Heal => CreateCurse(upgradedAttack, UnitAttackType.ReduceLevel, upgradedAttack.Level, globals.AttackConversionCurseHealAccuracyPercent),
            UnitAttackType.IncreaseDamage => ConvertIncreaseDamageToCurse(upgradedAttack, globals),
            UnitAttackType.Revive => CreateCurse(upgradedAttack, UnitAttackType.ReduceLevel, upgradedAttack.Level, globals.AttackConversionCurseReviveAccuracyPercent),
            UnitAttackType.Cure => CreateCurse(upgradedAttack, UnitAttackType.ReduceInitiative, 1, globals.AttackConversionCurseCureAccuracyPercent),
            UnitAttackType.GiveProtection => CreateCurse(upgradedAttack, UnitAttackType.Petrify, upgradedAttack.Level, globals.AttackConversionCurseGiveProtectionAccuracyPercent),
            UnitAttackType.GiveAdditionalAttack => CreateCurse(upgradedAttack, UnitAttackType.Paralyze, upgradedAttack.Level, globals.AttackConversionCurseGiveAdditionalAttackAccuracyPercent),
            UnitAttackType.Damage => attack,
            UnitAttackType.DrainLife => attack,
            UnitAttackType.Paralyze => attack,
            UnitAttackType.Fear => attack,
            UnitAttackType.Petrify => attack,
            UnitAttackType.ReduceDamage => attack,
            UnitAttackType.ReduceInitiative => attack,
            UnitAttackType.Poison => attack,
            UnitAttackType.Frostbite => attack,
            UnitAttackType.DrainLifeOverflow => attack,
            UnitAttackType.Summon => attack,
            UnitAttackType.ReduceLevel => attack,
            UnitAttackType.Doppelganger => attack,
            UnitAttackType.TransformSelf => attack,
            UnitAttackType.TransformEnemy => attack,
            UnitAttackType.Blister => attack,
            UnitAttackType.ReduceArmor => attack
        };
    }

    private static UnitAttackDefinition ConvertIncreaseDamageToCurse(UnitAttackDefinition upgradedAttack, GlobalVariables globals)
    {
        return upgradedAttack.Level switch
        {
            1 => CreateCurse(upgradedAttack, UnitAttackType.ReduceDamage, 1, globals.AttackConversionCurseIncreaseDamageAccuracyPercentLevel1),
            2 => CreateCurse(upgradedAttack, UnitAttackType.ReduceDamage, 1, globals.AttackConversionCurseIncreaseDamageAccuracyPercentLevel2),
            3 => CreateCurse(upgradedAttack, UnitAttackType.ReduceDamage, 2, globals.AttackConversionCurseIncreaseDamageAccuracyPercentLevel3),
            4 => CreateCurse(upgradedAttack, UnitAttackType.ReduceDamage, 2, globals.AttackConversionCurseIncreaseDamageAccuracyPercentLevel4),
            _ => throw new ArgumentOutOfRangeException(nameof(upgradedAttack), upgradedAttack, null)
        };
    }

    private static UnitAttackDefinition CreateCurse(UnitAttackDefinition upgradedAttack, UnitAttackType type, int level, int accuracyPercent)
    {
        return upgradedAttack with
        {
            Type = type,
            Accuracy = Scale(upgradedAttack.Accuracy, accuracyPercent),
            Heal = 0,
            Level = level
        };
    }

    private static UnitAttackDefinition GetUpgradedAttack(
        UnitAttackDefinition attack,
        UnitDefinition definition,
        int level,
        int hitpoints,
        IGameDefinitionProvider definitions,
        GlobalVariables globals)
    {
        UnitAttackStats stats = UnitAttackStatsCalculator.CalculateForUnit(definition, attack, level, hitpoints, [], LeaderAbility.None, definitions, globals);

        return attack with
        {
            Accuracy = stats.Accuracy,
            Damage = stats.Damage,
            Heal = stats.Heal
        };
    }

    private static int GetGeneratedAccuracy(UnitDefinition definition, int level, GlobalVariables globals)
    {
        int gainedLevels = level - definition.Level;

        return globals.AttackConversionAccuracy + Math.Min(gainedLevels, globals.AttackConversionAccuracyMaxLevels);
    }

    private static int GetGeneratedValue(
        double value,
        UnitAttackDefinition upgradedAttack,
        UnitDefinition definition,
        int level,
        GlobalVariables globals)
    {
        double result = value;

        if (definition.AttacksTwice)
        {
            result = result * globals.AttackConversionAttacksTwicePercent / 100.0;
        }

        int gainedLevels = level - definition.Level;
        result = result * (PercentMax + (gainedLevels * globals.AttackConversionLevelPercent)) / 100.0;
        result = result * upgradedAttack.Accuracy / 100.0;

        return (int)Math.Round(result, MidpointRounding.AwayFromZero);
    }

    private static int Scale(int value, int percent)
    {
        return (int)Math.Round(value * percent / 100.0, MidpointRounding.AwayFromZero);
    }
}
