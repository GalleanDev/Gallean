namespace Gallean.Engine.Tests;

public sealed class BattleEngineWardTests
{
    [Test]
    public void SourceWardTest()
    {
        UnitWard ward = new UnitAttackSourceWard(UnitAttackSource.Fire, UnitWardCategory.Once);
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("attacker", maxHitpoints: 10, initiative: 50, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("fire"), initiative: 50, damage: 5, accuracy: 100, reach: UnitAttackReach.Any) with
            {
                Source = UnitAttackSource.Fire
            }
        };
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 10, initiative: 40, damage: 5) with
        {
            Wards = [ward]
        };

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 10);

        BattleUnit defender = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(defenderDefinition)
            .WithAttacker(attacker, new GridPosition(0, 0))
            .WithDefender(defender, new GridPosition(0, 0))
            .Build();

        engine.CheckCommand(
            new BattleAttackCommand(new BattleUnitId(0), new BattleAttackUnitTarget(new BattleUnitId(1))),
            [
                new BattleUnitAttackEvent(new BattleUnitId(0), new BattleAttackUnitTarget(new BattleUnitId(1)), [new UnitAttackDefinitionId("fire")]),
                new BattleUnitAttackedEvent(new BattleUnitId(0), new BattleUnitId(1), new UnitAttackDefinitionId("fire")),
                new BattleUnitAttackBlockedEvent(new BattleUnitId(0), new BattleUnitId(1), new UnitAttackDefinitionId("fire"), ward),
                new BattleUnitWardConsumedEvent(new BattleUnitId(1), ward),
                new BattleUnitTurnEndingEvent(new BattleUnitId(0)),
                new BattleUnitTurnEndedEvent(new BattleUnitId(0)),
                new BattleUnitTurnStartedEvent(new BattleUnitTurn(new BattleUnitId(1), BattleUnitTurnType.Normal))
            ]);

        UnitGrid<BattleUnit> expectedAttackerGrid = new UnitGrid<BattleUnit>.Builder()
            .Place(attacker, new GridPosition(0, 0), false)
            .Build();

        UnitGrid<BattleUnit> expectedDefenderGrid = new UnitGrid<BattleUnit>.Builder()
            .Place(defender with { ConsumedWards = [ward] }, new GridPosition(0, 0), false)
            .Build();

        Assert.That(engine.State, Is.EqualTo(
            engine.State with
            {
                AttackerGrid = expectedAttackerGrid,
                DefenderGrid = expectedDefenderGrid,
                CurrentUnitTurn = new BattleUnitTurn(new BattleUnitId(1), BattleUnitTurnType.Normal),
                CurrentRound = BattleRound.Normal(1)
            }));
    }

    [Test]
    public void ClassImmunityTest()
    {
        UnitWard ward = new UnitAttackClassWard(UnitAttackType.Poison, UnitWardCategory.Always);
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("attacker", maxHitpoints: 10, initiative: 50, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("poison"), initiative: 50, damage: 5, accuracy: 100, reach: UnitAttackReach.Any) with
            {
                Type = UnitAttackType.Poison,
                Source = UnitAttackSource.Death,
                IsInfinite = false
            }
        };
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 10, initiative: 40, damage: 5) with
        {
            Wards = [ward]
        };

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 10);

        BattleUnit defender = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(defenderDefinition)
            .WithAttacker(attacker, new GridPosition(0, 0))
            .WithDefender(defender, new GridPosition(0, 0))
            .Build();

        engine.CheckCommand(
            new BattleAttackCommand(new BattleUnitId(0), new BattleAttackUnitTarget(new BattleUnitId(1))),
            [
                new BattleUnitAttackEvent(new BattleUnitId(0), new BattleAttackUnitTarget(new BattleUnitId(1)), [new UnitAttackDefinitionId("poison")]),
                new BattleUnitAttackedEvent(new BattleUnitId(0), new BattleUnitId(1), new UnitAttackDefinitionId("poison")),
                new BattleUnitAttackBlockedEvent(new BattleUnitId(0), new BattleUnitId(1), new UnitAttackDefinitionId("poison"), ward),
                new BattleUnitTurnEndingEvent(new BattleUnitId(0)),
                new BattleUnitTurnEndedEvent(new BattleUnitId(0)),
                new BattleUnitTurnStartedEvent(new BattleUnitTurn(new BattleUnitId(1), BattleUnitTurnType.Normal))
            ]);

        UnitGrid<BattleUnit> expectedAttackerGrid = new UnitGrid<BattleUnit>.Builder()
            .Place(attacker, new GridPosition(0, 0), false)
            .Build();

        UnitGrid<BattleUnit> expectedDefenderGrid = new UnitGrid<BattleUnit>.Builder()
            .Place(defender, new GridPosition(0, 0), false)
            .Build();

        Assert.That(engine.State, Is.EqualTo(
            engine.State with
            {
                AttackerGrid = expectedAttackerGrid,
                DefenderGrid = expectedDefenderGrid,
                CurrentUnitTurn = new BattleUnitTurn(new BattleUnitId(1), BattleUnitTurnType.Normal),
                CurrentRound = BattleRound.Normal(1)
            }));
    }

    [Test]
    public void MissTest()
    {
        UnitWard ward = new UnitAttackSourceWard(UnitAttackSource.Fire, UnitWardCategory.Once);
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("attacker", maxHitpoints: 10, initiative: 50, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("fire"), initiative: 50, damage: 5, accuracy: 0, reach: UnitAttackReach.Any) with
            {
                Source = UnitAttackSource.Fire
            }
        };
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 10, initiative: 40, damage: 5) with
        {
            Wards = [ward]
        };

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 10);

        BattleUnit defender = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(defenderDefinition)
            .WithAttacker(attacker, new GridPosition(0, 0))
            .WithDefender(defender, new GridPosition(0, 0))
            .Build();

        engine.CheckCommand(
            new BattleAttackCommand(new BattleUnitId(0), new BattleAttackUnitTarget(new BattleUnitId(1))),
            [
                new BattleUnitAttackEvent(new BattleUnitId(0), new BattleAttackUnitTarget(new BattleUnitId(1)), [new UnitAttackDefinitionId("fire")]),
                new BattleUnitAttackedEvent(new BattleUnitId(0), new BattleUnitId(1), new UnitAttackDefinitionId("fire")),
                new BattleUnitAttackMissedEvent(new BattleUnitId(0), new BattleUnitId(1), new UnitAttackDefinitionId("fire")),
                new BattleUnitTurnEndingEvent(new BattleUnitId(0)),
                new BattleUnitTurnEndedEvent(new BattleUnitId(0)),
                new BattleUnitTurnStartedEvent(new BattleUnitTurn(new BattleUnitId(1), BattleUnitTurnType.Normal))
            ]);

        UnitGrid<BattleUnit> expectedAttackerGrid = new UnitGrid<BattleUnit>.Builder()
            .Place(attacker, new GridPosition(0, 0), false)
            .Build();

        UnitGrid<BattleUnit> expectedDefenderGrid = new UnitGrid<BattleUnit>.Builder()
            .Place(defender, new GridPosition(0, 0), false)
            .Build();

        Assert.That(engine.State, Is.EqualTo(
            engine.State with
            {
                AttackerGrid = expectedAttackerGrid,
                DefenderGrid = expectedDefenderGrid,
                CurrentUnitTurn = new BattleUnitTurn(new BattleUnitId(1), BattleUnitTurnType.Normal),
                CurrentRound = BattleRound.Normal(1)
            }));
    }

    [Test]
    public void ModifierWardTest()
    {
        UnitModifierDefinition modifier = TestHelpers.SimpleModifier("modifier") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                Wards = [new UnitAttackSourceWard(UnitAttackSource.Fire, UnitWardCategory.Once)]
            }
        };
        UnitWard ward = modifier.Effects.Wards[0];
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("attacker", maxHitpoints: 10, initiative: 50, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("fire"), initiative: 50, damage: 5, accuracy: 100, reach: UnitAttackReach.Any) with
            {
                Source = UnitAttackSource.Fire
            }
        };
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 10, initiative: 40, damage: 5);

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 10);

        BattleUnit defender = new(
            Id: new BattleUnitId(1),
            WorldUnitId: null,
            DefinitionId: defenderDefinition.Id,
            Side: BattleSide.Defender,
            Hitpoints: 10,
            Experience: 0,
            ExperienceGained: 0,
            Level: 1,
            Modifiers: [UnitModifier.Permanent(modifier.Id)],
            StatusEffects: [],
            SummonerId: null,
            EquipmentAttackIds: [],
            Name: null,
            IsTypeLocked: false);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(defenderDefinition)
            .WithDefinition(modifier)
            .WithAttacker(attacker, new GridPosition(0, 0))
            .WithDefender(defender, new GridPosition(0, 0))
            .Build();

        engine.CheckCommand(
            new BattleAttackCommand(new BattleUnitId(0), new BattleAttackUnitTarget(new BattleUnitId(1))),
            [
                new BattleUnitAttackEvent(new BattleUnitId(0), new BattleAttackUnitTarget(new BattleUnitId(1)), [new UnitAttackDefinitionId("fire")]),
                new BattleUnitAttackedEvent(new BattleUnitId(0), new BattleUnitId(1), new UnitAttackDefinitionId("fire")),
                new BattleUnitAttackBlockedEvent(new BattleUnitId(0), new BattleUnitId(1), new UnitAttackDefinitionId("fire"), ward),
                new BattleUnitWardConsumedEvent(new BattleUnitId(1), ward),
                new BattleUnitTurnEndingEvent(new BattleUnitId(0)),
                new BattleUnitTurnEndedEvent(new BattleUnitId(0)),
                new BattleUnitTurnStartedEvent(new BattleUnitTurn(new BattleUnitId(1), BattleUnitTurnType.Normal))
            ]);

        UnitGrid<BattleUnit> expectedDefenderGrid = new UnitGrid<BattleUnit>.Builder()
            .Place(defender with { ConsumedWards = [ward] }, new GridPosition(0, 0), false)
            .Build();

        UnitGrid<BattleUnit> expectedAttackerGrid = new UnitGrid<BattleUnit>.Builder()
            .Place(attacker, new GridPosition(0, 0), false)
            .Build();

        Assert.That(engine.State, Is.EqualTo(
            engine.State with
            {
                AttackerGrid = expectedAttackerGrid,
                DefenderGrid = expectedDefenderGrid,
                CurrentUnitTurn = new BattleUnitTurn(new BattleUnitId(1), BattleUnitTurnType.Normal),
                CurrentRound = BattleRound.Normal(1)
            }));
    }

    [Test]
    public void ConditionalWardTest()
    {
        UnitWard ward = new UnitAttackSourceWard(UnitAttackSource.Fire, UnitWardCategory.Once);
        UnitModifierDefinition modifier = TestHelpers.SimpleModifier("modifier") with
        {
            ConditionalEffects =
            [
                new UnitModifierConditionalEffects(
                    [new UnitModifierCondition.HitpointsPercent(UnitModifierCondition.ComparisonType.Less, 50)],
                    TestHelpers.SimpleModifierEffects() with { Wards = [ward] },
                    IsSecondaryAttack: false,
                    IsWoundScaled: false)
            ]
        };
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("attacker", maxHitpoints: 100, initiative: 50, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("fire"), initiative: 50, damage: 5, accuracy: 100, reach: UnitAttackReach.Any) with
            {
                Source = UnitAttackSource.Fire
            }
        };
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 100, initiative: 40, damage: 5);

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 100);

        BattleUnit defender = new(
            Id: new BattleUnitId(1),
            WorldUnitId: null,
            DefinitionId: defenderDefinition.Id,
            Side: BattleSide.Defender,
            Hitpoints: 40,
            Experience: 0,
            ExperienceGained: 0,
            Level: 1,
            Modifiers: [UnitModifier.Permanent(modifier.Id)],
            StatusEffects: [],
            SummonerId: null,
            EquipmentAttackIds: [],
            Name: null,
            IsTypeLocked: false);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(defenderDefinition)
            .WithDefinition(modifier)
            .WithAttacker(attacker, new GridPosition(0, 0))
            .WithDefender(defender, new GridPosition(0, 0))
            .Build();

        engine.CheckCommand(
            new BattleAttackCommand(new BattleUnitId(0), new BattleAttackUnitTarget(new BattleUnitId(1))),
            [
                new BattleUnitAttackEvent(new BattleUnitId(0), new BattleAttackUnitTarget(new BattleUnitId(1)), [new UnitAttackDefinitionId("fire")]),
                new BattleUnitAttackedEvent(new BattleUnitId(0), new BattleUnitId(1), new UnitAttackDefinitionId("fire")),
                new BattleUnitAttackBlockedEvent(new BattleUnitId(0), new BattleUnitId(1), new UnitAttackDefinitionId("fire"), ward),
                new BattleUnitWardConsumedEvent(new BattleUnitId(1), ward),
                new BattleUnitTurnEndingEvent(new BattleUnitId(0)),
                new BattleUnitTurnEndedEvent(new BattleUnitId(0)),
                new BattleUnitTurnStartedEvent(new BattleUnitTurn(new BattleUnitId(1), BattleUnitTurnType.Normal))
            ]);

        UnitGrid<BattleUnit> expectedDefenderGrid = new UnitGrid<BattleUnit>.Builder()
            .Place(defender with { ConsumedWards = [ward] }, new GridPosition(0, 0), false)
            .Build();

        UnitGrid<BattleUnit> expectedAttackerGrid = new UnitGrid<BattleUnit>.Builder()
            .Place(attacker, new GridPosition(0, 0), false)
            .Build();

        Assert.That(engine.State, Is.EqualTo(
            engine.State with
            {
                AttackerGrid = expectedAttackerGrid,
                DefenderGrid = expectedDefenderGrid,
                CurrentUnitTurn = new BattleUnitTurn(new BattleUnitId(1), BattleUnitTurnType.Normal),
                CurrentRound = BattleRound.Normal(1)
            }));
    }

    [Test]
    public void UnmetConditionalWardTest()
    {
        UnitWard ward = new UnitAttackSourceWard(UnitAttackSource.Fire, UnitWardCategory.Once);
        UnitModifierDefinition modifier = TestHelpers.SimpleModifier("modifier") with
        {
            ConditionalEffects =
            [
                new UnitModifierConditionalEffects(
                    [new UnitModifierCondition.HitpointsPercent(UnitModifierCondition.ComparisonType.Less, 50)],
                    TestHelpers.SimpleModifierEffects() with { Wards = [ward] },
                    IsSecondaryAttack: false,
                    IsWoundScaled: false)
            ]
        };
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("attacker", maxHitpoints: 100, initiative: 50, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("fire"), initiative: 50, damage: 5, accuracy: 100, reach: UnitAttackReach.Any) with
            {
                Source = UnitAttackSource.Fire
            }
        };
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 100, initiative: 40, damage: 5);

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 100);

        BattleUnit defender = new(
            Id: new BattleUnitId(1),
            WorldUnitId: null,
            DefinitionId: defenderDefinition.Id,
            Side: BattleSide.Defender,
            Hitpoints: 60,
            Experience: 0,
            ExperienceGained: 0,
            Level: 1,
            Modifiers: [UnitModifier.Permanent(modifier.Id)],
            StatusEffects: [],
            SummonerId: null,
            EquipmentAttackIds: [],
            Name: null,
            IsTypeLocked: false);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(defenderDefinition)
            .WithDefinition(modifier)
            .WithAttacker(attacker, new GridPosition(0, 0))
            .WithDefender(defender, new GridPosition(0, 0))
            .Build();

        engine.CheckCommand(
            new BattleAttackCommand(new BattleUnitId(0), new BattleAttackUnitTarget(new BattleUnitId(1))),
            [
                new BattleUnitAttackEvent(new BattleUnitId(0), new BattleAttackUnitTarget(new BattleUnitId(1)), [new UnitAttackDefinitionId("fire")]),
                new BattleUnitAttackedEvent(new BattleUnitId(0), new BattleUnitId(1), new UnitAttackDefinitionId("fire")),
                new BattleUnitAttackHitEvent(new BattleUnitId(0), new BattleUnitId(1), new UnitAttackDefinitionId("fire"), 5, 0),
                new BattleUnitTurnEndingEvent(new BattleUnitId(0)),
                new BattleUnitTurnEndedEvent(new BattleUnitId(0)),
                new BattleUnitTurnStartedEvent(new BattleUnitTurn(new BattleUnitId(1), BattleUnitTurnType.Normal))
            ]);

        UnitGrid<BattleUnit> expectedDefenderGrid = new UnitGrid<BattleUnit>.Builder()
            .Place(defender with { Hitpoints = 55 }, new GridPosition(0, 0), false)
            .Build();

        UnitGrid<BattleUnit> expectedAttackerGrid = new UnitGrid<BattleUnit>.Builder()
            .Place(attacker, new GridPosition(0, 0), false)
            .Build();

        Assert.That(engine.State, Is.EqualTo(
            engine.State with
            {
                AttackerGrid = expectedAttackerGrid,
                DefenderGrid = expectedDefenderGrid,
                CurrentUnitTurn = new BattleUnitTurn(new BattleUnitId(1), BattleUnitTurnType.Normal),
                CurrentRound = BattleRound.Normal(1)
            }));
    }

    [Test]
    public void ConsumedConditionalWardTest()
    {
        UnitWard ward = new UnitAttackSourceWard(UnitAttackSource.Fire, UnitWardCategory.Once);
        UnitModifierDefinition modifier = TestHelpers.SimpleModifier("modifier") with
        {
            ConditionalEffects =
            [
                new UnitModifierConditionalEffects(
                    [new UnitModifierCondition.HitpointsPercent(UnitModifierCondition.ComparisonType.Less, 50)],
                    TestHelpers.SimpleModifierEffects() with { Wards = [ward] },
                    IsSecondaryAttack: false,
                    IsWoundScaled: false)
            ]
        };
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("attacker", maxHitpoints: 100, initiative: 50, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("fire"), initiative: 50, damage: 5, accuracy: 100, reach: UnitAttackReach.Any) with
            {
                Source = UnitAttackSource.Fire
            }
        };
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 100, initiative: 40, damage: 5);

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 100);

        BattleUnit defender = new(
            Id: new BattleUnitId(1),
            WorldUnitId: null,
            DefinitionId: defenderDefinition.Id,
            Side: BattleSide.Defender,
            Hitpoints: 40,
            Experience: 0,
            ExperienceGained: 0,
            Level: 1,
            Modifiers: [UnitModifier.Permanent(modifier.Id)],
            StatusEffects: [],
            SummonerId: null,
            EquipmentAttackIds: [],
            Name: null,
            IsTypeLocked: false)
        {
            ConsumedWards = [ward]
        };

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(defenderDefinition)
            .WithDefinition(modifier)
            .WithAttacker(attacker, new GridPosition(0, 0))
            .WithDefender(defender, new GridPosition(0, 0))
            .Build();

        engine.CheckCommand(
            new BattleAttackCommand(new BattleUnitId(0), new BattleAttackUnitTarget(new BattleUnitId(1))),
            [
                new BattleUnitAttackEvent(new BattleUnitId(0), new BattleAttackUnitTarget(new BattleUnitId(1)), [new UnitAttackDefinitionId("fire")]),
                new BattleUnitAttackedEvent(new BattleUnitId(0), new BattleUnitId(1), new UnitAttackDefinitionId("fire")),
                new BattleUnitAttackHitEvent(new BattleUnitId(0), new BattleUnitId(1), new UnitAttackDefinitionId("fire"), 5, 0),
                new BattleUnitTurnEndingEvent(new BattleUnitId(0)),
                new BattleUnitTurnEndedEvent(new BattleUnitId(0)),
                new BattleUnitTurnStartedEvent(new BattleUnitTurn(new BattleUnitId(1), BattleUnitTurnType.Normal))
            ]);

        UnitGrid<BattleUnit> expectedDefenderGrid = new UnitGrid<BattleUnit>.Builder()
            .Place(defender with { Hitpoints = 35 }, new GridPosition(0, 0), false)
            .Build();

        UnitGrid<BattleUnit> expectedAttackerGrid = new UnitGrid<BattleUnit>.Builder()
            .Place(attacker, new GridPosition(0, 0), false)
            .Build();

        Assert.That(engine.State, Is.EqualTo(
            engine.State with
            {
                AttackerGrid = expectedAttackerGrid,
                DefenderGrid = expectedDefenderGrid,
                CurrentUnitTurn = new BattleUnitTurn(new BattleUnitId(1), BattleUnitTurnType.Normal),
                CurrentRound = BattleRound.Normal(1)
            }));
    }

    [Test]
    public void AttackSourceModifierTest()
    {
        UnitWard ward = new UnitAttackSourceWard(UnitAttackSource.Fire, UnitWardCategory.Once);
        UnitModifierDefinition modifier = TestHelpers.SimpleModifier("fire") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { AttackSource = UnitAttackSource.Fire }
        };
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("attacker", maxHitpoints: 10, initiative: 50, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("sword"), initiative: 50, damage: 5, accuracy: 100, reach: UnitAttackReach.Any)
        };
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 10, initiative: 40, damage: 5) with
        {
            Wards = [ward]
        };

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 10) with
        {
            Modifiers = [UnitModifier.Permanent(modifier.Id)]
        };

        BattleUnit defender = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(defenderDefinition)
            .WithDefinition(modifier)
            .WithAttacker(attacker, new GridPosition(0, 0))
            .WithDefender(defender, new GridPosition(0, 0))
            .Build();

        engine.CheckCommand(
            new BattleAttackCommand(new BattleUnitId(0), new BattleAttackUnitTarget(new BattleUnitId(1))),
            [
                new BattleUnitAttackEvent(new BattleUnitId(0), new BattleAttackUnitTarget(new BattleUnitId(1)), [new UnitAttackDefinitionId("sword")]),
                new BattleUnitAttackedEvent(new BattleUnitId(0), new BattleUnitId(1), new UnitAttackDefinitionId("sword")),
                new BattleUnitAttackBlockedEvent(new BattleUnitId(0), new BattleUnitId(1), new UnitAttackDefinitionId("sword"), ward),
                new BattleUnitWardConsumedEvent(new BattleUnitId(1), ward),
                new BattleUnitTurnEndingEvent(new BattleUnitId(0)),
                new BattleUnitTurnEndedEvent(new BattleUnitId(0)),
                new BattleUnitTurnStartedEvent(new BattleUnitTurn(new BattleUnitId(1), BattleUnitTurnType.Normal))
            ]);

        UnitGrid<BattleUnit> expectedAttackerGrid = new UnitGrid<BattleUnit>.Builder()
            .Place(attacker, new GridPosition(0, 0), false)
            .Build();

        UnitGrid<BattleUnit> expectedDefenderGrid = new UnitGrid<BattleUnit>.Builder()
            .Place(defender with { ConsumedWards = [ward] }, new GridPosition(0, 0), false)
            .Build();

        Assert.That(engine.State, Is.EqualTo(
            engine.State with
            {
                AttackerGrid = expectedAttackerGrid,
                DefenderGrid = expectedDefenderGrid,
                CurrentUnitTurn = new BattleUnitTurn(new BattleUnitId(1), BattleUnitTurnType.Normal),
                CurrentRound = BattleRound.Normal(1)
            }));
    }

    [Test]
    public void DowngradedWardTest()
    {
        UnitModifierDefinition downgrade = TestHelpers.SimpleModifier("downgrade") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { DowngradedWardSources = [UnitAttackSource.Fire] }
        };
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("attacker", maxHitpoints: 10, initiative: 50, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("fire"), initiative: 50, damage: 5, accuracy: 100, reach: UnitAttackReach.Any) with
            {
                Source = UnitAttackSource.Fire
            }
        };
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 10, initiative: 40, damage: 5) with
        {
            Wards = [new UnitAttackSourceWard(UnitAttackSource.Fire, UnitWardCategory.Once)]
        };

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 10);

        BattleUnit defender = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10) with
        {
            Modifiers = [UnitModifier.FromWeakenSpell(downgrade.Id, 1, casterId: null)]
        };

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(defenderDefinition)
            .WithDefinition(downgrade)
            .WithAttacker(attacker, new GridPosition(0, 0))
            .WithDefender(defender, new GridPosition(0, 0))
            .Build();

        engine.CheckCommand(
            new BattleAttackCommand(new BattleUnitId(0), new BattleAttackUnitTarget(new BattleUnitId(1))),
            [
                new BattleUnitAttackEvent(new BattleUnitId(0), new BattleAttackUnitTarget(new BattleUnitId(1)), [new UnitAttackDefinitionId("fire")]),
                new BattleUnitAttackedEvent(new BattleUnitId(0), new BattleUnitId(1), new UnitAttackDefinitionId("fire")),
                new BattleUnitAttackHitEvent(new BattleUnitId(0), new BattleUnitId(1), new UnitAttackDefinitionId("fire"), 5, 0),
                new BattleUnitTurnEndingEvent(new BattleUnitId(0)),
                new BattleUnitTurnEndedEvent(new BattleUnitId(0)),
                new BattleUnitTurnStartedEvent(new BattleUnitTurn(new BattleUnitId(1), BattleUnitTurnType.Normal))
            ]);

        UnitGrid<BattleUnit> expectedAttackerGrid = new UnitGrid<BattleUnit>.Builder()
            .Place(attacker, new GridPosition(0, 0), false)
            .Build();

        UnitGrid<BattleUnit> expectedDefenderGrid = new UnitGrid<BattleUnit>.Builder()
            .Place(defender with { Hitpoints = 5 }, new GridPosition(0, 0), false)
            .Build();

        Assert.That(engine.State, Is.EqualTo(
            engine.State with
            {
                AttackerGrid = expectedAttackerGrid,
                DefenderGrid = expectedDefenderGrid,
                CurrentUnitTurn = new BattleUnitTurn(new BattleUnitId(1), BattleUnitTurnType.Normal),
                CurrentRound = BattleRound.Normal(1)
            }));
    }

    [Test]
    public void DowngradedImmunityTest()
    {
        UnitWard ward = new UnitAttackSourceWard(UnitAttackSource.Fire, UnitWardCategory.Once);
        UnitModifierDefinition downgrade = TestHelpers.SimpleModifier("downgrade") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { DowngradedWardSources = [UnitAttackSource.Fire] }
        };
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("attacker", maxHitpoints: 10, initiative: 50, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("fire"), initiative: 50, damage: 5, accuracy: 100, reach: UnitAttackReach.Any) with
            {
                Source = UnitAttackSource.Fire
            }
        };
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 10, initiative: 40, damage: 5) with
        {
            Wards = [new UnitAttackSourceWard(UnitAttackSource.Fire, UnitWardCategory.Always)]
        };

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 10);

        BattleUnit defender = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10) with
        {
            Modifiers = [UnitModifier.FromWeakenSpell(downgrade.Id, 1, casterId: null)]
        };

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(defenderDefinition)
            .WithDefinition(downgrade)
            .WithAttacker(attacker, new GridPosition(0, 0))
            .WithDefender(defender, new GridPosition(0, 0))
            .Build();

        engine.CheckCommand(
            new BattleAttackCommand(new BattleUnitId(0), new BattleAttackUnitTarget(new BattleUnitId(1))),
            [
                new BattleUnitAttackEvent(new BattleUnitId(0), new BattleAttackUnitTarget(new BattleUnitId(1)), [new UnitAttackDefinitionId("fire")]),
                new BattleUnitAttackedEvent(new BattleUnitId(0), new BattleUnitId(1), new UnitAttackDefinitionId("fire")),
                new BattleUnitAttackBlockedEvent(new BattleUnitId(0), new BattleUnitId(1), new UnitAttackDefinitionId("fire"), ward),
                new BattleUnitWardConsumedEvent(new BattleUnitId(1), ward),
                new BattleUnitTurnEndingEvent(new BattleUnitId(0)),
                new BattleUnitTurnEndedEvent(new BattleUnitId(0)),
                new BattleUnitTurnStartedEvent(new BattleUnitTurn(new BattleUnitId(1), BattleUnitTurnType.Normal))
            ]);

        UnitGrid<BattleUnit> expectedAttackerGrid = new UnitGrid<BattleUnit>.Builder()
            .Place(attacker, new GridPosition(0, 0), false)
            .Build();

        UnitGrid<BattleUnit> expectedDefenderGrid = new UnitGrid<BattleUnit>.Builder()
            .Place(defender with { ConsumedWards = [ward] }, new GridPosition(0, 0), false)
            .Build();

        Assert.That(engine.State, Is.EqualTo(
            engine.State with
            {
                AttackerGrid = expectedAttackerGrid,
                DefenderGrid = expectedDefenderGrid,
                CurrentUnitTurn = new BattleUnitTurn(new BattleUnitId(1), BattleUnitTurnType.Normal),
                CurrentRound = BattleRound.Normal(1)
            }));
    }

    [Test]
    public void DowngradedMissingWardTest()
    {
        UnitModifierDefinition downgrade = TestHelpers.SimpleModifier("downgrade") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { DowngradedWardSources = [UnitAttackSource.Fire] }
        };
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("attacker", maxHitpoints: 10, initiative: 50, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("fire"), initiative: 50, damage: 5, accuracy: 100, reach: UnitAttackReach.Any) with
            {
                Source = UnitAttackSource.Fire
            }
        };
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 10, initiative: 40, damage: 5);

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 10);

        BattleUnit defender = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10) with
        {
            Modifiers = [UnitModifier.FromWeakenSpell(downgrade.Id, 1, casterId: null)]
        };

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(defenderDefinition)
            .WithDefinition(downgrade)
            .WithAttacker(attacker, new GridPosition(0, 0))
            .WithDefender(defender, new GridPosition(0, 0))
            .Build();

        engine.CheckCommand(
            new BattleAttackCommand(new BattleUnitId(0), new BattleAttackUnitTarget(new BattleUnitId(1))),
            [
                new BattleUnitAttackEvent(new BattleUnitId(0), new BattleAttackUnitTarget(new BattleUnitId(1)), [new UnitAttackDefinitionId("fire")]),
                new BattleUnitAttackedEvent(new BattleUnitId(0), new BattleUnitId(1), new UnitAttackDefinitionId("fire")),
                new BattleUnitAttackHitEvent(new BattleUnitId(0), new BattleUnitId(1), new UnitAttackDefinitionId("fire"), 5, 0),
                new BattleUnitTurnEndingEvent(new BattleUnitId(0)),
                new BattleUnitTurnEndedEvent(new BattleUnitId(0)),
                new BattleUnitTurnStartedEvent(new BattleUnitTurn(new BattleUnitId(1), BattleUnitTurnType.Normal))
            ]);

        UnitGrid<BattleUnit> expectedAttackerGrid = new UnitGrid<BattleUnit>.Builder()
            .Place(attacker, new GridPosition(0, 0), false)
            .Build();

        UnitGrid<BattleUnit> expectedDefenderGrid = new UnitGrid<BattleUnit>.Builder()
            .Place(defender with { Hitpoints = 5 }, new GridPosition(0, 0), false)
            .Build();

        Assert.That(engine.State, Is.EqualTo(
            engine.State with
            {
                AttackerGrid = expectedAttackerGrid,
                DefenderGrid = expectedDefenderGrid,
                CurrentUnitTurn = new BattleUnitTurn(new BattleUnitId(1), BattleUnitTurnType.Normal),
                CurrentRound = BattleRound.Normal(1)
            }));
    }

    [Test]
    public void ResistedWardDowngradeTest()
    {
        UnitWard ward = new UnitAttackSourceWard(UnitAttackSource.Fire, UnitWardCategory.Always);
        UnitModifierDefinition downgrade = TestHelpers.SimpleModifier("downgrade") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { DowngradedWardSources = [UnitAttackSource.Fire] }
        };
        UnitModifierDefinition resistance = TestHelpers.SimpleModifier("resistance") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { WeakenSpellResistancePercent = 100 }
        };
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("attacker", maxHitpoints: 10, initiative: 50, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("fire"), initiative: 50, damage: 5, accuracy: 100, reach: UnitAttackReach.Any) with
            {
                Source = UnitAttackSource.Fire
            }
        };
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 10, initiative: 40, damage: 5) with
        {
            Wards = [ward]
        };

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 10);

        BattleUnit defender = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10) with
        {
            Modifiers = [UnitModifier.FromWeakenSpell(downgrade.Id, 1, casterId: null), UnitModifier.Permanent(resistance.Id)]
        };

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(defenderDefinition)
            .WithDefinition(downgrade)
            .WithDefinition(resistance)
            .WithAttacker(attacker, new GridPosition(0, 0))
            .WithDefender(defender, new GridPosition(0, 0))
            .Build();

        engine.CheckCommand(
            new BattleAttackCommand(new BattleUnitId(0), new BattleAttackUnitTarget(new BattleUnitId(1))),
            [
                new BattleUnitAttackEvent(new BattleUnitId(0), new BattleAttackUnitTarget(new BattleUnitId(1)), [new UnitAttackDefinitionId("fire")]),
                new BattleUnitAttackedEvent(new BattleUnitId(0), new BattleUnitId(1), new UnitAttackDefinitionId("fire")),
                new BattleUnitAttackBlockedEvent(new BattleUnitId(0), new BattleUnitId(1), new UnitAttackDefinitionId("fire"), ward),
                new BattleUnitTurnEndingEvent(new BattleUnitId(0)),
                new BattleUnitTurnEndedEvent(new BattleUnitId(0)),
                new BattleUnitTurnStartedEvent(new BattleUnitTurn(new BattleUnitId(1), BattleUnitTurnType.Normal))
            ]);

        UnitGrid<BattleUnit> expectedAttackerGrid = new UnitGrid<BattleUnit>.Builder()
            .Place(attacker, new GridPosition(0, 0), false)
            .Build();

        UnitGrid<BattleUnit> expectedDefenderGrid = new UnitGrid<BattleUnit>.Builder()
            .Place(defender, new GridPosition(0, 0), false)
            .Build();

        Assert.That(engine.State, Is.EqualTo(
            engine.State with
            {
                AttackerGrid = expectedAttackerGrid,
                DefenderGrid = expectedDefenderGrid,
                CurrentUnitTurn = new BattleUnitTurn(new BattleUnitId(1), BattleUnitTurnType.Normal),
                CurrentRound = BattleRound.Normal(1)
            }));
    }
}
