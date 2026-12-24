using System.Collections.Immutable;

namespace Gallean.Engine.Tests;

public sealed class UnitStatsProviderTests
{
    [Test]
    public void ArmorTest()
    {
        UnitDefinition definition = TestHelpers.SimpleUnitDefinition("unit", maxHitpoints: 100, initiative: 50, damage: 25) with { Armor = 20 };
        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder().AddUnit(definition).Build();
        GlobalVariables globals = new();

        BattleUnit unit = new(new BattleUnitId(0), null, definition.Id, BattleSide.Defender, 100, 0, 0, 1, [], [], null, [], null, false);
        BattleState state = new BattleStateBuilder(definitions).Add(unit, GridPosition.FrontBottom).Build(BattleModifiers.None, TestHelpers.SimpleBattleInfo());

        UnitStats stats = new UnitStatsProvider(definitions, globals, GameScenarioProvider.Empty.Definition).GetBattleUnitStats(state, unit.Id);

        Assert.That(stats, Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 20,
            Regeneration: 5,
            Initiative: 50,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
    }

    [Test]
    public void NoArmorTest()
    {
        UnitDefinition definition = TestHelpers.SimpleUnitDefinition("unit", maxHitpoints: 100, initiative: 50, damage: 25);
        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder().AddUnit(definition).Build();
        GlobalVariables globals = new();

        BattleUnit unit = new(new BattleUnitId(0), null, definition.Id, BattleSide.Defender, 100, 0, 0, 1, [], [], null, [], null, false);
        BattleState state = new BattleStateBuilder(definitions).Add(unit, GridPosition.FrontBottom).Build(BattleModifiers.None, TestHelpers.SimpleBattleInfo());

        UnitStats stats = new UnitStatsProvider(definitions, globals, GameScenarioProvider.Empty.Definition).GetBattleUnitStats(state, unit.Id);

        Assert.That(stats, Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 0,
            Regeneration: 5,
            Initiative: 50,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
    }

    [Test]
    public void ShatteredArmorTest()
    {
        UnitDefinition definition = TestHelpers.SimpleUnitDefinition("unit", maxHitpoints: 100, initiative: 50, damage: 25) with { Armor = 50 };
        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder().AddUnit(definition).Build();
        GlobalVariables globals = new();

        BattleUnit unit = new(new BattleUnitId(0), null, definition.Id, BattleSide.Defender, 100, 0, 0, 1, [], [new BattleShatterArmorStatusEffect(30)], null, [], null, false);
        BattleState state = new BattleStateBuilder(definitions).Add(unit, GridPosition.FrontBottom).Build(BattleModifiers.None, TestHelpers.SimpleBattleInfo());

        UnitStats stats = new UnitStatsProvider(definitions, globals, GameScenarioProvider.Empty.Definition).GetBattleUnitStats(state, unit.Id);

        Assert.That(stats, Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 20,
            Regeneration: 5,
            Initiative: 50,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
    }

    [Test]
    public void FortificationLowArmorTest()
    {
        UnitDefinition definition = TestHelpers.SimpleUnitDefinition("unit", maxHitpoints: 100, initiative: 50, damage: 25) with { Armor = 10 };
        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder().AddUnit(definition).Build();
        GlobalVariables globals = new();

        BattleUnit unit = new(new BattleUnitId(0), null, definition.Id, BattleSide.Defender, 100, 0, 0, 1, [], [new BattleFortificationStatusEffect(30)], null, [], null, false);
        BattleState state = new BattleStateBuilder(definitions).Add(unit, GridPosition.FrontBottom).Build(BattleModifiers.None, TestHelpers.SimpleBattleInfo());

        UnitStats stats = new UnitStatsProvider(definitions, globals, GameScenarioProvider.Empty.Definition).GetBattleUnitStats(state, unit.Id);

        Assert.That(stats, Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 30,
            Regeneration: 5,
            Initiative: 50,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
    }

    [Test]
    public void FortificationHighArmorTest()
    {
        UnitDefinition definition = TestHelpers.SimpleUnitDefinition("unit", maxHitpoints: 100, initiative: 50, damage: 25) with { Armor = 45 };
        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder().AddUnit(definition).Build();
        GlobalVariables globals = new();

        BattleUnit unit = new(new BattleUnitId(0), null, definition.Id, BattleSide.Defender, 100, 0, 0, 1, [], [new BattleFortificationStatusEffect(30)], null, [], null, false);
        BattleState state = new BattleStateBuilder(definitions).Add(unit, GridPosition.FrontBottom).Build(BattleModifiers.None, TestHelpers.SimpleBattleInfo());

        UnitStats stats = new UnitStatsProvider(definitions, globals, GameScenarioProvider.Empty.Definition).GetBattleUnitStats(state, unit.Id);

        Assert.That(stats, Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 45,
            Regeneration: 5,
            Initiative: 50,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
    }

    [Test]
    public void FortificationShatterTest()
    {
        UnitDefinition definition = TestHelpers.SimpleUnitDefinition("unit", maxHitpoints: 100, initiative: 50, damage: 25) with { Armor = 45 };
        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder().AddUnit(definition).Build();
        GlobalVariables globals = new();

        BattleUnit unit = new(new BattleUnitId(0), null, definition.Id, BattleSide.Defender, 100, 0, 0, 1, [], [new BattleFortificationStatusEffect(30), new BattleShatterArmorStatusEffect(45)], null, [], null, false);
        BattleState state = new BattleStateBuilder(definitions).Add(unit, GridPosition.FrontBottom).Build(BattleModifiers.None, TestHelpers.SimpleBattleInfo());

        UnitStats stats = new UnitStatsProvider(definitions, globals, GameScenarioProvider.Empty.Definition).GetBattleUnitStats(state, unit.Id);

        Assert.That(stats, Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 30,
            Regeneration: 5,
            Initiative: 50,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
    }

    [Test]
    public void FortificationModifierTest()
    {
        UnitDefinition definition = TestHelpers.SimpleUnitDefinition("unit", maxHitpoints: 100, initiative: 50, damage: 25) with { Armor = 45 };
        UnitModifierDefinition protection = TestHelpers.SimpleModifier("protection") with { Effects = TestHelpers.SimpleModifierEffects() with { Armor = new UnitStatModifier(30, 0, 0) } };
        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder().AddUnit(definition).AddUnitModifier(protection).Build();
        GlobalVariables globals = new();

        BattleUnit unit = new(new BattleUnitId(0), null, definition.Id, BattleSide.Defender, 100, 0, 0, 1, [UnitModifier.FromFortification(protection.Id)], [new BattleFortificationStatusEffect(30)], null, [], null, false);
        BattleState state = new BattleStateBuilder(definitions).Add(unit, GridPosition.FrontBottom).Build(BattleModifiers.None, TestHelpers.SimpleBattleInfo());

        UnitStats stats = new UnitStatsProvider(definitions, globals, GameScenarioProvider.Empty.Definition).GetBattleUnitStats(state, unit.Id);

        Assert.That(stats, Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 75,
            Regeneration: 5,
            Initiative: 50,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
    }

    [Test]
    public void FortificationModifierCappedTest()
    {
        UnitDefinition definition = TestHelpers.SimpleUnitDefinition("unit", maxHitpoints: 100, initiative: 50, damage: 25) with { Armor = 80 };
        UnitModifierDefinition protection = TestHelpers.SimpleModifier("protection") with { Effects = TestHelpers.SimpleModifierEffects() with { Armor = new UnitStatModifier(30, 0, 0) } };
        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder().AddUnit(definition).AddUnitModifier(protection).Build();
        GlobalVariables globals = new();

        BattleUnit unit = new(new BattleUnitId(0), null, definition.Id, BattleSide.Defender, 100, 0, 0, 1, [UnitModifier.FromFortification(protection.Id)], [new BattleFortificationStatusEffect(30)], null, [], null, false);
        BattleState state = new BattleStateBuilder(definitions).Add(unit, GridPosition.FrontBottom).Build(BattleModifiers.None, TestHelpers.SimpleBattleInfo());

        UnitStats stats = new UnitStatsProvider(definitions, globals, GameScenarioProvider.Empty.Definition).GetBattleUnitStats(state, unit.Id);

        Assert.That(stats, Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 90,
            Regeneration: 5,
            Initiative: 50,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
    }

    [Test]
    public void FortificationModifierShatterTest()
    {
        UnitDefinition definition = TestHelpers.SimpleUnitDefinition("unit", maxHitpoints: 100, initiative: 50, damage: 25) with { Armor = 45 };
        UnitModifierDefinition protection = TestHelpers.SimpleModifier("protection") with { Effects = TestHelpers.SimpleModifierEffects() with { Armor = new UnitStatModifier(30, 0, 0) } };
        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder().AddUnit(definition).AddUnitModifier(protection).Build();
        GlobalVariables globals = new();

        BattleUnit unit = new(new BattleUnitId(0), null, definition.Id, BattleSide.Defender, 100, 0, 0, 1, [UnitModifier.FromFortification(protection.Id)], [new BattleFortificationStatusEffect(30), new BattleShatterArmorStatusEffect(60)], null, [], null, false);
        BattleState state = new BattleStateBuilder(definitions).Add(unit, GridPosition.FrontBottom).Build(BattleModifiers.None, TestHelpers.SimpleBattleInfo());

        UnitStats stats = new UnitStatsProvider(definitions, globals, GameScenarioProvider.Empty.Definition).GetBattleUnitStats(state, unit.Id);

        Assert.That(stats, Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 30,
            Regeneration: 5,
            Initiative: 50,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
    }

    [Test]
    public void DefendTest()
    {
        UnitDefinition definition = TestHelpers.SimpleUnitDefinition("unit", maxHitpoints: 100, initiative: 50, damage: 25) with { Armor = 20 };
        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder().AddUnit(definition).Build();
        GlobalVariables globals = new();

        BattleUnit unit = new(new BattleUnitId(0), null, definition.Id, BattleSide.Defender, 100, 0, 0, 1, [], [new BattleDefendStatusEffect()], null, [], null, false);
        BattleState state = new BattleStateBuilder(definitions).Add(unit, GridPosition.FrontBottom).Build(BattleModifiers.None, TestHelpers.SimpleBattleInfo());

        UnitStats stats = new UnitStatsProvider(definitions, globals, GameScenarioProvider.Empty.Definition).GetBattleUnitStats(state, unit.Id);

        Assert.That(stats, Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 60,
            Regeneration: 5,
            Initiative: 50,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
    }

    [Test]
    public void DefendCappedTest()
    {
        UnitDefinition definition = TestHelpers.SimpleUnitDefinition("unit", maxHitpoints: 100, initiative: 50, damage: 25) with { Armor = 85 };
        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder().AddUnit(definition).Build();
        GlobalVariables globals = new();

        BattleUnit unit = new(new BattleUnitId(0), null, definition.Id, BattleSide.Defender, 100, 0, 0, 1, [], [new BattleDefendStatusEffect()], null, [], null, false);
        BattleState state = new BattleStateBuilder(definitions).Add(unit, GridPosition.FrontBottom).Build(BattleModifiers.None, TestHelpers.SimpleBattleInfo());

        UnitStats stats = new UnitStatsProvider(definitions, globals, GameScenarioProvider.Empty.Definition).GetBattleUnitStats(state, unit.Id);

        Assert.That(stats, Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 90,
            Regeneration: 5,
            Initiative: 50,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
    }

    [Test]
    public void DefendWithoutArmorTest()
    {
        UnitDefinition definition = TestHelpers.SimpleUnitDefinition("unit", maxHitpoints: 100, initiative: 50, damage: 25);
        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder().AddUnit(definition).Build();
        GlobalVariables globals = new();

        BattleUnit unit = new(new BattleUnitId(0), null, definition.Id, BattleSide.Defender, 100, 0, 0, 1, [], [new BattleDefendStatusEffect()], null, [], null, false);
        BattleState state = new BattleStateBuilder(definitions).Add(unit, GridPosition.FrontBottom).Build(BattleModifiers.None, TestHelpers.SimpleBattleInfo());

        UnitStats stats = new UnitStatsProvider(definitions, globals, GameScenarioProvider.Empty.Definition).GetBattleUnitStats(state, unit.Id);

        Assert.That(stats, Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 50,
            Regeneration: 5,
            Initiative: 50,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
    }

    [Test]
    public void DefendAfterFortificationTest()
    {
        UnitDefinition definition = TestHelpers.SimpleUnitDefinition("unit", maxHitpoints: 100, initiative: 50, damage: 25) with { Armor = 10 };
        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder().AddUnit(definition).Build();
        GlobalVariables globals = new();

        BattleUnit unit = new(new BattleUnitId(0), null, definition.Id, BattleSide.Defender, 100, 0, 0, 1, [], [new BattleFortificationStatusEffect(50), new BattleDefendStatusEffect()], null, [], null, false);
        BattleState state = new BattleStateBuilder(definitions).Add(unit, GridPosition.FrontBottom).Build(BattleModifiers.None, TestHelpers.SimpleBattleInfo());

        UnitStats stats = new UnitStatsProvider(definitions, globals, GameScenarioProvider.Empty.Definition).GetBattleUnitStats(state, unit.Id);

        Assert.That(stats, Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 75,
            Regeneration: 5,
            Initiative: 50,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
    }

    [Test]
    public void BoostAndLowerDamageTest()
    {
        UnitDefinition definition = TestHelpers.SimpleUnitDefinition("unit", maxHitpoints: 100, initiative: 50, damage: 101);
        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder().AddUnit(definition).Build();
        GlobalVariables globals = new();

        BattleUnit unit = new(new BattleUnitId(0), null, definition.Id, BattleSide.Attacker, 100, 0, 0, 1, [], [new BattleIncreaseDamageStatusEffect(25, false), new BattleReduceDamageStatusEffect(50, false)], null, [], null, false);
        BattleState state = new BattleStateBuilder(definitions).Add(unit, GridPosition.FrontBottom).Build(BattleModifiers.None, TestHelpers.SimpleBattleInfo());

        UnitAttackStats stats = new UnitStatsProvider(definitions, globals, GameScenarioProvider.Empty.Definition).GetBattleAttackStats(state, unit.Id, definition.Attack);

        Assert.That(stats, Is.EqualTo(new UnitAttackStats(
            Source: UnitAttackSource.Weapon,
            Reach: UnitAttackReach.Any,
            IsInfinite: false,
            InfiniteChancePercent: 0,
            Accuracy: 100,
            AccuracyReductionPerTarget: 0,
            Damage: 76,
            MaxDamage: 300,
            Heal: 0,
            DrainPercent: 0,
            IncreaseDamagePercent: 0,
            ReduceDamagePercent: 0,
            ReduceInitiativePercent: 0,
            CriticalHitDamagePercent: 0,
            CriticalHitAccuracy: 0,
            CriticalHitDamage: 0,
            DamageRatio: new UnitAttackDamageRatio.Additional(100),
            DamageShare: 1.0,
            WardModifierIds: [])));
    }

    [Test]
    public void ReduceInitiativeTest()
    {
        UnitDefinition definition = TestHelpers.SimpleUnitDefinition("unit", maxHitpoints: 100, initiative: 50, damage: 10);
        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder().AddUnit(definition).Build();
        GlobalVariables globals = new();

        BattleUnit unit = new(new BattleUnitId(0), null, definition.Id, BattleSide.Attacker, 100, 0, 0, 1, [], [new BattleReduceInitiativeStatusEffect(50, false)], null, [], null, false);
        BattleState state = new BattleStateBuilder(definitions).Add(unit, GridPosition.FrontBottom).Build(BattleModifiers.None, TestHelpers.SimpleBattleInfo());
        UnitStatsProvider provider = new(definitions, globals, GameScenarioProvider.Empty.Definition);

        Assert.That(provider.GetBattleUnitInitiative(state, unit.Id, 9), Is.EqualTo(30));
        Assert.That(provider.GetBattleUnitInitiative(state, unit.Id, 0), Is.EqualTo(25));
    }

    [Test]
    public void BoostedEquipmentAttackTest()
    {
        UnitDefinition definition = TestHelpers.SimpleUnitDefinition("unit", maxHitpoints: 100, initiative: 50, damage: 10);
        UnitAttackDefinition weapon = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("weapon"), initiative: 50, damage: 41, accuracy: 80, reach: UnitAttackReach.Any);
        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder().AddUnit(definition).Build();
        GlobalVariables globals = new();

        BattleUnit unit = new(new BattleUnitId(0), null, definition.Id, BattleSide.Attacker, 100, 0, 0, 1, [], [new BattleIncreaseDamageStatusEffect(50, false)], null, [weapon.Id], null, false);
        BattleState state = new BattleStateBuilder(definitions).Add(unit, GridPosition.FrontBottom).Build(BattleModifiers.None, TestHelpers.SimpleBattleInfo());

        UnitAttackStats stats = new UnitStatsProvider(definitions, globals, GameScenarioProvider.Empty.Definition).GetBattleAttackStats(state, unit.Id, weapon);

        Assert.That(stats, Is.EqualTo(new UnitAttackStats(
            Source: UnitAttackSource.Weapon,
            Reach: UnitAttackReach.Any,
            IsInfinite: false,
            InfiniteChancePercent: 0,
            Accuracy: 80,
            AccuracyReductionPerTarget: 0,
            Damage: 61,
            MaxDamage: 300,
            Heal: 0,
            DrainPercent: 0,
            IncreaseDamagePercent: 0,
            ReduceDamagePercent: 0,
            ReduceInitiativePercent: 0,
            CriticalHitDamagePercent: 0,
            CriticalHitAccuracy: 0,
            CriticalHitDamage: 0,
            DamageRatio: new UnitAttackDamageRatio.Additional(100),
            DamageShare: 1.0,
            WardModifierIds: [])));
    }

    [Test]
    public void BoostedItemAttackTest()
    {
        UnitDefinition definition = TestHelpers.SimpleUnitDefinition("unit", maxHitpoints: 100, initiative: 50, damage: 10);
        UnitAttackDefinition weapon = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("weapon"), initiative: 50, damage: 41, accuracy: 80, reach: UnitAttackReach.Any);
        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder().AddUnit(definition).Build();
        GlobalVariables globals = new();

        BattleUnit unit = new(new BattleUnitId(0), null, definition.Id, BattleSide.Attacker, 100, 0, 0, 1, [], [new BattleIncreaseDamageStatusEffect(50, false)], null, [], null, false);
        BattleState state = new BattleStateBuilder(definitions).Add(unit, GridPosition.FrontBottom).Build(BattleModifiers.None, TestHelpers.SimpleBattleInfo());

        UnitAttackStats stats = new UnitStatsProvider(definitions, globals, GameScenarioProvider.Empty.Definition).GetBattleAttackStats(state, unit.Id, weapon);

        Assert.That(stats, Is.EqualTo(new UnitAttackStats(
            Source: UnitAttackSource.Weapon,
            Reach: UnitAttackReach.Any,
            IsInfinite: false,
            InfiniteChancePercent: 0,
            Accuracy: 80,
            AccuracyReductionPerTarget: 0,
            Damage: 61,
            MaxDamage: 300,
            Heal: 0,
            DrainPercent: 0,
            IncreaseDamagePercent: 0,
            ReduceDamagePercent: 0,
            ReduceInitiativePercent: 0,
            CriticalHitDamagePercent: 0,
            CriticalHitAccuracy: 0,
            CriticalHitDamage: 0,
            DamageRatio: new UnitAttackDamageRatio.Additional(100),
            DamageShare: 1.0,
            WardModifierIds: [])));
    }

    [Test]
    public void TransformedExperienceTest()
    {
        UnitDefinition originalDefinition = TestHelpers.SimpleUnitDefinition("original", maxHitpoints: 100, initiative: 50, damage: 25);
        UnitDefinition transformedDefinition = TestHelpers.SimpleUnitDefinition("transformed", maxHitpoints: 30, initiative: 40, damage: 5) with { ExperienceNextLevel = 100 };
        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder().AddUnit(originalDefinition).AddUnit(transformedDefinition).Build();
        GlobalVariables globals = new();

        BattleUnit unit = new(new BattleUnitId(0), null, transformedDefinition.Id, BattleSide.Defender, 30, 500, 0, 1, [], [new BattleTransformStatusEffect(BattleTransformType.Transform, originalDefinition.Id, 1, null)], null, [], null, false);
        BattleState state = new BattleStateBuilder(definitions).Add(unit, GridPosition.FrontBottom).Build(BattleModifiers.None, TestHelpers.SimpleBattleInfo());

        UnitExperience experience = new UnitStatsProvider(definitions, globals, GameScenarioProvider.Empty.Definition).GetBattleUnitExperience(state, unit.Id);

        Assert.That(experience, Is.EqualTo(new UnitExperience(Current: 0, NextLevel: 100, IsMaxLevel: false, IsPendingUpgrade: false)));
    }

    [Test]
    public void WorldSecondaryAttackTest()
    {
        UnitAttackDefinition poison = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("poison"), initiative: 50, damage: 10, accuracy: 80, reach: UnitAttackReach.Any) with { Type = UnitAttackType.Poison };
        UnitDefinition definition = TestHelpers.SimpleUnitDefinition("unit", maxHitpoints: 100, initiative: 50, damage: 25) with { SecondaryAttack = poison };
        UnitModifierDefinition might = TestHelpers.SimpleModifier("might") with { Effects = TestHelpers.SimpleModifierEffects() with { Damage = new UnitStatModifier(0, 100, 0) } };
        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder().AddUnit(definition).AddUnitModifier(might).Build();
        GlobalVariables globals = new();

        WorldUnit unit = TestHelpers.SimpleUnit(new WorldUnitId("unit"), definition) with { Modifiers = [UnitModifier.Permanent(might.Id)] };
        UnitStatsProvider provider = new(definitions, globals, GameScenarioProvider.Empty.Definition);

        Assert.That(provider.GetWorldAttackStats(unit, definition.Attack), Is.EqualTo(new UnitAttackStats(
            Source: UnitAttackSource.Weapon,
            Reach: UnitAttackReach.Any,
            IsInfinite: false,
            InfiniteChancePercent: 0,
            Accuracy: 100,
            AccuracyReductionPerTarget: 0,
            Damage: 50,
            MaxDamage: 300,
            Heal: 0,
            DrainPercent: 0,
            IncreaseDamagePercent: 0,
            ReduceDamagePercent: 0,
            ReduceInitiativePercent: 0,
            CriticalHitDamagePercent: 0,
            CriticalHitAccuracy: 0,
            CriticalHitDamage: 0,
            DamageRatio: new UnitAttackDamageRatio.Additional(100),
            DamageShare: 1.0,
            WardModifierIds: [])));
        Assert.That(provider.GetWorldAttackStats(unit, poison), Is.EqualTo(new UnitAttackStats(
            Source: UnitAttackSource.Weapon,
            Reach: UnitAttackReach.Any,
            IsInfinite: false,
            InfiniteChancePercent: 0,
            Accuracy: 80,
            AccuracyReductionPerTarget: 0,
            Damage: 10,
            MaxDamage: 300,
            Heal: 0,
            DrainPercent: 0,
            IncreaseDamagePercent: 0,
            ReduceDamagePercent: 0,
            ReduceInitiativePercent: 0,
            CriticalHitDamagePercent: 0,
            CriticalHitAccuracy: 0,
            CriticalHitDamage: 0,
            DamageRatio: new UnitAttackDamageRatio.Additional(100),
            DamageShare: 1.0,
            WardModifierIds: [])));
    }

    [Test]
    public void WorldIncreaseDamageAttackTest()
    {
        UnitAttackDefinition boost = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("boost"), initiative: 50, damage: 0, accuracy: 100, reach: UnitAttackReach.Any) with
        {
            Type = UnitAttackType.IncreaseDamage,
            Level = 3
        };
        UnitDefinition definition = TestHelpers.SimpleUnitDefinition("booster", maxHitpoints: 50, initiative: 50, damage: 0) with { Attack = boost };
        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder().AddUnit(definition).Build();
        GlobalVariables globals = new();

        WorldUnit unit = TestHelpers.SimpleUnit(new WorldUnitId("booster"), definition);
        UnitStatsProvider provider = new(definitions, globals, GameScenarioProvider.Empty.Definition);

        Assert.That(provider.GetWorldAttackStats(unit, boost), Is.EqualTo(new UnitAttackStats(
            Source: UnitAttackSource.Weapon,
            Reach: UnitAttackReach.Any,
            IsInfinite: false,
            InfiniteChancePercent: 0,
            Accuracy: 100,
            AccuracyReductionPerTarget: 0,
            Damage: 0,
            MaxDamage: 300,
            Heal: 0,
            DrainPercent: 0,
            IncreaseDamagePercent: 75,
            ReduceDamagePercent: 0,
            ReduceInitiativePercent: 0,
            CriticalHitDamagePercent: 0,
            CriticalHitAccuracy: 0,
            CriticalHitDamage: 0,
            DamageRatio: new UnitAttackDamageRatio.Additional(100),
            DamageShare: 1.0,
            WardModifierIds: [])));
    }

    [Test]
    public void WorldReduceDamageAttackTest()
    {
        UnitAttackDefinition weaken = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("weaken"), initiative: 50, damage: 0, accuracy: 80, reach: UnitAttackReach.Any) with
        {
            Type = UnitAttackType.ReduceDamage,
            Level = 2
        };
        UnitDefinition definition = TestHelpers.SimpleUnitDefinition("witch", maxHitpoints: 50, initiative: 50, damage: 0) with { Attack = weaken };
        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder().AddUnit(definition).Build();
        GlobalVariables globals = new();

        WorldUnit unit = TestHelpers.SimpleUnit(new WorldUnitId("witch"), definition);
        UnitStatsProvider provider = new(definitions, globals, GameScenarioProvider.Empty.Definition);

        Assert.That(provider.GetWorldAttackStats(unit, weaken), Is.EqualTo(new UnitAttackStats(
            Source: UnitAttackSource.Weapon,
            Reach: UnitAttackReach.Any,
            IsInfinite: false,
            InfiniteChancePercent: 0,
            Accuracy: 80,
            AccuracyReductionPerTarget: 0,
            Damage: 0,
            MaxDamage: 300,
            Heal: 0,
            DrainPercent: 0,
            IncreaseDamagePercent: 0,
            ReduceDamagePercent: 33,
            ReduceInitiativePercent: 0,
            CriticalHitDamagePercent: 0,
            CriticalHitAccuracy: 0,
            CriticalHitDamage: 0,
            DamageRatio: new UnitAttackDamageRatio.Additional(100),
            DamageShare: 1.0,
            WardModifierIds: [])));
    }

    [Test]
    public void WorldReduceInitiativeAttackTest()
    {
        UnitAttackDefinition slow = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("slow"), initiative: 50, damage: 0, accuracy: 80, reach: UnitAttackReach.Any) with
        {
            Type = UnitAttackType.ReduceInitiative,
            Level = 1
        };
        UnitDefinition definition = TestHelpers.SimpleUnitDefinition("witch", maxHitpoints: 50, initiative: 50, damage: 0) with { Attack = slow };
        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder().AddUnit(definition).Build();
        GlobalVariables globals = new();

        WorldUnit unit = TestHelpers.SimpleUnit(new WorldUnitId("witch"), definition);
        UnitStatsProvider provider = new(definitions, globals, GameScenarioProvider.Empty.Definition);

        Assert.That(provider.GetWorldAttackStats(unit, slow), Is.EqualTo(new UnitAttackStats(
            Source: UnitAttackSource.Weapon,
            Reach: UnitAttackReach.Any,
            IsInfinite: false,
            InfiniteChancePercent: 0,
            Accuracy: 80,
            AccuracyReductionPerTarget: 0,
            Damage: 0,
            MaxDamage: 300,
            Heal: 0,
            DrainPercent: 0,
            IncreaseDamagePercent: 0,
            ReduceDamagePercent: 0,
            ReduceInitiativePercent: 50,
            CriticalHitDamagePercent: 0,
            CriticalHitAccuracy: 0,
            CriticalHitDamage: 0,
            DamageRatio: new UnitAttackDamageRatio.Additional(100),
            DamageShare: 1.0,
            WardModifierIds: [])));
    }

    [Test]
    public void AccuracyReductionPerTargetTest()
    {
        UnitDefinition archmage = TestHelpers.SimpleUnitDefinition("archmage", maxHitpoints: 30, initiative: 50, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("archmage"), 50, 5, accuracy: 90, reach: UnitAttackReach.All),
            Category = UnitCategory.Leader,
            LeaderCategory = UnitLeaderCategory.Mage
        };
        UnitDefinition mage = TestHelpers.SimpleUnitDefinition("mage", maxHitpoints: 30, initiative: 50, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("mage"), 50, 5, accuracy: 90, reach: UnitAttackReach.All)
        };
        UnitAttackDefinition crystal = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("crystal"), initiative: 50, damage: 0, accuracy: 80, reach: UnitAttackReach.Any) with { Type = UnitAttackType.Paralyze };
        WorldRaceDefinition race = new(
            WorldRace.Human,
            new GlobalTextId("Empire"),
            new WorldResourceSet(100, 0, 0, 25, 0, 0),
            WorldMapTerrain.Human,
            true,
            35,
            null,
            [],
            [archmage.Id],
            [],
            0,
            0);
        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder().AddUnit(archmage).AddUnit(mage).AddRace(race).Build();
        GlobalVariables globals = new();

        WorldUnit archmageUnit = TestHelpers.SimpleUnit(new WorldUnitId("archmage"), archmage);
        WorldUnit mageUnit = TestHelpers.SimpleUnit(new WorldUnitId("mage"), mage);
        UnitStatsProvider provider = new(definitions, globals, GameScenarioProvider.Empty.Definition);

        Assert.That(provider.GetWorldAttackStats(archmageUnit, archmage.Attack), Is.EqualTo(new UnitAttackStats(
            Source: UnitAttackSource.Weapon,
            Reach: UnitAttackReach.All,
            IsInfinite: false,
            InfiniteChancePercent: 0,
            Accuracy: 90,
            AccuracyReductionPerTarget: 10,
            Damage: 5,
            MaxDamage: 300,
            Heal: 0,
            DrainPercent: 0,
            IncreaseDamagePercent: 0,
            ReduceDamagePercent: 0,
            ReduceInitiativePercent: 0,
            CriticalHitDamagePercent: 0,
            CriticalHitAccuracy: 0,
            CriticalHitDamage: 0,
            DamageRatio: new UnitAttackDamageRatio.Additional(100),
            DamageShare: 1.0,
            WardModifierIds: [])));
        Assert.That(provider.GetWorldAttackStats(archmageUnit, crystal), Is.EqualTo(new UnitAttackStats(
            Source: UnitAttackSource.Weapon,
            Reach: UnitAttackReach.Any,
            IsInfinite: false,
            InfiniteChancePercent: 0,
            Accuracy: 80,
            AccuracyReductionPerTarget: 10,
            Damage: 0,
            MaxDamage: 300,
            Heal: 0,
            DrainPercent: 0,
            IncreaseDamagePercent: 0,
            ReduceDamagePercent: 0,
            ReduceInitiativePercent: 0,
            CriticalHitDamagePercent: 0,
            CriticalHitAccuracy: 0,
            CriticalHitDamage: 0,
            DamageRatio: new UnitAttackDamageRatio.Additional(100),
            DamageShare: 1.0,
            WardModifierIds: [])));
        Assert.That(provider.GetWorldAttackStats(mageUnit, mage.Attack), Is.EqualTo(new UnitAttackStats(
            Source: UnitAttackSource.Weapon,
            Reach: UnitAttackReach.All,
            IsInfinite: false,
            InfiniteChancePercent: 0,
            Accuracy: 90,
            AccuracyReductionPerTarget: 0,
            Damage: 5,
            MaxDamage: 300,
            Heal: 0,
            DrainPercent: 0,
            IncreaseDamagePercent: 0,
            ReduceDamagePercent: 0,
            ReduceInitiativePercent: 0,
            CriticalHitDamagePercent: 0,
            CriticalHitAccuracy: 0,
            CriticalHitDamage: 0,
            DamageRatio: new UnitAttackDamageRatio.Additional(100),
            DamageShare: 1.0,
            WardModifierIds: [])));
    }

    [Test]
    public void WorldCriticalHitAttackTest()
    {
        UnitAttackDefinition drain = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("drain"), initiative: 50, damage: 40, accuracy: 80, reach: UnitAttackReach.Adjacent) with
        {
            Type = UnitAttackType.DrainLife,
            HasCriticalHit = true
        };
        UnitDefinition savage = TestHelpers.SimpleUnitDefinition("savage", maxHitpoints: 210, initiative: 35, damage: 100) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("club"), initiative: 35, damage: 100, accuracy: 80, reach: UnitAttackReach.Adjacent) with { HasCriticalHit = true }
        };
        UnitDefinition vampire = TestHelpers.SimpleUnitDefinition("vampire", maxHitpoints: 100, initiative: 50, damage: 40) with { Attack = drain };
        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder().AddUnit(savage).AddUnit(vampire).Build();
        GlobalVariables globals = new();

        UnitStatsProvider provider = new(definitions, globals, GameScenarioProvider.Empty.Definition);

        Assert.That(provider.GetWorldAttackStats(TestHelpers.SimpleUnit(new WorldUnitId("savage"), savage), savage.Attack), Is.EqualTo(new UnitAttackStats(
            Source: UnitAttackSource.Weapon,
            Reach: UnitAttackReach.Adjacent,
            IsInfinite: false,
            InfiniteChancePercent: 0,
            Accuracy: 80,
            AccuracyReductionPerTarget: 0,
            Damage: 100,
            MaxDamage: 300,
            Heal: 0,
            DrainPercent: 0,
            IncreaseDamagePercent: 0,
            ReduceDamagePercent: 0,
            ReduceInitiativePercent: 0,
            CriticalHitDamagePercent: 5,
            CriticalHitAccuracy: 100,
            CriticalHitDamage: 5,
            DamageRatio: new UnitAttackDamageRatio.Additional(100),
            DamageShare: 1.0,
            WardModifierIds: [])));
        Assert.That(provider.GetWorldAttackStats(TestHelpers.SimpleUnit(new WorldUnitId("vampire"), vampire), drain), Is.EqualTo(new UnitAttackStats(
            Source: UnitAttackSource.Weapon,
            Reach: UnitAttackReach.Adjacent,
            IsInfinite: false,
            InfiniteChancePercent: 0,
            Accuracy: 80,
            AccuracyReductionPerTarget: 0,
            Damage: 40,
            MaxDamage: 300,
            Heal: 0,
            DrainPercent: 50,
            IncreaseDamagePercent: 0,
            ReduceDamagePercent: 0,
            ReduceInitiativePercent: 0,
            CriticalHitDamagePercent: 0,
            CriticalHitAccuracy: 0,
            CriticalHitDamage: 0,
            DamageRatio: new UnitAttackDamageRatio.Additional(100),
            DamageShare: 1.0,
            WardModifierIds: [])));
    }

    [Test]
    public void WorldCriticalHitAbilityTest()
    {
        UnitDefinition definition = TestHelpers.SimpleUnitDefinition("unit", maxHitpoints: 100, initiative: 50, damage: 60);
        UnitAttackDefinition talisman = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("talisman"), initiative: 50, damage: 40, accuracy: 80, reach: UnitAttackReach.Any);
        UnitModifierDefinition criticalHit = TestHelpers.SimpleModifier("critical") with { Effects = TestHelpers.SimpleModifierEffects() with { LeaderAbilities = LeaderAbility.CriticalHit } };
        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder().AddUnit(definition).AddUnitModifier(criticalHit).Build();
        GlobalVariables globals = new();

        WorldUnit unit = TestHelpers.SimpleUnit(new WorldUnitId("unit"), definition) with { Modifiers = [UnitModifier.Permanent(criticalHit.Id)] };
        UnitStatsProvider provider = new(definitions, globals, GameScenarioProvider.Empty.Definition);

        Assert.That(provider.GetWorldAttackStats(unit, definition.Attack), Is.EqualTo(new UnitAttackStats(
            Source: UnitAttackSource.Weapon,
            Reach: UnitAttackReach.Any,
            IsInfinite: false,
            InfiniteChancePercent: 0,
            Accuracy: 100,
            AccuracyReductionPerTarget: 0,
            Damage: 60,
            MaxDamage: 300,
            Heal: 0,
            DrainPercent: 0,
            IncreaseDamagePercent: 0,
            ReduceDamagePercent: 0,
            ReduceInitiativePercent: 0,
            CriticalHitDamagePercent: 5,
            CriticalHitAccuracy: 100,
            CriticalHitDamage: 3,
            DamageRatio: new UnitAttackDamageRatio.Additional(100),
            DamageShare: 1.0,
            WardModifierIds: [])));
        Assert.That(provider.GetWorldAttackStats(unit, talisman), Is.EqualTo(new UnitAttackStats(
            Source: UnitAttackSource.Weapon,
            Reach: UnitAttackReach.Any,
            IsInfinite: false,
            InfiniteChancePercent: 0,
            Accuracy: 80,
            AccuracyReductionPerTarget: 0,
            Damage: 40,
            MaxDamage: 300,
            Heal: 0,
            DrainPercent: 0,
            IncreaseDamagePercent: 0,
            ReduceDamagePercent: 0,
            ReduceInitiativePercent: 0,
            CriticalHitDamagePercent: 5,
            CriticalHitAccuracy: 100,
            CriticalHitDamage: 2,
            DamageRatio: new UnitAttackDamageRatio.Additional(100),
            DamageShare: 1.0,
            WardModifierIds: [])));
    }

    [Test]
    public void AttackCriticalHitValuesTest()
    {
        UnitDefinition definition = TestHelpers.SimpleUnitDefinition("unit", maxHitpoints: 100, initiative: 50, damage: 60) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("unit"), initiative: 50, damage: 60, accuracy: 100, reach: UnitAttackReach.Adjacent) with
            {
                HasCriticalHit = true,
                CriticalHitDamagePercent = 50,
                CriticalHitAccuracy = 60
            }
        };
        UnitAttackDefinition talisman = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("talisman"), initiative: 50, damage: 40, accuracy: 80, reach: UnitAttackReach.Any) with
        {
            CriticalHitDamagePercent = 50,
            CriticalHitAccuracy = 60
        };
        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder().AddUnit(definition).Build();
        GlobalVariables globals = new();

        WorldUnit unit = TestHelpers.SimpleUnit(new WorldUnitId("unit"), definition);
        UnitStatsProvider provider = new(definitions, globals, GameScenarioProvider.Empty.Definition);

        Assert.That(provider.GetWorldAttackStats(unit, definition.Attack), Is.EqualTo(new UnitAttackStats(
            Source: UnitAttackSource.Weapon,
            Reach: UnitAttackReach.Adjacent,
            IsInfinite: false,
            InfiniteChancePercent: 0,
            Accuracy: 100,
            AccuracyReductionPerTarget: 0,
            Damage: 60,
            MaxDamage: 300,
            Heal: 0,
            DrainPercent: 0,
            IncreaseDamagePercent: 0,
            ReduceDamagePercent: 0,
            ReduceInitiativePercent: 0,
            CriticalHitDamagePercent: 50,
            CriticalHitAccuracy: 60,
            CriticalHitDamage: 30,
            DamageRatio: new UnitAttackDamageRatio.Additional(100),
            DamageShare: 1.0,
            WardModifierIds: [])));
        Assert.That(provider.GetWorldAttackStats(unit, talisman), Is.EqualTo(new UnitAttackStats(
            Source: UnitAttackSource.Weapon,
            Reach: UnitAttackReach.Any,
            IsInfinite: false,
            InfiniteChancePercent: 0,
            Accuracy: 80,
            AccuracyReductionPerTarget: 0,
            Damage: 40,
            MaxDamage: 300,
            Heal: 0,
            DrainPercent: 0,
            IncreaseDamagePercent: 0,
            ReduceDamagePercent: 0,
            ReduceInitiativePercent: 0,
            CriticalHitDamagePercent: 0,
            CriticalHitAccuracy: 0,
            CriticalHitDamage: 0,
            DamageRatio: new UnitAttackDamageRatio.Additional(100),
            DamageShare: 1.0,
            WardModifierIds: [])));
    }

    [Test]
    public void HitpointsConditionalEffectsTest()
    {
        UnitDefinition definition = TestHelpers.SimpleUnitDefinition("unit", maxHitpoints: 100, initiative: 50, damage: 25);
        UnitModifierDefinition modifier = TestHelpers.SimpleModifier("modifier") with
        {
            ConditionalEffects =
            [
                new UnitModifierConditionalEffects(
                    [new UnitModifierCondition.HitpointsPercent(UnitModifierCondition.ComparisonType.Less, 50)],
                    TestHelpers.SimpleModifierEffects() with { Armor = new UnitStatModifier(1, 0, 0) },
                    IsSecondaryAttack: false,
                    IsWoundScaled: false),
                new UnitModifierConditionalEffects(
                    [new UnitModifierCondition.HitpointsPercent(UnitModifierCondition.ComparisonType.LessOrEqual, 50)],
                    TestHelpers.SimpleModifierEffects() with { Armor = new UnitStatModifier(2, 0, 0) },
                    IsSecondaryAttack: false,
                    IsWoundScaled: false),
                new UnitModifierConditionalEffects(
                    [new UnitModifierCondition.HitpointsPercent(UnitModifierCondition.ComparisonType.Greater, 50)],
                    TestHelpers.SimpleModifierEffects() with { Armor = new UnitStatModifier(4, 0, 0) },
                    IsSecondaryAttack: false,
                    IsWoundScaled: false),
                new UnitModifierConditionalEffects(
                    [new UnitModifierCondition.HitpointsPercent(UnitModifierCondition.ComparisonType.GreaterOrEqual, 50)],
                    TestHelpers.SimpleModifierEffects() with { Armor = new UnitStatModifier(8, 0, 0) },
                    IsSecondaryAttack: false,
                    IsWoundScaled: false)
            ]
        };
        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder().AddUnit(definition).AddUnitModifier(modifier).Build();
        GlobalVariables globals = new();

        BattleUnit below = new(new BattleUnitId(0), null, definition.Id, BattleSide.Defender, 49, 0, 0, 1, [UnitModifier.Permanent(modifier.Id)], [], null, [], null, false);
        BattleUnit equal = new(new BattleUnitId(1), null, definition.Id, BattleSide.Defender, 50, 0, 0, 1, [UnitModifier.Permanent(modifier.Id)], [], null, [], null, false);
        BattleUnit above = new(new BattleUnitId(2), null, definition.Id, BattleSide.Defender, 51, 0, 0, 1, [UnitModifier.Permanent(modifier.Id)], [], null, [], null, false);
        BattleState state = new BattleStateBuilder(definitions)
            .Add(below, GridPosition.FrontBottom)
            .Add(equal, GridPosition.FrontCenter)
            .Add(above, GridPosition.FrontTop)
            .Build(BattleModifiers.None, TestHelpers.SimpleBattleInfo());

        UnitStatsProvider provider = new(definitions, globals, GameScenarioProvider.Empty.Definition);

        Assert.That(provider.GetBattleUnitStats(state, below.Id), Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 3,
            Regeneration: 5,
            Initiative: 50,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
        Assert.That(provider.GetBattleUnitStats(state, equal.Id), Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 10,
            Regeneration: 5,
            Initiative: 50,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
        Assert.That(provider.GetBattleUnitStats(state, above.Id), Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 12,
            Regeneration: 5,
            Initiative: 50,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
    }

    [Test]
    public void HitpointsConditionalEffectsModifiedMaxTest()
    {
        UnitDefinition definition = TestHelpers.SimpleUnitDefinition("unit", maxHitpoints: 100, initiative: 50, damage: 25);
        UnitModifierDefinition modifier = TestHelpers.SimpleModifier("modifier") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { Hitpoints = new UnitStatModifier(0, 100, 0) },
            ConditionalEffects =
            [
                new UnitModifierConditionalEffects(
                    [new UnitModifierCondition.HitpointsPercent(UnitModifierCondition.ComparisonType.Less, 50)],
                    TestHelpers.SimpleModifierEffects() with { Armor = new UnitStatModifier(10, 0, 0) },
                    IsSecondaryAttack: false,
                    IsWoundScaled: false)
            ]
        };
        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder().AddUnit(definition).AddUnitModifier(modifier).Build();
        GlobalVariables globals = new();

        BattleUnit below = new(new BattleUnitId(0), null, definition.Id, BattleSide.Defender, 99, 0, 0, 1, [UnitModifier.Permanent(modifier.Id)], [], null, [], null, false);
        BattleUnit equal = new(new BattleUnitId(1), null, definition.Id, BattleSide.Defender, 100, 0, 0, 1, [UnitModifier.Permanent(modifier.Id)], [], null, [], null, false);
        BattleState state = new BattleStateBuilder(definitions)
            .Add(below, GridPosition.FrontBottom)
            .Add(equal, GridPosition.FrontCenter)
            .Build(BattleModifiers.None, TestHelpers.SimpleBattleInfo());

        UnitStatsProvider provider = new(definitions, globals, GameScenarioProvider.Empty.Definition);

        Assert.That(provider.GetBattleUnitStats(state, below.Id), Is.EqualTo(new UnitStats(
            MaxHitpoints: 200,
            Armor: 10,
            Regeneration: 5,
            Initiative: 50,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
        Assert.That(provider.GetBattleUnitStats(state, equal.Id), Is.EqualTo(new UnitStats(
            MaxHitpoints: 200,
            Armor: 0,
            Regeneration: 5,
            Initiative: 50,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
    }

    [Test]
    public void LevelConditionalEffectsTest()
    {
        UnitDefinition lowDefinition = TestHelpers.SimpleUnitDefinition("low", maxHitpoints: 100, initiative: 50, damage: 25) with { Level = 2 };
        UnitDefinition highDefinition = TestHelpers.SimpleUnitDefinition("high", maxHitpoints: 100, initiative: 50, damage: 25) with { Level = 3 };
        UnitModifierDefinition modifier = TestHelpers.SimpleModifier("modifier") with
        {
            ConditionalEffects =
            [
                new UnitModifierConditionalEffects(
                    [new UnitModifierCondition.Level(UnitModifierCondition.ComparisonType.GreaterOrEqual, 3)],
                    TestHelpers.SimpleModifierEffects() with { Armor = new UnitStatModifier(10, 0, 0) },
                    IsSecondaryAttack: false,
                    IsWoundScaled: false)
            ]
        };
        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(lowDefinition)
            .AddUnit(highDefinition)
            .AddUnitModifier(modifier)
            .Build();
        GlobalVariables globals = new();

        BattleUnit low = new(new BattleUnitId(0), null, lowDefinition.Id, BattleSide.Defender, 100, 0, 0, 2, [UnitModifier.Permanent(modifier.Id)], [], null, [], null, false);
        BattleUnit high = new(new BattleUnitId(1), null, highDefinition.Id, BattleSide.Defender, 100, 0, 0, 3, [UnitModifier.Permanent(modifier.Id)], [], null, [], null, false);
        BattleState state = new BattleStateBuilder(definitions)
            .Add(low, GridPosition.FrontBottom)
            .Add(high, GridPosition.FrontCenter)
            .Build(BattleModifiers.None, TestHelpers.SimpleBattleInfo());

        UnitStatsProvider provider = new(definitions, globals, GameScenarioProvider.Empty.Definition);

        Assert.That(provider.GetBattleUnitStats(state, low.Id), Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 0,
            Regeneration: 5,
            Initiative: 50,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
        Assert.That(provider.GetBattleUnitStats(state, high.Id), Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 10,
            Regeneration: 5,
            Initiative: 50,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
    }

    [Test]
    public void SeveralConditionsTest()
    {
        UnitDefinition lowDefinition = TestHelpers.SimpleUnitDefinition("low", maxHitpoints: 100, initiative: 50, damage: 25) with { Level = 2 };
        UnitDefinition highDefinition = TestHelpers.SimpleUnitDefinition("high", maxHitpoints: 100, initiative: 50, damage: 25) with { Level = 3 };
        UnitModifierDefinition modifier = TestHelpers.SimpleModifier("modifier") with
        {
            ConditionalEffects =
            [
                new UnitModifierConditionalEffects(
                    [
                        new UnitModifierCondition.HitpointsPercent(UnitModifierCondition.ComparisonType.Less, 50),
                        new UnitModifierCondition.Level(UnitModifierCondition.ComparisonType.GreaterOrEqual, 3)
                    ],
                    TestHelpers.SimpleModifierEffects() with { Armor = new UnitStatModifier(10, 0, 0) },
                    IsSecondaryAttack: false,
                    IsWoundScaled: false)
            ]
        };
        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(lowDefinition)
            .AddUnit(highDefinition)
            .AddUnitModifier(modifier)
            .Build();
        GlobalVariables globals = new();

        BattleUnit woundedLow = new(new BattleUnitId(0), null, lowDefinition.Id, BattleSide.Defender, 40, 0, 0, 2, [UnitModifier.Permanent(modifier.Id)], [], null, [], null, false);
        BattleUnit healthyHigh = new(new BattleUnitId(1), null, highDefinition.Id, BattleSide.Defender, 60, 0, 0, 3, [UnitModifier.Permanent(modifier.Id)], [], null, [], null, false);
        BattleUnit woundedHigh = new(new BattleUnitId(2), null, highDefinition.Id, BattleSide.Defender, 40, 0, 0, 3, [UnitModifier.Permanent(modifier.Id)], [], null, [], null, false);
        BattleState state = new BattleStateBuilder(definitions)
            .Add(woundedLow, GridPosition.FrontBottom)
            .Add(healthyHigh, GridPosition.FrontCenter)
            .Add(woundedHigh, GridPosition.FrontTop)
            .Build(BattleModifiers.None, TestHelpers.SimpleBattleInfo());

        UnitStatsProvider provider = new(definitions, globals, GameScenarioProvider.Empty.Definition);

        Assert.That(provider.GetBattleUnitStats(state, woundedLow.Id), Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 0,
            Regeneration: 5,
            Initiative: 50,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
        Assert.That(provider.GetBattleUnitStats(state, healthyHigh.Id), Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 0,
            Regeneration: 5,
            Initiative: 50,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
        Assert.That(provider.GetBattleUnitStats(state, woundedHigh.Id), Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 10,
            Regeneration: 5,
            Initiative: 50,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
    }

    [Test]
    public void AttackConditionalEffectsTest()
    {
        UnitDefinition definition = TestHelpers.SimpleUnitDefinition("unit", maxHitpoints: 100, initiative: 50, damage: 40);
        UnitModifierDefinition modifier = TestHelpers.SimpleModifier("modifier") with
        {
            ConditionalEffects =
            [
                new UnitModifierConditionalEffects(
                    [new UnitModifierCondition.HitpointsPercent(UnitModifierCondition.ComparisonType.Less, 50)],
                    TestHelpers.SimpleModifierEffects() with { Damage = new UnitStatModifier(0, 50, 0), Accuracy = new UnitStatModifier(-20, 0, 0), DrainPercent = 25 },
                    IsSecondaryAttack: false,
                    IsWoundScaled: false)
            ]
        };
        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder().AddUnit(definition).AddUnitModifier(modifier).Build();
        GlobalVariables globals = new();

        BattleUnit wounded = new(new BattleUnitId(0), null, definition.Id, BattleSide.Defender, 40, 0, 0, 1, [UnitModifier.Permanent(modifier.Id)], [], null, [], null, false);
        BattleUnit healthy = new(new BattleUnitId(1), null, definition.Id, BattleSide.Defender, 60, 0, 0, 1, [UnitModifier.Permanent(modifier.Id)], [], null, [], null, false);
        BattleState state = new BattleStateBuilder(definitions)
            .Add(wounded, GridPosition.FrontBottom)
            .Add(healthy, GridPosition.FrontCenter)
            .Build(BattleModifiers.None, TestHelpers.SimpleBattleInfo());

        UnitStatsProvider provider = new(definitions, globals, GameScenarioProvider.Empty.Definition);

        Assert.That(provider.GetBattleAttackStats(state, wounded.Id, definition.Attack), Is.EqualTo(new UnitAttackStats(
            Source: UnitAttackSource.Weapon,
            Reach: UnitAttackReach.Any,
            IsInfinite: false,
            InfiniteChancePercent: 0,
            Accuracy: 80,
            AccuracyReductionPerTarget: 0,
            Damage: 60,
            MaxDamage: 300,
            Heal: 0,
            DrainPercent: 25,
            IncreaseDamagePercent: 0,
            ReduceDamagePercent: 0,
            ReduceInitiativePercent: 0,
            CriticalHitDamagePercent: 0,
            CriticalHitAccuracy: 0,
            CriticalHitDamage: 0,
            DamageRatio: new UnitAttackDamageRatio.Additional(100),
            DamageShare: 1.0,
            WardModifierIds: [])));
        Assert.That(provider.GetBattleAttackStats(state, healthy.Id, definition.Attack), Is.EqualTo(new UnitAttackStats(
            Source: UnitAttackSource.Weapon,
            Reach: UnitAttackReach.Any,
            IsInfinite: false,
            InfiniteChancePercent: 0,
            Accuracy: 100,
            AccuracyReductionPerTarget: 0,
            Damage: 40,
            MaxDamage: 300,
            Heal: 0,
            DrainPercent: 0,
            IncreaseDamagePercent: 0,
            ReduceDamagePercent: 0,
            ReduceInitiativePercent: 0,
            CriticalHitDamagePercent: 0,
            CriticalHitAccuracy: 0,
            CriticalHitDamage: 0,
            DamageRatio: new UnitAttackDamageRatio.Additional(100),
            DamageShare: 1.0,
            WardModifierIds: [])));
    }

    [Test]
    public void WorldConditionalEffectsTest()
    {
        UnitDefinition definition = TestHelpers.SimpleUnitDefinition("unit", maxHitpoints: 100, initiative: 50, damage: 40);
        UnitModifierDefinition modifier = TestHelpers.SimpleModifier("modifier") with
        {
            ConditionalEffects =
            [
                new UnitModifierConditionalEffects(
                    [new UnitModifierCondition.HitpointsPercent(UnitModifierCondition.ComparisonType.Less, 50)],
                    TestHelpers.SimpleModifierEffects() with { RegenerationPercent = 20, Damage = new UnitStatModifier(10, 0, 0) },
                    IsSecondaryAttack: false,
                    IsWoundScaled: false)
            ]
        };
        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder().AddUnit(definition).AddUnitModifier(modifier).Build();
        GlobalVariables globals = new();

        WorldUnit wounded = TestHelpers.SimpleUnit(new WorldUnitId("wounded"), definition) with { Hitpoints = 40, Modifiers = [UnitModifier.Permanent(modifier.Id)] };
        WorldUnit healthy = TestHelpers.SimpleUnit(new WorldUnitId("healthy"), definition) with { Hitpoints = 60, Modifiers = [UnitModifier.Permanent(modifier.Id)] };
        UnitStatsProvider provider = new(definitions, globals, GameScenarioProvider.Empty.Definition);

        Assert.That(provider.GetWorldUnitStats(wounded), Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 0,
            Regeneration: 20,
            Initiative: 50,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
        Assert.That(provider.GetWorldUnitStats(healthy), Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 0,
            Regeneration: 5,
            Initiative: 50,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
        Assert.That(provider.GetWorldAttackStats(wounded, definition.Attack), Is.EqualTo(new UnitAttackStats(
            Source: UnitAttackSource.Weapon,
            Reach: UnitAttackReach.Any,
            IsInfinite: false,
            InfiniteChancePercent: 0,
            Accuracy: 100,
            AccuracyReductionPerTarget: 0,
            Damage: 50,
            MaxDamage: 300,
            Heal: 0,
            DrainPercent: 0,
            IncreaseDamagePercent: 0,
            ReduceDamagePercent: 0,
            ReduceInitiativePercent: 0,
            CriticalHitDamagePercent: 0,
            CriticalHitAccuracy: 0,
            CriticalHitDamage: 0,
            DamageRatio: new UnitAttackDamageRatio.Additional(100),
            DamageShare: 1.0,
            WardModifierIds: [])));
        Assert.That(provider.GetWorldAttackStats(healthy, definition.Attack), Is.EqualTo(new UnitAttackStats(
            Source: UnitAttackSource.Weapon,
            Reach: UnitAttackReach.Any,
            IsInfinite: false,
            InfiniteChancePercent: 0,
            Accuracy: 100,
            AccuracyReductionPerTarget: 0,
            Damage: 40,
            MaxDamage: 300,
            Heal: 0,
            DrainPercent: 0,
            IncreaseDamagePercent: 0,
            ReduceDamagePercent: 0,
            ReduceInitiativePercent: 0,
            CriticalHitDamagePercent: 0,
            CriticalHitAccuracy: 0,
            CriticalHitDamage: 0,
            DamageRatio: new UnitAttackDamageRatio.Additional(100),
            DamageShare: 1.0,
            WardModifierIds: [])));
    }

    [Test]
    public void HitpointsConditionalEffectsConditionalMaxTest()
    {
        UnitDefinition definition = TestHelpers.SimpleUnitDefinition("unit", maxHitpoints: 100, initiative: 50, damage: 25) with { Level = 3 };
        UnitModifierDefinition modifier = TestHelpers.SimpleModifier("modifier") with
        {
            ConditionalEffects =
            [
                new UnitModifierConditionalEffects(
                    [new UnitModifierCondition.Level(UnitModifierCondition.ComparisonType.GreaterOrEqual, 3)],
                    TestHelpers.SimpleModifierEffects() with { Hitpoints = new UnitStatModifier(0, 100, 0) },
                    IsSecondaryAttack: false,
                    IsWoundScaled: false),
                new UnitModifierConditionalEffects(
                    [new UnitModifierCondition.HitpointsPercent(UnitModifierCondition.ComparisonType.Less, 50)],
                    TestHelpers.SimpleModifierEffects() with { Armor = new UnitStatModifier(10, 0, 0) },
                    IsSecondaryAttack: false,
                    IsWoundScaled: false)
            ]
        };
        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder().AddUnit(definition).AddUnitModifier(modifier).Build();
        GlobalVariables globals = new();

        BattleUnit below = new(new BattleUnitId(0), null, definition.Id, BattleSide.Defender, 99, 0, 0, 3, [UnitModifier.Permanent(modifier.Id)], [], null, [], null, false);
        BattleUnit equal = new(new BattleUnitId(1), null, definition.Id, BattleSide.Defender, 100, 0, 0, 3, [UnitModifier.Permanent(modifier.Id)], [], null, [], null, false);
        BattleState state = new BattleStateBuilder(definitions)
            .Add(below, GridPosition.FrontBottom)
            .Add(equal, GridPosition.FrontCenter)
            .Build(BattleModifiers.None, TestHelpers.SimpleBattleInfo());

        UnitStatsProvider provider = new(definitions, globals, GameScenarioProvider.Empty.Definition);

        Assert.That(provider.GetBattleUnitStats(state, below.Id), Is.EqualTo(new UnitStats(
            MaxHitpoints: 200,
            Armor: 10,
            Regeneration: 5,
            Initiative: 50,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
        Assert.That(provider.GetBattleUnitStats(state, equal.Id), Is.EqualTo(new UnitStats(
            MaxHitpoints: 200,
            Armor: 0,
            Regeneration: 5,
            Initiative: 50,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
    }

    [Test]
    public void AbsoluteHitpointsConditionalEffectsTest()
    {
        UnitDefinition definition = TestHelpers.SimpleUnitDefinition("unit", maxHitpoints: 100, initiative: 50, damage: 25);
        UnitModifierDefinition modifier = TestHelpers.SimpleModifier("modifier") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { Hitpoints = new UnitStatModifier(0, 100, 0) },
            ConditionalEffects =
            [
                new UnitModifierConditionalEffects(
                    [new UnitModifierCondition.Hitpoints(UnitModifierCondition.ComparisonType.Less, 50)],
                    TestHelpers.SimpleModifierEffects() with { Armor = new UnitStatModifier(10, 0, 0) },
                    IsSecondaryAttack: false,
                    IsWoundScaled: false)
            ]
        };
        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder().AddUnit(definition).AddUnitModifier(modifier).Build();
        GlobalVariables globals = new();

        WorldUnit below = TestHelpers.SimpleUnit(new WorldUnitId("below"), definition) with { Hitpoints = 49, Modifiers = [UnitModifier.Permanent(modifier.Id)] };
        WorldUnit equal = TestHelpers.SimpleUnit(new WorldUnitId("equal"), definition) with { Hitpoints = 50, Modifiers = [UnitModifier.Permanent(modifier.Id)] };
        UnitStatsProvider provider = new(definitions, globals, GameScenarioProvider.Empty.Definition);

        Assert.That(provider.GetWorldUnitStats(below), Is.EqualTo(new UnitStats(
            MaxHitpoints: 200,
            Armor: 10,
            Regeneration: 5,
            Initiative: 50,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
        Assert.That(provider.GetWorldUnitStats(equal), Is.EqualTo(new UnitStats(
            MaxHitpoints: 200,
            Armor: 0,
            Regeneration: 5,
            Initiative: 50,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
    }

    [Test]
    public void SizeConditionalEffectsTest()
    {
        UnitDefinition smallDefinition = TestHelpers.SimpleUnitDefinition("small", maxHitpoints: 100, initiative: 50, damage: 25);
        UnitDefinition largeDefinition = TestHelpers.SimpleUnitDefinition("large", maxHitpoints: 100, initiative: 50, damage: 25) with { IsLarge = true };
        UnitModifierDefinition modifier = TestHelpers.SimpleModifier("modifier") with
        {
            ConditionalEffects =
            [
                new UnitModifierConditionalEffects(
                    [new UnitModifierCondition.Size(IsLarge: false)],
                    TestHelpers.SimpleModifierEffects() with { Armor = new UnitStatModifier(10, 0, 0) },
                    IsSecondaryAttack: false,
                    IsWoundScaled: false),
                new UnitModifierConditionalEffects(
                    [new UnitModifierCondition.Size(IsLarge: true)],
                    TestHelpers.SimpleModifierEffects() with { Armor = new UnitStatModifier(20, 0, 0) },
                    IsSecondaryAttack: false,
                    IsWoundScaled: false)
            ]
        };
        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(smallDefinition)
            .AddUnit(largeDefinition)
            .AddUnitModifier(modifier)
            .Build();
        GlobalVariables globals = new();

        WorldUnit small = TestHelpers.SimpleUnit(new WorldUnitId("small"), smallDefinition) with { Modifiers = [UnitModifier.Permanent(modifier.Id)] };
        WorldUnit large = TestHelpers.SimpleUnit(new WorldUnitId("large"), largeDefinition) with { Modifiers = [UnitModifier.Permanent(modifier.Id)] };
        UnitStatsProvider provider = new(definitions, globals, GameScenarioProvider.Empty.Definition);

        Assert.That(provider.GetWorldUnitStats(small), Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 10,
            Regeneration: 5,
            Initiative: 50,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
        Assert.That(provider.GetWorldUnitStats(large), Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 20,
            Regeneration: 5,
            Initiative: 50,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
    }

    [Test]
    public void LeaderCategoryConditionalEffectsTest()
    {
        UnitDefinition explorerDefinition = TestHelpers.SimpleUnitDefinition("explorer", maxHitpoints: 100, initiative: 50, damage: 25) with { LeaderCategory = UnitLeaderCategory.Explorer };
        UnitDefinition mageDefinition = TestHelpers.SimpleUnitDefinition("mage", maxHitpoints: 100, initiative: 50, damage: 25) with { LeaderCategory = UnitLeaderCategory.Mage };
        UnitDefinition soldierDefinition = TestHelpers.SimpleUnitDefinition("soldier", maxHitpoints: 100, initiative: 50, damage: 25);
        UnitModifierDefinition modifier = TestHelpers.SimpleModifier("modifier") with
        {
            ConditionalEffects =
            [
                new UnitModifierConditionalEffects(
                    [new UnitModifierCondition.LeaderCategory(UnitLeaderCategory.Explorer)],
                    TestHelpers.SimpleModifierEffects() with { Armor = new UnitStatModifier(10, 0, 0) },
                    IsSecondaryAttack: false,
                    IsWoundScaled: false)
            ]
        };
        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(explorerDefinition)
            .AddUnit(mageDefinition)
            .AddUnit(soldierDefinition)
            .AddUnitModifier(modifier)
            .Build();
        GlobalVariables globals = new();

        WorldUnit explorer = TestHelpers.SimpleUnit(new WorldUnitId("explorer"), explorerDefinition) with { Modifiers = [UnitModifier.Permanent(modifier.Id)] };
        WorldUnit mage = TestHelpers.SimpleUnit(new WorldUnitId("mage"), mageDefinition) with { Modifiers = [UnitModifier.Permanent(modifier.Id)] };
        WorldUnit soldier = TestHelpers.SimpleUnit(new WorldUnitId("soldier"), soldierDefinition) with { Modifiers = [UnitModifier.Permanent(modifier.Id)] };
        UnitStatsProvider provider = new(definitions, globals, GameScenarioProvider.Empty.Definition);

        Assert.That(provider.GetWorldUnitStats(explorer), Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 10,
            Regeneration: 5,
            Initiative: 50,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
        Assert.That(provider.GetWorldUnitStats(mage), Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 0,
            Regeneration: 5,
            Initiative: 50,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
        Assert.That(provider.GetWorldUnitStats(soldier), Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 0,
            Regeneration: 5,
            Initiative: 50,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
    }

    [Test]
    public void UnitConditionalEffectsTest()
    {
        UnitDefinition namedDefinition = TestHelpers.SimpleUnitDefinition("named", maxHitpoints: 100, initiative: 50, damage: 25);
        UnitDefinition otherDefinition = TestHelpers.SimpleUnitDefinition("other", maxHitpoints: 100, initiative: 50, damage: 25);
        UnitModifierDefinition modifier = TestHelpers.SimpleModifier("modifier") with
        {
            ConditionalEffects =
            [
                new UnitModifierConditionalEffects(
                    [new UnitModifierCondition.Unit(namedDefinition.Id)],
                    TestHelpers.SimpleModifierEffects() with { Armor = new UnitStatModifier(10, 0, 0) },
                    IsSecondaryAttack: false,
                    IsWoundScaled: false)
            ]
        };
        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(namedDefinition)
            .AddUnit(otherDefinition)
            .AddUnitModifier(modifier)
            .Build();
        GlobalVariables globals = new();

        WorldUnit named = TestHelpers.SimpleUnit(new WorldUnitId("named"), namedDefinition) with { Modifiers = [UnitModifier.Permanent(modifier.Id)] };
        WorldUnit other = TestHelpers.SimpleUnit(new WorldUnitId("other"), otherDefinition) with { Modifiers = [UnitModifier.Permanent(modifier.Id)] };
        UnitStatsProvider provider = new(definitions, globals, GameScenarioProvider.Empty.Definition);

        Assert.That(provider.GetWorldUnitStats(named), Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 10,
            Regeneration: 5,
            Initiative: 50,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
        Assert.That(provider.GetWorldUnitStats(other), Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 0,
            Regeneration: 5,
            Initiative: 50,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
    }

    [Test]
    public void HasModifierConditionalEffectsTest()
    {
        UnitDefinition definition = TestHelpers.SimpleUnitDefinition("unit", maxHitpoints: 100, initiative: 50, damage: 25);
        UnitModifierDefinition companion = TestHelpers.SimpleModifier("companion");
        UnitModifierDefinition modifier = TestHelpers.SimpleModifier("modifier") with
        {
            ConditionalEffects =
            [
                new UnitModifierConditionalEffects(
                    [new UnitModifierCondition.HasModifier(companion.Id)],
                    TestHelpers.SimpleModifierEffects() with { Armor = new UnitStatModifier(10, 0, 0) },
                    IsSecondaryAttack: false,
                    IsWoundScaled: false)
            ]
        };
        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(definition)
            .AddUnitModifier(companion)
            .AddUnitModifier(modifier)
            .Build();
        GlobalVariables globals = new();

        WorldUnit paired = TestHelpers.SimpleUnit(new WorldUnitId("paired"), definition) with { Modifiers = [UnitModifier.Permanent(modifier.Id), UnitModifier.FromEquipment(companion.Id)] };
        WorldUnit alone = TestHelpers.SimpleUnit(new WorldUnitId("alone"), definition) with { Modifiers = [UnitModifier.Permanent(modifier.Id)] };
        UnitStatsProvider provider = new(definitions, globals, GameScenarioProvider.Empty.Definition);

        Assert.That(provider.GetWorldUnitStats(paired), Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 10,
            Regeneration: 5,
            Initiative: 50,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
        Assert.That(provider.GetWorldUnitStats(alone), Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 0,
            Regeneration: 5,
            Initiative: 50,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
    }

    [Test]
    public void WorldConditionalWardsTest()
    {
        UnitDefinition definition = TestHelpers.SimpleUnitDefinition("unit", maxHitpoints: 100, initiative: 50, damage: 25) with
        {
            Wards = [new UnitAttackSourceWard(UnitAttackSource.Death, UnitWardCategory.Always)]
        };
        UnitModifierDefinition modifier = TestHelpers.SimpleModifier("modifier") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                Wards = [new UnitAttackSourceWard(UnitAttackSource.Fire, UnitWardCategory.Once)]
            },
            ConditionalEffects =
            [
                new UnitModifierConditionalEffects(
                    [new UnitModifierCondition.HitpointsPercent(UnitModifierCondition.ComparisonType.Less, 50)],
                    TestHelpers.SimpleModifierEffects() with
                    {
                        Wards =
                        [
                            new UnitAttackSourceWard(UnitAttackSource.Water, UnitWardCategory.Once),
                            new UnitAttackClassWard(UnitAttackType.Poison, UnitWardCategory.Always)
                        ]
                    },
                    IsSecondaryAttack: false,
                    IsWoundScaled: false)
            ]
        };
        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder().AddUnit(definition).AddUnitModifier(modifier).Build();
        GlobalVariables globals = new();

        WorldUnit wounded = TestHelpers.SimpleUnit(new WorldUnitId("wounded"), definition) with { Hitpoints = 40, Modifiers = [UnitModifier.Permanent(modifier.Id)] };
        WorldUnit healthy = TestHelpers.SimpleUnit(new WorldUnitId("healthy"), definition) with { Hitpoints = 60, Modifiers = [UnitModifier.Permanent(modifier.Id)] };
        UnitStatsProvider provider = new(definitions, globals, GameScenarioProvider.Empty.Definition);

        Assert.That(provider.GetWorldUnitWards(wounded), Is.EqualTo(new UnitWard[]
        {
            new UnitAttackSourceWard(UnitAttackSource.Death, UnitWardCategory.Always),
            new UnitAttackSourceWard(UnitAttackSource.Fire, UnitWardCategory.Once),
            new UnitAttackSourceWard(UnitAttackSource.Water, UnitWardCategory.Once),
            new UnitAttackClassWard(UnitAttackType.Poison, UnitWardCategory.Always)
        }));
        Assert.That(provider.GetWorldUnitWards(healthy), Is.EqualTo(new UnitWard[]
        {
            new UnitAttackSourceWard(UnitAttackSource.Death, UnitWardCategory.Always),
            new UnitAttackSourceWard(UnitAttackSource.Fire, UnitWardCategory.Once)
        }));
    }

    [Test]
    public void BattleConditionalWardsTest()
    {
        UnitDefinition definition = TestHelpers.SimpleUnitDefinition("unit", maxHitpoints: 100, initiative: 50, damage: 25) with
        {
            Wards = [new UnitAttackSourceWard(UnitAttackSource.Death, UnitWardCategory.Always)]
        };
        UnitModifierDefinition modifier = TestHelpers.SimpleModifier("modifier") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                Wards = [new UnitAttackSourceWard(UnitAttackSource.Fire, UnitWardCategory.Once)]
            },
            ConditionalEffects =
            [
                new UnitModifierConditionalEffects(
                    [new UnitModifierCondition.HitpointsPercent(UnitModifierCondition.ComparisonType.Less, 50)],
                    TestHelpers.SimpleModifierEffects() with
                    {
                        Wards =
                        [
                            new UnitAttackSourceWard(UnitAttackSource.Water, UnitWardCategory.Once),
                            new UnitAttackClassWard(UnitAttackType.Poison, UnitWardCategory.Always)
                        ]
                    },
                    IsSecondaryAttack: false,
                    IsWoundScaled: false)
            ]
        };
        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder().AddUnit(definition).AddUnitModifier(modifier).Build();
        GlobalVariables globals = new();

        BattleUnit wounded = new(new BattleUnitId(0), null, definition.Id, BattleSide.Defender, 40, 0, 0, 1, [UnitModifier.Permanent(modifier.Id)], [], null, [], null, false);
        BattleUnit healthy = new(new BattleUnitId(1), null, definition.Id, BattleSide.Defender, 60, 0, 0, 1, [UnitModifier.Permanent(modifier.Id)], [], null, [], null, false);
        BattleUnit spent = new(new BattleUnitId(2), null, definition.Id, BattleSide.Defender, 40, 0, 0, 1, [UnitModifier.Permanent(modifier.Id)], [], null, [], null, false)
        {
            ConsumedWards = [new UnitAttackSourceWard(UnitAttackSource.Water, UnitWardCategory.Once)]
        };
        BattleState state = new BattleStateBuilder(definitions)
            .Add(wounded, GridPosition.FrontBottom)
            .Add(healthy, GridPosition.FrontCenter)
            .Add(spent, GridPosition.FrontTop)
            .Build(BattleModifiers.None, TestHelpers.SimpleBattleInfo());

        UnitStatsProvider provider = new(definitions, globals, GameScenarioProvider.Empty.Definition);

        Assert.That(provider.GetBattleUnitWards(state, wounded.Id), Is.EqualTo(new UnitWard[]
        {
            new UnitAttackSourceWard(UnitAttackSource.Death, UnitWardCategory.Always),
            new UnitAttackSourceWard(UnitAttackSource.Fire, UnitWardCategory.Once),
            new UnitAttackSourceWard(UnitAttackSource.Water, UnitWardCategory.Once),
            new UnitAttackClassWard(UnitAttackType.Poison, UnitWardCategory.Always)
        }));
        Assert.That(provider.GetBattleUnitWards(state, healthy.Id), Is.EqualTo(new UnitWard[]
        {
            new UnitAttackSourceWard(UnitAttackSource.Death, UnitWardCategory.Always),
            new UnitAttackSourceWard(UnitAttackSource.Fire, UnitWardCategory.Once)
        }));
        Assert.That(provider.GetBattleUnitWards(state, spent.Id), Is.EqualTo(new UnitWard[]
        {
            new UnitAttackSourceWard(UnitAttackSource.Death, UnitWardCategory.Always),
            new UnitAttackSourceWard(UnitAttackSource.Fire, UnitWardCategory.Once),
            new UnitAttackClassWard(UnitAttackType.Poison, UnitWardCategory.Always)
        }));
    }

    [Test]
    public void BattleGrantedWardsTest()
    {
        UnitDefinition definition = TestHelpers.SimpleUnitDefinition("unit", maxHitpoints: 100, initiative: 50, damage: 25) with
        {
            Wards = [new UnitAttackSourceWard(UnitAttackSource.Fire, UnitWardCategory.Once)]
        };
        UnitModifierDefinition modifier = TestHelpers.SimpleModifier("modifier") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                Wards = [new UnitAttackSourceWard(UnitAttackSource.Fire, UnitWardCategory.Once)]
            }
        };
        UnitModifierDefinition airWardModifier = TestHelpers.SimpleModifier("airward") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                Wards = [new UnitAttackSourceWard(UnitAttackSource.Air, UnitWardCategory.Once)]
            }
        };
        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(definition)
            .AddUnitModifier(modifier)
            .AddUnitModifier(airWardModifier)
            .Build();
        GlobalVariables globals = new();
        BattleUnitWardModifier granted = new(
            new BattleUnitId(9),
            airWardModifier.Id,
            new UnitAttackSourceWard(UnitAttackSource.Air, UnitWardCategory.Once));

        BattleUnit warded = new(new BattleUnitId(0), null, definition.Id, BattleSide.Defender, 100, 0, 0, 1, [UnitModifier.Permanent(modifier.Id), UnitModifier.FromAttack(airWardModifier.Id)], [], null, [], null, false)
        {
            WardModifiers = [granted]
        };
        BattleUnit spent = new(new BattleUnitId(1), null, definition.Id, BattleSide.Defender, 100, 0, 0, 1, [UnitModifier.Permanent(modifier.Id), UnitModifier.FromAttack(airWardModifier.Id)], [], null, [], null, false)
        {
            ConsumedWards = [new UnitAttackSourceWard(UnitAttackSource.Fire, UnitWardCategory.Once)],
            WardModifiers = [granted]
        };
        BattleState state = new BattleStateBuilder(definitions)
            .Add(warded, GridPosition.FrontBottom)
            .Add(spent, GridPosition.FrontCenter)
            .Build(BattleModifiers.None, TestHelpers.SimpleBattleInfo());

        UnitStatsProvider provider = new(definitions, globals, GameScenarioProvider.Empty.Definition);

        Assert.That(provider.GetBattleUnitWards(state, warded.Id), Is.EqualTo(new UnitWard[]
        {
            new UnitAttackSourceWard(UnitAttackSource.Fire, UnitWardCategory.Once),
            new UnitAttackSourceWard(UnitAttackSource.Fire, UnitWardCategory.Once),
            new UnitAttackSourceWard(UnitAttackSource.Air, UnitWardCategory.Once)
        }));
        Assert.That(provider.GetBattleUnitWards(state, spent.Id), Is.EqualTo(new UnitWard[]
        {
            new UnitAttackSourceWard(UnitAttackSource.Air, UnitWardCategory.Once)
        }));
    }

    [Test]
    public void HitpointsConditionalHitpointsTest()
    {
        UnitDefinition definition = TestHelpers.SimpleUnitDefinition("unit", maxHitpoints: 100, initiative: 50, damage: 25);
        UnitModifierDefinition modifier = TestHelpers.SimpleModifier("modifier") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { Hitpoints = new UnitStatModifier(0, 100, 0) },
            ConditionalEffects =
            [
                new UnitModifierConditionalEffects(
                    [new UnitModifierCondition.HitpointsPercent(UnitModifierCondition.ComparisonType.Less, 30)],
                    TestHelpers.SimpleModifierEffects() with { Hitpoints = new UnitStatModifier(0, 15, 0) },
                    IsSecondaryAttack: false,
                    IsWoundScaled: false)
            ]
        };
        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder().AddUnit(definition).AddUnitModifier(modifier).Build();
        GlobalVariables globals = new();

        BattleUnit below = new(new BattleUnitId(0), null, definition.Id, BattleSide.Defender, 59, 0, 0, 1, [UnitModifier.Permanent(modifier.Id)], [], null, [], null, false);
        BattleUnit equal = new(new BattleUnitId(1), null, definition.Id, BattleSide.Defender, 60, 0, 0, 1, [UnitModifier.Permanent(modifier.Id)], [], null, [], null, false);
        BattleState state = new BattleStateBuilder(definitions)
            .Add(below, GridPosition.FrontBottom)
            .Add(equal, GridPosition.FrontCenter)
            .Build(BattleModifiers.None, TestHelpers.SimpleBattleInfo());

        UnitStatsProvider provider = new(definitions, globals, GameScenarioProvider.Empty.Definition);

        Assert.That(provider.GetBattleUnitStats(state, below.Id), Is.EqualTo(new UnitStats(
            MaxHitpoints: 230,
            Armor: 0,
            Regeneration: 5,
            Initiative: 50,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
        Assert.That(provider.GetBattleUnitStats(state, equal.Id), Is.EqualTo(new UnitStats(
            MaxHitpoints: 200,
            Armor: 0,
            Regeneration: 5,
            Initiative: 50,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
    }

    [Test]
    public void SecondaryAttackEffectsTest()
    {
        UnitAttackDefinition poison = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("unit-poison"), initiative: 50, damage: 10, accuracy: 60, reach: UnitAttackReach.Any) with
        {
            Type = UnitAttackType.Poison,
            Source = UnitAttackSource.Death
        };
        UnitDefinition definition = TestHelpers.SimpleUnitDefinition("unit", maxHitpoints: 100, initiative: 50, damage: 40) with { SecondaryAttack = poison };
        UnitModifierDefinition modifier = TestHelpers.SimpleModifier("modifier") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { Damage = new UnitStatModifier(0, 50, 0) },
            ConditionalEffects =
            [
                new UnitModifierConditionalEffects(
                    [],
                    TestHelpers.SimpleModifierEffects() with
                    {
                        Damage = new UnitStatModifier(5, 0, 0),
                        Accuracy = new UnitStatModifier(20, 0, 0),
                        AttackSource = UnitAttackSource.Fire,
                        AttackIsInfinite = true
                    },
                    IsSecondaryAttack: true,
                    IsWoundScaled: false),
                new UnitModifierConditionalEffects(
                    [new UnitModifierCondition.HitpointsPercent(UnitModifierCondition.ComparisonType.Less, 50)],
                    TestHelpers.SimpleModifierEffects() with { Damage = new UnitStatModifier(0, 100, 0) },
                    IsSecondaryAttack: true,
                    IsWoundScaled: false),
                new UnitModifierConditionalEffects(
                    [new UnitModifierCondition.HitpointsPercent(UnitModifierCondition.ComparisonType.Less, 50)],
                    TestHelpers.SimpleModifierEffects() with { Accuracy = new UnitStatModifier(-30, 0, 0) },
                    IsSecondaryAttack: false,
                    IsWoundScaled: false)
            ]
        };
        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder().AddUnit(definition).AddUnitModifier(modifier).Build();
        GlobalVariables globals = new();

        BattleUnit wounded = new(new BattleUnitId(0), null, definition.Id, BattleSide.Defender, 40, 0, 0, 1, [UnitModifier.Permanent(modifier.Id)], [], null, [], null, false);
        BattleUnit healthy = new(new BattleUnitId(1), null, definition.Id, BattleSide.Defender, 60, 0, 0, 1, [UnitModifier.Permanent(modifier.Id)], [], null, [], null, false);
        BattleState state = new BattleStateBuilder(definitions)
            .Add(wounded, GridPosition.FrontBottom)
            .Add(healthy, GridPosition.FrontCenter)
            .Build(BattleModifiers.None, TestHelpers.SimpleBattleInfo());

        UnitStatsProvider provider = new(definitions, globals, GameScenarioProvider.Empty.Definition);

        Assert.That(provider.GetBattleAttackStats(state, wounded.Id, definition.Attack), Is.EqualTo(new UnitAttackStats(
            Source: UnitAttackSource.Weapon,
            Reach: UnitAttackReach.Any,
            IsInfinite: false,
            InfiniteChancePercent: 0,
            Accuracy: 70,
            AccuracyReductionPerTarget: 0,
            Damage: 60,
            MaxDamage: 300,
            Heal: 0,
            DrainPercent: 0,
            IncreaseDamagePercent: 0,
            ReduceDamagePercent: 0,
            ReduceInitiativePercent: 0,
            CriticalHitDamagePercent: 0,
            CriticalHitAccuracy: 0,
            CriticalHitDamage: 0,
            DamageRatio: new UnitAttackDamageRatio.Additional(100),
            DamageShare: 1.0,
            WardModifierIds: [])));
        Assert.That(provider.GetBattleAttackStats(state, wounded.Id, poison), Is.EqualTo(new UnitAttackStats(
            Source: UnitAttackSource.Fire,
            Reach: UnitAttackReach.Any,
            IsInfinite: true,
            InfiniteChancePercent: 0,
            Accuracy: 80,
            AccuracyReductionPerTarget: 0,
            Damage: 30,
            MaxDamage: 300,
            Heal: 0,
            DrainPercent: 0,
            IncreaseDamagePercent: 0,
            ReduceDamagePercent: 0,
            ReduceInitiativePercent: 0,
            CriticalHitDamagePercent: 0,
            CriticalHitAccuracy: 0,
            CriticalHitDamage: 0,
            DamageRatio: new UnitAttackDamageRatio.Additional(100),
            DamageShare: 1.0,
            WardModifierIds: [])));
        Assert.That(provider.GetBattleAttackStats(state, healthy.Id, definition.Attack), Is.EqualTo(new UnitAttackStats(
            Source: UnitAttackSource.Weapon,
            Reach: UnitAttackReach.Any,
            IsInfinite: false,
            InfiniteChancePercent: 0,
            Accuracy: 100,
            AccuracyReductionPerTarget: 0,
            Damage: 60,
            MaxDamage: 300,
            Heal: 0,
            DrainPercent: 0,
            IncreaseDamagePercent: 0,
            ReduceDamagePercent: 0,
            ReduceInitiativePercent: 0,
            CriticalHitDamagePercent: 0,
            CriticalHitAccuracy: 0,
            CriticalHitDamage: 0,
            DamageRatio: new UnitAttackDamageRatio.Additional(100),
            DamageShare: 1.0,
            WardModifierIds: [])));
        Assert.That(provider.GetBattleAttackStats(state, healthy.Id, poison), Is.EqualTo(new UnitAttackStats(
            Source: UnitAttackSource.Fire,
            Reach: UnitAttackReach.Any,
            IsInfinite: true,
            InfiniteChancePercent: 0,
            Accuracy: 80,
            AccuracyReductionPerTarget: 0,
            Damage: 15,
            MaxDamage: 300,
            Heal: 0,
            DrainPercent: 0,
            IncreaseDamagePercent: 0,
            ReduceDamagePercent: 0,
            ReduceInitiativePercent: 0,
            CriticalHitDamagePercent: 0,
            CriticalHitAccuracy: 0,
            CriticalHitDamage: 0,
            DamageRatio: new UnitAttackDamageRatio.Additional(100),
            DamageShare: 1.0,
            WardModifierIds: [])));
    }

    [Test]
    public void AttackReplacementTest()
    {
        UnitAttackDefinition rage = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("rage"), initiative: 70, damage: 80, accuracy: 90, reach: UnitAttackReach.Any);
        UnitAttackDefinition poison = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("poison"), initiative: 50, damage: 10, accuracy: 60, reach: UnitAttackReach.Any) with
        {
            Type = UnitAttackType.Poison,
            Source = UnitAttackSource.Death
        };
        UnitDefinition definition = TestHelpers.SimpleUnitDefinition("unit", maxHitpoints: 100, initiative: 50, damage: 40);
        UnitDynamicUpgradeDefinition dynamicUpgrade = new(
            definition.Id,
            UpgradeChangeLevel: 10,
            LowLevelUpgrade: UnitDynamicUpgrade.Empty with { Damage = 10, Initiative = 5 },
            HighLevelUpgrade: UnitDynamicUpgrade.Empty);
        UnitModifierDefinition modifier = TestHelpers.SimpleModifier("modifier") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { Damage = new UnitStatModifier(0, 50, 0) },
            ConditionalEffects =
            [
                new UnitModifierConditionalEffects(
                    [new UnitModifierCondition.HitpointsPercent(UnitModifierCondition.ComparisonType.Less, 50)],
                    TestHelpers.SimpleModifierEffects() with { AttackId = rage.Id },
                    IsSecondaryAttack: false,
                    IsWoundScaled: false),
                new UnitModifierConditionalEffects(
                    [],
                    TestHelpers.SimpleModifierEffects() with { AttackId = poison.Id },
                    IsSecondaryAttack: true,
                    IsWoundScaled: false)
            ]
        };
        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(definition)
            .AddAttack(rage)
            .AddAttack(poison)
            .AddUnitDynamicUpgrade(dynamicUpgrade)
            .AddUnitModifier(modifier)
            .Build();
        GlobalVariables globals = new();

        BattleUnit wounded = new(new BattleUnitId(0), null, definition.Id, BattleSide.Defender, 40, 0, 0, 3, [UnitModifier.Permanent(modifier.Id)], [], null, [], null, false);
        BattleUnit healthy = new(new BattleUnitId(1), null, definition.Id, BattleSide.Defender, 60, 0, 0, 3, [UnitModifier.Permanent(modifier.Id)], [], null, [], null, false);
        BattleState state = new BattleStateBuilder(definitions)
            .Add(wounded, GridPosition.FrontBottom)
            .Add(healthy, GridPosition.FrontCenter)
            .Build(BattleModifiers.None, TestHelpers.SimpleBattleInfo());

        UnitStatsProvider provider = new(definitions, globals, GameScenarioProvider.Empty.Definition);

        Assert.That(provider.GetBattleUnitAttacks(state, wounded.Id), Is.EqualTo(new UnitAttacks(rage, poison)));
        Assert.That(provider.GetBattleUnitAttacks(state, healthy.Id), Is.EqualTo(new UnitAttacks(definition.Attack, poison)));
        Assert.That(provider.GetBattleUnitStats(state, wounded.Id), Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 0,
            Regeneration: 5,
            Initiative: 70,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
        Assert.That(provider.GetBattleUnitStats(state, healthy.Id), Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 0,
            Regeneration: 5,
            Initiative: 60,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
        Assert.That(provider.GetBattleAttackStats(state, wounded.Id, rage), Is.EqualTo(new UnitAttackStats(
            Source: UnitAttackSource.Weapon,
            Reach: UnitAttackReach.Any,
            IsInfinite: false,
            InfiniteChancePercent: 0,
            Accuracy: 90,
            AccuracyReductionPerTarget: 0,
            Damage: 120,
            MaxDamage: 300,
            Heal: 0,
            DrainPercent: 0,
            IncreaseDamagePercent: 0,
            ReduceDamagePercent: 0,
            ReduceInitiativePercent: 0,
            CriticalHitDamagePercent: 0,
            CriticalHitAccuracy: 0,
            CriticalHitDamage: 0,
            DamageRatio: new UnitAttackDamageRatio.Additional(100),
            DamageShare: 1.0,
            WardModifierIds: [])));
        Assert.That(provider.GetBattleAttackStats(state, healthy.Id, definition.Attack), Is.EqualTo(new UnitAttackStats(
            Source: UnitAttackSource.Weapon,
            Reach: UnitAttackReach.Any,
            IsInfinite: false,
            InfiniteChancePercent: 0,
            Accuracy: 100,
            AccuracyReductionPerTarget: 0,
            Damage: 90,
            MaxDamage: 300,
            Heal: 0,
            DrainPercent: 0,
            IncreaseDamagePercent: 0,
            ReduceDamagePercent: 0,
            ReduceInitiativePercent: 0,
            CriticalHitDamagePercent: 0,
            CriticalHitAccuracy: 0,
            CriticalHitDamage: 0,
            DamageRatio: new UnitAttackDamageRatio.Additional(100),
            DamageShare: 1.0,
            WardModifierIds: [])));
        Assert.That(provider.GetBattleAttackStats(state, wounded.Id, poison), Is.EqualTo(new UnitAttackStats(
            Source: UnitAttackSource.Death,
            Reach: UnitAttackReach.Any,
            IsInfinite: false,
            InfiniteChancePercent: 0,
            Accuracy: 60,
            AccuracyReductionPerTarget: 0,
            Damage: 10,
            MaxDamage: 300,
            Heal: 0,
            DrainPercent: 0,
            IncreaseDamagePercent: 0,
            ReduceDamagePercent: 0,
            ReduceInitiativePercent: 0,
            CriticalHitDamagePercent: 0,
            CriticalHitAccuracy: 0,
            CriticalHitDamage: 0,
            DamageRatio: new UnitAttackDamageRatio.Additional(100),
            DamageShare: 1.0,
            WardModifierIds: [])));
    }

    [Test]
    public void DamageConversionTest()
    {
        UnitAttackDefinition heal = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("heal"), initiative: 50, damage: 0, accuracy: 100, reach: UnitAttackReach.Any) with
        {
            Type = UnitAttackType.Heal,
            Source = UnitAttackSource.Life,
            Heal = 40
        };
        UnitAttackDefinition cure = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("cure"), initiative: 50, damage: 0, accuracy: 100, reach: UnitAttackReach.Any) with
        {
            Type = UnitAttackType.Cure,
            Source = UnitAttackSource.Life
        };
        UnitAttackDefinition paralyze = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("paralyze"), initiative: 50, damage: 0, accuracy: 60, reach: UnitAttackReach.Any) with
        {
            Type = UnitAttackType.Paralyze,
            Source = UnitAttackSource.Mind
        };
        UnitAttackDefinition poison = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("poison"), initiative: 50, damage: 10, accuracy: 60, reach: UnitAttackReach.Any) with
        {
            Type = UnitAttackType.Poison,
            Source = UnitAttackSource.Death
        };
        UnitDefinition healerDefinition = TestHelpers.SimpleUnitDefinition("healer", maxHitpoints: 100, initiative: 50, damage: 0) with
        {
            Attack = heal,
            SecondaryAttack = cure
        };
        UnitDefinition paralyzerDefinition = TestHelpers.SimpleUnitDefinition("paralyzer", maxHitpoints: 100, initiative: 50, damage: 0) with
        {
            Attack = paralyze
        };
        UnitDefinition fighterDefinition = TestHelpers.SimpleUnitDefinition("fighter", maxHitpoints: 100, initiative: 50, damage: 40) with
        {
            SecondaryAttack = poison
        };
        UnitDynamicUpgradeDefinition dynamicUpgrade = new(
            healerDefinition.Id,
            UpgradeChangeLevel: 10,
            LowLevelUpgrade: UnitDynamicUpgrade.Empty with { Damage = 7, Heal = 5, Accuracy = 1 },
            HighLevelUpgrade: UnitDynamicUpgrade.Empty);
        UnitModifierDefinition modifier = TestHelpers.SimpleModifier("modifier") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                AttackConversion = UnitAttackConversionType.Damage,
                Damage = new UnitStatModifier(0, 50, 0)
            }
        };
        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(healerDefinition)
            .AddUnit(paralyzerDefinition)
            .AddUnit(fighterDefinition)
            .AddUnitDynamicUpgrade(dynamicUpgrade)
            .AddUnitModifier(modifier)
            .Build();
        GlobalVariables globals = new();

        BattleUnit healer = new(new BattleUnitId(0), null, healerDefinition.Id, BattleSide.Defender, 100, 0, 0, 3, [UnitModifier.Permanent(modifier.Id)], [], null, [], null, false);
        BattleUnit paralyzer = new(new BattleUnitId(1), null, paralyzerDefinition.Id, BattleSide.Defender, 100, 0, 0, 1, [UnitModifier.Permanent(modifier.Id)], [], null, [], null, false);
        BattleUnit fighter = new(new BattleUnitId(2), null, fighterDefinition.Id, BattleSide.Defender, 100, 0, 0, 1, [UnitModifier.Permanent(modifier.Id)], [], null, [], null, false);
        BattleState state = new BattleStateBuilder(definitions)
            .Add(healer, GridPosition.FrontBottom)
            .Add(paralyzer, GridPosition.FrontCenter)
            .Add(fighter, GridPosition.FrontTop)
            .Build(BattleModifiers.None, TestHelpers.SimpleBattleInfo());

        UnitStatsProvider provider = new(definitions, globals, GameScenarioProvider.Empty.Definition);

        UnitAttackDefinition healDamage = heal with
        {
            Type = UnitAttackType.Damage,
            Accuracy = 82,
            Damage = 50,
            Heal = 0
        };

        Assert.That(provider.GetBattleUnitAttacks(state, healer.Id), Is.EqualTo(new UnitAttacks(
            healDamage,
            cure with
            {
                Type = UnitAttackType.Damage,
                Accuracy = 82,
                Damage = 14,
                DamageRatio = new UnitAttackDamageRatio.Split()
            })));
        Assert.That(provider.GetBattleUnitAttacks(state, paralyzer.Id), Is.EqualTo(new UnitAttacks(
            paralyze with
            {
                Type = UnitAttackType.Damage,
                Accuracy = 80,
                Damage = 36,
                DamageRatio = new UnitAttackDamageRatio.Split()
            },
            null)));
        Assert.That(provider.GetBattleUnitAttacks(state, fighter.Id), Is.EqualTo(new UnitAttacks(fighterDefinition.Attack, poison)));
        Assert.That(provider.GetBattleAttackStats(state, healer.Id, healDamage), Is.EqualTo(new UnitAttackStats(
            Source: UnitAttackSource.Life,
            Reach: UnitAttackReach.Any,
            IsInfinite: false,
            InfiniteChancePercent: 0,
            Accuracy: 82,
            AccuracyReductionPerTarget: 0,
            Damage: 75,
            MaxDamage: 300,
            Heal: 0,
            DrainPercent: 0,
            IncreaseDamagePercent: 0,
            ReduceDamagePercent: 0,
            ReduceInitiativePercent: 0,
            CriticalHitDamagePercent: 0,
            CriticalHitAccuracy: 0,
            CriticalHitDamage: 0,
            DamageRatio: new UnitAttackDamageRatio.Additional(100),
            DamageShare: 1.0,
            WardModifierIds: [])));
    }

    [Test]
    public void DrainLifeConversionTest()
    {
        UnitAttackDefinition poison = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("poison"), initiative: 50, damage: 10, accuracy: 60, reach: UnitAttackReach.Any) with
        {
            Type = UnitAttackType.Poison,
            Source = UnitAttackSource.Death
        };
        UnitDefinition fighterDefinition = TestHelpers.SimpleUnitDefinition("fighter", maxHitpoints: 100, initiative: 50, damage: 40) with
        {
            SecondaryAttack = poison
        };
        UnitDefinition vampireDefinition = TestHelpers.SimpleUnitDefinition("vampire", maxHitpoints: 100, initiative: 50, damage: 30) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("vampire"), initiative: 50, damage: 30, accuracy: 100, reach: UnitAttackReach.Any) with
            {
                Type = UnitAttackType.DrainLife,
                Source = UnitAttackSource.Death
            }
        };
        UnitModifierDefinition drainLife = TestHelpers.SimpleModifier("drainLife") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { AttackConversion = UnitAttackConversionType.DrainLife }
        };
        UnitModifierDefinition drainLifeOverflow = TestHelpers.SimpleModifier("drainLifeOverflow") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { AttackConversion = UnitAttackConversionType.DrainLifeOverflow }
        };
        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(fighterDefinition)
            .AddUnit(vampireDefinition)
            .AddUnitModifier(drainLife)
            .AddUnitModifier(drainLifeOverflow)
            .Build();
        GlobalVariables globals = new();

        BattleUnit fighter = new(new BattleUnitId(0), null, fighterDefinition.Id, BattleSide.Defender, 100, 0, 0, 1, [UnitModifier.Permanent(drainLife.Id)], [], null, [], null, false);
        BattleUnit vampire = new(new BattleUnitId(1), null, vampireDefinition.Id, BattleSide.Defender, 100, 0, 0, 1, [UnitModifier.Permanent(drainLife.Id)], [], null, [], null, false);
        BattleUnit thaumaturge = new(new BattleUnitId(2), null, vampireDefinition.Id, BattleSide.Defender, 100, 0, 0, 1, [UnitModifier.Permanent(drainLife.Id), UnitModifier.Permanent(drainLifeOverflow.Id)], [], null, [], null, false);
        BattleState state = new BattleStateBuilder(definitions)
            .Add(fighter, GridPosition.FrontBottom)
            .Add(vampire, GridPosition.FrontCenter)
            .Add(thaumaturge, GridPosition.FrontTop)
            .Build(BattleModifiers.None, TestHelpers.SimpleBattleInfo());

        UnitStatsProvider provider = new(definitions, globals, GameScenarioProvider.Empty.Definition);

        UnitAttackDefinition fighterDrainLife = fighterDefinition.Attack with { Type = UnitAttackType.DrainLife };

        Assert.That(provider.GetBattleUnitAttacks(state, fighter.Id), Is.EqualTo(new UnitAttacks(
            fighterDrainLife,
            poison with { Type = UnitAttackType.DrainLife })));
        Assert.That(provider.GetBattleUnitAttacks(state, vampire.Id), Is.EqualTo(new UnitAttacks(vampireDefinition.Attack, null)));
        Assert.That(provider.GetBattleUnitAttacks(state, thaumaturge.Id), Is.EqualTo(new UnitAttacks(
            vampireDefinition.Attack with { Type = UnitAttackType.DrainLifeOverflow },
            null)));
        Assert.That(provider.GetBattleAttackStats(state, fighter.Id, fighterDrainLife), Is.EqualTo(new UnitAttackStats(
            Source: UnitAttackSource.Weapon,
            Reach: UnitAttackReach.Any,
            IsInfinite: false,
            InfiniteChancePercent: 0,
            Accuracy: 100,
            AccuracyReductionPerTarget: 0,
            Damage: 40,
            MaxDamage: 300,
            Heal: 0,
            DrainPercent: 50,
            IncreaseDamagePercent: 0,
            ReduceDamagePercent: 0,
            ReduceInitiativePercent: 0,
            CriticalHitDamagePercent: 0,
            CriticalHitAccuracy: 0,
            CriticalHitDamage: 0,
            DamageRatio: new UnitAttackDamageRatio.Additional(100),
            DamageShare: 1.0,
            WardModifierIds: [])));
    }

    [Test]
    public void HealConversionTest()
    {
        UnitAttackDefinition paralyze = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("paralyze"), initiative: 50, damage: 0, accuracy: 70, reach: UnitAttackReach.Any) with
        {
            Type = UnitAttackType.Paralyze,
            Source = UnitAttackSource.Mind
        };
        UnitAttackDefinition increaseDamage = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("increaseDamage"), initiative: 50, damage: 0, accuracy: 100, reach: UnitAttackReach.Any) with
        {
            Type = UnitAttackType.IncreaseDamage,
            Source = UnitAttackSource.Life,
            Level = 1
        };
        UnitAttackDefinition heal = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("heal"), initiative: 50, damage: 0, accuracy: 100, reach: UnitAttackReach.Any) with
        {
            Type = UnitAttackType.Heal,
            Source = UnitAttackSource.Life,
            Heal = 40
        };
        UnitDefinition fighterDefinition = TestHelpers.SimpleUnitDefinition("fighter", maxHitpoints: 100, initiative: 50, damage: 40) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("fighter"), initiative: 50, damage: 40, accuracy: 80, reach: UnitAttackReach.Any),
            SecondaryAttack = paralyze
        };
        UnitDefinition supporterDefinition = TestHelpers.SimpleUnitDefinition("supporter", maxHitpoints: 100, initiative: 50, damage: 0) with
        {
            Attack = increaseDamage
        };
        UnitDefinition healerDefinition = TestHelpers.SimpleUnitDefinition("healer", maxHitpoints: 100, initiative: 50, damage: 0) with
        {
            Attack = heal,
            SecondaryAttack = increaseDamage
        };
        UnitModifierDefinition modifier = TestHelpers.SimpleModifier("modifier") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { AttackConversion = UnitAttackConversionType.Heal }
        };
        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(fighterDefinition)
            .AddUnit(supporterDefinition)
            .AddUnit(healerDefinition)
            .AddUnitModifier(modifier)
            .Build();
        GlobalVariables globals = new();

        BattleUnit fighter = new(new BattleUnitId(0), null, fighterDefinition.Id, BattleSide.Defender, 100, 0, 0, 1, [UnitModifier.Permanent(modifier.Id)], [], null, [], null, false);
        BattleUnit supporter = new(new BattleUnitId(1), null, supporterDefinition.Id, BattleSide.Defender, 100, 0, 0, 1, [UnitModifier.Permanent(modifier.Id)], [], null, [], null, false);
        BattleUnit healer = new(new BattleUnitId(2), null, healerDefinition.Id, BattleSide.Defender, 100, 0, 0, 1, [UnitModifier.Permanent(modifier.Id)], [], null, [], null, false);
        BattleState state = new BattleStateBuilder(definitions)
            .Add(fighter, GridPosition.FrontBottom)
            .Add(supporter, GridPosition.FrontCenter)
            .Add(healer, GridPosition.FrontTop)
            .Build(BattleModifiers.None, TestHelpers.SimpleBattleInfo());

        UnitStatsProvider provider = new(definitions, globals, GameScenarioProvider.Empty.Definition);

        Assert.That(provider.GetBattleUnitAttacks(state, fighter.Id), Is.EqualTo(new UnitAttacks(
            fighterDefinition.Attack with
            {
                Type = UnitAttackType.Heal,
                Source = UnitAttackSource.Life,
                Accuracy = 100,
                Damage = 0,
                Heal = 32
            },
            paralyze with
            {
                Type = UnitAttackType.Heal,
                Source = UnitAttackSource.Life,
                Accuracy = 100,
                Heal = 6
            })));
        Assert.That(provider.GetBattleUnitAttacks(state, supporter.Id), Is.EqualTo(new UnitAttacks(
            increaseDamage with
            {
                Type = UnitAttackType.Heal,
                Accuracy = 100,
                Heal = 45
            },
            null)));
        Assert.That(provider.GetBattleUnitAttacks(state, healer.Id), Is.EqualTo(new UnitAttacks(heal, increaseDamage)));
    }

    [Test]
    public void CurseConversionTest()
    {
        UnitAttackDefinition heal = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("heal"), initiative: 50, damage: 0, accuracy: 100, reach: UnitAttackReach.Any) with
        {
            Type = UnitAttackType.Heal,
            Source = UnitAttackSource.Life,
            Heal = 40
        };
        UnitAttackDefinition cure = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("cure"), initiative: 50, damage: 0, accuracy: 100, reach: UnitAttackReach.Any) with
        {
            Type = UnitAttackType.Cure,
            Source = UnitAttackSource.Life
        };
        UnitAttackDefinition increaseDamage = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("increaseDamage"), initiative: 50, damage: 0, accuracy: 90, reach: UnitAttackReach.Any) with
        {
            Type = UnitAttackType.IncreaseDamage,
            Source = UnitAttackSource.Life,
            Level = 3
        };
        UnitAttackDefinition giveAdditionalAttack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("giveAdditionalAttack"), initiative: 50, damage: 0, accuracy: 100, reach: UnitAttackReach.Any) with
        {
            Type = UnitAttackType.GiveAdditionalAttack,
            Source = UnitAttackSource.Life
        };
        UnitAttackDefinition summon = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("summon"), initiative: 50, damage: 0, accuracy: 100, reach: UnitAttackReach.Any) with
        {
            Type = UnitAttackType.Summon
        };
        UnitDefinition healerDefinition = TestHelpers.SimpleUnitDefinition("healer", maxHitpoints: 100, initiative: 50, damage: 0) with
        {
            Attack = heal,
            SecondaryAttack = cure
        };
        UnitDefinition supporterDefinition = TestHelpers.SimpleUnitDefinition("supporter", maxHitpoints: 100, initiative: 50, damage: 0) with
        {
            Attack = increaseDamage
        };
        UnitDefinition granterDefinition = TestHelpers.SimpleUnitDefinition("granter", maxHitpoints: 100, initiative: 50, damage: 0) with
        {
            Attack = giveAdditionalAttack,
            SecondaryAttack = cure
        };
        UnitDefinition summonerDefinition = TestHelpers.SimpleUnitDefinition("summoner", maxHitpoints: 100, initiative: 50, damage: 0) with
        {
            Attack = summon,
            SecondaryAttack = heal
        };
        UnitModifierDefinition modifier = TestHelpers.SimpleModifier("modifier") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { AttackConversion = UnitAttackConversionType.Curse }
        };
        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(healerDefinition)
            .AddUnit(supporterDefinition)
            .AddUnit(granterDefinition)
            .AddUnit(summonerDefinition)
            .AddUnitModifier(modifier)
            .Build();
        GlobalVariables globals = new();

        BattleUnit healer = new(new BattleUnitId(0), null, healerDefinition.Id, BattleSide.Defender, 100, 0, 0, 1, [UnitModifier.Permanent(modifier.Id)], [], null, [], null, false);
        BattleUnit supporter = new(new BattleUnitId(1), null, supporterDefinition.Id, BattleSide.Defender, 100, 0, 0, 1, [UnitModifier.Permanent(modifier.Id)], [], null, [], null, false);
        BattleUnit granter = new(new BattleUnitId(2), null, granterDefinition.Id, BattleSide.Defender, 100, 0, 0, 1, [UnitModifier.Permanent(modifier.Id)], [], null, [], null, false);
        BattleUnit summoner = new(new BattleUnitId(3), null, summonerDefinition.Id, BattleSide.Defender, 100, 0, 0, 1, [UnitModifier.Permanent(modifier.Id)], [], null, [], null, false);
        BattleState state = new BattleStateBuilder(definitions)
            .Add(healer, GridPosition.FrontBottom)
            .Add(supporter, GridPosition.FrontCenter)
            .Add(granter, GridPosition.FrontTop)
            .Add(summoner, GridPosition.BackBottom)
            .Build(BattleModifiers.None, TestHelpers.SimpleBattleInfo());

        UnitStatsProvider provider = new(definitions, globals, GameScenarioProvider.Empty.Definition);

        Assert.That(provider.GetBattleUnitAttacks(state, healer.Id), Is.EqualTo(new UnitAttacks(
            heal with
            {
                Type = UnitAttackType.ReduceLevel,
                Accuracy = 55,
                Heal = 0
            },
            cure with
            {
                Type = UnitAttackType.ReduceInitiative,
                Accuracy = 70,
                Level = 1
            })));
        Assert.That(provider.GetBattleUnitAttacks(state, supporter.Id), Is.EqualTo(new UnitAttacks(
            increaseDamage with
            {
                Type = UnitAttackType.ReduceDamage,
                Accuracy = 59,
                Level = 2
            },
            null)));
        Assert.That(provider.GetBattleUnitAttacks(state, granter.Id), Is.EqualTo(new UnitAttacks(
            giveAdditionalAttack with
            {
                Type = UnitAttackType.Paralyze,
                Accuracy = 80
            },
            null)));
        Assert.That(provider.GetBattleUnitAttacks(state, summoner.Id), Is.EqualTo(new UnitAttacks(summon, heal)));
    }

    [Test]
    public void FractionalPercentTest()
    {
        UnitDefinition definition = TestHelpers.SimpleUnitDefinition("unit", maxHitpoints: 130, initiative: 50, damage: 25);
        UnitModifierDefinition large = TestHelpers.SimpleModifier("large") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { Hitpoints = new UnitStatModifier(0, -7.5m, 0) }
        };
        UnitModifierDefinition small = TestHelpers.SimpleModifier("small") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { Hitpoints = new UnitStatModifier(0, -2.5m, 0) }
        };
        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder().AddUnit(definition).AddUnitModifier(large).AddUnitModifier(small).Build();
        GlobalVariables globals = new();

        BattleUnit one = new(new BattleUnitId(0), null, definition.Id, BattleSide.Defender, 100, 0, 0, 1, [UnitModifier.Permanent(large.Id)], [], null, [], null, false);
        BattleUnit both = new(new BattleUnitId(1), null, definition.Id, BattleSide.Defender, 100, 0, 0, 1, [UnitModifier.Permanent(large.Id), UnitModifier.Permanent(small.Id)], [], null, [], null, false);
        BattleState state = new BattleStateBuilder(definitions)
            .Add(one, GridPosition.FrontBottom)
            .Add(both, GridPosition.FrontCenter)
            .Build(BattleModifiers.None, TestHelpers.SimpleBattleInfo());

        UnitStatsProvider provider = new(definitions, globals, GameScenarioProvider.Empty.Definition);

        Assert.That(provider.GetBattleUnitStats(state, one.Id), Is.EqualTo(new UnitStats(
            MaxHitpoints: 121,
            Armor: 0,
            Regeneration: 5,
            Initiative: 50,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
        Assert.That(provider.GetBattleUnitStats(state, both.Id), Is.EqualTo(new UnitStats(
            MaxHitpoints: 118,
            Armor: 0,
            Regeneration: 5,
            Initiative: 50,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
    }

    [Test]
    public void NoModifierConditionalEffectsTest()
    {
        UnitDefinition definition = TestHelpers.SimpleUnitDefinition("unit", maxHitpoints: 100, initiative: 50, damage: 25);
        UnitModifierDefinition companion = TestHelpers.SimpleModifier("companion");
        UnitModifierDefinition modifier = TestHelpers.SimpleModifier("modifier") with
        {
            ConditionalEffects =
            [
                new UnitModifierConditionalEffects(
                    [new UnitModifierCondition.NoModifier(companion.Id)],
                    TestHelpers.SimpleModifierEffects() with { Armor = new UnitStatModifier(10, 0, 0) },
                    IsSecondaryAttack: false,
                    IsWoundScaled: false)
            ]
        };
        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(definition)
            .AddUnitModifier(companion)
            .AddUnitModifier(modifier)
            .Build();
        GlobalVariables globals = new();

        WorldUnit paired = TestHelpers.SimpleUnit(new WorldUnitId("paired"), definition) with { Modifiers = [UnitModifier.Permanent(modifier.Id), UnitModifier.FromEquipment(companion.Id)] };
        WorldUnit alone = TestHelpers.SimpleUnit(new WorldUnitId("alone"), definition) with { Modifiers = [UnitModifier.Permanent(modifier.Id)] };
        UnitStatsProvider provider = new(definitions, globals, GameScenarioProvider.Empty.Definition);

        Assert.That(provider.GetWorldUnitStats(paired), Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 0,
            Regeneration: 5,
            Initiative: 50,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
        Assert.That(provider.GetWorldUnitStats(alone), Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 10,
            Regeneration: 5,
            Initiative: 50,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
    }

    [Test]
    public void AttackTypeTest()
    {
        UnitAttackDefinition paralyze = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("paralyze"), initiative: 50, damage: 0, accuracy: 70, reach: UnitAttackReach.Any) with
        {
            Type = UnitAttackType.Paralyze,
            Source = UnitAttackSource.Mind
        };
        UnitAttackDefinition burn = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("burn"), initiative: 50, damage: 10, accuracy: 90, reach: UnitAttackReach.Any) with
        {
            Source = UnitAttackSource.Fire
        };
        UnitAttackDefinition heal = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("heal"), initiative: 50, damage: 0, accuracy: 100, reach: UnitAttackReach.Any) with
        {
            Type = UnitAttackType.Heal,
            Source = UnitAttackSource.Life,
            Heal = 40
        };
        UnitDefinition fighterDefinition = TestHelpers.SimpleUnitDefinition("fighter", maxHitpoints: 100, initiative: 50, damage: 40) with
        {
            SecondaryAttack = paralyze
        };
        UnitDefinition arsonistDefinition = TestHelpers.SimpleUnitDefinition("arsonist", maxHitpoints: 100, initiative: 50, damage: 30) with
        {
            SecondaryAttack = burn
        };
        UnitDefinition healerDefinition = TestHelpers.SimpleUnitDefinition("healer", maxHitpoints: 100, initiative: 50, damage: 0) with
        {
            Attack = heal
        };
        UnitDynamicUpgradeDefinition dynamicUpgrade = new(
            fighterDefinition.Id,
            UpgradeChangeLevel: 10,
            LowLevelUpgrade: UnitDynamicUpgrade.Empty with { Damage = 10 },
            HighLevelUpgrade: UnitDynamicUpgrade.Empty);
        UnitModifierDefinition drainLifeOverflow = TestHelpers.SimpleModifier("drainLifeOverflow") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { AttackType = UnitAttackType.DrainLifeOverflow }
        };
        UnitModifierDefinition damage = TestHelpers.SimpleModifier("damage") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { AttackType = UnitAttackType.Damage }
        };
        UnitModifierDefinition blister = TestHelpers.SimpleModifier("blister") with
        {
            ConditionalEffects =
            [
                new UnitModifierConditionalEffects(
                    [],
                    TestHelpers.SimpleModifierEffects() with { AttackType = UnitAttackType.Blister },
                    IsSecondaryAttack: true,
                    IsWoundScaled: false)
            ]
        };
        UnitModifierDefinition giveProtection = TestHelpers.SimpleModifier("giveProtection") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { AttackType = UnitAttackType.GiveProtection }
        };
        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(fighterDefinition)
            .AddUnit(arsonistDefinition)
            .AddUnit(healerDefinition)
            .AddUnitDynamicUpgrade(dynamicUpgrade)
            .AddUnitModifier(drainLifeOverflow)
            .AddUnitModifier(damage)
            .AddUnitModifier(blister)
            .AddUnitModifier(giveProtection)
            .Build();
        GlobalVariables globals = new();

        BattleUnit fighter = new(new BattleUnitId(0), null, fighterDefinition.Id, BattleSide.Defender, 100, 0, 0, 3, [UnitModifier.Permanent(drainLifeOverflow.Id)], [], null, [], null, false);
        BattleUnit duelist = new(new BattleUnitId(1), null, fighterDefinition.Id, BattleSide.Defender, 100, 0, 0, 3, [UnitModifier.Permanent(damage.Id)], [], null, [], null, false);
        BattleUnit arsonist = new(new BattleUnitId(2), null, arsonistDefinition.Id, BattleSide.Defender, 100, 0, 0, 1, [UnitModifier.Permanent(blister.Id)], [], null, [], null, false);
        BattleUnit healer = new(new BattleUnitId(3), null, healerDefinition.Id, BattleSide.Defender, 100, 0, 0, 1, [UnitModifier.Permanent(giveProtection.Id)], [], null, [], null, false);
        BattleState state = new BattleStateBuilder(definitions)
            .Add(fighter, GridPosition.FrontBottom)
            .Add(duelist, GridPosition.FrontCenter)
            .Add(arsonist, GridPosition.FrontTop)
            .Add(healer, GridPosition.BackCenter)
            .Build(BattleModifiers.None, TestHelpers.SimpleBattleInfo());

        UnitStatsProvider provider = new(definitions, globals, GameScenarioProvider.Empty.Definition);

        UnitAttackDefinition fighterDrainLifeOverflow = fighterDefinition.Attack with
        {
            Type = UnitAttackType.DrainLifeOverflow
        };

        Assert.That(provider.GetBattleUnitAttacks(state, fighter.Id), Is.EqualTo(new UnitAttacks(fighterDrainLifeOverflow, paralyze)));
        Assert.That(provider.GetBattleUnitAttacks(state, duelist.Id), Is.EqualTo(new UnitAttacks(fighterDefinition.Attack, paralyze)));
        Assert.That(provider.GetBattleUnitAttacks(state, arsonist.Id), Is.EqualTo(new UnitAttacks(
            arsonistDefinition.Attack,
            burn with { Type = UnitAttackType.Blister })));
        Assert.That(provider.GetBattleUnitAttacks(state, healer.Id), Is.EqualTo(new UnitAttacks(
            heal with { Type = UnitAttackType.GiveProtection },
            null)));
        Assert.That(provider.GetBattleAttackStats(state, fighter.Id, fighterDrainLifeOverflow), Is.EqualTo(new UnitAttackStats(
            Source: UnitAttackSource.Weapon,
            Reach: UnitAttackReach.Any,
            IsInfinite: false,
            InfiniteChancePercent: 0,
            Accuracy: 100,
            AccuracyReductionPerTarget: 0,
            Damage: 60,
            MaxDamage: 300,
            Heal: 0,
            DrainPercent: 50,
            IncreaseDamagePercent: 0,
            ReduceDamagePercent: 0,
            ReduceInitiativePercent: 0,
            CriticalHitDamagePercent: 0,
            CriticalHitAccuracy: 0,
            CriticalHitDamage: 0,
            DamageRatio: new UnitAttackDamageRatio.Additional(100),
            DamageShare: 1.0,
            WardModifierIds: [])));
    }

    [Test]
    public void DowngradedWardsTest()
    {
        UnitDefinition definition = TestHelpers.SimpleUnitDefinition("unit", maxHitpoints: 100, initiative: 50, damage: 25) with
        {
            Wards =
            [
                new UnitAttackSourceWard(UnitAttackSource.Fire, UnitWardCategory.Always),
                new UnitAttackSourceWard(UnitAttackSource.Water, UnitWardCategory.Once),
                new UnitAttackSourceWard(UnitAttackSource.Earth, UnitWardCategory.Always),
                new UnitAttackClassWard(UnitAttackType.Poison, UnitWardCategory.Always)
            ]
        };
        UnitModifierDefinition blessing = TestHelpers.SimpleModifier("blessing") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                Wards =
                [
                    new UnitAttackSourceWard(UnitAttackSource.Water, UnitWardCategory.Always),
                    new UnitAttackSourceWard(UnitAttackSource.Air, UnitWardCategory.Once)
                ]
            }
        };
        UnitModifierDefinition downgrade = TestHelpers.SimpleModifier("downgrade") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                DowngradedWardSources = [UnitAttackSource.Fire, UnitAttackSource.Water, UnitAttackSource.Air, UnitAttackSource.Death]
            }
        };
        UnitModifierDefinition otherDowngrade = TestHelpers.SimpleModifier("otherdowngrade") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { DowngradedWardSources = [UnitAttackSource.Fire] }
        };
        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(definition)
            .AddUnitModifier(blessing)
            .AddUnitModifier(downgrade)
            .AddUnitModifier(otherDowngrade)
            .Build();
        ImmutableArray<UnitModifier> modifiers =
        [
            UnitModifier.FromWeakenSpell(downgrade.Id, 1, casterId: null),
            UnitModifier.FromWeakenSpell(otherDowngrade.Id, 1, casterId: null),
            UnitModifier.FromSpell(blessing.Id, 1, casterId: null)
        ];

        WorldUnit worldUnit = TestHelpers.SimpleUnit(new WorldUnitId("unit"), definition) with { Modifiers = modifiers };
        BattleUnit battleUnit = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, definition.Id, BattleSide.Defender, hitpoints: 100) with
        {
            Modifiers = modifiers
        };
        BattleUnit spent = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, definition.Id, BattleSide.Defender, hitpoints: 100) with
        {
            Modifiers = modifiers,
            ConsumedWards = [new UnitAttackSourceWard(UnitAttackSource.Fire, UnitWardCategory.Once)]
        };
        BattleState state = new BattleStateBuilder(definitions)
            .Add(battleUnit, GridPosition.FrontBottom)
            .Add(spent, GridPosition.FrontCenter)
            .Build(BattleModifiers.None, TestHelpers.SimpleBattleInfo());

        UnitStatsProvider provider = new(definitions, new GlobalVariables(), GameScenarioProvider.Empty.Definition);

        Assert.That(provider.GetWorldUnitWards(worldUnit), Is.EqualTo(new UnitWard[]
        {
            new UnitAttackSourceWard(UnitAttackSource.Fire, UnitWardCategory.Once),
            new UnitAttackSourceWard(UnitAttackSource.Earth, UnitWardCategory.Always),
            new UnitAttackClassWard(UnitAttackType.Poison, UnitWardCategory.Always),
            new UnitAttackSourceWard(UnitAttackSource.Water, UnitWardCategory.Once)
        }));
        Assert.That(provider.GetBattleUnitWards(state, battleUnit.Id), Is.EqualTo(new UnitWard[]
        {
            new UnitAttackSourceWard(UnitAttackSource.Fire, UnitWardCategory.Once),
            new UnitAttackSourceWard(UnitAttackSource.Earth, UnitWardCategory.Always),
            new UnitAttackClassWard(UnitAttackType.Poison, UnitWardCategory.Always),
            new UnitAttackSourceWard(UnitAttackSource.Water, UnitWardCategory.Once)
        }));
        Assert.That(provider.GetBattleUnitWards(state, spent.Id), Is.EqualTo(new UnitWard[]
        {
            new UnitAttackSourceWard(UnitAttackSource.Earth, UnitWardCategory.Always),
            new UnitAttackClassWard(UnitAttackType.Poison, UnitWardCategory.Always),
            new UnitAttackSourceWard(UnitAttackSource.Water, UnitWardCategory.Once)
        }));
    }

    [Test]
    public void NoModifierDowngradedWardsTest()
    {
        UnitDefinition definition = TestHelpers.SimpleUnitDefinition("unit", maxHitpoints: 100, initiative: 50, damage: 25) with
        {
            Wards = [new UnitAttackSourceWard(UnitAttackSource.Fire, UnitWardCategory.Always)]
        };
        UnitModifierDefinition immunity = TestHelpers.SimpleModifier("immunity");
        UnitModifierDefinition downgrade = TestHelpers.SimpleModifier("downgrade") with
        {
            ConditionalEffects =
            [
                new UnitModifierConditionalEffects(
                    [new UnitModifierCondition.NoModifier(immunity.Id)],
                    TestHelpers.SimpleModifierEffects() with { DowngradedWardSources = [UnitAttackSource.Fire] },
                    IsSecondaryAttack: false,
                    IsWoundScaled: false)
            ]
        };
        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(definition)
            .AddUnitModifier(immunity)
            .AddUnitModifier(downgrade)
            .Build();

        WorldUnit downgraded = TestHelpers.SimpleUnit(new WorldUnitId("downgraded"), definition) with
        {
            Modifiers = [UnitModifier.FromWeakenSpell(downgrade.Id, 1, casterId: null)]
        };
        WorldUnit immune = TestHelpers.SimpleUnit(new WorldUnitId("immune"), definition) with
        {
            Modifiers = [UnitModifier.FromWeakenSpell(downgrade.Id, 1, casterId: null), UnitModifier.Permanent(immunity.Id)]
        };
        UnitStatsProvider provider = new(definitions, new GlobalVariables(), GameScenarioProvider.Empty.Definition);

        Assert.That(provider.GetWorldUnitWards(downgraded), Is.EqualTo(new UnitWard[]
        {
            new UnitAttackSourceWard(UnitAttackSource.Fire, UnitWardCategory.Once)
        }));
        Assert.That(provider.GetWorldUnitWards(immune), Is.EqualTo(new UnitWard[]
        {
            new UnitAttackSourceWard(UnitAttackSource.Fire, UnitWardCategory.Always)
        }));
    }
}
