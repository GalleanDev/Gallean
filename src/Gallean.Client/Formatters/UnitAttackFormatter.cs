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

    public static string FormatSource(UnitAttackSource source)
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
            return Tr("Source {0}", source.Value);
        }
    }
}
