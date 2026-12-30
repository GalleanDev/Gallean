using System.Diagnostics;
using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Immutable;

namespace Gallean.Client;

internal static partial class Icons
{
    public static IconGeometry Create(AssetIcon icon)
    {
        List<IconLayer> layers = [];

        foreach (AssetIconPath path in icon.Paths)
        {
            string fillRule = path.FillRule switch
            {
                AssetIconFillRule.NonZero => "F1",
                AssetIconFillRule.EvenOdd => "F0"
            };

            IImmutableBrush? brush = path.Color is not null ? MakeSolidBrush(path.Color) : null;

            layers.Add(new IconLayer(Geometry.Parse($"{fillRule} {path.Data}"), brush));
        }

        return new IconGeometry(layers, icon.ViewBox, GetCenter(icon.ViewBox));
    }

    public static IconGeometry Get(IconMoniker moniker)
    {
        return moniker switch
        {
            IconMoniker.AbilityBannerUse => AbilityBannerUseIcon,
            IconMoniker.AbilityCriticalHit => AbilityCriticalHitIcon,
            IconMoniker.AbilityIncorruptible => AbilityIncorruptibleIcon,
            IconMoniker.AbilityJewelryUse => AbilityJewelryUseIcon,
            IconMoniker.AbilityOrbUse => AbilityOrbUseIcon,
            IconMoniker.AbilityRod => AbilityRodIcon,
            IconMoniker.AbilityTalismanUse => AbilityTalismanUseIcon,
            IconMoniker.AbilityTravelItemUse => AbilityTravelItemUseIcon,
            IconMoniker.AbilityWandScrollUse => AbilityWandScrollUseIcon,
            IconMoniker.AbilityWeaponArmorUse => AbilityWeaponArmorUseIcon,
            IconMoniker.AbilityWeaponMaster => AbilityWeaponMasterIcon,
            IconMoniker.AbilityZealot => AbilityZealotIcon,
            IconMoniker.Accuracy => AccuracyIcon,
            IconMoniker.Armor => ArmorIcon,
            IconMoniker.Artifact => ArtifactIcon,
            IconMoniker.AttackSourceAir => AttackSourceAirIcon,
            IconMoniker.AttackSourceDeath => AttackSourceDeathIcon,
            IconMoniker.AttackSourceEarth => AttackSourceEarthIcon,
            IconMoniker.AttackSourceFire => AttackSourceFireIcon,
            IconMoniker.AttackSourceLife => AttackSourceLifeIcon,
            IconMoniker.AttackSourceMind => AttackSourceMindIcon,
            IconMoniker.AttackSourceWater => AttackSourceWaterIcon,
            IconMoniker.AttackSourceWeapon => AttackSourceWeaponIcon,
            IconMoniker.Banner => BannerIcon,
            IconMoniker.BattleItem => BattleItemIcon,
            IconMoniker.Blister => AttackSourceFireIcon,
            IconMoniker.Boot => BootIcon,
            IconMoniker.BuildingHub => BuildingHubIcon,
            IconMoniker.Buildings => BuildingsIcon,
            IconMoniker.Check => CheckIcon,
            IconMoniker.ChevronLeft => ChevronLeftIcon,
            IconMoniker.ChevronRight => ChevronRightIcon,
            IconMoniker.ChevronsLeft => ChevronsLeftIcon,
            IconMoniker.ChevronsRight => ChevronsRightIcon,
            IconMoniker.Close => CloseIcon,
            IconMoniker.Coins => CoinsIcon,
            IconMoniker.Collapse => CollapseIcon,
            IconMoniker.Computer => ComputerIcon,
            IconMoniker.CrossedSwords => CrossedSwordsIcon,
            IconMoniker.Cure => CureIcon,
            IconMoniker.Damage => AttackSourceWeaponIcon,
            IconMoniker.Defend => DefendIcon,
            IconMoniker.Delete => DeleteIcon,
            IconMoniker.DestroyRod => DestroyRodIcon,
            IconMoniker.DrainLife => HitpointIcon,
            IconMoniker.DrainLifeOverflow => DrainLifeOverflowIcon,
            IconMoniker.Exchange => ExchangeIcon,
            IconMoniker.Exit => ExitIcon,
            IconMoniker.Expand => ExpandIcon,
            IconMoniker.Experience => ExperienceIcon,
            IconMoniker.FastForward => FastForwardIcon,
            IconMoniker.Fortification => FortificationIcon,
            IconMoniker.Frostbite => FrostbiteIcon,
            IconMoniker.GamepadA => GamepadAIcon,
            IconMoniker.GamepadB => GamepadBIcon,
            IconMoniker.GamepadCircle => GamepadCircleIcon,
            IconMoniker.GamepadCross => GamepadCrossIcon,
            IconMoniker.GamepadDpadLeft => GamepadDpadLeftIcon,
            IconMoniker.GamepadDpadRight => GamepadDpadRightIcon,
            IconMoniker.GamepadL1 => GamepadL1Icon,
            IconMoniker.GamepadL2 => GamepadL2Icon,
            IconMoniker.GamepadLB => GamepadLBIcon,
            IconMoniker.GamepadLT => GamepadLTIcon,
            IconMoniker.GamepadR1 => GamepadR1Icon,
            IconMoniker.GamepadR2 => GamepadR2Icon,
            IconMoniker.GamepadRB => GamepadRBIcon,
            IconMoniker.GamepadRT => GamepadRTIcon,
            IconMoniker.GamepadSelect => GamepadSelectIcon,
            IconMoniker.GamepadSquare => GamepadSquareIcon,
            IconMoniker.GamepadStart => GamepadStartIcon,
            IconMoniker.GamepadTriangle => GamepadTriangleIcon,
            IconMoniker.GamepadX => GamepadXIcon,
            IconMoniker.GamepadY => GamepadYIcon,
            IconMoniker.Gold => GoldIcon,
            IconMoniker.Heal => HealIcon,
            IconMoniker.HighLevel => HighLevelIcon,
            IconMoniker.Hitpoint => HitpointIcon,
            IconMoniker.Home => HomeIcon,
            IconMoniker.Human => HumanIcon,
            IconMoniker.Immunity => DefendIcon,
            IconMoniker.IncreaseDamage => IncreaseDamageIcon,
            IconMoniker.Initiative => InitiativeIcon,
            IconMoniker.LanguageCzech => LanguageCzechIcon,
            IconMoniker.LanguageEnglish => LanguageEnglishIcon,
            IconMoniker.LanguageFrench => LanguageFrenchIcon,
            IconMoniker.LanguageGerman => LanguageGermanIcon,
            IconMoniker.LanguageItalian => LanguageItalianIcon,
            IconMoniker.LanguagePolish => LanguagePolishIcon,
            IconMoniker.LanguageRussian => LanguageRussianIcon,
            IconMoniker.LanguageSpanish => LanguageSpanishIcon,
            IconMoniker.Leader => AttackSourceWeaponIcon,
            IconMoniker.Leadership => LeadershipIcon,
            IconMoniker.LearnAbility => LearnAbilityIcon,
            IconMoniker.LoadGame => LoadGameIcon,
            IconMoniker.Locked => LockedIcon,
            IconMoniker.Magic => MagicIcon,
            IconMoniker.ManaDeath => ManaDeathIcon,
            IconMoniker.ManaGrove => ManaGroveIcon,
            IconMoniker.ManaInfernal => ManaInfernalIcon,
            IconMoniker.ManaLife => ManaLifeIcon,
            IconMoniker.ManaRune => ManaRuneIcon,
            IconMoniker.Menu => MenuIcon,
            IconMoniker.Minus => MinusIcon,
            IconMoniker.ModifierAbilityBannerUse => ModifierAbilityBannerUseIcon,
            IconMoniker.ModifierAbilityCriticalHit => ModifierAbilityCriticalHitIcon,
            IconMoniker.ModifierAbilityIncorruptible => ModifierAbilityIncorruptibleIcon,
            IconMoniker.ModifierAbilityJewelryUse => ModifierAbilityJewelryUseIcon,
            IconMoniker.ModifierAbilityOrbUse => ModifierAbilityOrbUseIcon,
            IconMoniker.ModifierAbilityRod => ModifierAbilityRodIcon,
            IconMoniker.ModifierAbilityTalismanUse => ModifierAbilityTalismanUseIcon,
            IconMoniker.ModifierAbilityTravelItemUse => ModifierAbilityTravelItemUseIcon,
            IconMoniker.ModifierAbilityWandScrollUse => ModifierAbilityWandScrollUseIcon,
            IconMoniker.ModifierAbilityWeaponArmorUse => ModifierAbilityWeaponArmorUseIcon,
            IconMoniker.ModifierAbilityWeaponMaster => ModifierAbilityWeaponMasterIcon,
            IconMoniker.ModifierAbilityZealot => ModifierAbilityZealotIcon,
            IconMoniker.ModifierAccuracy => ModifierAccuracyIcon,
            IconMoniker.ModifierArmor => ModifierArmorIcon,
            IconMoniker.ModifierCoins => ModifierCoinsIcon,
            IconMoniker.ModifierDamage => ModifierDamageIcon,
            IconMoniker.ModifierExperience => ModifierExperienceIcon,
            IconMoniker.ModifierHeal => ModifierHealIcon,
            IconMoniker.ModifierHitpoint => ModifierHitpointIcon,
            IconMoniker.ModifierImmunity => ModifierImmunityIcon,
            IconMoniker.ModifierInitiative => ModifierInitiativeIcon,
            IconMoniker.ModifierLeadership => ModifierLeadershipIcon,
            IconMoniker.ModifierLearnAbility => ModifierLearnAbilityIcon,
            IconMoniker.ModifierMoveAbilityFlying => ModifierMoveAbilityFlyingIcon,
            IconMoniker.ModifierMoveAbilityForest => ModifierMoveAbilityForestIcon,
            IconMoniker.ModifierMoveAbilityWater => ModifierMoveAbilityWaterIcon,
            IconMoniker.ModifierMovement => ModifierMovementIcon,
            IconMoniker.ModifierReduceLevel => ModifierReduceLevelIcon,
            IconMoniker.ModifierRetreat => ModifierRetreatIcon,
            IconMoniker.ModifierTarget => ModifierTargetIcon,
            IconMoniker.ModifierThiefSpy => ModifierThiefSpyIcon,
            IconMoniker.ModifierVision => ModifierVisionIcon,
            IconMoniker.ModifierWard => ModifierWardIcon,
            IconMoniker.ModifierWardAir => ModifierWardAirIcon,
            IconMoniker.ModifierWardDeath => ModifierWardDeathIcon,
            IconMoniker.ModifierWardEarth => ModifierWardEarthIcon,
            IconMoniker.ModifierWardFire => ModifierWardFireIcon,
            IconMoniker.ModifierWardLife => ModifierWardLifeIcon,
            IconMoniker.ModifierWardMind => ModifierWardMindIcon,
            IconMoniker.ModifierWardWater => ModifierWardWaterIcon,
            IconMoniker.ModifierWardWeapon => ModifierWardWeaponIcon,
            IconMoniker.MoveAbilityFlying => MoveAbilityFlyingIcon,
            IconMoniker.MoveAbilityForest => MoveAbilityForestIcon,
            IconMoniker.MoveAbilityWater => MoveAbilityWaterIcon,
            IconMoniker.Movement => MovementIcon,
            IconMoniker.OrnamentCurl => OrnamentCurlIcon,
            IconMoniker.OrnamentFinial => OrnamentFinialIcon,
            IconMoniker.OrnamentFinialSmall => OrnamentFinialSmallIcon,
            IconMoniker.OrnamentSpear => OrnamentSpearIcon,
            IconMoniker.OrnamentVine => OrnamentVineIcon,
            IconMoniker.OrnamentVineCorner => OrnamentVineCornerIcon,
            IconMoniker.Paralyze => ParalyzeIcon,
            IconMoniker.Petrify => AttackSourceEarthIcon,
            IconMoniker.PlantRod => PlantRodIcon,
            IconMoniker.Plus => PlusIcon,
            IconMoniker.Poison => PoisonIcon,
            IconMoniker.Potion => PotionIcon,
            IconMoniker.Quest => QuestIcon,
            IconMoniker.ReduceDamage => ReduceDamageIcon,
            IconMoniker.ReduceInitiative => ReduceInitiativeIcon,
            IconMoniker.ReduceLevel => ReduceLevelIcon,
            IconMoniker.Research => ResearchIcon,
            IconMoniker.Resurrect => ResurrectIcon,
            IconMoniker.Retreat => RetreatIcon,
            IconMoniker.SaveGame => SaveGameIcon,
            IconMoniker.ShatterArmor => ShatterArmorIcon,
            IconMoniker.Skip => SkipIcon,
            IconMoniker.Spellbook => SpellbookIcon,
            IconMoniker.Stack => StackIcon,
            IconMoniker.Target => TargetIcon,
            IconMoniker.Tiles => TilesIcon,
            IconMoniker.ThiefActionAssassinate => ThiefActionAssassinateIcon,
            IconMoniker.ThiefActionBribe => ThiefActionBribeIcon,
            IconMoniker.ThiefActionCounterfeitOrders => ThiefActionCounterfeitOrdersIcon,
            IconMoniker.ThiefActionDuel => ThiefActionDuelIcon,
            IconMoniker.ThiefActionPoisonCity => ThiefActionPoisonCityIcon,
            IconMoniker.ThiefActionPoisonStack => ThiefActionPoisonStackIcon,
            IconMoniker.ThiefActionRiotCity => ThiefActionRiotCityIcon,
            IconMoniker.ThiefActionSabotageMarket => ThiefActionSabotageMarketIcon,
            IconMoniker.ThiefActionSpy => ThiefActionSpyIcon,
            IconMoniker.ThiefActionSpyRuin => ThiefActionSpyRuinIcon,
            IconMoniker.ThiefActionStealGold => ThiefActionStealGoldIcon,
            IconMoniker.ThiefActionStealItem => ThiefActionStealItemIcon,
            IconMoniker.ThiefActionStealMage => ThiefActionStealMageIcon,
            IconMoniker.ThiefActionStealMarket => ThiefActionStealMarketIcon,
            IconMoniker.ThiefActionStealMerchant => ThiefActionStealMerchantIcon,
            IconMoniker.ThiefActionStealSpell => ThiefActionStealSpellIcon,
            IconMoniker.ThiefCaptured => ThiefCapturedIcon,
            IconMoniker.ThiefSpy => ThiefSpyIcon,
            IconMoniker.Tome => TomeIcon,
            IconMoniker.Transform => TransformIcon,
            IconMoniker.Unknown => UnknownIcon,
            IconMoniker.Vision => VisionIcon,
            IconMoniker.Wait => WaitIcon,
            IconMoniker.Ward => WardIcon,
            IconMoniker.Warning => WarningIcon
        };
    }

    private static IconGeometry CreateCompound(double viewBox, Point anchor, FillRule fillRule, params string[] paths)
    {
        GeometryGroup group = new() { FillRule = fillRule };

        foreach (string path in paths)
        {
            group.Children.Add(Geometry.Parse(path));
        }

        return new IconGeometry([new IconLayer(group, null)], viewBox, anchor);
    }

    private static IconGeometry CreateColored(double viewBox, IReadOnlyList<Geometry> shapes, params IImmutableBrush[] brushes)
    {
        Debug.Assert(shapes.Count == brushes.Length);

        List<IconLayer> layers = [];

        for (int index = 0; index < shapes.Count; index++)
        {
            layers.Add(new IconLayer(shapes[index], brushes[index]));
        }

        return new IconGeometry(layers, viewBox, GetCenter(viewBox));
    }

    private static IconGeometry WithShadow(IconGeometry icon, Vector offset, IImmutableBrush brush)
    {
        GeometryGroup shadow = new()
        {
            FillRule = FillRule.NonZero,
            Transform = new TranslateTransform(offset.X, offset.Y)
        };

        foreach (IconLayer layer in icon.Layers)
        {
            shadow.Children.Add(layer.Geometry);
        }

        return icon with { Layers = [new IconLayer(shadow, brush), .. icon.Layers] };
    }

    private static IconGeometry Create(double viewBox, double offsetX, double offsetY, string path)
    {
        Geometry geometry = Geometry.Parse(path);

        if (offsetX != 0 || offsetY != 0)
        {
            geometry.Transform = new TranslateTransform(offsetX, offsetY);
        }

        return new IconGeometry([new IconLayer(geometry, null)], viewBox, GetCenter(viewBox));
    }

    private static Point GetCenter(double viewBox)
    {
        return new Point(viewBox / 2.0, viewBox / 2.0);
    }

    private static IImmutableBrush MakeSolidBrush(string color)
    {
        return new ImmutableSolidColorBrush(Color.Parse(color));
    }

    private static IImmutableBrush MakeLinearGradientBrush(Point start, Point end, ImmutableGradientStop[] stops)
    {
        return new ImmutableLinearGradientBrush(
            stops,
            startPoint: new RelativePoint(start, RelativeUnit.Absolute),
            endPoint: new RelativePoint(end, RelativeUnit.Absolute));
    }

    private static IImmutableBrush MakeRadialGradientBrush(Point center, double radiusX, double radiusY, ImmutableGradientStop[] stops)
    {
        RelativePoint origin = new(center, RelativeUnit.Absolute);

        return new ImmutableRadialGradientBrush(
            stops,
            center: origin,
            gradientOrigin: origin,
            radiusX: new RelativeScalar(radiusX, RelativeUnit.Absolute),
            radiusY: new RelativeScalar(radiusY, RelativeUnit.Absolute));
    }

    private static ImmutableGradientStop MakeGradientStop(string color, double offset)
    {
        return new ImmutableGradientStop(offset, Color.Parse(color));
    }
}
