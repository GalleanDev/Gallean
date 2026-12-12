using Avalonia.Media;
using Gallean.Engine;

namespace Gallean.Client;

internal sealed record UnitAttackSourceViewModel(IconMoniker Icon, string Text, Color Color)
{
    public static UnitAttackSourceViewModel Create(UnitAttackSource source, IGameDefinitionProvider definitions, IGameTextProvider texts)
    {
        string text = UnitAttackFormatter.FormatSource(source, definitions, texts);

        if (source == UnitAttackSource.Weapon)
        {
            return new UnitAttackSourceViewModel(IconMoniker.AttackSourceWeapon, text, Theme.AttackSource.WeaponColor);
        }
        else if (source == UnitAttackSource.Mind)
        {
            return new UnitAttackSourceViewModel(IconMoniker.AttackSourceMind, text, Theme.AttackSource.MindColor);
        }
        else if (source == UnitAttackSource.Life)
        {
            return new UnitAttackSourceViewModel(IconMoniker.AttackSourceLife, text, Theme.AttackSource.LifeColor);
        }
        else if (source == UnitAttackSource.Death)
        {
            return new UnitAttackSourceViewModel(IconMoniker.AttackSourceDeath, text, Theme.AttackSource.DeathColor);
        }
        else if (source == UnitAttackSource.Fire)
        {
            return new UnitAttackSourceViewModel(IconMoniker.AttackSourceFire, text, Theme.AttackSource.FireColor);
        }
        else if (source == UnitAttackSource.Water)
        {
            return new UnitAttackSourceViewModel(IconMoniker.AttackSourceWater, text, Theme.AttackSource.WaterColor);
        }
        else if (source == UnitAttackSource.Earth)
        {
            return new UnitAttackSourceViewModel(IconMoniker.AttackSourceEarth, text, Theme.AttackSource.EarthColor);
        }
        else if (source == UnitAttackSource.Air)
        {
            return new UnitAttackSourceViewModel(IconMoniker.AttackSourceAir, text, Theme.AttackSource.AirColor);
        }
        else
        {
            return new UnitAttackSourceViewModel(IconMoniker.Damage, text, Theme.AttackSource.WeaponColor);
        }
    }
}
