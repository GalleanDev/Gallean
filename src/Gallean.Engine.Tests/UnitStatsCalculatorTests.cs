using System.Collections.Immutable;

namespace Gallean.Engine.Tests;

public sealed class UnitStatsCalculatorTests
{
    private static UnitDefinition BaseUnit()
    {
        return TestHelpers.SimpleUnitDefinition("unit", maxHitpoints: 100, initiative: 50, damage: 40) with
        {
            Armor = 10
        };
    }

    [Test]
    public void NoModifiersTest()
    {
        UnitDefinition definition = BaseUnit();
        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder().AddUnit(definition).Build();

        UnitStats stats = UnitStatsCalculator.GetBaseStats(definition, definition.Level, definitions, new GlobalVariables());

        Assert.That(stats, Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 10,
            Regeneration: 5,
            Initiative: 50,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
    }

    [Test]
    public void FlatAndPercentModifiersTest()
    {
        UnitDefinition definition = BaseUnit();

        UnitModifierDefinition armorBonus = TestHelpers.SimpleModifier("armor") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                Armor = new UnitStatModifier(20, 0, 0)
            }
        };

        UnitModifierDefinition hitpointsBonus = TestHelpers.SimpleModifier("hitpoints") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                Hitpoints = new UnitStatModifier(0, 15, 0)
            }
        };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(definition)
            .AddUnitModifier(armorBonus)
            .AddUnitModifier(hitpointsBonus)
            .Build();

        UnitStats stats = UnitStatsCalculator.GetStats(definition, definition.Level, definition.MaxHitpoints, [UnitModifier.Permanent(armorBonus.Id), UnitModifier.Permanent(hitpointsBonus.Id)], definitions, new GlobalVariables());

        Assert.That(stats, Is.EqualTo(new UnitStats(
            MaxHitpoints: 115,
            Armor: 30,
            Regeneration: 5,
            Initiative: 50,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
    }

    [Test]
    public void ChainedPercentModifiersTest()
    {
        UnitDefinition definition = BaseUnit();

        UnitModifierDefinition initiativeBonus = TestHelpers.SimpleModifier("initiative") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                Initiative = new UnitStatModifier(0, 10, 0)
            }
        };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(definition)
            .AddUnitModifier(initiativeBonus)
            .Build();

        UnitStats stats = UnitStatsCalculator.GetStats(
            definition,
            definition.Level,
            definition.MaxHitpoints,
            [UnitModifier.Permanent(initiativeBonus.Id), UnitModifier.Permanent(initiativeBonus.Id)],
            definitions,
            new GlobalVariables());

        Assert.That(stats, Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 10,
            Regeneration: 5,
            Initiative: 60,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
    }

    [Test]
    public void WorldUnitStatsTest()
    {
        UnitDefinition definition = BaseUnit();

        UnitModifierDefinition damageBonus = TestHelpers.SimpleModifier("damage") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                Damage = new UnitStatModifier(0, 50, 0)
            }
        };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(definition)
            .AddUnitModifier(damageBonus)
            .Build();

        IUnitStatsProvider statsProvider = new UnitStatsProvider(definitions, new GlobalVariables(), GameScenarioProvider.Empty.Definition);

        WorldUnit unit = new(new WorldUnitId("unit"), definition.Id, definition.MaxHitpoints, 0, definition.Level, [UnitModifier.Permanent(damageBonus.Id)], null, false);

        UnitAttackStats stats = statsProvider.GetWorldAttackStats(unit, definition.Attack);

        Assert.That(stats, Is.EqualTo(new UnitAttackStats(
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
    }

    [Test]
    public void ArmorCapTest()
    {
        UnitDefinition definition = BaseUnit() with { Armor = 80 };

        UnitModifierDefinition armorBonus = TestHelpers.SimpleModifier("armor") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                Armor = new UnitStatModifier(20, 0, 0)
            }
        };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(definition)
            .AddUnitModifier(armorBonus)
            .Build();

        UnitStats stats = UnitStatsCalculator.GetStats(definition, definition.Level, definition.MaxHitpoints, [UnitModifier.Permanent(armorBonus.Id)], definitions, new GlobalVariables());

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
    public void ArmorUnderCapTest()
    {
        UnitDefinition definition = BaseUnit() with { Armor = 80 };

        UnitModifierDefinition armorBonus = TestHelpers.SimpleModifier("armor") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                Armor = new UnitStatModifier(9, 0, 0)
            }
        };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(definition)
            .AddUnitModifier(armorBonus)
            .Build();

        UnitStats stats = UnitStatsCalculator.GetStats(definition, definition.Level, definition.MaxHitpoints, [UnitModifier.Permanent(armorBonus.Id)], definitions, new GlobalVariables());

        Assert.That(stats, Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 89,
            Regeneration: 5,
            Initiative: 50,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
    }

    [Test]
    public void DamageCapTest()
    {
        UnitDefinition definition = TestHelpers.SimpleUnitDefinition("unit", maxHitpoints: 100, initiative: 50, damage: 250);

        UnitModifierDefinition damageBonus = TestHelpers.SimpleModifier("damage") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                Damage = new UnitStatModifier(100, 0, 0)
            }
        };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(definition)
            .AddUnitModifier(damageBonus)
            .Build();

        UnitAttackStats attackStats = UnitAttackStatsCalculator.CalculateForUnit(definition, definition.Attack, definition.Level, definition.MaxHitpoints, [UnitModifier.Permanent(damageBonus.Id)], LeaderAbility.None, definitions, new GlobalVariables());

        Assert.That(attackStats, Is.EqualTo(new UnitAttackStats(
            Source: UnitAttackSource.Weapon,
            Reach: UnitAttackReach.Any,
            IsInfinite: false,
            InfiniteChancePercent: 0,
            Accuracy: 100,
            AccuracyReductionPerTarget: 0,
            Damage: 300,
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
    public void DamageUnderCapTest()
    {
        UnitDefinition definition = TestHelpers.SimpleUnitDefinition("unit", maxHitpoints: 100, initiative: 50, damage: 250);

        UnitModifierDefinition damageBonus = TestHelpers.SimpleModifier("damage") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                Damage = new UnitStatModifier(49, 0, 0)
            }
        };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(definition)
            .AddUnitModifier(damageBonus)
            .Build();

        UnitAttackStats attackStats = UnitAttackStatsCalculator.CalculateForUnit(definition, definition.Attack, definition.Level, definition.MaxHitpoints, [UnitModifier.Permanent(damageBonus.Id)], LeaderAbility.None, definitions, new GlobalVariables());

        Assert.That(attackStats, Is.EqualTo(new UnitAttackStats(
            Source: UnitAttackSource.Weapon,
            Reach: UnitAttackReach.Any,
            IsInfinite: false,
            InfiniteChancePercent: 0,
            Accuracy: 100,
            AccuracyReductionPerTarget: 0,
            Damage: 299,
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
    public void VisionRadiusCapTest()
    {
        UnitDefinition definition = BaseUnit() with { VisionRadius = 5 };

        UnitModifierDefinition visionBonus = TestHelpers.SimpleModifier("vision") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                VisionRadius = new UnitStatModifier(5, 0, 0)
            }
        };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(definition)
            .AddUnitModifier(visionBonus)
            .Build();

        int visionRadius = UnitStatsCalculator.GetVisionRadius(definition, 1, [UnitModifier.Permanent(visionBonus.Id)], definitions, new GlobalVariables());

        Assert.That(visionRadius, Is.EqualTo(8));
    }

    [Test]
    public void VisionRadiusUnderCapTest()
    {
        UnitDefinition definition = BaseUnit() with { VisionRadius = 5 };

        UnitModifierDefinition visionBonus = TestHelpers.SimpleModifier("vision") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                VisionRadius = new UnitStatModifier(2, 0, 0)
            }
        };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(definition)
            .AddUnitModifier(visionBonus)
            .Build();

        int visionRadius = UnitStatsCalculator.GetVisionRadius(definition, 1, [UnitModifier.Permanent(visionBonus.Id)], definitions, new GlobalVariables());

        Assert.That(visionRadius, Is.EqualTo(7));
    }

    [Test]
    public void HitpointsCapTest()
    {
        UnitDefinition definition = TestHelpers.SimpleUnitDefinition("unit", maxHitpoints: 9000, initiative: 50, damage: 40);

        UnitModifierDefinition hitpointsBonus = TestHelpers.SimpleModifier("hitpoints") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                Hitpoints = new UnitStatModifier(1500, 0, 0)
            }
        };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(definition)
            .AddUnitModifier(hitpointsBonus)
            .Build();

        UnitStats stats = UnitStatsCalculator.GetStats(definition, definition.Level, definition.MaxHitpoints, [UnitModifier.Permanent(hitpointsBonus.Id)], definitions, new GlobalVariables());

        Assert.That(stats, Is.EqualTo(new UnitStats(
            MaxHitpoints: 9999,
            Armor: 0,
            Regeneration: 5,
            Initiative: 50,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
    }

    [Test]
    public void HitpointsUnderCapTest()
    {
        UnitDefinition definition = TestHelpers.SimpleUnitDefinition("unit", maxHitpoints: 9000, initiative: 50, damage: 40);

        UnitModifierDefinition hitpointsBonus = TestHelpers.SimpleModifier("hitpoints") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                Hitpoints = new UnitStatModifier(998, 0, 0)
            }
        };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(definition)
            .AddUnitModifier(hitpointsBonus)
            .Build();

        UnitStats stats = UnitStatsCalculator.GetStats(definition, definition.Level, definition.MaxHitpoints, [UnitModifier.Permanent(hitpointsBonus.Id)], definitions, new GlobalVariables());

        Assert.That(stats, Is.EqualTo(new UnitStats(
            MaxHitpoints: 9998,
            Armor: 0,
            Regeneration: 5,
            Initiative: 50,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
    }

    [Test]
    public void InitiativeCapTest()
    {
        UnitDefinition definition = TestHelpers.SimpleUnitDefinition("unit", maxHitpoints: 100, initiative: 120, damage: 40);

        UnitModifierDefinition initiativeBonus = TestHelpers.SimpleModifier("initiative") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                Initiative = new UnitStatModifier(50, 0, 0)
            }
        };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(definition)
            .AddUnitModifier(initiativeBonus)
            .Build();

        UnitStats stats = UnitStatsCalculator.GetStats(definition, definition.Level, definition.MaxHitpoints, [UnitModifier.Permanent(initiativeBonus.Id)], definitions, new GlobalVariables());

        Assert.That(stats, Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 0,
            Regeneration: 5,
            Initiative: 150,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
    }

    [Test]
    public void InitiativeUnderCapTest()
    {
        UnitDefinition definition = TestHelpers.SimpleUnitDefinition("unit", maxHitpoints: 100, initiative: 120, damage: 40);

        UnitModifierDefinition initiativeBonus = TestHelpers.SimpleModifier("initiative") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                Initiative = new UnitStatModifier(29, 0, 0)
            }
        };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(definition)
            .AddUnitModifier(initiativeBonus)
            .Build();

        UnitStats stats = UnitStatsCalculator.GetStats(definition, definition.Level, definition.MaxHitpoints, [UnitModifier.Permanent(initiativeBonus.Id)], definitions, new GlobalVariables());

        Assert.That(stats, Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 0,
            Regeneration: 5,
            Initiative: 149,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
    }

    [Test]
    public void AccuracyCapTest()
    {
        UnitDefinition definition = TestHelpers.SimpleUnitDefinition("unit", maxHitpoints: 100, initiative: 50, damage: 40) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("unit"), initiative: 50, damage: 40, accuracy: 80, reach: UnitAttackReach.Any)
        };

        UnitModifierDefinition accuracyBonus = TestHelpers.SimpleModifier("accuracy") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                Accuracy = new UnitStatModifier(30, 0, 0)
            }
        };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(definition)
            .AddUnitModifier(accuracyBonus)
            .Build();

        UnitStats stats = UnitStatsCalculator.GetStats(definition, definition.Level, definition.MaxHitpoints, [UnitModifier.Permanent(accuracyBonus.Id)], definitions, new GlobalVariables());
        UnitAttackStats attackStats = UnitAttackStatsCalculator.CalculateForUnit(definition, definition.Attack, definition.Level, definition.MaxHitpoints, [UnitModifier.Permanent(accuracyBonus.Id)], LeaderAbility.None, definitions, new GlobalVariables());

        Assert.That(stats, Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 0,
            Regeneration: 5,
            Initiative: 50,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));

        Assert.That(attackStats, Is.EqualTo(new UnitAttackStats(
            UnitAttackSource.Weapon,
            UnitAttackReach.Any,
            false,
            0,
            100,
            0,
            40,
            300,
            0,
            0,
            0,
            0,
            0,
            0,
            0,
            0,
            new UnitAttackDamageRatio.Additional(100),
            1.0,
            [])));
    }

    [Test]
    public void AccuracyUnderCapTest()
    {
        UnitDefinition definition = TestHelpers.SimpleUnitDefinition("unit", maxHitpoints: 100, initiative: 50, damage: 40) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("unit"), initiative: 50, damage: 40, accuracy: 80, reach: UnitAttackReach.Any)
        };

        UnitModifierDefinition accuracyBonus = TestHelpers.SimpleModifier("accuracy") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                Accuracy = new UnitStatModifier(19, 0, 0)
            }
        };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(definition)
            .AddUnitModifier(accuracyBonus)
            .Build();

        UnitStats stats = UnitStatsCalculator.GetStats(definition, definition.Level, definition.MaxHitpoints, [UnitModifier.Permanent(accuracyBonus.Id)], definitions, new GlobalVariables());
        UnitAttackStats attackStats = UnitAttackStatsCalculator.CalculateForUnit(definition, definition.Attack, definition.Level, definition.MaxHitpoints, [UnitModifier.Permanent(accuracyBonus.Id)], LeaderAbility.None, definitions, new GlobalVariables());

        Assert.That(stats, Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 0,
            Regeneration: 5,
            Initiative: 50,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));

        Assert.That(attackStats, Is.EqualTo(new UnitAttackStats(
            UnitAttackSource.Weapon,
            UnitAttackReach.Any,
            false,
            0,
            99,
            0,
            40,
            300,
            0,
            0,
            0,
            0,
            0,
            0,
            0,
            0,
            new UnitAttackDamageRatio.Additional(100),
            1.0,
            [])));
    }

    [Test]
    public void DrainModifiersTest()
    {
        UnitDefinition definition = BaseUnit();

        UnitModifierDefinition weaponDrain = TestHelpers.SimpleModifier("weapondrain") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                DrainPercent = 25
            }
        };

        UnitModifierDefinition amuletDrain = TestHelpers.SimpleModifier("amuletdrain") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                DrainPercent = 10
            }
        };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(definition)
            .AddUnitModifier(weaponDrain)
            .AddUnitModifier(amuletDrain)
            .Build();

        UnitAttackStats attackStats = UnitAttackStatsCalculator.CalculateForUnit(
            definition,
            definition.Attack,
            definition.Level,
            definition.MaxHitpoints,
            [UnitModifier.Permanent(weaponDrain.Id), UnitModifier.Permanent(amuletDrain.Id)],
            LeaderAbility.None,
            definitions,
            new GlobalVariables());

        Assert.That(attackStats, Is.EqualTo(new UnitAttackStats(
            UnitAttackSource.Weapon,
            UnitAttackReach.Any,
            false,
            0,
            100,
            0,
            40,
            300,
            0,
            35,
            0,
            0,
            0,
            0,
            0,
            0,
            new UnitAttackDamageRatio.Additional(100),
            1.0,
            [])));
    }

    [Test]
    public void RegenerationModifierTest()
    {
        UnitDefinition definition = BaseUnit();

        UnitModifierDefinition regenerationBonus = TestHelpers.SimpleModifier("regeneration") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                RegenerationPercent = 10
            }
        };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(definition)
            .AddUnitModifier(regenerationBonus)
            .Build();

        UnitStats stats = UnitStatsCalculator.GetStats(definition, definition.Level, definition.MaxHitpoints, [UnitModifier.Permanent(regenerationBonus.Id)], definitions, new GlobalVariables());

        Assert.That(stats, Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 10,
            Regeneration: 10,
            Initiative: 50,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
    }

    [Test]
    public void RegenerationModifierOnZeroRateTest()
    {
        UnitDefinition definition = BaseUnit() with { Regeneration = 0 };

        UnitModifierDefinition regenerationBonus = TestHelpers.SimpleModifier("regeneration") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                RegenerationPercent = 10
            }
        };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(definition)
            .AddUnitModifier(regenerationBonus)
            .Build();

        UnitStats stats = UnitStatsCalculator.GetStats(definition, definition.Level, definition.MaxHitpoints, [UnitModifier.Permanent(regenerationBonus.Id)], definitions, new GlobalVariables());

        Assert.That(stats, Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 10,
            Regeneration: 10,
            Initiative: 50,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
    }

    [Test]
    public void RegenerationModifiersKeepHighestTest()
    {
        UnitDefinition definition = BaseUnit();

        UnitModifierDefinition lowerRegeneration = TestHelpers.SimpleModifier("lower-regeneration") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                RegenerationPercent = 10
            }
        };

        UnitModifierDefinition higherRegeneration = TestHelpers.SimpleModifier("higher-regeneration") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                RegenerationPercent = 15
            }
        };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(definition)
            .AddUnitModifier(lowerRegeneration)
            .AddUnitModifier(higherRegeneration)
            .Build();

        UnitStats stats = UnitStatsCalculator.GetStats(
            definition,
            definition.Level,
            definition.MaxHitpoints,
            [UnitModifier.Permanent(higherRegeneration.Id), UnitModifier.Permanent(lowerRegeneration.Id)],
            definitions,
            new GlobalVariables());

        Assert.That(stats, Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 10,
            Regeneration: 15,
            Initiative: 50,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
    }

    [Test]
    public void RegenerationAboveModifierTest()
    {
        UnitDefinition definition = BaseUnit() with { Regeneration = 20 };

        UnitModifierDefinition regenerationBonus = TestHelpers.SimpleModifier("regeneration") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                RegenerationPercent = 10
            }
        };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(definition)
            .AddUnitModifier(regenerationBonus)
            .Build();

        UnitStats stats = UnitStatsCalculator.GetStats(definition, definition.Level, definition.MaxHitpoints, [UnitModifier.Permanent(regenerationBonus.Id)], definitions, new GlobalVariables());

        Assert.That(stats, Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 10,
            Regeneration: 20,
            Initiative: 50,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
    }

    [Test]
    public void RegenerationScalesWithLevelTest()
    {
        UnitDefinition definition = BaseUnit();

        UnitDynamicUpgradeDefinition dynamicUpgrade = new(
            definition.Id,
            UpgradeChangeLevel: 5,
            LowLevelUpgrade: UnitDynamicUpgrade.Empty with
            {
                MaxHitpoints = 10,
                Armor = 1,
                Regeneration = 1,
                Initiative = 2,
                Damage = 3,
                Accuracy = 1,
                ExperienceKilled = 5,
                ExperienceNextLevel = 100
            },
            HighLevelUpgrade: UnitDynamicUpgrade.Empty with
            {
                MaxHitpoints = 20,
                Armor = 2,
                Regeneration = 2,
                Initiative = 4,
                Damage = 6,
                Accuracy = 2,
                ExperienceKilled = 10,
                ExperienceNextLevel = 200
            });

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(definition)
            .AddUnitDynamicUpgrade(dynamicUpgrade)
            .Build();

        UnitStats stats = UnitStatsCalculator.GetBaseStats(definition, definition.Level + 2, definitions, new GlobalVariables());

        Assert.That(stats, Is.EqualTo(new UnitStats(
            MaxHitpoints: 120,
            Armor: 12,
            Regeneration: 7,
            Initiative: 54,
            ExperienceKilled: 10,
            ExperienceNextLevel: 1200,
            AttacksTwice: false)));
    }

    [Test]
    public void NegotiateTest()
    {
        UnitDefinition definition = BaseUnit() with { Negotiate = 10 };

        UnitDynamicUpgradeDefinition dynamicUpgrade = new(
            definition.Id,
            UpgradeChangeLevel: 5,
            LowLevelUpgrade: UnitDynamicUpgrade.Empty with { Negotiate = 5 },
            HighLevelUpgrade: UnitDynamicUpgrade.Empty);

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(definition)
            .AddUnitDynamicUpgrade(dynamicUpgrade)
            .Build();

        Assert.That(UnitStatsCalculator.GetNegotiate(definition, definition.Level, [], definitions), Is.EqualTo(10));
        Assert.That(UnitStatsCalculator.GetNegotiate(definition, definition.Level + 3, [], definitions), Is.EqualTo(25));
        Assert.That(UnitStatsCalculator.GetNegotiate(definition, definition.Level + 6, [], definitions), Is.EqualTo(30));
    }

    [Test]
    public void NegotiateWithoutValueTest()
    {
        UnitDefinition definition = BaseUnit();
        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder().AddUnit(definition).Build();

        Assert.That(UnitStatsCalculator.GetNegotiate(definition, definition.Level, [], definitions), Is.Zero);
    }

    [Test]
    public void WorldUnitWardsTest()
    {
        UnitDefinition definition = BaseUnit() with
        {
            Wards = [new UnitAttackSourceWard(UnitAttackSource.Death, UnitWardCategory.Always)]
        };

        UnitModifierDefinition fireWard = TestHelpers.SimpleModifier("fireward") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                Wards = [new UnitAttackSourceWard(UnitAttackSource.Fire, UnitWardCategory.Once)]
            }
        };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(definition)
            .AddUnitModifier(fireWard)
            .Build();

        IUnitStatsProvider statsProvider = new UnitStatsProvider(definitions, new GlobalVariables(), GameScenarioProvider.Empty.Definition);

        WorldUnit unit = new(new WorldUnitId("unit"), definition.Id, definition.MaxHitpoints, 0, definition.Level, [UnitModifier.Permanent(fireWard.Id)], null, false);

        Assert.That(statsProvider.GetWorldUnitWards(unit), Is.EqualTo(new UnitWard[]
        {
            new UnitAttackSourceWard(UnitAttackSource.Death, UnitWardCategory.Always),
            new UnitAttackSourceWard(UnitAttackSource.Fire, UnitWardCategory.Once)
        }));
    }

    [Test]
    public void MovementPointsScaleWithLevelTest()
    {
        UnitDefinition definition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 3);

        UnitDynamicUpgradeDefinition dynamicUpgrade = new(
            definition.Id,
            UpgradeChangeLevel: 5,
            LowLevelUpgrade: UnitDynamicUpgrade.Empty with { MovementPoints = 1 },
            HighLevelUpgrade: UnitDynamicUpgrade.Empty with { MovementPoints = 2 });

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(definition)
            .AddUnitDynamicUpgrade(dynamicUpgrade)
            .Build();

        Assert.That(UnitStatsCalculator.GetMaxMovementPoints(definition, 1, 100, [], definitions, new GlobalVariables()), Is.EqualTo(6));
        Assert.That(UnitStatsCalculator.GetMaxMovementPoints(definition, 3, 100, [], definitions, new GlobalVariables()), Is.EqualTo(8));
        Assert.That(UnitStatsCalculator.GetMaxMovementPoints(definition, 7, 100, [], definitions, new GlobalVariables()), Is.EqualTo(14));
    }

    [Test]
    public void CostsScaleWithLevelTest()
    {
        UnitDefinition definition = BaseUnit();

        UnitDynamicUpgradeDefinition dynamicUpgrade = new(
            definition.Id,
            UpgradeChangeLevel: 5,
            LowLevelUpgrade: UnitDynamicUpgrade.Empty with
            {
                PurchaseCost = new WorldResourceSet(Gold: 15, DeathMana: 1, RuneMana: 0, LifeMana: 0, InfernalMana: 0, GroveMana: 0),
                ReviveCost = new WorldResourceSet(Gold: 10, DeathMana: 0, RuneMana: 0, LifeMana: 0, InfernalMana: 0, GroveMana: 0),
                HealCost = new WorldResourceSet(Gold: 1, DeathMana: 0, RuneMana: 0, LifeMana: 0, InfernalMana: 0, GroveMana: 0),
                TrainingCost = new WorldResourceSet(Gold: 2, DeathMana: 0, RuneMana: 0, LifeMana: 0, InfernalMana: 0, GroveMana: 0)
            },
            HighLevelUpgrade: UnitDynamicUpgrade.Empty with
            {
                PurchaseCost = new WorldResourceSet(Gold: 30, DeathMana: 2, RuneMana: 0, LifeMana: 0, InfernalMana: 0, GroveMana: 0),
                ReviveCost = new WorldResourceSet(Gold: 20, DeathMana: 0, RuneMana: 0, LifeMana: 0, InfernalMana: 0, GroveMana: 0),
                HealCost = new WorldResourceSet(Gold: 2, DeathMana: 0, RuneMana: 0, LifeMana: 0, InfernalMana: 0, GroveMana: 0),
                TrainingCost = new WorldResourceSet(Gold: 4, DeathMana: 0, RuneMana: 0, LifeMana: 0, InfernalMana: 0, GroveMana: 0)
            });

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(definition)
            .AddUnitDynamicUpgrade(dynamicUpgrade)
            .Build();

        Assert.That(UnitStatsCalculator.GetCosts(definition, 1, definitions), Is.EqualTo(new UnitCosts(
            PurchaseCost: new WorldResourceSet(Gold: 50, DeathMana: 0, RuneMana: 0, LifeMana: 0, InfernalMana: 0, GroveMana: 0),
            ReviveCost: new WorldResourceSet(Gold: 50, DeathMana: 0, RuneMana: 0, LifeMana: 0, InfernalMana: 0, GroveMana: 0),
            HealCost: new WorldResourceSet(Gold: 1, DeathMana: 0, RuneMana: 0, LifeMana: 0, InfernalMana: 0, GroveMana: 0),
            TrainingCost: WorldResourceSet.Empty)));

        Assert.That(UnitStatsCalculator.GetCosts(definition, 7, definitions), Is.EqualTo(new UnitCosts(
            PurchaseCost: new WorldResourceSet(Gold: 170, DeathMana: 8, RuneMana: 0, LifeMana: 0, InfernalMana: 0, GroveMana: 0),
            ReviveCost: new WorldResourceSet(Gold: 130, DeathMana: 0, RuneMana: 0, LifeMana: 0, InfernalMana: 0, GroveMana: 0),
            HealCost: new WorldResourceSet(Gold: 9, DeathMana: 0, RuneMana: 0, LifeMana: 0, InfernalMana: 0, GroveMana: 0),
            TrainingCost: new WorldResourceSet(Gold: 16, DeathMana: 0, RuneMana: 0, LifeMana: 0, InfernalMana: 0, GroveMana: 0))));
    }

    [Test]
    public void ChainedFlatAndPercentHitpointsModifiersTest()
    {
        UnitDefinition definition = BaseUnit();

        UnitModifierDefinition flatHitpoints = TestHelpers.SimpleModifier("flatHitpoints") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                Hitpoints = new UnitStatModifier(50, 0, 0)
            }
        };

        UnitModifierDefinition percentHitpoints = TestHelpers.SimpleModifier("percentHitpoints") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                Hitpoints = new UnitStatModifier(0, 20, 0)
            }
        };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(definition)
            .AddUnitModifier(flatHitpoints)
            .AddUnitModifier(percentHitpoints)
            .Build();

        UnitStats stats = UnitStatsCalculator.GetStats(
            definition,
            definition.Level,
            definition.MaxHitpoints,
            [UnitModifier.Permanent(flatHitpoints.Id), UnitModifier.Permanent(percentHitpoints.Id)],
            definitions,
            new GlobalVariables());

        Assert.That(stats, Is.EqualTo(new UnitStats(
            MaxHitpoints: 180,
            Armor: 10,
            Regeneration: 5,
            Initiative: 50,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
    }

    [Test]
    public void ArmorClampedPerModifierTest()
    {
        UnitDefinition definition = BaseUnit() with { Armor = 0 };

        UnitModifierDefinition armorLoss = TestHelpers.SimpleModifier("armorLoss") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                Armor = new UnitStatModifier(-50, 0, 0)
            }
        };

        UnitModifierDefinition armorGain = TestHelpers.SimpleModifier("armorGain") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                Armor = new UnitStatModifier(20, 0, 0)
            }
        };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(definition)
            .AddUnitModifier(armorLoss)
            .AddUnitModifier(armorGain)
            .Build();

        UnitStats stats = UnitStatsCalculator.GetStats(
            definition,
            definition.Level,
            definition.MaxHitpoints,
            [UnitModifier.Permanent(armorLoss.Id), UnitModifier.Permanent(armorGain.Id)],
            definitions,
            new GlobalVariables());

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
    public void LeadershipFloorTest()
    {
        UnitDefinition definition = BaseUnit() with { Leadership = 1 };

        UnitModifierDefinition leadershipLoss = TestHelpers.SimpleModifier("leadershipLoss") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                Leadership = new UnitStatModifier(-1, 0, 0)
            }
        };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(definition)
            .AddUnitModifier(leadershipLoss)
            .Build();

        int leadership = UnitStatsCalculator.GetLeadership(definition, 1, [UnitModifier.Permanent(leadershipLoss.Id)], definitions);

        Assert.That(leadership, Is.EqualTo(1));
    }

    [Test]
    public void HealDynamicLevelTest()
    {
        UnitDefinition definition = BaseUnit() with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("unit"), initiative: 50, damage: 0, accuracy: 100, reach: UnitAttackReach.Any) with
            {
                Type = UnitAttackType.Heal,
                Heal = 30
            }
        };

        UnitDynamicUpgradeDefinition dynamicUpgrade = new(
            definition.Id,
            UpgradeChangeLevel: 3,
            LowLevelUpgrade: UnitDynamicUpgrade.Empty with { Heal = 5 },
            HighLevelUpgrade: UnitDynamicUpgrade.Empty with { Heal = 2 });

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(definition)
            .AddUnitDynamicUpgrade(dynamicUpgrade)
            .Build();

        UnitAttackStats attackStats = UnitAttackStatsCalculator.CalculateForUnit(definition, definition.Attack, definition.Level + 3, definition.MaxHitpoints, [], LeaderAbility.None, definitions, new GlobalVariables());

        Assert.That(attackStats, Is.EqualTo(new UnitAttackStats(
            Source: UnitAttackSource.Weapon,
            Reach: UnitAttackReach.Any,
            IsInfinite: false,
            InfiniteChancePercent: 0,
            Accuracy: 100,
            AccuracyReductionPerTarget: 0,
            Damage: 0,
            MaxDamage: 300,
            Heal: 42,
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
    public void NoHealDynamicLevelTest()
    {
        UnitDefinition definition = BaseUnit();

        UnitDynamicUpgradeDefinition dynamicUpgrade = new(
            definition.Id,
            UpgradeChangeLevel: 10,
            LowLevelUpgrade: UnitDynamicUpgrade.Empty with { Heal = 5 },
            HighLevelUpgrade: UnitDynamicUpgrade.Empty);

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(definition)
            .AddUnitDynamicUpgrade(dynamicUpgrade)
            .Build();

        UnitAttackStats attackStats = UnitAttackStatsCalculator.CalculateForUnit(definition, definition.Attack, definition.Level + 2, definition.MaxHitpoints, [], LeaderAbility.None, definitions, new GlobalVariables());

        Assert.That(attackStats, Is.EqualTo(new UnitAttackStats(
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
    public void NoDamageDynamicLevelTest()
    {
        UnitDefinition definition = BaseUnit() with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("unit"), initiative: 40, damage: 0, accuracy: 0, reach: UnitAttackReach.Any) with
            {
                Type = UnitAttackType.TransformSelf
            }
        };

        UnitDynamicUpgradeDefinition dynamicUpgrade = new(
            definition.Id,
            UpgradeChangeLevel: 10,
            LowLevelUpgrade: UnitDynamicUpgrade.Empty with { Damage = 4, Accuracy = 1 },
            HighLevelUpgrade: UnitDynamicUpgrade.Empty);

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(definition)
            .AddUnitDynamicUpgrade(dynamicUpgrade)
            .Build();

        UnitAttackStats attackStats = UnitAttackStatsCalculator.CalculateForUnit(definition, definition.Attack, definition.Level + 2, definition.MaxHitpoints, [], LeaderAbility.None, definitions, new GlobalVariables());

        Assert.That(attackStats, Is.EqualTo(new UnitAttackStats(
            Source: UnitAttackSource.Weapon,
            Reach: UnitAttackReach.Any,
            IsInfinite: false,
            InfiniteChancePercent: 0,
            Accuracy: 0,
            AccuracyReductionPerTarget: 0,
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
    }

    [Test]
    public void NoDamageModifiersTest()
    {
        UnitDefinition definition = BaseUnit() with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("unit"), initiative: 40, damage: 0, accuracy: 0, reach: UnitAttackReach.Any) with
            {
                Type = UnitAttackType.TransformSelf
            }
        };

        UnitModifierDefinition hitpointsBonus = TestHelpers.SimpleModifier("hitpoints") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                Hitpoints = new UnitStatModifier(20, 0, 0)
            }
        };

        UnitModifierDefinition damageBonus = TestHelpers.SimpleModifier("damage") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                Damage = new UnitStatModifier(10, 25, 0),
                Accuracy = new UnitStatModifier(10, 0, 0)
            }
        };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(definition)
            .AddUnitModifier(hitpointsBonus)
            .AddUnitModifier(damageBonus)
            .Build();

        UnitAttackStats attackStats = UnitAttackStatsCalculator.CalculateForUnit(
            definition,
            definition.Attack,
            definition.Level,
            definition.MaxHitpoints,
            [UnitModifier.Permanent(hitpointsBonus.Id), UnitModifier.Permanent(damageBonus.Id)],
            LeaderAbility.None,
            definitions,
            new GlobalVariables());

        Assert.That(attackStats, Is.EqualTo(new UnitAttackStats(
            Source: UnitAttackSource.Weapon,
            Reach: UnitAttackReach.Any,
            IsInfinite: false,
            InfiniteChancePercent: 0,
            Accuracy: 0,
            AccuracyReductionPerTarget: 0,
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
    }

    [Test]
    public void DrainAttackTest()
    {
        UnitDefinition definition = BaseUnit() with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("unit"), initiative: 50, damage: 40, accuracy: 100, reach: UnitAttackReach.Any) with
            {
                Type = UnitAttackType.DrainLifeOverflow
            }
        };

        UnitModifierDefinition amuletDrain = TestHelpers.SimpleModifier("amuletdrain") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                DrainPercent = 10
            }
        };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(definition)
            .AddUnitModifier(amuletDrain)
            .Build();

        UnitAttackStats attackStats = UnitAttackStatsCalculator.CalculateForUnit(
            definition,
            definition.Attack,
            definition.Level,
            definition.MaxHitpoints,
            [UnitModifier.Permanent(amuletDrain.Id)],
            LeaderAbility.None,
            definitions,
            new GlobalVariables());

        Assert.That(attackStats, Is.EqualTo(new UnitAttackStats(
            Source: UnitAttackSource.Weapon,
            Reach: UnitAttackReach.Any,
            IsInfinite: false,
            InfiniteChancePercent: 0,
            Accuracy: 100,
            AccuracyReductionPerTarget: 0,
            Damage: 40,
            MaxDamage: 300,
            Heal: 0,
            DrainPercent: 60,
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
    public void SumRegenerationModifiersTest()
    {
        UnitDefinition definition = BaseUnit();

        UnitModifierDefinition lowerRegeneration = TestHelpers.SimpleModifier("lower-regeneration") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                RegenerationPercent = 10
            }
        };

        UnitModifierDefinition higherRegeneration = TestHelpers.SimpleModifier("higher-regeneration") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                RegenerationPercent = 15
            }
        };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(definition)
            .AddUnitModifier(lowerRegeneration)
            .AddUnitModifier(higherRegeneration)
            .Build();

        GlobalVariables defaults = new();
        GlobalVariables globals = new() { ModifierStacking = defaults.ModifierStacking with { RegenerationPercent = UnitModifierStackingType.Sum } };

        UnitStats stats = UnitStatsCalculator.GetStats(
            definition,
            definition.Level,
            definition.MaxHitpoints,
            [UnitModifier.Permanent(higherRegeneration.Id), UnitModifier.Permanent(lowerRegeneration.Id)],
            definitions,
            globals);

        Assert.That(stats, Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 10,
            Regeneration: 30,
            Initiative: 50,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
    }

    [Test]
    public void SumStatModifiersTest()
    {
        UnitDefinition definition = BaseUnit();

        UnitModifierDefinition hitpointsBonus = TestHelpers.SimpleModifier("hitpoints") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                Hitpoints = new UnitStatModifier(0, 50, 0)
            }
        };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(definition)
            .AddUnitModifier(hitpointsBonus)
            .Build();

        GlobalVariables defaults = new();
        GlobalVariables globals = new() { ModifierStacking = defaults.ModifierStacking with { Hitpoints = UnitModifierStackingType.Sum } };

        UnitStats stats = UnitStatsCalculator.GetStats(
            definition,
            definition.Level,
            definition.MaxHitpoints,
            [UnitModifier.Permanent(hitpointsBonus.Id), UnitModifier.Permanent(hitpointsBonus.Id)],
            definitions,
            globals);

        Assert.That(stats, Is.EqualTo(new UnitStats(
            MaxHitpoints: 200,
            Armor: 10,
            Regeneration: 5,
            Initiative: 50,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
    }

    [Test]
    public void SumDamageModifiersTest()
    {
        UnitDefinition definition = BaseUnit();

        UnitModifierDefinition damageBonus = TestHelpers.SimpleModifier("damage") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                Damage = new UnitStatModifier(0, 25, 0)
            }
        };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(definition)
            .AddUnitModifier(damageBonus)
            .Build();

        GlobalVariables defaults = new();
        GlobalVariables globals = new() { ModifierStacking = defaults.ModifierStacking with { Damage = UnitModifierStackingType.Sum } };

        UnitAttackStats attackStats = UnitAttackStatsCalculator.CalculateForUnit(
            definition,
            definition.Attack,
            definition.Level,
            definition.MaxHitpoints,
            [UnitModifier.Permanent(damageBonus.Id), UnitModifier.Permanent(damageBonus.Id)],
            LeaderAbility.None,
            definitions,
            globals);

        Assert.That(attackStats, Is.EqualTo(new UnitAttackStats(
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
    }

    [Test]
    public void MaxHitpointsTest()
    {
        UnitDefinition definition = TestHelpers.SimpleUnitDefinition("unit", maxHitpoints: 100, initiative: 50, damage: 40) with { Level = 3 };
        UnitModifierDefinition modifier = TestHelpers.SimpleModifier("modifier") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { Hitpoints = new UnitStatModifier(20, 0, 0) },
            ConditionalEffects =
            [
                new UnitModifierConditionalEffects(
                    [new UnitModifierCondition.Level(UnitModifierCondition.ComparisonType.GreaterOrEqual, 3)],
                    TestHelpers.SimpleModifierEffects() with { Hitpoints = new UnitStatModifier(30, 0, 0) },
                    IsSecondaryAttack: false,
                    IsWoundScaled: false),
                new UnitModifierConditionalEffects(
                    [new UnitModifierCondition.Level(UnitModifierCondition.ComparisonType.Less, 3)],
                    TestHelpers.SimpleModifierEffects() with { Hitpoints = new UnitStatModifier(40, 0, 0) },
                    IsSecondaryAttack: false,
                    IsWoundScaled: false),
                new UnitModifierConditionalEffects(
                    [new UnitModifierCondition.HitpointsPercent(UnitModifierCondition.ComparisonType.GreaterOrEqual, 0)],
                    TestHelpers.SimpleModifierEffects() with { Hitpoints = new UnitStatModifier(50, 0, 0) },
                    IsSecondaryAttack: false,
                    IsWoundScaled: false),
                new UnitModifierConditionalEffects(
                    [new UnitModifierCondition.Hitpoints(UnitModifierCondition.ComparisonType.GreaterOrEqual, 0)],
                    TestHelpers.SimpleModifierEffects() with { Hitpoints = new UnitStatModifier(60, 0, 0) },
                    IsSecondaryAttack: false,
                    IsWoundScaled: false)
            ]
        };
        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder().AddUnit(definition).AddUnitModifier(modifier).Build();

        int maxHitpoints = UnitStatsCalculator.GetMaxHitpoints(definition, definition.Level, [UnitModifier.Permanent(modifier.Id)], definitions, new GlobalVariables());

        Assert.That(maxHitpoints, Is.EqualTo(150));
    }

    [Test]
    public void SumHealModifiersTest()
    {
        UnitDefinition definition = BaseUnit() with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("unit"), initiative: 50, damage: 0, accuracy: 100, reach: UnitAttackReach.Any) with
            {
                Type = UnitAttackType.Heal,
                Heal = 40
            }
        };

        UnitModifierDefinition healBonus = TestHelpers.SimpleModifier("heal") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                Heal = new UnitStatModifier(0, 25, 0)
            }
        };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(definition)
            .AddUnitModifier(healBonus)
            .Build();

        GlobalVariables defaults = new();
        GlobalVariables globals = new() { ModifierStacking = defaults.ModifierStacking with { Heal = UnitModifierStackingType.Sum } };

        UnitAttackStats attackStats = UnitAttackStatsCalculator.CalculateForUnit(
            definition,
            definition.Attack,
            definition.Level,
            definition.MaxHitpoints,
            [UnitModifier.Permanent(healBonus.Id), UnitModifier.Permanent(healBonus.Id)],
            LeaderAbility.None,
            definitions,
            globals);

        Assert.That(attackStats, Is.EqualTo(new UnitAttackStats(
            Source: UnitAttackSource.Weapon,
            Reach: UnitAttackReach.Any,
            IsInfinite: false,
            InfiniteChancePercent: 0,
            Accuracy: 100,
            AccuracyReductionPerTarget: 0,
            Damage: 0,
            MaxDamage: 300,
            Heal: 60,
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
    public void SumExperienceModifiersTest()
    {
        UnitDefinition definition = BaseUnit() with
        {
            ExperienceKilled = 80
        };

        UnitModifierDefinition experienceBonus = TestHelpers.SimpleModifier("experience") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                ExperienceKilled = new UnitStatModifier(0, 25, 0),
                ExperienceNextLevel = new UnitStatModifier(0, -10, 0)
            }
        };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(definition)
            .AddUnitModifier(experienceBonus)
            .Build();

        GlobalVariables defaults = new();
        GlobalVariables globals = new()
        {
            ModifierStacking = defaults.ModifierStacking with
            {
                ExperienceKilled = UnitModifierStackingType.Sum,
                ExperienceNextLevel = UnitModifierStackingType.Sum
            }
        };

        UnitStats stats = UnitStatsCalculator.GetStats(
            definition,
            definition.Level,
            definition.MaxHitpoints,
            [UnitModifier.Permanent(experienceBonus.Id), UnitModifier.Permanent(experienceBonus.Id)],
            definitions,
            globals);

        Assert.That(stats, Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 10,
            Regeneration: 5,
            Initiative: 50,
            ExperienceKilled: 120,
            ExperienceNextLevel: 800,
            AttacksTwice: false)));
    }

    [Test]
    public void CriticalHitModifierTest()
    {
        UnitDefinition definition = BaseUnit();

        UnitModifierDefinition criticalHit = TestHelpers.SimpleModifier("critical") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                CriticalHit = new UnitCriticalHit(DamagePercent: null, Accuracy: null)
            }
        };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(definition)
            .AddUnitModifier(criticalHit)
            .Build();

        UnitAttackStats attackStats = UnitAttackStatsCalculator.CalculateForUnit(
            definition,
            definition.Attack,
            definition.Level,
            definition.MaxHitpoints,
            [UnitModifier.Permanent(criticalHit.Id)],
            LeaderAbility.None,
            definitions,
            new GlobalVariables());

        Assert.That(attackStats, Is.EqualTo(new UnitAttackStats(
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
            CriticalHitDamagePercent: 5,
            CriticalHitAccuracy: 100,
            CriticalHitDamage: 2,
            DamageRatio: new UnitAttackDamageRatio.Additional(100),
            DamageShare: 1.0,
            WardModifierIds: [])));
    }

    [Test]
    public void CriticalHitModifierValuesTest()
    {
        UnitDefinition definition = BaseUnit();
        UnitDefinition criticalDefinition = BaseUnit() with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("unit"), initiative: 50, damage: 40, accuracy: 100, reach: UnitAttackReach.Any) with
            {
                HasCriticalHit = true,
                CriticalHitDamagePercent = 20,
                CriticalHitAccuracy = 70
            }
        };

        UnitModifierDefinition criticalHit = TestHelpers.SimpleModifier("critical") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                CriticalHit = new UnitCriticalHit(DamagePercent: 25, Accuracy: 80)
            }
        };
        UnitModifierDefinition bonus = TestHelpers.SimpleModifier("bonus") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                CriticalHitDamagePercent = 10,
                CriticalHitAccuracy = -30
            }
        };
        UnitModifierDefinition strongerCriticalHit = TestHelpers.SimpleModifier("stronger") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                CriticalHit = new UnitCriticalHit(DamagePercent: 40, Accuracy: null)
            }
        };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(definition)
            .AddUnitModifier(criticalHit)
            .AddUnitModifier(bonus)
            .AddUnitModifier(strongerCriticalHit)
            .Build();

        UnitAttackStats attackStats = UnitAttackStatsCalculator.CalculateForUnit(
            definition,
            definition.Attack,
            definition.Level,
            definition.MaxHitpoints,
            [UnitModifier.Permanent(criticalHit.Id), UnitModifier.Permanent(bonus.Id)],
            LeaderAbility.None,
            definitions,
            new GlobalVariables());
        UnitAttackStats replacedAttackStats = UnitAttackStatsCalculator.CalculateForUnit(
            definition,
            definition.Attack,
            definition.Level,
            definition.MaxHitpoints,
            [UnitModifier.Permanent(criticalHit.Id), UnitModifier.Permanent(bonus.Id), UnitModifier.Permanent(strongerCriticalHit.Id)],
            LeaderAbility.None,
            definitions,
            new GlobalVariables());
        UnitAttackStats criticalAttackStats = UnitAttackStatsCalculator.CalculateForUnit(
            criticalDefinition,
            criticalDefinition.Attack,
            criticalDefinition.Level,
            criticalDefinition.MaxHitpoints,
            [UnitModifier.Permanent(criticalHit.Id), UnitModifier.Permanent(bonus.Id)],
            LeaderAbility.None,
            definitions,
            new GlobalVariables());

        Assert.That(attackStats, Is.EqualTo(new UnitAttackStats(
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
            CriticalHitDamagePercent: 35,
            CriticalHitAccuracy: 50,
            CriticalHitDamage: 14,
            DamageRatio: new UnitAttackDamageRatio.Additional(100),
            DamageShare: 1.0,
            WardModifierIds: [])));
        Assert.That(replacedAttackStats, Is.EqualTo(new UnitAttackStats(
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
            CriticalHitDamagePercent: 50,
            CriticalHitAccuracy: 70,
            CriticalHitDamage: 20,
            DamageRatio: new UnitAttackDamageRatio.Additional(100),
            DamageShare: 1.0,
            WardModifierIds: [])));
        Assert.That(criticalAttackStats, Is.EqualTo(new UnitAttackStats(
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
            CriticalHitDamagePercent: 30,
            CriticalHitAccuracy: 40,
            CriticalHitDamage: 12,
            DamageRatio: new UnitAttackDamageRatio.Additional(100),
            DamageShare: 1.0,
            WardModifierIds: [])));
    }

    [Test]
    public void CriticalHitBonusModifierTest()
    {
        UnitDefinition definition = BaseUnit();
        UnitDefinition criticalDefinition = BaseUnit() with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("unit"), initiative: 50, damage: 40, accuracy: 100, reach: UnitAttackReach.Any) with
            {
                HasCriticalHit = true,
                CriticalHitDamagePercent = 20,
                CriticalHitAccuracy = 70
            }
        };

        UnitModifierDefinition bonus = TestHelpers.SimpleModifier("bonus") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                CriticalHitDamagePercent = 15,
                CriticalHitAccuracy = 20
            }
        };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(definition)
            .AddUnitModifier(bonus)
            .Build();

        UnitAttackStats attackStats = UnitAttackStatsCalculator.CalculateForUnit(
            definition,
            definition.Attack,
            definition.Level,
            definition.MaxHitpoints,
            [UnitModifier.Permanent(bonus.Id), UnitModifier.Permanent(bonus.Id)],
            LeaderAbility.None,
            definitions,
            new GlobalVariables());
        UnitAttackStats criticalAttackStats = UnitAttackStatsCalculator.CalculateForUnit(
            criticalDefinition,
            criticalDefinition.Attack,
            criticalDefinition.Level,
            criticalDefinition.MaxHitpoints,
            [UnitModifier.Permanent(bonus.Id), UnitModifier.Permanent(bonus.Id)],
            LeaderAbility.None,
            definitions,
            new GlobalVariables());

        Assert.That(attackStats, Is.EqualTo(new UnitAttackStats(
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
        Assert.That(criticalAttackStats, Is.EqualTo(new UnitAttackStats(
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
            CriticalHitDamagePercent: 50,
            CriticalHitAccuracy: 100,
            CriticalHitDamage: 20,
            DamageRatio: new UnitAttackDamageRatio.Additional(100),
            DamageShare: 1.0,
            WardModifierIds: [])));
    }

    [Test]
    public void ConditionalCriticalHitModifierTest()
    {
        UnitDefinition definition = BaseUnit();
        UnitAttackDefinition heal = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("heal"), initiative: 50, damage: 0, accuracy: 100, reach: UnitAttackReach.Any) with
        {
            Type = UnitAttackType.Heal,
            Heal = 40
        };

        UnitModifierDefinition criticalHit = TestHelpers.SimpleModifier("critical") with
        {
            ConditionalEffects =
            [
                new UnitModifierConditionalEffects(
                    [new UnitModifierCondition.HitpointsPercent(UnitModifierCondition.ComparisonType.Less, 50)],
                    TestHelpers.SimpleModifierEffects() with { CriticalHit = new UnitCriticalHit(DamagePercent: 30, Accuracy: 60) },
                    IsSecondaryAttack: false,
                    IsWoundScaled: false)
            ]
        };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(definition)
            .AddUnitModifier(criticalHit)
            .Build();

        UnitAttackStats attackStats = UnitAttackStatsCalculator.CalculateForUnit(
            definition,
            definition.Attack,
            definition.Level,
            definition.MaxHitpoints,
            [UnitModifier.Permanent(criticalHit.Id)],
            LeaderAbility.None,
            definitions,
            new GlobalVariables());
        UnitAttackStats woundedAttackStats = UnitAttackStatsCalculator.CalculateForUnit(
            definition,
            definition.Attack,
            definition.Level,
            40,
            [UnitModifier.Permanent(criticalHit.Id)],
            LeaderAbility.None,
            definitions,
            new GlobalVariables());
        UnitAttackStats woundedHealStats = UnitAttackStatsCalculator.CalculateForUnit(
            definition,
            heal,
            definition.Level,
            40,
            [UnitModifier.Permanent(criticalHit.Id)],
            LeaderAbility.None,
            definitions,
            new GlobalVariables());

        Assert.That(attackStats, Is.EqualTo(new UnitAttackStats(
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
        Assert.That(woundedAttackStats, Is.EqualTo(new UnitAttackStats(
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
            CriticalHitDamagePercent: 30,
            CriticalHitAccuracy: 60,
            CriticalHitDamage: 12,
            DamageRatio: new UnitAttackDamageRatio.Additional(100),
            DamageShare: 1.0,
            WardModifierIds: [])));
        Assert.That(woundedHealStats, Is.EqualTo(new UnitAttackStats(
            Source: UnitAttackSource.Weapon,
            Reach: UnitAttackReach.Any,
            IsInfinite: false,
            InfiniteChancePercent: 0,
            Accuracy: 100,
            AccuracyReductionPerTarget: 0,
            Damage: 0,
            MaxDamage: 300,
            Heal: 40,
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
    public void AttackSourceModifierTest()
    {
        UnitDefinition definition = BaseUnit();

        UnitModifierDefinition fire = TestHelpers.SimpleModifier("fire") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { AttackSource = UnitAttackSource.Fire }
        };
        UnitModifierDefinition armor = TestHelpers.SimpleModifier("armor") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { Armor = new UnitStatModifier(10, 0, 0) }
        };
        UnitModifierDefinition water = TestHelpers.SimpleModifier("water") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { AttackSource = UnitAttackSource.Water }
        };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(definition)
            .AddUnitModifier(fire)
            .AddUnitModifier(armor)
            .AddUnitModifier(water)
            .Build();

        UnitAttackStats fireStats = UnitAttackStatsCalculator.CalculateForUnit(
            definition,
            definition.Attack,
            definition.Level,
            definition.MaxHitpoints,
            [UnitModifier.Permanent(fire.Id), UnitModifier.Permanent(armor.Id)],
            LeaderAbility.None,
            definitions,
            new GlobalVariables());
        UnitAttackStats waterStats = UnitAttackStatsCalculator.CalculateForUnit(
            definition,
            definition.Attack,
            definition.Level,
            definition.MaxHitpoints,
            [UnitModifier.Permanent(fire.Id), UnitModifier.Permanent(water.Id)],
            LeaderAbility.None,
            definitions,
            new GlobalVariables());

        Assert.That(fireStats, Is.EqualTo(new UnitAttackStats(
            Source: UnitAttackSource.Fire,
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
        Assert.That(waterStats, Is.EqualTo(new UnitAttackStats(
            Source: UnitAttackSource.Water,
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
    public void ConditionalAttackSourceModifierTest()
    {
        UnitDefinition definition = BaseUnit();

        UnitModifierDefinition fire = TestHelpers.SimpleModifier("fire") with
        {
            ConditionalEffects =
            [
                new UnitModifierConditionalEffects(
                    [new UnitModifierCondition.HitpointsPercent(UnitModifierCondition.ComparisonType.Less, 50)],
                    TestHelpers.SimpleModifierEffects() with { AttackSource = UnitAttackSource.Fire },
                    IsSecondaryAttack: false,
                    IsWoundScaled: false)
            ]
        };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(definition)
            .AddUnitModifier(fire)
            .Build();

        UnitAttackStats attackStats = UnitAttackStatsCalculator.CalculateForUnit(
            definition,
            definition.Attack,
            definition.Level,
            definition.MaxHitpoints,
            [UnitModifier.Permanent(fire.Id)],
            LeaderAbility.None,
            definitions,
            new GlobalVariables());
        UnitAttackStats woundedAttackStats = UnitAttackStatsCalculator.CalculateForUnit(
            definition,
            definition.Attack,
            definition.Level,
            40,
            [UnitModifier.Permanent(fire.Id)],
            LeaderAbility.None,
            definitions,
            new GlobalVariables());

        Assert.That(attackStats, Is.EqualTo(new UnitAttackStats(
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
        Assert.That(woundedAttackStats, Is.EqualTo(new UnitAttackStats(
            Source: UnitAttackSource.Fire,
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
    public void AttackReachModifierTest()
    {
        UnitDefinition definition = BaseUnit();

        UnitModifierDefinition adjacent = TestHelpers.SimpleModifier("adjacent") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { AttackReach = UnitAttackReach.Adjacent }
        };
        UnitModifierDefinition all = TestHelpers.SimpleModifier("all") with
        {
            ConditionalEffects =
            [
                new UnitModifierConditionalEffects(
                    [new UnitModifierCondition.HitpointsPercent(UnitModifierCondition.ComparisonType.Less, 50)],
                    TestHelpers.SimpleModifierEffects() with { AttackReach = UnitAttackReach.All },
                    IsSecondaryAttack: false,
                    IsWoundScaled: false)
            ]
        };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(definition)
            .AddUnitModifier(adjacent)
            .AddUnitModifier(all)
            .Build();

        UnitAttackStats attackStats = UnitAttackStatsCalculator.CalculateForUnit(
            definition,
            definition.Attack,
            definition.Level,
            definition.MaxHitpoints,
            [UnitModifier.Permanent(adjacent.Id), UnitModifier.Permanent(all.Id)],
            LeaderAbility.None,
            definitions,
            new GlobalVariables());
        UnitAttackStats woundedAttackStats = UnitAttackStatsCalculator.CalculateForUnit(
            definition,
            definition.Attack,
            definition.Level,
            40,
            [UnitModifier.Permanent(adjacent.Id), UnitModifier.Permanent(all.Id)],
            LeaderAbility.None,
            definitions,
            new GlobalVariables());

        Assert.That(attackStats, Is.EqualTo(new UnitAttackStats(
            Source: UnitAttackSource.Weapon,
            Reach: UnitAttackReach.Adjacent,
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
        Assert.That(woundedAttackStats, Is.EqualTo(new UnitAttackStats(
            Source: UnitAttackSource.Weapon,
            Reach: UnitAttackReach.All,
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
    public void AttackDamageRatioModifierTest()
    {
        UnitDefinition definition = BaseUnit();
        UnitAttackDefinition repeat = definition.Attack with { Id = new UnitAttackDefinitionId("repeat"), DamageRatio = new UnitAttackDamageRatio.Repeat(80) };
        UnitAttackDefinition split = definition.Attack with { Id = new UnitAttackDefinitionId("split"), DamageRatio = new UnitAttackDamageRatio.Split() };
        UnitDefinition repeatDefinition = definition with { Id = new UnitDefinitionId("repeat"), Attack = repeat };
        UnitDefinition splitDefinition = definition with { Id = new UnitDefinitionId("split"), Attack = split };

        UnitModifierDefinition half = TestHelpers.SimpleModifier("half") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { AttackDamageRatioPercent = 50 }
        };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(definition)
            .AddUnit(repeatDefinition)
            .AddUnit(splitDefinition)
            .AddUnitModifier(half)
            .Build();

        UnitAttackStats attackStats = UnitAttackStatsCalculator.CalculateForUnit(
            definition,
            definition.Attack,
            definition.Level,
            definition.MaxHitpoints,
            [UnitModifier.Permanent(half.Id)],
            LeaderAbility.None,
            definitions,
            new GlobalVariables());
        UnitAttackStats repeatStats = UnitAttackStatsCalculator.CalculateForUnit(
            repeatDefinition,
            repeat,
            repeatDefinition.Level,
            repeatDefinition.MaxHitpoints,
            [UnitModifier.Permanent(half.Id)],
            LeaderAbility.None,
            definitions,
            new GlobalVariables());
        UnitAttackStats splitStats = UnitAttackStatsCalculator.CalculateForUnit(
            splitDefinition,
            split,
            splitDefinition.Level,
            splitDefinition.MaxHitpoints,
            [UnitModifier.Permanent(half.Id)],
            LeaderAbility.None,
            definitions,
            new GlobalVariables());

        Assert.That(attackStats, Is.EqualTo(new UnitAttackStats(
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
            DamageRatio: new UnitAttackDamageRatio.Additional(50),
            DamageShare: 1.0,
            WardModifierIds: [])));
        Assert.That(repeatStats, Is.EqualTo(new UnitAttackStats(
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
            DamageRatio: new UnitAttackDamageRatio.Repeat(50),
            DamageShare: 1.0,
            WardModifierIds: [])));
        Assert.That(splitStats, Is.EqualTo(new UnitAttackStats(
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
            DamageRatio: new UnitAttackDamageRatio.Split(),
            DamageShare: 1.0,
            WardModifierIds: [])));
    }

    [Test]
    public void AttacksTwiceModifierTest()
    {
        UnitDefinition definition = BaseUnit();

        UnitModifierDefinition twice = TestHelpers.SimpleModifier("twice") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { AttacksTwice = true }
        };
        UnitModifierDefinition once = TestHelpers.SimpleModifier("once") with
        {
            ConditionalEffects =
            [
                new UnitModifierConditionalEffects(
                    [new UnitModifierCondition.HitpointsPercent(UnitModifierCondition.ComparisonType.Less, 50)],
                    TestHelpers.SimpleModifierEffects() with { AttacksTwice = false },
                    IsSecondaryAttack: false,
                    IsWoundScaled: false)
            ]
        };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(definition)
            .AddUnitModifier(twice)
            .AddUnitModifier(once)
            .Build();

        UnitStats stats = UnitStatsCalculator.GetStats(
            definition,
            definition.Level,
            definition.MaxHitpoints,
            [UnitModifier.Permanent(twice.Id), UnitModifier.Permanent(once.Id)],
            definitions,
            new GlobalVariables());
        UnitStats woundedStats = UnitStatsCalculator.GetStats(
            definition,
            definition.Level,
            40,
            [UnitModifier.Permanent(twice.Id), UnitModifier.Permanent(once.Id)],
            definitions,
            new GlobalVariables());

        Assert.That(stats, Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 10,
            Regeneration: 5,
            Initiative: 50,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: true)));
        Assert.That(woundedStats, Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 10,
            Regeneration: 5,
            Initiative: 50,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
    }

    [Test]
    public void AttackIsInfiniteModifierTest()
    {
        UnitDefinition definition = BaseUnit();

        UnitModifierDefinition infinite = TestHelpers.SimpleModifier("infinite") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { AttackIsInfinite = true }
        };
        UnitModifierDefinition temporary = TestHelpers.SimpleModifier("temporary") with
        {
            ConditionalEffects =
            [
                new UnitModifierConditionalEffects(
                    [new UnitModifierCondition.HitpointsPercent(UnitModifierCondition.ComparisonType.Less, 50)],
                    TestHelpers.SimpleModifierEffects() with { AttackIsInfinite = false },
                    IsSecondaryAttack: false,
                    IsWoundScaled: false)
            ]
        };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(definition)
            .AddUnitModifier(infinite)
            .AddUnitModifier(temporary)
            .Build();

        UnitAttackStats attackStats = UnitAttackStatsCalculator.CalculateForUnit(
            definition,
            definition.Attack,
            definition.Level,
            definition.MaxHitpoints,
            [UnitModifier.Permanent(infinite.Id), UnitModifier.Permanent(temporary.Id)],
            LeaderAbility.None,
            definitions,
            new GlobalVariables());
        UnitAttackStats woundedAttackStats = UnitAttackStatsCalculator.CalculateForUnit(
            definition,
            definition.Attack,
            definition.Level,
            40,
            [UnitModifier.Permanent(infinite.Id), UnitModifier.Permanent(temporary.Id)],
            LeaderAbility.None,
            definitions,
            new GlobalVariables());

        Assert.That(attackStats, Is.EqualTo(new UnitAttackStats(
            Source: UnitAttackSource.Weapon,
            Reach: UnitAttackReach.Any,
            IsInfinite: true,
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
        Assert.That(woundedAttackStats, Is.EqualTo(new UnitAttackStats(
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
    public void HealLimitTest()
    {
        UnitDefinition definition = BaseUnit() with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("unit"), initiative: 50, damage: 0, accuracy: 100, reach: UnitAttackReach.Any) with
            {
                Type = UnitAttackType.Heal,
                Heal = 220
            }
        };

        UnitDynamicUpgradeDefinition dynamicUpgrade = new(
            definition.Id,
            UpgradeChangeLevel: 10,
            LowLevelUpgrade: UnitDynamicUpgrade.Empty with { Heal = 10 },
            HighLevelUpgrade: UnitDynamicUpgrade.Empty);

        UnitModifierDefinition healBonus = TestHelpers.SimpleModifier("healBonus") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                Heal = new UnitStatModifier(10, 0, 0)
            }
        };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(definition)
            .AddUnitDynamicUpgrade(dynamicUpgrade)
            .AddUnitModifier(healBonus)
            .Build();

        GlobalVariables globals = new() { MaxAttackHealPercent = 75 };

        UnitAttackStats attackStats = UnitAttackStatsCalculator.CalculateForUnit(definition, definition.Attack, definition.Level, definition.MaxHitpoints, [], LeaderAbility.None, definitions, globals);
        UnitAttackStats upgradedAttackStats = UnitAttackStatsCalculator.CalculateForUnit(definition, definition.Attack, definition.Level + 1, definition.MaxHitpoints, [], LeaderAbility.None, definitions, globals);
        UnitAttackStats modifiedAttackStats = UnitAttackStatsCalculator.CalculateForUnit(definition, definition.Attack, definition.Level, definition.MaxHitpoints, [UnitModifier.Permanent(healBonus.Id)], LeaderAbility.None, definitions, globals);
        UnitAttackStats itemAttackStats = UnitAttackStatsCalculator.CalculateForItem(definition, definition.Attack with { Heal = 450 }, LeaderAbility.None, definitions, globals);

        Assert.That(attackStats, Is.EqualTo(new UnitAttackStats(
            Source: UnitAttackSource.Weapon,
            Reach: UnitAttackReach.Any,
            IsInfinite: false,
            InfiniteChancePercent: 0,
            Accuracy: 100,
            AccuracyReductionPerTarget: 0,
            Damage: 0,
            MaxDamage: 300,
            Heal: 220,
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
        Assert.That(upgradedAttackStats, Is.EqualTo(new UnitAttackStats(
            Source: UnitAttackSource.Weapon,
            Reach: UnitAttackReach.Any,
            IsInfinite: false,
            InfiniteChancePercent: 0,
            Accuracy: 100,
            AccuracyReductionPerTarget: 0,
            Damage: 0,
            MaxDamage: 300,
            Heal: 225,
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
        Assert.That(modifiedAttackStats, Is.EqualTo(new UnitAttackStats(
            Source: UnitAttackSource.Weapon,
            Reach: UnitAttackReach.Any,
            IsInfinite: false,
            InfiniteChancePercent: 0,
            Accuracy: 100,
            AccuracyReductionPerTarget: 0,
            Damage: 0,
            MaxDamage: 300,
            Heal: 225,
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
        Assert.That(itemAttackStats, Is.EqualTo(new UnitAttackStats(
            Source: UnitAttackSource.Weapon,
            Reach: UnitAttackReach.Any,
            IsInfinite: false,
            InfiniteChancePercent: 0,
            Accuracy: 100,
            AccuracyReductionPerTarget: 0,
            Damage: 0,
            MaxDamage: 300,
            Heal: 450,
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
    public void WeakenSpellResistanceTest()
    {
        UnitDefinition definition = BaseUnit();

        UnitModifierDefinition weaken = TestHelpers.SimpleModifier("weaken") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                Armor = new UnitStatModifier(-10, 0, 0),
                Initiative = new UnitStatModifier(0, -20, 0)
            }
        };
        UnitModifierDefinition curse = TestHelpers.SimpleModifier("curse") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                Hitpoints = new UnitStatModifier(-20, 0, 0)
            }
        };
        UnitModifierDefinition resistance = TestHelpers.SimpleModifier("resistance") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { WeakenSpellResistancePercent = 25 }
        };
        UnitModifierDefinition immunity = TestHelpers.SimpleModifier("immunity") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { WeakenSpellResistancePercent = 90 }
        };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(definition)
            .AddUnitModifier(weaken)
            .AddUnitModifier(curse)
            .AddUnitModifier(resistance)
            .AddUnitModifier(immunity)
            .Build();

        UnitStats stats = UnitStatsCalculator.GetStats(
            definition,
            definition.Level,
            definition.MaxHitpoints,
            [UnitModifier.FromWeakenSpell(weaken.Id, 2, null), UnitModifier.Permanent(curse.Id)],
            definitions,
            new GlobalVariables());
        UnitStats resistantStats = UnitStatsCalculator.GetStats(
            definition,
            definition.Level,
            definition.MaxHitpoints,
            [UnitModifier.FromWeakenSpell(weaken.Id, 2, null), UnitModifier.Permanent(curse.Id), UnitModifier.Permanent(resistance.Id)],
            definitions,
            new GlobalVariables());
        UnitStats immuneStats = UnitStatsCalculator.GetStats(
            definition,
            definition.Level,
            definition.MaxHitpoints,
            [UnitModifier.FromWeakenSpell(weaken.Id, 2, null), UnitModifier.Permanent(curse.Id), UnitModifier.Permanent(resistance.Id), UnitModifier.Permanent(immunity.Id)],
            definitions,
            new GlobalVariables());

        Assert.That(stats, Is.EqualTo(new UnitStats(
            MaxHitpoints: 80,
            Armor: 0,
            Regeneration: 5,
            Initiative: 40,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
        Assert.That(resistantStats, Is.EqualTo(new UnitStats(
            MaxHitpoints: 80,
            Armor: 3,
            Regeneration: 5,
            Initiative: 43,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
        Assert.That(immuneStats, Is.EqualTo(new UnitStats(
            MaxHitpoints: 80,
            Armor: 10,
            Regeneration: 5,
            Initiative: 50,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
    }

    [Test]
    public void WeakenSpellResistanceMovementTest()
    {
        UnitDefinition definition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3) with
        {
            VisionRadius = 7
        };

        UnitModifierDefinition weaken = TestHelpers.SimpleModifier("weaken") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                MaxMovement = new UnitStatModifier(0, -50, 0),
                VisionRadius = new UnitStatModifier(-3, 0, 0)
            }
        };
        UnitModifierDefinition resistance = TestHelpers.SimpleModifier("resistance") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { WeakenSpellResistancePercent = 50 }
        };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(definition)
            .AddUnitModifier(weaken)
            .AddUnitModifier(resistance)
            .Build();

        Assert.That(UnitStatsCalculator.GetMaxMovementPoints(definition, 1, 100, [UnitModifier.FromWeakenSpell(weaken.Id, 2, null)], definitions, new GlobalVariables()), Is.EqualTo(10));
        Assert.That(UnitStatsCalculator.GetMaxMovementPoints(definition, 1, 100, [UnitModifier.FromWeakenSpell(weaken.Id, 2, null), UnitModifier.Permanent(resistance.Id)], definitions, new GlobalVariables()), Is.EqualTo(15));
        Assert.That(UnitStatsCalculator.GetVisionRadius(definition, 1, [UnitModifier.FromWeakenSpell(weaken.Id, 2, null)], definitions, new GlobalVariables()), Is.EqualTo(4));
        Assert.That(UnitStatsCalculator.GetVisionRadius(definition, 1, [UnitModifier.FromWeakenSpell(weaken.Id, 2, null), UnitModifier.Permanent(resistance.Id)], definitions, new GlobalVariables()), Is.EqualTo(6));
    }
    [Test]
    public void MaxCriticalHitDamageTest()
    {
        UnitDefinition definition = BaseUnit() with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("unit"), initiative: 50, damage: 40, accuracy: 100, reach: UnitAttackReach.Any) with
            {
                HasCriticalHit = true,
                CriticalHitDamagePercent = 20,
                CriticalHitAccuracy = 70
            }
        };

        UnitModifierDefinition bonus = TestHelpers.SimpleModifier("bonus") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                CriticalHitDamagePercent = 40
            }
        };
        UnitModifierDefinition limit = TestHelpers.SimpleModifier("limit") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                MaxCriticalHitDamagePercent = 25
            }
        };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(definition)
            .AddUnitModifier(bonus)
            .AddUnitModifier(limit)
            .Build();
        GlobalVariables globals = new()
        {
            MaxCriticalHitDamagePercent = 30
        };

        UnitAttackStats attackStats = UnitAttackStatsCalculator.CalculateForUnit(
            definition,
            definition.Attack,
            definition.Level,
            definition.MaxHitpoints,
            [UnitModifier.Permanent(bonus.Id)],
            LeaderAbility.None,
            definitions,
            globals);
        UnitAttackStats limitAttackStats = UnitAttackStatsCalculator.CalculateForUnit(
            definition,
            definition.Attack,
            definition.Level,
            definition.MaxHitpoints,
            [UnitModifier.Permanent(bonus.Id), UnitModifier.Permanent(limit.Id)],
            LeaderAbility.None,
            definitions,
            globals);

        Assert.That(attackStats, Is.EqualTo(new UnitAttackStats(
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
            CriticalHitDamagePercent: 30,
            CriticalHitAccuracy: 70,
            CriticalHitDamage: 12,
            DamageRatio: new UnitAttackDamageRatio.Additional(100),
            DamageShare: 1.0,
            WardModifierIds: [])));
        Assert.That(limitAttackStats, Is.EqualTo(new UnitAttackStats(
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
            CriticalHitDamagePercent: 55,
            CriticalHitAccuracy: 70,
            CriticalHitDamage: 22,
            DamageRatio: new UnitAttackDamageRatio.Additional(100),
            DamageShare: 1.0,
            WardModifierIds: [])));
    }

    [Test]
    public void CriticalHitIgnoresDamageModifiersTest()
    {
        UnitDefinition definition = BaseUnit() with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("unit"), initiative: 50, damage: 40, accuracy: 100, reach: UnitAttackReach.Any) with
            {
                HasCriticalHit = true,
                CriticalHitDamagePercent = 50,
                CriticalHitAccuracy = 70
            }
        };

        UnitModifierDefinition bonus = TestHelpers.SimpleModifier("bonus") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                Damage = new UnitStatModifier(0, 50, 0)
            }
        };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(definition)
            .AddUnitModifier(bonus)
            .Build();

        UnitAttackStats attackStats = UnitAttackStatsCalculator.CalculateForUnit(
            definition,
            definition.Attack,
            definition.Level,
            definition.MaxHitpoints,
            [UnitModifier.Permanent(bonus.Id)],
            LeaderAbility.None,
            definitions,
            new GlobalVariables());
        UnitAttackStats unmodifiedAttackStats = UnitAttackStatsCalculator.CalculateForUnit(
            definition,
            definition.Attack,
            definition.Level,
            definition.MaxHitpoints,
            [UnitModifier.Permanent(bonus.Id)],
            LeaderAbility.None,
            definitions,
            new GlobalVariables
            {
                CriticalHitIgnoresDamageModifiers = true
            });

        Assert.That(attackStats, Is.EqualTo(new UnitAttackStats(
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
            CriticalHitDamagePercent: 50,
            CriticalHitAccuracy: 70,
            CriticalHitDamage: 30,
            DamageRatio: new UnitAttackDamageRatio.Additional(100),
            DamageShare: 1.0,
            WardModifierIds: [])));
        Assert.That(unmodifiedAttackStats, Is.EqualTo(new UnitAttackStats(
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
            CriticalHitDamagePercent: 50,
            CriticalHitAccuracy: 70,
            CriticalHitDamage: 20,
            DamageRatio: new UnitAttackDamageRatio.Additional(100),
            DamageShare: 1.0,
            WardModifierIds: [])));
    }

    [Test]
    public void NegotiateModifierTest()
    {
        UnitDefinition definition = BaseUnit() with { Negotiate = 10 };

        UnitModifierDefinition guard = TestHelpers.SimpleModifier("guard") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { Negotiate = new UnitStatModifier(5, 0, 0) }
        };
        UnitModifierDefinition betrayal = TestHelpers.SimpleModifier("betrayal") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { Negotiate = new UnitStatModifier(-20, 0, 0) }
        };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(definition)
            .AddUnitModifier(guard)
            .AddUnitModifier(betrayal)
            .Build();

        Assert.That(UnitStatsCalculator.GetNegotiate(definition, definition.Level, [UnitModifier.Permanent(guard.Id)], definitions), Is.EqualTo(15));
        Assert.That(
            UnitStatsCalculator.GetNegotiate(definition, definition.Level, [UnitModifier.Permanent(guard.Id), UnitModifier.Permanent(betrayal.Id)], definitions),
            Is.EqualTo(-5));
    }

    [Test]
    public void SumCompoundStatModifiersTest()
    {
        UnitDefinition definition = BaseUnit();

        UnitModifierDefinition hitpointsBonus = TestHelpers.SimpleModifier("hitpoints") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                Hitpoints = new UnitStatModifier(0, 50, 0)
            }
        };
        UnitModifierDefinition hitpointsCompound = TestHelpers.SimpleModifier("compound") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                Hitpoints = new UnitStatModifier(0, 0, 20)
            }
        };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(definition)
            .AddUnitModifier(hitpointsBonus)
            .AddUnitModifier(hitpointsCompound)
            .Build();

        GlobalVariables defaults = new();
        GlobalVariables globals = new() { ModifierStacking = defaults.ModifierStacking with { Hitpoints = UnitModifierStackingType.Sum } };

        UnitStats stats = UnitStatsCalculator.GetStats(
            definition,
            definition.Level,
            definition.MaxHitpoints,
            [UnitModifier.Permanent(hitpointsCompound.Id), UnitModifier.Permanent(hitpointsBonus.Id), UnitModifier.Permanent(hitpointsBonus.Id)],
            definitions,
            globals);

        Assert.That(stats, Is.EqualTo(new UnitStats(
            MaxHitpoints: 240,
            Armor: 10,
            Regeneration: 5,
            Initiative: 50,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
    }

    [Test]
    public void AttackInfiniteChanceModifierTest()
    {
        UnitDefinition definition = BaseUnit();

        UnitModifierDefinition chance = TestHelpers.SimpleModifier("chance") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { AttackInfiniteChancePercent = 10 }
        };
        UnitModifierDefinition woundedChance = TestHelpers.SimpleModifier("woundedChance") with
        {
            ConditionalEffects =
            [
                new UnitModifierConditionalEffects(
                    [new UnitModifierCondition.HitpointsPercent(UnitModifierCondition.ComparisonType.Less, 50)],
                    TestHelpers.SimpleModifierEffects() with { AttackInfiniteChancePercent = 25 },
                    IsSecondaryAttack: false,
                    IsWoundScaled: false)
            ]
        };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(definition)
            .AddUnitModifier(chance)
            .AddUnitModifier(woundedChance)
            .Build();

        UnitAttackStats attackStats = UnitAttackStatsCalculator.CalculateForUnit(
            definition,
            definition.Attack,
            definition.Level,
            definition.MaxHitpoints,
            [UnitModifier.Permanent(chance.Id), UnitModifier.Permanent(woundedChance.Id)],
            LeaderAbility.None,
            definitions,
            new GlobalVariables());
        UnitAttackStats woundedAttackStats = UnitAttackStatsCalculator.CalculateForUnit(
            definition,
            definition.Attack,
            definition.Level,
            40,
            [UnitModifier.Permanent(chance.Id), UnitModifier.Permanent(woundedChance.Id)],
            LeaderAbility.None,
            definitions,
            new GlobalVariables());

        Assert.That(attackStats, Is.EqualTo(new UnitAttackStats(
            Source: UnitAttackSource.Weapon,
            Reach: UnitAttackReach.Any,
            IsInfinite: false,
            InfiniteChancePercent: 10,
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
        Assert.That(woundedAttackStats, Is.EqualTo(new UnitAttackStats(
            Source: UnitAttackSource.Weapon,
            Reach: UnitAttackReach.Any,
            IsInfinite: false,
            InfiniteChancePercent: 35,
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
    public void WoundScaledModifierTest()
    {
        UnitDefinition definition = BaseUnit();

        UnitModifierDefinition rage = TestHelpers.SimpleModifier("rage") with
        {
            ConditionalEffects =
            [
                new UnitModifierConditionalEffects(
                    [],
                    TestHelpers.SimpleModifierEffects() with
                    {
                        Armor = new UnitStatModifier(20, 0, 0),
                        Damage = new UnitStatModifier(50, 0, 0),
                        DrainPercent = 30
                    },
                    IsSecondaryAttack: false,
                    IsWoundScaled: true)
            ]
        };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(definition)
            .AddUnitModifier(rage)
            .Build();

        UnitStats stats = UnitStatsCalculator.GetStats(definition, definition.Level, definition.MaxHitpoints, [UnitModifier.Permanent(rage.Id)], definitions, new GlobalVariables());
        UnitStats woundedStats = UnitStatsCalculator.GetStats(definition, definition.Level, 35, [UnitModifier.Permanent(rage.Id)], definitions, new GlobalVariables());
        UnitAttackStats attackStats = UnitAttackStatsCalculator.CalculateForUnit(
            definition,
            definition.Attack,
            definition.Level,
            definition.MaxHitpoints,
            [UnitModifier.Permanent(rage.Id)],
            LeaderAbility.None,
            definitions,
            new GlobalVariables());
        UnitAttackStats woundedAttackStats = UnitAttackStatsCalculator.CalculateForUnit(
            definition,
            definition.Attack,
            definition.Level,
            35,
            [UnitModifier.Permanent(rage.Id)],
            LeaderAbility.None,
            definitions,
            new GlobalVariables());

        Assert.That(stats, Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 10,
            Regeneration: 5,
            Initiative: 50,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
        Assert.That(woundedStats, Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 23,
            Regeneration: 5,
            Initiative: 50,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
        Assert.That(attackStats, Is.EqualTo(new UnitAttackStats(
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
        Assert.That(woundedAttackStats, Is.EqualTo(new UnitAttackStats(
            Source: UnitAttackSource.Weapon,
            Reach: UnitAttackReach.Any,
            IsInfinite: false,
            InfiniteChancePercent: 0,
            Accuracy: 100,
            AccuracyReductionPerTarget: 0,
            Damage: 72,
            MaxDamage: 300,
            Heal: 0,
            DrainPercent: 19,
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
    public void WoundScaledMovementTest()
    {
        UnitDefinition definition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);

        UnitModifierDefinition boots = TestHelpers.SimpleModifier("boots") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { MaxMovement = new UnitStatModifier(10, 0, 0) },
            ConditionalEffects =
            [
                new UnitModifierConditionalEffects(
                    [],
                    TestHelpers.SimpleModifierEffects() with { MaxMovement = new UnitStatModifier(10, 0, 0) },
                    IsSecondaryAttack: false,
                    IsWoundScaled: true)
            ]
        };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(definition)
            .AddUnitModifier(boots)
            .Build();

        Assert.That(UnitStatsCalculator.GetMaxMovementPoints(definition, 1, 100, [UnitModifier.Permanent(boots.Id)], definitions, new GlobalVariables()), Is.EqualTo(30));
        Assert.That(UnitStatsCalculator.GetMaxMovementPoints(definition, 1, 35, [UnitModifier.Permanent(boots.Id)], definitions, new GlobalVariables()), Is.EqualTo(36));
        Assert.That(UnitStatsCalculator.GetMaxMovementPoints(definition, 1, 0, [UnitModifier.Permanent(boots.Id)], definitions, new GlobalVariables()), Is.EqualTo(40));
    }

    [Test]
    public void StatConditionModifierTest()
    {
        UnitDefinition definition = BaseUnit();

        UnitModifierDefinition strength = TestHelpers.SimpleModifier("strength") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { Damage = new UnitStatModifier(0, 50, 0) }
        };

        UnitModifierDefinition veteran = TestHelpers.SimpleModifier("veteran") with
        {
            ConditionalEffects =
            [
                new UnitModifierConditionalEffects(
                    [new UnitModifierCondition.Damage(UnitModifierCondition.ComparisonType.Greater, 50)],
                    TestHelpers.SimpleModifierEffects() with { Initiative = new UnitStatModifier(10, 0, 0) },
                    IsSecondaryAttack: false,
                    IsWoundScaled: false),
                new UnitModifierConditionalEffects(
                    [new UnitModifierCondition.Damage(UnitModifierCondition.ComparisonType.Greater, 70)],
                    TestHelpers.SimpleModifierEffects() with { Initiative = new UnitStatModifier(100, 0, 0) },
                    IsSecondaryAttack: false,
                    IsWoundScaled: false),
                new UnitModifierConditionalEffects(
                    [new UnitModifierCondition.Initiative(UnitModifierCondition.ComparisonType.Greater, 55)],
                    TestHelpers.SimpleModifierEffects() with { Damage = new UnitStatModifier(100, 0, 0) },
                    IsSecondaryAttack: false,
                    IsWoundScaled: false),
                new UnitModifierConditionalEffects(
                    [new UnitModifierCondition.Accuracy(UnitModifierCondition.ComparisonType.GreaterOrEqual, 100)],
                    TestHelpers.SimpleModifierEffects() with { Armor = new UnitStatModifier(5, 0, 0) },
                    IsSecondaryAttack: false,
                    IsWoundScaled: false),
                new UnitModifierConditionalEffects(
                    [new UnitModifierCondition.Armor(UnitModifierCondition.ComparisonType.LessOrEqual, 10)],
                    TestHelpers.SimpleModifierEffects() with { DrainPercent = 20 },
                    IsSecondaryAttack: false,
                    IsWoundScaled: false)
            ]
        };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(definition)
            .AddUnitModifier(strength)
            .AddUnitModifier(veteran)
            .Build();

        UnitStats stats = UnitStatsCalculator.GetStats(definition, definition.Level, definition.MaxHitpoints, [UnitModifier.Permanent(veteran.Id)], definitions, new GlobalVariables());
        UnitStats strongStats = UnitStatsCalculator.GetStats(definition, definition.Level, definition.MaxHitpoints, [UnitModifier.Permanent(strength.Id), UnitModifier.Permanent(veteran.Id)], definitions, new GlobalVariables());
        UnitAttackStats attackStats = UnitAttackStatsCalculator.CalculateForUnit(
            definition,
            definition.Attack,
            definition.Level,
            definition.MaxHitpoints,
            [UnitModifier.Permanent(veteran.Id)],
            LeaderAbility.None,
            definitions,
            new GlobalVariables());
        UnitAttackStats strongAttackStats = UnitAttackStatsCalculator.CalculateForUnit(
            definition,
            definition.Attack,
            definition.Level,
            definition.MaxHitpoints,
            [UnitModifier.Permanent(strength.Id), UnitModifier.Permanent(veteran.Id)],
            LeaderAbility.None,
            definitions,
            new GlobalVariables());

        Assert.That(stats, Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 15,
            Regeneration: 5,
            Initiative: 50,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
        Assert.That(strongStats, Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 15,
            Regeneration: 5,
            Initiative: 60,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
        Assert.That(attackStats, Is.EqualTo(new UnitAttackStats(
            Source: UnitAttackSource.Weapon,
            Reach: UnitAttackReach.Any,
            IsInfinite: false,
            InfiniteChancePercent: 0,
            Accuracy: 100,
            AccuracyReductionPerTarget: 0,
            Damage: 40,
            MaxDamage: 300,
            Heal: 0,
            DrainPercent: 20,
            IncreaseDamagePercent: 0,
            ReduceDamagePercent: 0,
            ReduceInitiativePercent: 0,
            CriticalHitDamagePercent: 0,
            CriticalHitAccuracy: 0,
            CriticalHitDamage: 0,
            DamageRatio: new UnitAttackDamageRatio.Additional(100),
            DamageShare: 1.0,
            WardModifierIds: [])));
        Assert.That(strongAttackStats, Is.EqualTo(new UnitAttackStats(
            Source: UnitAttackSource.Weapon,
            Reach: UnitAttackReach.Any,
            IsInfinite: false,
            InfiniteChancePercent: 0,
            Accuracy: 100,
            AccuracyReductionPerTarget: 0,
            Damage: 60,
            MaxDamage: 300,
            Heal: 0,
            DrainPercent: 20,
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
    public void StatConditionOwnEffectsTest()
    {
        UnitDefinition definition = BaseUnit();

        UnitModifierDefinition veteran = TestHelpers.SimpleModifier("veteran") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { Damage = new UnitStatModifier(0, 50, 0) },
            ConditionalEffects =
            [
                new UnitModifierConditionalEffects(
                    [new UnitModifierCondition.Damage(UnitModifierCondition.ComparisonType.Greater, 50)],
                    TestHelpers.SimpleModifierEffects() with { Initiative = new UnitStatModifier(10, 0, 0) },
                    IsSecondaryAttack: false,
                    IsWoundScaled: false)
            ]
        };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(definition)
            .AddUnitModifier(veteran)
            .Build();

        UnitStats stats = UnitStatsCalculator.GetStats(definition, definition.Level, definition.MaxHitpoints, [UnitModifier.Permanent(veteran.Id)], definitions, new GlobalVariables());
        UnitAttackStats attackStats = UnitAttackStatsCalculator.CalculateForUnit(
            definition,
            definition.Attack,
            definition.Level,
            definition.MaxHitpoints,
            [UnitModifier.Permanent(veteran.Id)],
            LeaderAbility.None,
            definitions,
            new GlobalVariables());

        Assert.That(stats, Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 10,
            Regeneration: 5,
            Initiative: 50,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
        Assert.That(attackStats, Is.EqualTo(new UnitAttackStats(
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
    }

    [Test]
    public void AttackConditionModifierTest()
    {
        UnitDefinition definition = BaseUnit();

        UnitModifierDefinition torch = TestHelpers.SimpleModifier("torch") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                AttackSource = UnitAttackSource.Fire,
                AttackReach = UnitAttackReach.Adjacent
            }
        };

        UnitModifierDefinition veteran = TestHelpers.SimpleModifier("veteran") with
        {
            ConditionalEffects =
            [
                new UnitModifierConditionalEffects(
                    [new UnitModifierCondition.AttackClass(UnitAttackType.Damage)],
                    TestHelpers.SimpleModifierEffects() with { Initiative = new UnitStatModifier(10, 0, 0) },
                    IsSecondaryAttack: false,
                    IsWoundScaled: false),
                new UnitModifierConditionalEffects(
                    [new UnitModifierCondition.AttackClass(UnitAttackType.Heal)],
                    TestHelpers.SimpleModifierEffects() with { Initiative = new UnitStatModifier(100, 0, 0) },
                    IsSecondaryAttack: false,
                    IsWoundScaled: false),
                new UnitModifierConditionalEffects(
                    [new UnitModifierCondition.AttackReach(UnitAttackReach.Any)],
                    TestHelpers.SimpleModifierEffects() with { Damage = new UnitStatModifier(0, 50, 0) },
                    IsSecondaryAttack: false,
                    IsWoundScaled: false),
                new UnitModifierConditionalEffects(
                    [new UnitModifierCondition.AttackReach(UnitAttackReach.Adjacent)],
                    TestHelpers.SimpleModifierEffects() with { Damage = new UnitStatModifier(0, 100, 0) },
                    IsSecondaryAttack: false,
                    IsWoundScaled: false),
                new UnitModifierConditionalEffects(
                    [new UnitModifierCondition.AttackSource(UnitAttackSource.Weapon)],
                    TestHelpers.SimpleModifierEffects() with { DrainPercent = 20 },
                    IsSecondaryAttack: false,
                    IsWoundScaled: false),
                new UnitModifierConditionalEffects(
                    [new UnitModifierCondition.AttackSource(UnitAttackSource.Fire)],
                    TestHelpers.SimpleModifierEffects() with { Armor = new UnitStatModifier(5, 0, 0) },
                    IsSecondaryAttack: false,
                    IsWoundScaled: false)
            ]
        };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(definition)
            .AddUnitModifier(torch)
            .AddUnitModifier(veteran)
            .Build();

        UnitStats stats = UnitStatsCalculator.GetStats(definition, definition.Level, definition.MaxHitpoints, [UnitModifier.Permanent(veteran.Id)], definitions, new GlobalVariables());
        UnitStats torchStats = UnitStatsCalculator.GetStats(definition, definition.Level, definition.MaxHitpoints, [UnitModifier.Permanent(torch.Id), UnitModifier.Permanent(veteran.Id)], definitions, new GlobalVariables());
        UnitAttackStats attackStats = UnitAttackStatsCalculator.CalculateForUnit(
            definition,
            definition.Attack,
            definition.Level,
            definition.MaxHitpoints,
            [UnitModifier.Permanent(veteran.Id)],
            LeaderAbility.None,
            definitions,
            new GlobalVariables());
        UnitAttackStats torchAttackStats = UnitAttackStatsCalculator.CalculateForUnit(
            definition,
            definition.Attack,
            definition.Level,
            definition.MaxHitpoints,
            [UnitModifier.Permanent(torch.Id), UnitModifier.Permanent(veteran.Id)],
            LeaderAbility.None,
            definitions,
            new GlobalVariables());

        Assert.That(stats, Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 10,
            Regeneration: 5,
            Initiative: 60,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
        Assert.That(torchStats, Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 15,
            Regeneration: 5,
            Initiative: 60,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
        Assert.That(attackStats, Is.EqualTo(new UnitAttackStats(
            Source: UnitAttackSource.Weapon,
            Reach: UnitAttackReach.Any,
            IsInfinite: false,
            InfiniteChancePercent: 0,
            Accuracy: 100,
            AccuracyReductionPerTarget: 0,
            Damage: 60,
            MaxDamage: 300,
            Heal: 0,
            DrainPercent: 20,
            IncreaseDamagePercent: 0,
            ReduceDamagePercent: 0,
            ReduceInitiativePercent: 0,
            CriticalHitDamagePercent: 0,
            CriticalHitAccuracy: 0,
            CriticalHitDamage: 0,
            DamageRatio: new UnitAttackDamageRatio.Additional(100),
            DamageShare: 1.0,
            WardModifierIds: [])));
        Assert.That(torchAttackStats, Is.EqualTo(new UnitAttackStats(
            Source: UnitAttackSource.Fire,
            Reach: UnitAttackReach.Adjacent,
            IsInfinite: false,
            InfiniteChancePercent: 0,
            Accuracy: 100,
            AccuracyReductionPerTarget: 0,
            Damage: 80,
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
    public void SecondaryAttackConditionModifierTest()
    {
        UnitAttackDefinition poison = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("poison"), initiative: 50, damage: 10, accuracy: 60, reach: UnitAttackReach.Any) with
        {
            Type = UnitAttackType.Poison
        };
        UnitAttackDefinition frostbite = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("frostbite"), initiative: 50, damage: 15, accuracy: 70, reach: UnitAttackReach.Any) with
        {
            Type = UnitAttackType.Frostbite
        };
        UnitDefinition definition = BaseUnit();

        UnitModifierDefinition chill = TestHelpers.SimpleModifier("chill") with
        {
            ConditionalEffects =
            [
                new UnitModifierConditionalEffects(
                    [],
                    TestHelpers.SimpleModifierEffects() with { AttackId = frostbite.Id },
                    IsSecondaryAttack: true,
                    IsWoundScaled: false)
            ]
        };

        UnitModifierDefinition veteran = TestHelpers.SimpleModifier("veteran") with
        {
            ConditionalEffects =
            [
                new UnitModifierConditionalEffects(
                    [new UnitModifierCondition.NoSecondaryAttack()],
                    TestHelpers.SimpleModifierEffects() with { AttackId = poison.Id },
                    IsSecondaryAttack: true,
                    IsWoundScaled: false),
                new UnitModifierConditionalEffects(
                    [new UnitModifierCondition.NoSecondaryAttack()],
                    TestHelpers.SimpleModifierEffects() with { Armor = new UnitStatModifier(5, 0, 0) },
                    IsSecondaryAttack: false,
                    IsWoundScaled: false),
                new UnitModifierConditionalEffects(
                    [new UnitModifierCondition.SecondaryAttackClass(UnitAttackType.Frostbite)],
                    TestHelpers.SimpleModifierEffects() with { Initiative = new UnitStatModifier(10, 0, 0) },
                    IsSecondaryAttack: false,
                    IsWoundScaled: false),
                new UnitModifierConditionalEffects(
                    [new UnitModifierCondition.SecondaryAttackClass(UnitAttackType.Poison)],
                    TestHelpers.SimpleModifierEffects() with { Initiative = new UnitStatModifier(100, 0, 0) },
                    IsSecondaryAttack: false,
                    IsWoundScaled: false)
            ]
        };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(definition)
            .AddAttack(poison)
            .AddAttack(frostbite)
            .AddUnitModifier(chill)
            .AddUnitModifier(veteran)
            .Build();

        UnitAttacks attacks = UnitStatsCalculator.GetAttacks(definition, definition.Level, definition.MaxHitpoints, [UnitModifier.Permanent(veteran.Id)], definitions, new GlobalVariables());
        UnitAttacks chillAttacks = UnitStatsCalculator.GetAttacks(definition, definition.Level, definition.MaxHitpoints, [UnitModifier.Permanent(chill.Id), UnitModifier.Permanent(veteran.Id)], definitions, new GlobalVariables());
        UnitStats stats = UnitStatsCalculator.GetStats(definition, definition.Level, definition.MaxHitpoints, [UnitModifier.Permanent(veteran.Id)], definitions, new GlobalVariables());
        UnitStats chillStats = UnitStatsCalculator.GetStats(definition, definition.Level, definition.MaxHitpoints, [UnitModifier.Permanent(chill.Id), UnitModifier.Permanent(veteran.Id)], definitions, new GlobalVariables());

        Assert.That(attacks, Is.EqualTo(new UnitAttacks(definition.Attack, poison)));
        Assert.That(chillAttacks, Is.EqualTo(new UnitAttacks(definition.Attack, frostbite)));
        Assert.That(stats, Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 15,
            Regeneration: 5,
            Initiative: 50,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
        Assert.That(chillStats, Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 10,
            Regeneration: 5,
            Initiative: 60,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
    }

    [Test]
    public void SecondaryAttackRemovalTest()
    {
        UnitAttackDefinition poison = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("poison"), initiative: 50, damage: 10, accuracy: 60, reach: UnitAttackReach.Any) with
        {
            Type = UnitAttackType.Poison
        };
        UnitAttackDefinition frostbite = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("frostbite"), initiative: 50, damage: 15, accuracy: 70, reach: UnitAttackReach.Any) with
        {
            Type = UnitAttackType.Frostbite
        };
        UnitDefinition definition = BaseUnit() with { SecondaryAttack = poison };

        UnitModifierDefinition weary = TestHelpers.SimpleModifier("weary") with
        {
            ConditionalEffects =
            [
                new UnitModifierConditionalEffects(
                    [new UnitModifierCondition.Hitpoints(UnitModifierCondition.ComparisonType.Less, 50)],
                    TestHelpers.SimpleModifierEffects() with { RemoveSecondaryAttack = true },
                    IsSecondaryAttack: true,
                    IsWoundScaled: false)
            ]
        };

        UnitModifierDefinition chill = TestHelpers.SimpleModifier("chill") with
        {
            ConditionalEffects =
            [
                new UnitModifierConditionalEffects(
                    [],
                    TestHelpers.SimpleModifierEffects() with { AttackId = frostbite.Id },
                    IsSecondaryAttack: true,
                    IsWoundScaled: false)
            ]
        };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(definition)
            .AddAttack(poison)
            .AddAttack(frostbite)
            .AddUnitModifier(weary)
            .AddUnitModifier(chill)
            .Build();

        UnitAttacks attacks = UnitStatsCalculator.GetAttacks(definition, definition.Level, 100, [UnitModifier.Permanent(weary.Id)], definitions, new GlobalVariables());
        UnitAttacks woundedAttacks = UnitStatsCalculator.GetAttacks(definition, definition.Level, 40, [UnitModifier.Permanent(weary.Id)], definitions, new GlobalVariables());
        UnitAttacks givenThenRemovedAttacks = UnitStatsCalculator.GetAttacks(definition, definition.Level, 40, [UnitModifier.Permanent(chill.Id), UnitModifier.Permanent(weary.Id)], definitions, new GlobalVariables());
        UnitAttacks removedThenGivenAttacks = UnitStatsCalculator.GetAttacks(definition, definition.Level, 40, [UnitModifier.Permanent(weary.Id), UnitModifier.Permanent(chill.Id)], definitions, new GlobalVariables());

        Assert.That(attacks, Is.EqualTo(new UnitAttacks(definition.Attack, poison)));
        Assert.That(woundedAttacks, Is.EqualTo(new UnitAttacks(definition.Attack, null)));
        Assert.That(givenThenRemovedAttacks, Is.EqualTo(new UnitAttacks(definition.Attack, null)));
        Assert.That(removedThenGivenAttacks, Is.EqualTo(new UnitAttacks(definition.Attack, frostbite)));
    }

    [Test]
    public void AttackLevelModifierTest()
    {
        UnitAttackDefinition boost = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("boost"), initiative: 50, damage: 0, accuracy: 100, reach: UnitAttackReach.Any) with
        {
            Type = UnitAttackType.IncreaseDamage,
            Level = 3
        };
        UnitAttackDefinition curse = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("curse"), initiative: 50, damage: 0, accuracy: 100, reach: UnitAttackReach.Any) with
        {
            Type = UnitAttackType.ReduceDamage,
            Level = 1
        };
        UnitDefinition definition = BaseUnit() with
        {
            Attack = boost,
            SecondaryAttack = curse
        };

        UnitModifierDefinition raise = TestHelpers.SimpleModifier("raise") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { AttackLevelBonus = 1 }
        };
        UnitModifierDefinition lower = TestHelpers.SimpleModifier("lower") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { AttackLevelBonus = -1 }
        };
        UnitModifierDefinition raiseSecondary = TestHelpers.SimpleModifier("raiseSecondary") with
        {
            ConditionalEffects =
            [
                new UnitModifierConditionalEffects(
                    [],
                    TestHelpers.SimpleModifierEffects() with { AttackLevelBonus = 1 },
                    IsSecondaryAttack: true,
                    IsWoundScaled: false)
            ]
        };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(definition)
            .AddAttack(boost)
            .AddAttack(curse)
            .AddUnitModifier(raise)
            .AddUnitModifier(lower)
            .AddUnitModifier(raiseSecondary)
            .Build();

        UnitAttackStats raisedStats = UnitAttackStatsCalculator.CalculateForUnit(
            definition,
            boost,
            definition.Level,
            definition.MaxHitpoints,
            [UnitModifier.Permanent(raise.Id), UnitModifier.Permanent(raise.Id)],
            LeaderAbility.None,
            definitions,
            new GlobalVariables());
        UnitAttackStats loweredStats = UnitAttackStatsCalculator.CalculateForUnit(
            definition,
            boost,
            definition.Level,
            definition.MaxHitpoints,
            [UnitModifier.Permanent(lower.Id)],
            LeaderAbility.None,
            definitions,
            new GlobalVariables());
        UnitAttackStats unchangedStats = UnitAttackStatsCalculator.CalculateForUnit(
            definition,
            boost,
            definition.Level,
            definition.MaxHitpoints,
            [UnitModifier.Permanent(raiseSecondary.Id)],
            LeaderAbility.None,
            definitions,
            new GlobalVariables());
        UnitAttackStats secondaryStats = UnitAttackStatsCalculator.CalculateForUnitSecondaryAttack(
            definition,
            curse,
            definition.Level,
            definition.MaxHitpoints,
            [UnitModifier.Permanent(raiseSecondary.Id)],
            LeaderAbility.None,
            definitions,
            new GlobalVariables());
        UnitAttackStats loweredSecondaryStats = UnitAttackStatsCalculator.CalculateForUnitSecondaryAttack(
            definition,
            curse,
            definition.Level,
            definition.MaxHitpoints,
            [UnitModifier.Permanent(lower.Id)],
            LeaderAbility.None,
            definitions,
            new GlobalVariables());

        Assert.That(raisedStats, Is.EqualTo(new UnitAttackStats(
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
            IncreaseDamagePercent: 100,
            ReduceDamagePercent: 0,
            ReduceInitiativePercent: 0,
            CriticalHitDamagePercent: 0,
            CriticalHitAccuracy: 0,
            CriticalHitDamage: 0,
            DamageRatio: new UnitAttackDamageRatio.Additional(100),
            DamageShare: 1.0,
            WardModifierIds: [])));
        Assert.That(loweredStats, Is.EqualTo(new UnitAttackStats(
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
            IncreaseDamagePercent: 50,
            ReduceDamagePercent: 0,
            ReduceInitiativePercent: 0,
            CriticalHitDamagePercent: 0,
            CriticalHitAccuracy: 0,
            CriticalHitDamage: 0,
            DamageRatio: new UnitAttackDamageRatio.Additional(100),
            DamageShare: 1.0,
            WardModifierIds: [])));
        Assert.That(unchangedStats, Is.EqualTo(new UnitAttackStats(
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
        Assert.That(secondaryStats, Is.EqualTo(new UnitAttackStats(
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
            IncreaseDamagePercent: 0,
            ReduceDamagePercent: 33,
            ReduceInitiativePercent: 0,
            CriticalHitDamagePercent: 0,
            CriticalHitAccuracy: 0,
            CriticalHitDamage: 0,
            DamageRatio: new UnitAttackDamageRatio.Additional(100),
            DamageShare: 1.0,
            WardModifierIds: [])));
        Assert.That(loweredSecondaryStats, Is.EqualTo(new UnitAttackStats(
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
            IncreaseDamagePercent: 0,
            ReduceDamagePercent: 50,
            ReduceInitiativePercent: 0,
            CriticalHitDamagePercent: 0,
            CriticalHitAccuracy: 0,
            CriticalHitDamage: 0,
            DamageRatio: new UnitAttackDamageRatio.Additional(100),
            DamageShare: 1.0,
            WardModifierIds: [])));
    }

    [Test]
    public void BoostSpellStrengthTest()
    {
        UnitDefinition definition = BaseUnit();

        UnitModifierDefinition blessing = TestHelpers.SimpleModifier("blessing") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                Armor = new UnitStatModifier(20, 0, 0),
                Initiative = new UnitStatModifier(0, 20, 0)
            }
        };
        UnitModifierDefinition weaker = TestHelpers.SimpleModifier("weaker") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { BoostSpellStrengthPercent = -60 }
        };
        UnitModifierDefinition stronger = TestHelpers.SimpleModifier("stronger") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { BoostSpellStrengthPercent = 30 }
        };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(definition)
            .AddUnitModifier(blessing)
            .AddUnitModifier(weaker)
            .AddUnitModifier(stronger)
            .Build();

        UnitStats stats = UnitStatsCalculator.GetStats(
            definition,
            definition.Level,
            definition.MaxHitpoints,
            [UnitModifier.FromSpell(blessing.Id, 2, null)],
            definitions,
            new GlobalVariables());
        UnitStats weakerStats = UnitStatsCalculator.GetStats(
            definition,
            definition.Level,
            definition.MaxHitpoints,
            [UnitModifier.FromSpell(blessing.Id, 2, null), UnitModifier.Permanent(weaker.Id)],
            definitions,
            new GlobalVariables());
        UnitStats strongerStats = UnitStatsCalculator.GetStats(
            definition,
            definition.Level,
            definition.MaxHitpoints,
            [UnitModifier.FromSpell(blessing.Id, 2, null), UnitModifier.Permanent(stronger.Id)],
            definitions,
            new GlobalVariables());
        UnitStats combinedStats = UnitStatsCalculator.GetStats(
            definition,
            definition.Level,
            definition.MaxHitpoints,
            [UnitModifier.FromSpell(blessing.Id, 2, null), UnitModifier.Permanent(weaker.Id), UnitModifier.Permanent(stronger.Id)],
            definitions,
            new GlobalVariables());

        Assert.That(stats, Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 30,
            Regeneration: 5,
            Initiative: 60,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
        Assert.That(weakerStats, Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 18,
            Regeneration: 5,
            Initiative: 54,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
        Assert.That(strongerStats, Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 36,
            Regeneration: 5,
            Initiative: 63,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
        Assert.That(combinedStats, Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 24,
            Regeneration: 5,
            Initiative: 57,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
    }

    [Test]
    public void BoostSpellStrengthLimitTest()
    {
        UnitDefinition definition = BaseUnit();

        UnitModifierDefinition blessing = TestHelpers.SimpleModifier("blessing") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                Armor = new UnitStatModifier(20, 0, 0),
                Initiative = new UnitStatModifier(0, 20, 0)
            }
        };
        UnitModifierDefinition weaker = TestHelpers.SimpleModifier("weaker") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { BoostSpellStrengthPercent = -60 }
        };
        UnitModifierDefinition stronger = TestHelpers.SimpleModifier("stronger") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { BoostSpellStrengthPercent = 70 }
        };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(definition)
            .AddUnitModifier(blessing)
            .AddUnitModifier(weaker)
            .AddUnitModifier(stronger)
            .Build();

        UnitStats weakestStats = UnitStatsCalculator.GetStats(
            definition,
            definition.Level,
            definition.MaxHitpoints,
            [UnitModifier.FromSpell(blessing.Id, 2, null), UnitModifier.Permanent(weaker.Id), UnitModifier.Permanent(weaker.Id)],
            definitions,
            new GlobalVariables());
        UnitStats strongestStats = UnitStatsCalculator.GetStats(
            definition,
            definition.Level,
            definition.MaxHitpoints,
            [UnitModifier.FromSpell(blessing.Id, 2, null), UnitModifier.Permanent(stronger.Id), UnitModifier.Permanent(stronger.Id)],
            definitions,
            new GlobalVariables());

        Assert.That(weakestStats, Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 10,
            Regeneration: 5,
            Initiative: 50,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
        Assert.That(strongestStats, Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 50,
            Regeneration: 5,
            Initiative: 70,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
    }

    [Test]
    public void BoostSpellStrengthResistanceTest()
    {
        UnitDefinition definition = BaseUnit();

        UnitModifierDefinition blessing = TestHelpers.SimpleModifier("blessing") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                Armor = new UnitStatModifier(20, 0, 0),
                Initiative = new UnitStatModifier(0, 20, 0)
            }
        };
        UnitModifierDefinition weaker = TestHelpers.SimpleModifier("weaker") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { BoostSpellStrengthPercent = -60 }
        };
        UnitModifierDefinition resistance = TestHelpers.SimpleModifier("resistance") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { WeakenSpellResistancePercent = 50 }
        };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(definition)
            .AddUnitModifier(blessing)
            .AddUnitModifier(weaker)
            .AddUnitModifier(resistance)
            .Build();

        UnitStats stats = UnitStatsCalculator.GetStats(
            definition,
            definition.Level,
            definition.MaxHitpoints,
            [UnitModifier.FromSpell(blessing.Id, 2, null), UnitModifier.FromWeakenSpell(weaker.Id, 2, null)],
            definitions,
            new GlobalVariables());
        UnitStats resistantStats = UnitStatsCalculator.GetStats(
            definition,
            definition.Level,
            definition.MaxHitpoints,
            [UnitModifier.FromSpell(blessing.Id, 2, null), UnitModifier.FromWeakenSpell(weaker.Id, 2, null), UnitModifier.Permanent(resistance.Id)],
            definitions,
            new GlobalVariables());
        UnitStats permanentStats = UnitStatsCalculator.GetStats(
            definition,
            definition.Level,
            definition.MaxHitpoints,
            [UnitModifier.FromSpell(blessing.Id, 2, null), UnitModifier.Permanent(weaker.Id), UnitModifier.Permanent(resistance.Id)],
            definitions,
            new GlobalVariables());

        Assert.That(stats, Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 18,
            Regeneration: 5,
            Initiative: 54,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
        Assert.That(resistantStats, Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 24,
            Regeneration: 5,
            Initiative: 57,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
        Assert.That(permanentStats, Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 18,
            Regeneration: 5,
            Initiative: 54,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
    }

    [Test]
    public void BoostSpellStrengthOtherSourcesTest()
    {
        UnitDefinition definition = BaseUnit();

        UnitModifierDefinition blessing = TestHelpers.SimpleModifier("blessing") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                Armor = new UnitStatModifier(20, 0, 0),
                Initiative = new UnitStatModifier(0, 20, 0)
            }
        };
        UnitModifierDefinition weaker = TestHelpers.SimpleModifier("weaker") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { BoostSpellStrengthPercent = -60 }
        };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(definition)
            .AddUnitModifier(blessing)
            .AddUnitModifier(weaker)
            .Build();

        UnitStats unitStats = UnitStatsCalculator.GetStats(
            definition,
            definition.Level,
            definition.MaxHitpoints,
            [UnitModifier.Permanent(blessing.Id), UnitModifier.Permanent(weaker.Id)],
            definitions,
            new GlobalVariables());
        UnitStats equipmentStats = UnitStatsCalculator.GetStats(
            definition,
            definition.Level,
            definition.MaxHitpoints,
            [UnitModifier.FromEquipment(blessing.Id), UnitModifier.Permanent(weaker.Id)],
            definitions,
            new GlobalVariables());
        UnitStats scenarioStats = UnitStatsCalculator.GetStats(
            definition,
            definition.Level,
            definition.MaxHitpoints,
            [UnitModifier.FromScenario(blessing.Id), UnitModifier.Permanent(weaker.Id)],
            definitions,
            new GlobalVariables());
        UnitStats fortificationStats = UnitStatsCalculator.GetStats(
            definition,
            definition.Level,
            definition.MaxHitpoints,
            [UnitModifier.FromFortification(blessing.Id), UnitModifier.Permanent(weaker.Id)],
            definitions,
            new GlobalVariables());
        UnitStats potionStats = UnitStatsCalculator.GetStats(
            definition,
            definition.Level,
            definition.MaxHitpoints,
            [UnitModifier.FromPotion(blessing.Id, 2), UnitModifier.Permanent(weaker.Id)],
            definitions,
            new GlobalVariables());
        UnitStats nativeStats = UnitStatsCalculator.GetStats(
            definition,
            definition.Level,
            definition.MaxHitpoints,
            [UnitModifier.Native(blessing.Id), UnitModifier.Permanent(weaker.Id)],
            definitions,
            new GlobalVariables());
        UnitStats attackStats = UnitStatsCalculator.GetStats(
            definition,
            definition.Level,
            definition.MaxHitpoints,
            [UnitModifier.FromAttack(blessing.Id), UnitModifier.Permanent(weaker.Id)],
            definitions,
            new GlobalVariables());
        UnitStats groupStats = UnitStatsCalculator.GetStats(
            definition,
            definition.Level,
            definition.MaxHitpoints,
            [UnitModifier.FromGroup(blessing.Id), UnitModifier.Permanent(weaker.Id)],
            definitions,
            new GlobalVariables());
        UnitStats worldStats = UnitStatsCalculator.GetStats(
            definition,
            definition.Level,
            definition.MaxHitpoints,
            [UnitModifier.FromWorld(blessing.Id), UnitModifier.Permanent(weaker.Id)],
            definitions,
            new GlobalVariables());
        UnitStats weakenSpellStats = UnitStatsCalculator.GetStats(
            definition,
            definition.Level,
            definition.MaxHitpoints,
            [UnitModifier.FromWeakenSpell(blessing.Id, 2, null), UnitModifier.Permanent(weaker.Id)],
            definitions,
            new GlobalVariables());

        Assert.That(unitStats, Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 30,
            Regeneration: 5,
            Initiative: 60,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
        Assert.That(equipmentStats, Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 30,
            Regeneration: 5,
            Initiative: 60,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
        Assert.That(scenarioStats, Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 30,
            Regeneration: 5,
            Initiative: 60,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
        Assert.That(fortificationStats, Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 30,
            Regeneration: 5,
            Initiative: 60,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
        Assert.That(potionStats, Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 30,
            Regeneration: 5,
            Initiative: 60,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
        Assert.That(nativeStats, Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 30,
            Regeneration: 5,
            Initiative: 60,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
        Assert.That(attackStats, Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 30,
            Regeneration: 5,
            Initiative: 60,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
        Assert.That(groupStats, Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 30,
            Regeneration: 5,
            Initiative: 60,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
        Assert.That(worldStats, Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 30,
            Regeneration: 5,
            Initiative: 60,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
        Assert.That(weakenSpellStats, Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 30,
            Regeneration: 5,
            Initiative: 60,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
    }

    [Test]
    public void BoostSpellStrengthFromPartyTest()
    {
        UnitDefinition definition = BaseUnit();

        UnitModifierDefinition blessing = TestHelpers.SimpleModifier("blessing") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                Armor = new UnitStatModifier(20, 0, 0),
                Initiative = new UnitStatModifier(0, 20, 0)
            }
        };
        UnitModifierDefinition stronger = TestHelpers.SimpleModifier("stronger") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { BoostSpellStrengthPercent = 10 }
        };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(definition)
            .AddUnitModifier(blessing)
            .AddUnitModifier(stronger)
            .Build();

        UnitStats stats = UnitStatsCalculator.GetStats(
            definition,
            definition.Level,
            definition.MaxHitpoints,
            [UnitModifier.FromSpell(blessing.Id, 2, null), UnitModifier.FromGroup(stronger.Id)],
            definitions,
            new GlobalVariables());

        Assert.That(stats, Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 32,
            Regeneration: 5,
            Initiative: 61,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
    }

    [Test]
    public void BoostSpellStrengthAttackTest()
    {
        UnitDefinition definition = BaseUnit();

        UnitModifierDefinition blessing = TestHelpers.SimpleModifier("blessing") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { DrainPercent = 25 },
            ConditionalEffects =
            [
                new UnitModifierConditionalEffects(
                    Conditions: [],
                    TestHelpers.SimpleModifierEffects() with
                    {
                        Damage = new UnitStatModifier(0, 50, 0),
                        CriticalHit = new UnitCriticalHit(null, null),
                        CriticalHitDamagePercent = 20
                    },
                    IsSecondaryAttack: false,
                    IsWoundScaled: false)
            ]
        };
        UnitModifierDefinition weaker = TestHelpers.SimpleModifier("weaker") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { BoostSpellStrengthPercent = -60 }
        };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(definition)
            .AddUnitModifier(blessing)
            .AddUnitModifier(weaker)
            .Build();

        UnitAttackStats attackStats = UnitAttackStatsCalculator.CalculateForUnit(
            definition,
            definition.Attack,
            definition.Level,
            definition.MaxHitpoints,
            [UnitModifier.FromSpell(blessing.Id, 2, null), UnitModifier.Permanent(weaker.Id)],
            LeaderAbility.None,
            definitions,
            new GlobalVariables());
        UnitAttackStats weakestAttackStats = UnitAttackStatsCalculator.CalculateForUnit(
            definition,
            definition.Attack,
            definition.Level,
            definition.MaxHitpoints,
            [UnitModifier.FromSpell(blessing.Id, 2, null), UnitModifier.Permanent(weaker.Id), UnitModifier.Permanent(weaker.Id)],
            LeaderAbility.None,
            definitions,
            new GlobalVariables());

        Assert.That(attackStats, Is.EqualTo(new UnitAttackStats(
            Source: UnitAttackSource.Weapon,
            Reach: UnitAttackReach.Any,
            IsInfinite: false,
            InfiniteChancePercent: 0,
            Accuracy: 100,
            AccuracyReductionPerTarget: 0,
            Damage: 48,
            MaxDamage: 300,
            Heal: 0,
            DrainPercent: 10,
            IncreaseDamagePercent: 0,
            ReduceDamagePercent: 0,
            ReduceInitiativePercent: 0,
            CriticalHitDamagePercent: 13,
            CriticalHitAccuracy: 100,
            CriticalHitDamage: 6,
            DamageRatio: new UnitAttackDamageRatio.Additional(100),
            DamageShare: 1.0,
            WardModifierIds: [])));
        Assert.That(weakestAttackStats, Is.EqualTo(new UnitAttackStats(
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
    public void BoostSpellStrengthWardTest()
    {
        UnitDefinition definition = BaseUnit();

        UnitModifierDefinition blessing = TestHelpers.SimpleModifier("blessing") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                Wards = [new UnitAttackSourceWard(UnitAttackSource.Weapon, UnitWardCategory.Once)]
            }
        };
        UnitModifierDefinition weaker = TestHelpers.SimpleModifier("weaker") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { BoostSpellStrengthPercent = -60 }
        };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(definition)
            .AddUnitModifier(blessing)
            .AddUnitModifier(weaker)
            .Build();

        ImmutableArray<UnitWard> wards = UnitStatsCalculator.GetWards(
            definition,
            definition.Level,
            definition.MaxHitpoints,
            [UnitModifier.FromSpell(blessing.Id, 2, null), UnitModifier.Permanent(weaker.Id)],
            definitions,
            new GlobalVariables());
        ImmutableArray<UnitWard> weakestWards = UnitStatsCalculator.GetWards(
            definition,
            definition.Level,
            definition.MaxHitpoints,
            [UnitModifier.FromSpell(blessing.Id, 2, null), UnitModifier.Permanent(weaker.Id), UnitModifier.Permanent(weaker.Id)],
            definitions,
            new GlobalVariables());

        Assert.That(wards, Is.EqualTo([new UnitAttackSourceWard(UnitAttackSource.Weapon, UnitWardCategory.Once)]));
        Assert.That(weakestWards, Is.Empty);
    }

    [Test]
    public void NoLeaderAbilityConditionTest()
    {
        UnitAttackDefinition attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("attack"), initiative: 50, damage: 40, accuracy: 80, reach: UnitAttackReach.Any);
        UnitAttackDefinition poison = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("poison"), initiative: 50, damage: 10, accuracy: 60, reach: UnitAttackReach.Any) with
        {
            Type = UnitAttackType.Poison
        };
        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(BaseUnit() with { Attack = attack, SecondaryAttack = poison }, movementPoints: 20, leadership: 3) with
        {
            LeaderAbilities = LeaderAbility.JewelryUse
        };
        UnitDefinition orbLeader = leader with { LeaderAbilities = LeaderAbility.OrbUse };
        UnitDefinition skilledLeader = leader with
        {
            LeaderAbilities = LeaderAbility.TalismanUse | LeaderAbility.OrbUse | LeaderAbility.TravelItemUse | LeaderAbility.BannerUse | LeaderAbility.WeaponArmorUse
        };
        UnitModifierDefinition book = TestHelpers.SimpleModifier("book") with
        {
            ConditionalEffects =
            [
                new UnitModifierConditionalEffects(
                    [new UnitModifierCondition.NoLeaderAbility(LeaderAbility.TalismanUse)],
                    TestHelpers.SimpleModifierEffects() with { Hitpoints = new UnitStatModifier(0, 10, 0) },
                    IsSecondaryAttack: false,
                    IsWoundScaled: false),
                new UnitModifierConditionalEffects(
                    [new UnitModifierCondition.NoLeaderAbility(LeaderAbility.OrbUse)],
                    TestHelpers.SimpleModifierEffects() with { Armor = new UnitStatModifier(10, 0, 0) },
                    IsSecondaryAttack: false,
                    IsWoundScaled: false),
                new UnitModifierConditionalEffects(
                    [new UnitModifierCondition.NoLeaderAbility(LeaderAbility.TravelItemUse)],
                    TestHelpers.SimpleModifierEffects() with { MaxMovement = new UnitStatModifier(4, 0, 0) },
                    IsSecondaryAttack: false,
                    IsWoundScaled: false),
                new UnitModifierConditionalEffects(
                    [new UnitModifierCondition.NoLeaderAbility(LeaderAbility.BannerUse)],
                    TestHelpers.SimpleModifierEffects() with { Initiative = new UnitStatModifier(0, 20, 0) },
                    IsSecondaryAttack: false,
                    IsWoundScaled: false),
                new UnitModifierConditionalEffects(
                    [new UnitModifierCondition.NoLeaderAbility(LeaderAbility.WeaponArmorUse)],
                    TestHelpers.SimpleModifierEffects() with { Accuracy = new UnitStatModifier(0, 10, 0) },
                    IsSecondaryAttack: false,
                    IsWoundScaled: false),
                new UnitModifierConditionalEffects(
                    [new UnitModifierCondition.NoLeaderAbility(LeaderAbility.WeaponArmorUse)],
                    TestHelpers.SimpleModifierEffects() with { Accuracy = new UnitStatModifier(0, 10, 0) },
                    IsSecondaryAttack: true,
                    IsWoundScaled: false)
            ]
        };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnitModifier(book)
            .Build();

        UnitStats stats = UnitStatsCalculator.GetStats(leader, leader.Level, leader.MaxHitpoints, [UnitModifier.FromEquipment(book.Id)], definitions, new GlobalVariables());
        UnitStats orbStats = UnitStatsCalculator.GetStats(orbLeader, orbLeader.Level, orbLeader.MaxHitpoints, [UnitModifier.FromEquipment(book.Id)], definitions, new GlobalVariables());
        UnitStats skilledStats = UnitStatsCalculator.GetStats(skilledLeader, skilledLeader.Level, skilledLeader.MaxHitpoints, [UnitModifier.FromEquipment(book.Id)], definitions, new GlobalVariables());
        int movement = UnitStatsCalculator.GetMaxMovementPoints(leader, leader.Level, leader.MaxHitpoints, [UnitModifier.FromEquipment(book.Id)], definitions, new GlobalVariables());
        int orbMovement = UnitStatsCalculator.GetMaxMovementPoints(orbLeader, orbLeader.Level, orbLeader.MaxHitpoints, [UnitModifier.FromEquipment(book.Id)], definitions, new GlobalVariables());
        int skilledMovement = UnitStatsCalculator.GetMaxMovementPoints(skilledLeader, skilledLeader.Level, skilledLeader.MaxHitpoints, [UnitModifier.FromEquipment(book.Id)], definitions, new GlobalVariables());
        UnitAttackStats attackStats = UnitAttackStatsCalculator.CalculateForUnit(
            leader,
            attack,
            leader.Level,
            leader.MaxHitpoints,
            [UnitModifier.FromEquipment(book.Id)],
            leader.LeaderAbilities,
            definitions,
            new GlobalVariables());
        UnitAttackStats secondaryAttackStats = UnitAttackStatsCalculator.CalculateForUnitSecondaryAttack(
            leader,
            poison,
            leader.Level,
            leader.MaxHitpoints,
            [UnitModifier.FromEquipment(book.Id)],
            leader.LeaderAbilities,
            definitions,
            new GlobalVariables());
        UnitAttackStats skilledAttackStats = UnitAttackStatsCalculator.CalculateForUnit(
            skilledLeader,
            attack,
            skilledLeader.Level,
            skilledLeader.MaxHitpoints,
            [UnitModifier.FromEquipment(book.Id)],
            skilledLeader.LeaderAbilities,
            definitions,
            new GlobalVariables());
        UnitAttackStats skilledSecondaryAttackStats = UnitAttackStatsCalculator.CalculateForUnitSecondaryAttack(
            skilledLeader,
            poison,
            skilledLeader.Level,
            skilledLeader.MaxHitpoints,
            [UnitModifier.FromEquipment(book.Id)],
            skilledLeader.LeaderAbilities,
            definitions,
            new GlobalVariables());

        Assert.That(stats, Is.EqualTo(new UnitStats(
            MaxHitpoints: 110,
            Armor: 20,
            Regeneration: 5,
            Initiative: 60,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
        Assert.That(orbStats, Is.EqualTo(new UnitStats(
            MaxHitpoints: 110,
            Armor: 10,
            Regeneration: 5,
            Initiative: 60,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
        Assert.That(skilledStats, Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 10,
            Regeneration: 5,
            Initiative: 50,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
        Assert.That(movement, Is.EqualTo(24));
        Assert.That(orbMovement, Is.EqualTo(24));
        Assert.That(skilledMovement, Is.EqualTo(20));
        Assert.That(attackStats, Is.EqualTo(new UnitAttackStats(
            Source: UnitAttackSource.Weapon,
            Reach: UnitAttackReach.Any,
            IsInfinite: false,
            InfiniteChancePercent: 0,
            Accuracy: 88,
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
        Assert.That(secondaryAttackStats, Is.EqualTo(new UnitAttackStats(
            Source: UnitAttackSource.Weapon,
            Reach: UnitAttackReach.Any,
            IsInfinite: false,
            InfiniteChancePercent: 0,
            Accuracy: 66,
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
        Assert.That(skilledAttackStats, Is.EqualTo(new UnitAttackStats(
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
        Assert.That(skilledSecondaryAttackStats, Is.EqualTo(new UnitAttackStats(
            Source: UnitAttackSource.Weapon,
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
    public void NoLeaderAbilityConditionGrantedAbilityTest()
    {
        UnitDefinition definition = TestHelpers.SimpleLeaderDefinition(BaseUnit(), movementPoints: 20, leadership: 3);
        UnitModifierDefinition book = TestHelpers.SimpleModifier("book") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { LeaderAbilities = LeaderAbility.BannerUse },
            ConditionalEffects =
            [
                new UnitModifierConditionalEffects(
                    [new UnitModifierCondition.NoLeaderAbility(LeaderAbility.OrbUse)],
                    TestHelpers.SimpleModifierEffects() with { Armor = new UnitStatModifier(10, 0, 0) },
                    IsSecondaryAttack: false,
                    IsWoundScaled: false),
                new UnitModifierConditionalEffects(
                    [new UnitModifierCondition.NoLeaderAbility(LeaderAbility.BannerUse)],
                    TestHelpers.SimpleModifierEffects() with { Initiative = new UnitStatModifier(0, 20, 0) },
                    IsSecondaryAttack: false,
                    IsWoundScaled: false)
            ]
        };
        UnitModifierDefinition potion = TestHelpers.SimpleModifier("potion") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { LeaderAbilities = LeaderAbility.OrbUse }
        };
        UnitModifierDefinition rage = TestHelpers.SimpleModifier("rage") with
        {
            ConditionalEffects =
            [
                new UnitModifierConditionalEffects(
                    [new UnitModifierCondition.HitpointsPercent(UnitModifierCondition.ComparisonType.GreaterOrEqual, 50)],
                    TestHelpers.SimpleModifierEffects() with { Initiative = new UnitStatModifier(1, 0, 0) },
                    IsSecondaryAttack: false,
                    IsWoundScaled: false)
            ]
        };
        UnitModifierDefinition guard = TestHelpers.SimpleModifier("guard") with
        {
            ConditionalEffects =
            [
                new UnitModifierConditionalEffects(
                    [new UnitModifierCondition.Armor(UnitModifierCondition.ComparisonType.GreaterOrEqual, 20)],
                    TestHelpers.SimpleModifierEffects() with { Initiative = new UnitStatModifier(2, 0, 0) },
                    IsSecondaryAttack: false,
                    IsWoundScaled: false)
            ]
        };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(definition)
            .AddUnitModifier(book)
            .AddUnitModifier(potion)
            .AddUnitModifier(rage)
            .AddUnitModifier(guard)
            .Build();

        UnitStats stats = UnitStatsCalculator.GetStats(definition, definition.Level, definition.MaxHitpoints, [UnitModifier.FromEquipment(book.Id)], definitions, new GlobalVariables());
        UnitStats potionStats = UnitStatsCalculator.GetStats(definition, definition.Level, definition.MaxHitpoints, [UnitModifier.FromEquipment(book.Id), UnitModifier.Permanent(potion.Id)], definitions, new GlobalVariables());
        UnitStats potionFirstStats = UnitStatsCalculator.GetStats(definition, definition.Level, definition.MaxHitpoints, [UnitModifier.Permanent(potion.Id), UnitModifier.FromEquipment(book.Id)], definitions, new GlobalVariables());
        UnitStats rageStats = UnitStatsCalculator.GetStats(definition, definition.Level, definition.MaxHitpoints, [UnitModifier.FromEquipment(book.Id), UnitModifier.Permanent(rage.Id)], definitions, new GlobalVariables());
        UnitStats ragePotionStats = UnitStatsCalculator.GetStats(definition, definition.Level, definition.MaxHitpoints, [UnitModifier.FromEquipment(book.Id), UnitModifier.Permanent(rage.Id), UnitModifier.Permanent(potion.Id)], definitions, new GlobalVariables());
        UnitStats guardStats = UnitStatsCalculator.GetStats(definition, definition.Level, definition.MaxHitpoints, [UnitModifier.FromEquipment(book.Id), UnitModifier.Permanent(guard.Id)], definitions, new GlobalVariables());
        UnitStats guardPotionStats = UnitStatsCalculator.GetStats(definition, definition.Level, definition.MaxHitpoints, [UnitModifier.FromEquipment(book.Id), UnitModifier.Permanent(guard.Id), UnitModifier.Permanent(potion.Id)], definitions, new GlobalVariables());

        Assert.That(stats, Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 20,
            Regeneration: 5,
            Initiative: 50,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
        Assert.That(potionStats, Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 10,
            Regeneration: 5,
            Initiative: 50,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
        Assert.That(potionFirstStats, Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 10,
            Regeneration: 5,
            Initiative: 50,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
        Assert.That(rageStats, Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 20,
            Regeneration: 5,
            Initiative: 51,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
        Assert.That(ragePotionStats, Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 10,
            Regeneration: 5,
            Initiative: 51,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
        Assert.That(guardStats, Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 20,
            Regeneration: 5,
            Initiative: 52,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
        Assert.That(guardPotionStats, Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 10,
            Regeneration: 5,
            Initiative: 50,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
    }
}
