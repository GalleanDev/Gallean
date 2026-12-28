using System.Collections.Immutable;
using Gallean.Common;
using Gallean.Engine;

namespace Gallean.Client;

internal sealed record UnitDetailsViewModel(
    AssetSpriteKey.UnitEventPortrait PortraitKey,
    string Name,
    TextSpans Description,
    int Level,
    int Hitpoints,
    int MaxHitpoints,
    int Experience,
    int NextLevelExperience,
    bool IsMaxLevel,
    bool IsPendingUpgrade,
    bool IsUpgradeBlocked,
    bool IsTypeLocked,
    UnitAttackViewModel Attack,
    StatValueViewModel Damage,
    bool IsMaxDamage,
    UnitDamageOverTimeViewModel? DamageOverTime,
    int? SecondaryDamage,
    UnitAttackViewModel? SecondaryAttack,
    UnitAttackViewModel? AlternativeAttack,
    IReadOnlyList<StatRowViewModel> Stats,
    UnitWardGridViewModel? Immunities,
    UnitWardGridViewModel? Wards,
    StatRowViewModel? Leadership,
    IReadOnlyList<UnitStatusViewModel> Statuses,
    UnitPermanentModifierListViewModel PermanentModifiers,
    UnitSummonsViewModel? Summons,
    UnitWardGridViewModel? GrantedWards,
    IReadOnlyList<UnitBattleItemViewModel> BattleItems)
{
    private const int MaxVisiblePermanentModifierCount = 4;
    private const int MinVisiblePermanentModifierCount = 2;
    private const int PermanentModifierOverflowIconLimit = 4;

    private sealed record AttackDetails(UnitAttackDefinition Attack, UnitAttackStats BaseStats, UnitAttackStats Stats, ImmutableArray<UnitAttackReachPreview> ReachPreviews);

    private static readonly ImmutableArray<Func<UnitWardCategory, UnitWard>> CommonWardTypes =
    [
        category => new UnitAttackSourceWard(UnitAttackSource.Weapon, category),
        category => new UnitAttackSourceWard(UnitAttackSource.Mind, category),
        category => new UnitAttackSourceWard(UnitAttackSource.Life, category),
        category => new UnitAttackSourceWard(UnitAttackSource.Death, category),
        category => new UnitAttackSourceWard(UnitAttackSource.Fire, category),
        category => new UnitAttackSourceWard(UnitAttackSource.Water, category),
        category => new UnitAttackSourceWard(UnitAttackSource.Earth, category),
        category => new UnitAttackSourceWard(UnitAttackSource.Air, category),
        category => new UnitAttackClassWard(UnitAttackType.Poison, category),
        category => new UnitAttackClassWard(UnitAttackType.ReduceArmor, category)
    ];

    public static WorldUnitId PreviewUnitId { get; } = new("preview");

    public bool CanHover { get; init; } = true;
    public string LevelText => Tr("Level {0}", Level);
    public IReadOnlyList<UnitPermanentModifierViewModel> VisiblePermanentModifiers => PermanentModifiers.GetRange(0, PermanentModifierVisibleLimit);
    public IReadOnlyList<UnitPermanentModifierViewModel> PermanentModifierOverflowIcons => PermanentModifiers.GetRange(PermanentModifierVisibleLimit, PermanentModifierOverflowIconLimit);
    public int PermanentModifierOverflowCount => PermanentModifiers.Count - VisiblePermanentModifiers.Count;

    public string? PermanentModifierOverflowText
    {
        get
        {
            if (PermanentModifierOverflowCount > 0)
            {
                if (CanHover)
                {
                    return Tr("Hover to see {0} more", PermanentModifierOverflowCount);
                }
                else
                {
                    return Tr("{0} more", PermanentModifierOverflowCount);
                }
            }
            else if (CanHover)
            {
                return Tr("Hover to see details");
            }
            else
            {
                return null;
            }
        }
    }

    private int PermanentModifierVisibleLimit => Math.Max(MaxVisiblePermanentModifierCount - Statuses.Count, MinVisiblePermanentModifierCount);

    public bool Equals(UnitDetailsViewModel? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return PortraitKey == other.PortraitKey &&
               Name == other.Name &&
               Description == other.Description &&
               Level == other.Level &&
               Hitpoints == other.Hitpoints &&
               MaxHitpoints == other.MaxHitpoints &&
               Experience == other.Experience &&
               NextLevelExperience == other.NextLevelExperience &&
               IsMaxLevel == other.IsMaxLevel &&
               IsPendingUpgrade == other.IsPendingUpgrade &&
               IsUpgradeBlocked == other.IsUpgradeBlocked &&
               IsTypeLocked == other.IsTypeLocked &&
               Attack == other.Attack &&
               Damage == other.Damage &&
               IsMaxDamage == other.IsMaxDamage &&
               DamageOverTime == other.DamageOverTime &&
               SecondaryDamage == other.SecondaryDamage &&
               SecondaryAttack == other.SecondaryAttack &&
               AlternativeAttack == other.AlternativeAttack &&
               Stats.SequenceEqual(other.Stats) &&
               Immunities == other.Immunities &&
               Wards == other.Wards &&
               Leadership == other.Leadership &&
               Statuses.SequenceEqual(other.Statuses) &&
               PermanentModifiers == other.PermanentModifiers &&
               Summons == other.Summons &&
               GrantedWards == other.GrantedWards &&
               BattleItems.SequenceEqual(other.BattleItems) &&
               CanHover == other.CanHover;
    }

    public static UnitDetailsViewModel CreateFromBattle(
        BattleState state,
        BattleUnitId unitId,
        WorldPlayer? owner,
        IGameDefinitionProvider definitions,
        IGameTextProvider texts,
        IUnitStatsProvider stats)
    {
        BattleUnit unit = state.GetUnit(unitId);
        UnitDefinition definition = definitions.GetUnit(unit.DefinitionId);
        string name = UnitNameResolver.Resolve(unit, definitions, texts);
        UnitStats unitStats = stats.GetBattleUnitStats(state, unitId);
        WorldUnit baseUnit = new(
            PreviewUnitId,
            unit.DefinitionId,
            unit.Hitpoints,
            unit.Experience,
            unit.Level,
            GetScenarioModifiers(unit.Modifiers),
            unit.Name,
            unit.IsTypeLocked);

        UnitStats baseStats = stats.GetWorldUnitStats(baseUnit);
        UnitAttacks attacks = stats.GetBattleUnitAttacks(state, unitId);
        AttackDetails attackDetails = new(
            attacks.Attack,
            stats.GetWorldAttackStats(baseUnit, attacks.Attack),
            stats.GetBattleAttackStats(state, unitId, attacks.Attack),
            stats.GetBattleAttackReachPreviews(state, unitId, attacks.Attack));
        UnitExperience experience = stats.GetBattleUnitExperience(state, unitId);

        if (state.Outcome is not null)
        {
            experience = experience with { Current = experience.Current + unit.ExperienceGained };
        }

        IReadOnlyList<UnitModifierViewModel> modifiers =
            UnitModifierViewModel.CreateAll(unit, definitions, texts);
        IReadOnlyList<UnitStatusViewModel> statuses =
            UnitStatusViewModel.CreateAll(BattleUnitState.StatusEffect.CreateAll(unit.StatusEffects), modifiers);
        UnitPermanentModifierListViewModel permanentModifiers = UnitPermanentModifierBuilder.Build(
            stats.GetWorldUnitAbilities(baseUnit),
            definition.MoveAbility,
            unit.Modifiers.RemoveAll(modifier => modifier.Source is UnitModifierSource.Fortification),
            GetLeaderUpgrades(owner, definitions),
            definitions,
            texts,
            stats);

        bool isUpgradeBlocked = CheckUpgradeBlocked(unit.DefinitionId, unit.IsTypeLocked, experience, owner, stats);

        AttackDetails? secondaryAttackDetails;
        if (attacks.SecondaryAttack is not null)
        {
            secondaryAttackDetails = new AttackDetails(
                attacks.SecondaryAttack,
                stats.GetWorldAttackStats(baseUnit, attacks.SecondaryAttack),
                stats.GetBattleAttackStats(state, unitId, attacks.SecondaryAttack),
                stats.GetBattleAttackReachPreviews(state, unitId, attacks.SecondaryAttack));
        }
        else
        {
            secondaryAttackDetails = null;
        }

        AttackDetails? alternativeAttackDetails;
        if (attacks.Attack.AlternativeAttackId is { } alternativeAttackId)
        {
            UnitAttackDefinition alternativeAttack = definitions.GetAttack(alternativeAttackId);

            alternativeAttackDetails = new AttackDetails(
                alternativeAttack,
                stats.GetWorldAttackStats(baseUnit, alternativeAttack),
                stats.GetBattleAttackStats(state, unitId, alternativeAttack),
                stats.GetBattleAttackReachPreviews(state, unitId, alternativeAttack));
        }
        else
        {
            alternativeAttackDetails = null;
        }

        return Build(
            unit.DefinitionId,
            definition,
            name,
            unitStats,
            baseStats,
            attackDetails,
            secondaryAttackDetails,
            alternativeAttackDetails,
            unit.Side,
            unit.Hitpoints,
            unit.Level,
            experience,
            isUpgradeBlocked,
            unit.IsTypeLocked,
            definitions,
            texts,
            stats.GetBattleUnitWards(state, unitId),
            stats.GetBattleUnitLeadership(state, unitId),
            statuses,
            permanentModifiers,
            CreateBattleItems(state, unit, definition, definitions, texts));
    }

    public static UnitDetailsViewModel CreateFromWorld(
        WorldUnit unit,
        WorldPlayer? owner,
        IGameDefinitionProvider definitions,
        IGameTextProvider texts,
        IUnitStatsProvider stats)
    {
        UnitDefinition definition = definitions.GetUnit(unit.DefinitionId);
        string name = UnitNameResolver.Resolve(unit, definitions, texts);
        UnitStats unitStats = stats.GetWorldUnitStats(unit);
        WorldUnit baseUnit = unit with { Modifiers = GetScenarioModifiers(unit.Modifiers) };
        UnitStats baseStats = stats.GetWorldUnitStats(baseUnit);
        UnitAttacks attacks = stats.GetWorldUnitAttacks(unit);
        UnitExperience experience = stats.GetWorldUnitExperience(unit);

        AttackDetails attackDetails = new(
            attacks.Attack,
            stats.GetWorldAttackStats(baseUnit, attacks.Attack),
            stats.GetWorldAttackStats(unit, attacks.Attack),
            stats.GetWorldAttackReachPreviews(unit, attacks.Attack));

        IReadOnlyList<UnitModifierViewModel> modifiers = UnitModifierViewModel.CreateAll(unit, definitions, texts);
        IReadOnlyList<UnitStatusViewModel> statuses = UnitStatusViewModel.CreateAll([], modifiers);
        UnitPermanentModifierListViewModel permanentModifiers = UnitPermanentModifierBuilder.Build(
            stats.GetWorldUnitAbilities(baseUnit),
            definition.MoveAbility,
            unit.Modifiers,
            GetLeaderUpgrades(owner, definitions),
            definitions,
            texts,
            stats);

        bool isUpgradeBlocked = CheckUpgradeBlocked(unit.DefinitionId, unit.IsTypeLocked, experience, owner, stats);

        AttackDetails? secondaryAttackDetails;
        if (attacks.SecondaryAttack is not null)
        {
            secondaryAttackDetails = new AttackDetails(
                attacks.SecondaryAttack,
                stats.GetWorldAttackStats(baseUnit, attacks.SecondaryAttack),
                stats.GetWorldAttackStats(unit, attacks.SecondaryAttack),
                stats.GetWorldAttackReachPreviews(unit, attacks.SecondaryAttack));
        }
        else
        {
            secondaryAttackDetails = null;
        }

        AttackDetails? alternativeAttackDetails;
        if (attacks.Attack.AlternativeAttackId is { } alternativeAttackId)
        {
            UnitAttackDefinition alternativeAttack = definitions.GetAttack(alternativeAttackId);

            alternativeAttackDetails = new AttackDetails(
                alternativeAttack,
                stats.GetWorldAttackStats(baseUnit, alternativeAttack),
                stats.GetWorldAttackStats(unit, alternativeAttack),
                stats.GetWorldAttackReachPreviews(unit, alternativeAttack));
        }
        else
        {
            alternativeAttackDetails = null;
        }

        return Build(
            unit.DefinitionId,
            definition,
            name,
            unitStats,
            baseStats,
            attackDetails,
            secondaryAttackDetails,
            alternativeAttackDetails,
            BattleSide.Attacker,
            unit.Hitpoints,
            unit.Level,
            experience,
            isUpgradeBlocked,
            unit.IsTypeLocked,
            definitions,
            texts,
            stats.GetWorldUnitWards(unit),
            stats.GetWorldUnitLeadership(unit),
            statuses,
            permanentModifiers,
            []);
    }

    private static ImmutableArray<LeaderUpgradeDefinition> GetLeaderUpgrades(WorldPlayer? owner, IGameDefinitionProvider definitions)
    {
        if (owner is not null)
        {
            return definitions.GetLeaderUpgrades(owner.LordId);
        }
        else
        {
            return [];
        }
    }

    private static ImmutableArray<UnitModifier> GetScenarioModifiers(ImmutableArray<UnitModifier> modifiers)
    {
        return [.. modifiers.Where(modifier => modifier.Source is UnitModifierSource.Scenario)];
    }

    private static UnitDetailsViewModel Build(
        UnitDefinitionId definitionId,
        UnitDefinition definition,
        string name,
        UnitStats unitStats,
        UnitStats baseStats,
        AttackDetails attackDetails,
        AttackDetails? secondaryAttackDetails,
        AttackDetails? alternativeAttackDetails,
        BattleSide side,
        int hitpoints,
        int level,
        UnitExperience experience,
        bool isUpgradeBlocked,
        bool isTypeLocked,
        IGameDefinitionProvider definitions,
        IGameTextProvider texts,
        ImmutableArray<UnitWard> wards,
        int leadership,
        IReadOnlyList<UnitStatusViewModel> statuses,
        UnitPermanentModifierListViewModel permanentModifiers,
        IReadOnlyList<UnitBattleItemViewModel> battleItems)
    {
        StatValueViewModel damage;
        bool isMaxDamage;
        if (attackDetails.BaseStats.Heal > 0)
        {
            damage = new StatValueViewModel(TextSpans.FromText(attackDetails.BaseStats.Heal.ToString()), attackDetails.Stats.Heal - attackDetails.BaseStats.Heal);
            isMaxDamage = false;
        }
        else if (attackDetails.BaseStats.Damage > 0 && attackDetails.Stats.Damage > 0)
        {
            damage = new StatValueViewModel(TextSpans.FromText(attackDetails.BaseStats.Damage.ToString()), attackDetails.Stats.Damage - attackDetails.BaseStats.Damage);
            isMaxDamage = attackDetails.Stats.Damage >= attackDetails.Stats.MaxDamage;
        }
        else if (attackDetails.BaseStats.IncreaseDamagePercent > 0)
        {
            damage = new StatValueViewModel(TextSpans.FromText($"+{attackDetails.BaseStats.IncreaseDamagePercent}%"), attackDetails.Stats.IncreaseDamagePercent - attackDetails.BaseStats.IncreaseDamagePercent);
            isMaxDamage = false;
        }
        else if (attackDetails.BaseStats.ReduceDamagePercent > 0)
        {
            damage = new StatValueViewModel(TextSpans.FromText($"-{attackDetails.BaseStats.ReduceDamagePercent}%"), 0);
            isMaxDamage = false;
        }
        else if (attackDetails.BaseStats.ReduceInitiativePercent > 0)
        {
            damage = new StatValueViewModel(TextSpans.FromText($"-{attackDetails.BaseStats.ReduceInitiativePercent}%"), 0);
            isMaxDamage = false;
        }
        else if (alternativeAttackDetails is not null && alternativeAttackDetails.BaseStats.Damage > 0 && alternativeAttackDetails.Stats.Damage > 0)
        {
            damage = new StatValueViewModel(TextSpans.FromText(alternativeAttackDetails.BaseStats.Damage.ToString()), alternativeAttackDetails.Stats.Damage - alternativeAttackDetails.BaseStats.Damage);
            isMaxDamage = alternativeAttackDetails.Stats.Damage >= alternativeAttackDetails.Stats.MaxDamage;
        }
        else if (secondaryAttackDetails is not null && secondaryAttackDetails.BaseStats.Heal > 0)
        {
            damage = new StatValueViewModel(TextSpans.FromText(secondaryAttackDetails.BaseStats.Heal.ToString()), secondaryAttackDetails.Stats.Heal - secondaryAttackDetails.BaseStats.Heal);
            isMaxDamage = false;
        }
        else
        {
            damage = new StatValueViewModel(TextSpans.FromText("—"), 0);
            isMaxDamage = false;
        }

        UnitAttackViewModel? secondaryAttack;
        StatValueViewModel? secondaryAccuracy;
        UnitDamageOverTimeViewModel? damageOverTime;
        int? secondaryDamage;
        if (secondaryAttackDetails is not null)
        {
            secondaryAttack = new UnitAttackViewModel(
                FormatSecondaryAttack(secondaryAttackDetails),
                UnitAttackSourceViewModel.Create(secondaryAttackDetails.Stats.Source, definitions, texts),
                false,
                CreateDrain(secondaryAttackDetails),
                null);
            secondaryAccuracy = CreateAccuracy(secondaryAttackDetails);
            damageOverTime = UnitDamageOverTimeViewModel.Create(secondaryAttackDetails.Attack, secondaryAttackDetails.Stats.Damage);
            secondaryDamage = GetSecondaryDamage(secondaryAttackDetails);
        }
        else
        {
            secondaryAttack = null;
            secondaryAccuracy = null;
            damageOverTime = null;
            secondaryDamage = null;
        }

        UnitAttackViewModel? alternativeAttack;
        StatValueViewModel? alternativeTargets;
        StatValueViewModel? alternativeAccuracy;
        string? targetsNote;
        if (alternativeAttackDetails is not null)
        {
            GlobalText alternativeAttackName = texts.GetGlobalText(alternativeAttackDetails.Attack.NameTextId);

            alternativeAttack = new UnitAttackViewModel(
                Tr("or {0}", alternativeAttackName.Text),
                UnitAttackSourceViewModel.Create(alternativeAttackDetails.Stats.Source, definitions, texts),
                false,
                CreateDrain(alternativeAttackDetails),
                CreateCriticalHit(alternativeAttackDetails));
            alternativeTargets = new StatValueViewModel(UnitAttackFormatter.FormatTargets(alternativeAttackDetails.Stats.Reach, texts), 0);
            alternativeAccuracy = CreateAccuracy(alternativeAttackDetails);
            targetsNote = FormatReachNames(attackDetails.Stats.Reach, alternativeAttackDetails.Stats.Reach, texts);
        }
        else
        {
            alternativeAttack = null;
            alternativeTargets = null;
            alternativeAccuracy = null;
            targetsNote = UnitAttackFormatter.FormatReachName(attackDetails.Stats.Reach, texts);
        }

        int currentExperience;
        if (experience.IsMaxLevel)
        {
            currentExperience = experience.NextLevel;
        }
        else
        {
            currentExperience = experience.Current;
        }

        string? accuracyNote;
        if (attackDetails.Stats.AccuracyReductionPerTarget > 0)
        {
            accuracyNote = Tr("Reduced by {0}% with each target", attackDetails.Stats.AccuracyReductionPerTarget);
        }
        else
        {
            accuracyNote = null;
        }

        StatValueViewModel targets = new(UnitAttackFormatter.FormatTargets(attackDetails.Stats.Reach, texts), 0);

        List<StatRowViewModel> rows =
        [
            new(IconMoniker.Target, null, Tr("Targets"), targets, alternativeTargets, targetsNote, CreateReach(attackDetails, alternativeAttackDetails, side)),
            new(IconMoniker.Armor, null, Tr("Armor"), new StatValueViewModel(TextSpans.FromText(baseStats.Armor.ToString()), unitStats.Armor - baseStats.Armor), null, null, null),
            new(IconMoniker.Accuracy, null, Tr("Accuracy"), CreateAccuracy(attackDetails), secondaryAccuracy ?? alternativeAccuracy, accuracyNote, null),
            new(IconMoniker.Initiative, null, Tr("Initiative"), new StatValueViewModel(TextSpans.FromText(baseStats.Initiative.ToString()), unitStats.Initiative - baseStats.Initiative), null, null, null)
        ];

        StatRowViewModel? leadershipRow;
        if (definition.LeaderCategory is not null)
        {
            leadershipRow = new StatRowViewModel(IconMoniker.Leadership, null, Tr("Leadership"), new StatValueViewModel(TextSpans.FromText(leadership.ToString()), 0), null, null, null);
        }
        else
        {
            leadershipRow = null;
        }

        GlobalText description = texts.GetGlobalText(definition.DescriptionTextId);
        GlobalText attackName = texts.GetGlobalText(attackDetails.Attack.NameTextId);
        UnitAttackSourceViewModel attackSourceViewModel = UnitAttackSourceViewModel.Create(attackDetails.Stats.Source, definitions, texts);
        UnitAttackViewModel attackViewModel = new(attackName.Text, attackSourceViewModel, unitStats.AttacksTwice, CreateDrain(attackDetails), CreateCriticalHit(attackDetails));

        return new UnitDetailsViewModel(
            new AssetSpriteKey.UnitEventPortrait(ScenarioEventPortraitId.Unit(definitionId)) { ModId = definitions.ModId },
            name,
            GlobalTextFormatter.Format(description),
            level,
            hitpoints,
            unitStats.MaxHitpoints,
            currentExperience,
            experience.NextLevel,
            experience.IsMaxLevel,
            experience.IsPendingUpgrade && !isUpgradeBlocked,
            isUpgradeBlocked,
            isTypeLocked,
            attackViewModel,
            damage,
            isMaxDamage,
            damageOverTime,
            secondaryDamage,
            secondaryAttack,
            alternativeAttack,
            rows,
            CreateWardGrid(wards, UnitWardCategory.Always, definitions, texts),
            CreateWardGrid(wards, UnitWardCategory.Once, definitions, texts),
            leadershipRow,
            statuses,
            permanentModifiers,
            UnitSummonsViewModel.Create(attackDetails.Attack, definitions, texts),
            CreateWardGrid(GetGrantedWards(attackDetails.Stats, definitions), UnitWardCategory.Once, definitions, texts),
            battleItems);
    }

    private static IReadOnlyList<UnitBattleItemViewModel> CreateBattleItems(
        BattleState state,
        BattleUnit unit,
        UnitDefinition definition,
        IGameDefinitionProvider definitions,
        IGameTextProvider texts)
    {
        List<UnitBattleItemViewModel> items = [];

        if (unit.SummonerId is null && definition.LeaderCategory is not null)
        {
            foreach (BattleItem item in state.Items)
            {
                if (item.Side == unit.Side && !item.Used)
                {
                    ItemDefinition itemDefinition = definitions.GetItem(item.ItemId);

                    items.Add(new UnitBattleItemViewModel(
                        ItemIconResolver.Resolve(definitions, item.ItemId),
                        ItemFormatter.FormatName(definitions, texts, item.ItemId, item.Charges),
                        ItemFormatter.FormatCategory(itemDefinition.Category)));
                }
            }
        }

        return items;
    }

    private static ImmutableArray<UnitWard> GetGrantedWards(UnitAttackStats attackStats, IGameDefinitionProvider definitions)
    {
        ImmutableArray<UnitWard>.Builder wards = ImmutableArray.CreateBuilder<UnitWard>();

        foreach (UnitModifierDefinitionId modifierId in attackStats.WardModifierIds)
        {
            UnitModifierDefinition modifier = definitions.GetUnitModifier(modifierId);

            wards.AddRange(modifier.Effects.Wards);
        }

        return wards.ToImmutable();
    }

    private static UnitWardGridViewModel? CreateWardGrid(
        ImmutableArray<UnitWard> wards,
        UnitWardCategory category,
        IGameDefinitionProvider definitions,
        IGameTextProvider texts)
    {
        List<UnitWardItemViewModel> commonItems = [];
        List<UnitWardItemViewModel> extraItems = [];
        bool hasActive = false;

        foreach (Func<UnitWardCategory, UnitWard> type in CommonWardTypes)
        {
            UnitWard ward = type(category);
            bool isActive = wards.Contains(ward);

            commonItems.Add(UnitWardItemBuilder.Build(ward, isActive, definitions, texts));

            if (isActive)
            {
                hasActive = true;
            }
        }

        foreach (UnitWard ward in GetExtraWards(wards, category))
        {
            extraItems.Add(UnitWardItemBuilder.Build(ward, isActive: true, definitions, texts));
            hasActive = true;
        }

        if (hasActive)
        {
            return new UnitWardGridViewModel(commonItems, extraItems);
        }
        else
        {
            return null;
        }
    }

    private static IReadOnlyList<UnitWard> GetExtraWards(ImmutableArray<UnitWard> wards, UnitWardCategory category)
    {
        List<UnitWard> result = [];

        foreach (UnitWard ward in wards)
        {
            if (ward is UnitAttackSourceWard && ward.Category == category && !IsCommonWard(ward) && !result.Contains(ward))
            {
                result.Add(ward);
            }
        }

        foreach (UnitAttackType type in Enum.GetValues<UnitAttackType>())
        {
            UnitWard ward = new UnitAttackClassWard(type, category);

            if (wards.Contains(ward) && !IsCommonWard(ward))
            {
                result.Add(ward);
            }
        }

        return result;
    }

    private static bool IsCommonWard(UnitWard ward)
    {
        foreach (Func<UnitWardCategory, UnitWard> type in CommonWardTypes)
        {
            if (type(ward.Category) == ward)
            {
                return true;
            }
        }

        return false;
    }

    private static bool CheckUpgradeBlocked(
        UnitDefinitionId definitionId,
        bool isTypeLocked,
        UnitExperience experience,
        WorldPlayer? owner,
        IUnitStatsProvider stats)
    {
        if (owner is not null)
        {
            if (experience.IsMaxLevel)
            {
                return false;
            }
            else
            {
                UnitUpgrade upgrade = stats.GetUnitUpgrade(definitionId, isTypeLocked, owner.Buildings);

                return upgrade is UnitUpgrade.Blocked;
            }
        }
        else
        {
            return false;
        }
    }

    private static StatValueViewModel CreateAccuracy(AttackDetails attackDetails)
    {
        return new StatValueViewModel(
            TextSpans.FromText($"{attackDetails.BaseStats.Accuracy}%"),
            attackDetails.Stats.Accuracy - attackDetails.BaseStats.Accuracy);
    }

    private static StatValueViewModel? CreateCriticalHit(AttackDetails attackDetails)
    {
        if (attackDetails.Stats.CriticalHitDamagePercent > 0)
        {
            int damage = attackDetails.Stats.CriticalHitDamage;
            int baseDamage = attackDetails.BaseStats.CriticalHitDamage;

            return new StatValueViewModel(TextSpans.FromText(Tr("+{0} Critical damage", damage)), damage - baseDamage);
        }
        else
        {
            return null;
        }
    }

    private static StatValueViewModel? CreateDrain(AttackDetails attackDetails)
    {
        if (attackDetails.Stats.DrainPercent > 0)
        {
            return new StatValueViewModel(
                TextSpans.FromText(Tr("{0}% Drain", attackDetails.Stats.DrainPercent)),
                attackDetails.Stats.DrainPercent - attackDetails.BaseStats.DrainPercent);
        }
        else
        {
            return null;
        }
    }

    private static int? GetSecondaryDamage(AttackDetails attackDetails)
    {
        return attackDetails.Attack.Type switch
        {
            UnitAttackType.Damage => attackDetails.Stats.Damage,
            UnitAttackType.DrainLife => attackDetails.Stats.Damage,
            UnitAttackType.DrainLifeOverflow => attackDetails.Stats.Damage,
            UnitAttackType.Paralyze => null,
            UnitAttackType.Heal => null,
            UnitAttackType.Fear => null,
            UnitAttackType.IncreaseDamage => null,
            UnitAttackType.Petrify => null,
            UnitAttackType.ReduceDamage => null,
            UnitAttackType.ReduceInitiative => null,
            UnitAttackType.Poison => null,
            UnitAttackType.Frostbite => null,
            UnitAttackType.Revive => null,
            UnitAttackType.Cure => null,
            UnitAttackType.Summon => null,
            UnitAttackType.ReduceLevel => null,
            UnitAttackType.GiveAdditionalAttack => null,
            UnitAttackType.Doppelganger => null,
            UnitAttackType.TransformSelf => null,
            UnitAttackType.TransformEnemy => null,
            UnitAttackType.Blister => null,
            UnitAttackType.GiveProtection => null,
            UnitAttackType.ReduceArmor => null
        };
    }

    private static string FormatSecondaryAttack(AttackDetails attackDetails)
    {
        if (attackDetails.Stats.ReduceDamagePercent > 0)
        {
            return Tr("Reduce damage by {0}%", attackDetails.Stats.ReduceDamagePercent);
        }
        else if (attackDetails.Stats.ReduceInitiativePercent > 0)
        {
            return Tr("Reduce initiative by {0}%", attackDetails.Stats.ReduceInitiativePercent);
        }
        else
        {
            return UnitAttackFormatter.FormatType(attackDetails.Attack.Type);
        }
    }

    private static AttackReachViewModel? CreateReach(AttackDetails attackDetails, AttackDetails? alternativeAttackDetails, BattleSide side)
    {
        List<AttackReachDiagram> diagrams = [];

        diagrams.AddRange(CreateReachDiagrams(attackDetails, side));

        if (alternativeAttackDetails is not null)
        {
            diagrams.AddRange(CreateReachDiagrams(alternativeAttackDetails, side));
        }

        if (diagrams.Count > 0)
        {
            return new AttackReachViewModel(diagrams);
        }
        else
        {
            return null;
        }
    }

    private static IReadOnlyList<AttackReachDiagram> CreateReachDiagrams(AttackDetails attackDetails, BattleSide side)
    {
        UnitAttackReach reach = attackDetails.Stats.Reach;

        if (reach == UnitAttackReach.All ||
            reach == UnitAttackReach.Any ||
            reach == UnitAttackReach.Adjacent)
        {
            return [];
        }
        else
        {
            List<AttackReachDiagram> result = [];

            foreach (UnitAttackReachPreview preview in attackDetails.ReachPreviews)
            {
                result.Add(AttackReachDiagramBuilder.Build(preview, side));
            }

            return result;
        }
    }

    private static string? FormatReachNames(UnitAttackReach reach, UnitAttackReach alternativeReach, IGameTextProvider texts)
    {
        string? name = UnitAttackFormatter.FormatReachName(reach, texts);
        string? alternativeName = UnitAttackFormatter.FormatReachName(alternativeReach, texts);

        if (name == alternativeName)
        {
            return name;
        }
        else
        {
            if (name is null)
            {
                name = "—";
            }

            if (alternativeName is null)
            {
                alternativeName = "—";
            }

            return $"{name} / {alternativeName}";
        }
    }

    public override int GetHashCode()
    {
        HashCode hash = new();

        hash.Add(PortraitKey);
        hash.Add(Name);
        hash.Add(Description);
        hash.Add(Level);
        hash.Add(Hitpoints);
        hash.Add(MaxHitpoints);
        hash.Add(Experience);
        hash.Add(NextLevelExperience);
        hash.Add(IsMaxLevel);
        hash.Add(IsPendingUpgrade);
        hash.Add(IsUpgradeBlocked);
        hash.Add(IsTypeLocked);
        hash.Add(Attack);
        hash.Add(Damage);
        hash.Add(IsMaxDamage);
        hash.Add(DamageOverTime);
        hash.Add(SecondaryDamage);
        hash.Add(SecondaryAttack);
        hash.Add(AlternativeAttack);
        hash.AddSequence(Stats);
        hash.Add(Immunities);
        hash.Add(Wards);
        hash.Add(Leadership);
        hash.AddSequence(Statuses);
        hash.Add(PermanentModifiers);
        hash.Add(Summons);
        hash.Add(GrantedWards);
        hash.AddSequence(BattleItems);
        hash.Add(CanHover);

        return hash.ToHashCode();
    }
}
