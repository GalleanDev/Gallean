using Gallean.Engine;

namespace Gallean.Client;

internal static class UnitAttackFormatter
{
    public static string FormatType(UnitAttackType type)
    {
        return type switch
        {
            UnitAttackType.Damage => Tr("Damage"),
            UnitAttackType.DrainLife => Tr("Drain life"),
            UnitAttackType.Paralyze => Tr("Paralyze"),
            UnitAttackType.Heal => Tr("Heal"),
            UnitAttackType.Fear => Tr("Fear"),
            UnitAttackType.IncreaseDamage => Tr("Increase damage"),
            UnitAttackType.Petrify => Tr("Petrify"),
            UnitAttackType.ReduceDamage => Tr("Reduce damage"),
            UnitAttackType.ReduceInitiative => Tr("Reduce initiative"),
            UnitAttackType.Poison => Tr("Poison"),
            UnitAttackType.Frostbite => Tr("Frostbite"),
            UnitAttackType.Revive => Tr("Revive"),
            UnitAttackType.DrainLifeOverflow => Tr("Drain overflow"),
            UnitAttackType.Cure => Tr("Cure"),
            UnitAttackType.Summon => Tr("Summon"),
            UnitAttackType.ReduceLevel => Tr("Reduce level"),
            UnitAttackType.GiveAdditionalAttack => Tr("Grant an extra attack"),
            UnitAttackType.Doppelganger => Tr("Doppelganger"),
            UnitAttackType.TransformSelf => Tr("Transform self"),
            UnitAttackType.TransformEnemy => Tr("Transform enemy"),
            UnitAttackType.Blister => Tr("Blister"),
            UnitAttackType.GiveProtection => Tr("Grant protection"),
            UnitAttackType.ReduceArmor => Tr("Shatter")
        };
    }

    public static string FormatSource(UnitAttackSource source, IGameDefinitionProvider definitions, IGameTextProvider texts)
    {
        if (source == UnitAttackSource.Weapon)
        {
            return Tr("Weapon");
        }
        else if (source == UnitAttackSource.Mind)
        {
            return Tr("Mind");
        }
        else if (source == UnitAttackSource.Life)
        {
            return Tr("Life");
        }
        else if (source == UnitAttackSource.Death)
        {
            return Tr("Death");
        }
        else if (source == UnitAttackSource.Fire)
        {
            return Tr("Fire");
        }
        else if (source == UnitAttackSource.Water)
        {
            return Tr("Water");
        }
        else if (source == UnitAttackSource.Earth)
        {
            return Tr("Earth");
        }
        else if (source == UnitAttackSource.Air)
        {
            return Tr("Air");
        }
        else
        {
            return FormatCustomSource(source, definitions, texts);
        }
    }

    public static TextSpans FormatTargets(UnitAttackReach reach, IGameTextProvider texts)
    {
        string count = FormatTargetCount(reach, texts);
        string qualifier = reach switch
        {
            { Area: UnitAttackArea.All } => Tr("(All)"),
            { IsMelee: false } => Tr("(Ranged)"),
            { IsMelee: true } => Tr("(Melee)")
        };

        return TrSpans("{0:b} {1:i}", count, qualifier);
    }

    public static string? FormatReachName(UnitAttackReach reach, IGameTextProvider texts)
    {
        if (reach.NameTextId is { } nameTextId)
        {
            GlobalText name = texts.GetGlobalText(nameTextId);

            return name.Text;
        }
        else
        {
            return null;
        }
    }

    private static string FormatCustomSource(UnitAttackSource source, IGameDefinitionProvider definitions, IGameTextProvider texts)
    {
        UnitAttackSourceDefinition definition = definitions.GetAttackSource(source);

        if (definition.NameTextId is { } nameTextId)
        {
            GlobalText name = texts.GetGlobalText(nameTextId);

            return name.Text;
        }
        else
        {
            return Tr("Source {0}", source.Value);
        }
    }

    private static string FormatTargetCount(UnitAttackReach reach, IGameTextProvider texts)
    {
        if (reach.TargetsTextId is { } textId)
        {
            GlobalText targets = texts.GetGlobalText(textId);

            return targets.Text;
        }
        else
        {
            return reach.Area switch
            {
                UnitAttackArea.All => GridPosition.Count.ToString(),
                UnitAttackArea.Pattern pattern => pattern.MaxTargets.ToString()
            };
        }
    }
}
