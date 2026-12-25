using Avalonia.Media;
using Gallean.Engine;

namespace Gallean.Client;

internal sealed record UnitAttackSourceViewModel(IconMoniker Icon, AssetIconKey IconKey, string Text, Color Color)
{
    public static UnitAttackSourceViewModel Create(UnitAttackSource source, IGameDefinitionProvider definitions, IGameTextProvider texts)
    {
        string text = UnitAttackFormatter.FormatSource(source, definitions, texts);
        AssetIconKey iconKey = new AssetIconKey.AttackSource(source) { ModId = definitions.ModId };

        if (source == UnitAttackSource.Weapon)
        {
            return new UnitAttackSourceViewModel(IconMoniker.AttackSourceWeapon, iconKey, text, Theme.AttackSource.WeaponColor);
        }
        else if (source == UnitAttackSource.Mind)
        {
            return new UnitAttackSourceViewModel(IconMoniker.AttackSourceMind, iconKey, text, Theme.AttackSource.MindColor);
        }
        else if (source == UnitAttackSource.Life)
        {
            return new UnitAttackSourceViewModel(IconMoniker.AttackSourceLife, iconKey, text, Theme.AttackSource.LifeColor);
        }
        else if (source == UnitAttackSource.Death)
        {
            return new UnitAttackSourceViewModel(IconMoniker.AttackSourceDeath, iconKey, text, Theme.AttackSource.DeathColor);
        }
        else if (source == UnitAttackSource.Fire)
        {
            return new UnitAttackSourceViewModel(IconMoniker.AttackSourceFire, iconKey, text, Theme.AttackSource.FireColor);
        }
        else if (source == UnitAttackSource.Water)
        {
            return new UnitAttackSourceViewModel(IconMoniker.AttackSourceWater, iconKey, text, Theme.AttackSource.WaterColor);
        }
        else if (source == UnitAttackSource.Earth)
        {
            return new UnitAttackSourceViewModel(IconMoniker.AttackSourceEarth, iconKey, text, Theme.AttackSource.EarthColor);
        }
        else if (source == UnitAttackSource.Air)
        {
            return new UnitAttackSourceViewModel(IconMoniker.AttackSourceAir, iconKey, text, Theme.AttackSource.AirColor);
        }
        else
        {
            return new UnitAttackSourceViewModel(IconMoniker.Damage, iconKey, text, GetCustomColor(source, definitions));
        }
    }

    private static Color GetCustomColor(UnitAttackSource source, IGameDefinitionProvider definitions)
    {
        UnitAttackSourceDefinition definition = definitions.GetAttackSource(source);

        if (definition.DarkColor is { } color)
        {
            return Color.FromRgb(color.Red, color.Green, color.Blue);
        }
        else
        {
            return Theme.AttackSource.WeaponColor;
        }
    }
}
