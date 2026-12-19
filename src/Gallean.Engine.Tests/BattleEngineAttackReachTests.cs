namespace Gallean.Engine.Tests;

public sealed class BattleEngineAttackReachTests
{
    [Test]
    public void EnemyFrontlineBlocksMeleeTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("warrior", maxHitpoints: 10, initiative: 50, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("warrior"), initiative: 50, damage: 5, accuracy: 100, reach: UnitAttackReach.Adjacent)
        };

        UnitDefinition defenderBackDefinition = TestHelpers.SimpleUnitDefinition("enemy_back", maxHitpoints: 10, initiative: 40, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("enemy_back"), initiative: 40, damage: 5, accuracy: 100, reach: UnitAttackReach.Adjacent)
        };

        UnitDefinition defenderFrontDefinition = TestHelpers.SimpleUnitDefinition("enemy_front", maxHitpoints: 10, initiative: 30, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("enemy_front"), initiative: 30, damage: 5, accuracy: 100, reach: UnitAttackReach.Adjacent)
        };

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 10);

        BattleUnit defenderBack = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, defenderBackDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleUnit defenderFront = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, defenderFrontDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(defenderBackDefinition)
            .WithDefinition(defenderFrontDefinition)
            .WithAttacker(attacker, new GridPosition(0, 0))
            .WithDefender(defenderBack, new GridPosition(1, 0))
            .WithDefender(defenderFront, new GridPosition(0, 1))
            .Build();

        engine.CheckCommandError(
            new BattleAttackCommand(attacker.Id, new BattleAttackUnitTarget(defenderBack.Id)),
            BattleCommandError.TargetNotReachable
        );
    }

    [Test]
    public void FlankBlocksMeleeTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("warrior_bottom", maxHitpoints: 10, initiative: 50, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("warrior_bottom"), initiative: 50, damage: 5, accuracy: 100, reach: UnitAttackReach.Adjacent)
        };

        UnitDefinition defenderTopDefinition = TestHelpers.SimpleUnitDefinition("enemy_top", maxHitpoints: 10, initiative: 40, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("enemy_top"), initiative: 40, damage: 5, accuracy: 100, reach: UnitAttackReach.Adjacent)
        };

        UnitDefinition defenderCenterDefinition = TestHelpers.SimpleUnitDefinition("enemy_center", maxHitpoints: 10, initiative: 30, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("enemy_center"), initiative: 30, damage: 5, accuracy: 100, reach: UnitAttackReach.Adjacent)
        };

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 10);

        BattleUnit defenderTop = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, defenderTopDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleUnit defenderCenter = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, defenderCenterDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(defenderTopDefinition)
            .WithDefinition(defenderCenterDefinition)
            .WithAttacker(attacker, new GridPosition(0, 0))
            .WithDefender(defenderTop, new GridPosition(0, 2))
            .WithDefender(defenderCenter, new GridPosition(0, 1))
            .Build();

        engine.CheckCommandError(
            new BattleAttackCommand(attacker.Id, new BattleAttackUnitTarget(defenderTop.Id)),
            BattleCommandError.TargetNotReachable
        );
    }

    [Test]
    public void OppositeFlankBlocksMeleeTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("warrior_bottom", maxHitpoints: 10, initiative: 50, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("warrior_bottom"), initiative: 50, damage: 5, accuracy: 100, reach: UnitAttackReach.Adjacent)
        };

        UnitDefinition defenderTopDefinition = TestHelpers.SimpleUnitDefinition("enemy_top", maxHitpoints: 10, initiative: 40, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("enemy_top"), initiative: 40, damage: 5, accuracy: 100, reach: UnitAttackReach.Adjacent)
        };

        UnitDefinition defenderBottomDefinition = TestHelpers.SimpleUnitDefinition("enemy_bottom", maxHitpoints: 10, initiative: 30, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("enemy_bottom"), initiative: 30, damage: 5, accuracy: 100, reach: UnitAttackReach.Adjacent)
        };

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 10);

        BattleUnit defenderTop = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, defenderTopDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleUnit defenderBottom = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, defenderBottomDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(defenderTopDefinition)
            .WithDefinition(defenderBottomDefinition)
            .WithAttacker(attacker, new GridPosition(0, 0))
            .WithDefender(defenderTop, new GridPosition(0, 2))
            .WithDefender(defenderBottom, new GridPosition(0, 0))
            .Build();

        engine.CheckCommandError(
            new BattleAttackCommand(attacker.Id, new BattleAttackUnitTarget(defenderTop.Id)),
            BattleCommandError.TargetNotReachable
        );
    }

    [Test]
    public void OwnFrontlineBlocksMeleeTest()
    {
        UnitDefinition attackerBackDefinition = TestHelpers.SimpleUnitDefinition("warrior_back", maxHitpoints: 10, initiative: 50, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("warrior_back"), initiative: 50, damage: 5, accuracy: 100, reach: UnitAttackReach.Adjacent)
        };

        UnitDefinition attackerFrontDefinition = TestHelpers.SimpleUnitDefinition("warrior_front", maxHitpoints: 10, initiative: 40, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("warrior_front"), initiative: 40, damage: 5, accuracy: 100, reach: UnitAttackReach.Adjacent)
        };

        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("enemy", maxHitpoints: 10, initiative: 30, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("enemy"), initiative: 30, damage: 5, accuracy: 100, reach: UnitAttackReach.Adjacent)
        };

        BattleUnit attackerBack = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerBackDefinition.Id, BattleSide.Attacker, hitpoints: 10);

        BattleUnit attackerFront = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, attackerFrontDefinition.Id, BattleSide.Attacker, hitpoints: 10);

        BattleUnit defender = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerBackDefinition)
            .WithDefinition(attackerFrontDefinition)
            .WithDefinition(defenderDefinition)
            .WithAttacker(attackerBack, new GridPosition(1, 0))
            .WithAttacker(attackerFront, new GridPosition(0, 1))
            .WithDefender(defender, new GridPosition(0, 0))
            .Build();

        engine.CheckCommandError(
            new BattleAttackCommand(attackerBack.Id, new BattleAttackUnitTarget(defender.Id)),
            BattleCommandError.TargetNotReachable
        );
    }

    [Test]
    public void MeleeReachFlankClearTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("warrior_bottom", maxHitpoints: 10, initiative: 50, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("warrior_bottom"), initiative: 50, damage: 5, accuracy: 100, reach: UnitAttackReach.Adjacent)
        };

        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("enemy_top", maxHitpoints: 10, initiative: 40, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("enemy_top"), initiative: 40, damage: 5, accuracy: 100, reach: UnitAttackReach.Adjacent)
        };

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 10);

        BattleUnit defender = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(defenderDefinition)
            .WithAttacker(attacker, new GridPosition(0, 0))
            .WithDefender(defender, new GridPosition(0, 2))
            .Build();

        engine.CheckCommand(
            new BattleAttackCommand(attacker.Id, new BattleAttackUnitTarget(defender.Id)),
            [
                new BattleUnitAttackEvent(attacker.Id, new BattleAttackUnitTarget(defender.Id), [new UnitAttackDefinitionId("warrior_bottom")]),
                new BattleUnitAttackedEvent(attacker.Id, defender.Id, new UnitAttackDefinitionId("warrior_bottom")),
                new BattleUnitAttackHitEvent(attacker.Id, defender.Id, new UnitAttackDefinitionId("warrior_bottom"), 5),
                new BattleUnitTurnEndingEvent(attacker.Id),
                new BattleUnitTurnEndedEvent(attacker.Id),
                new BattleUnitTurnStartedEvent(new BattleUnitTurn(defender.Id, BattleUnitTurnType.Normal))
            ]
        );

        UnitGrid<BattleUnit> expectedDefenderGrid = new UnitGrid<BattleUnit>.Builder()
            .Place(defender with { Hitpoints = 5 }, new GridPosition(0, 2), false)
            .Build();

        Assert.That(engine.State, Is.EqualTo(
            engine.State with
            {
                DefenderGrid = expectedDefenderGrid,
                CurrentUnitTurn = new BattleUnitTurn(defender.Id, BattleUnitTurnType.Normal),
                CurrentRound = BattleRound.Normal(1)
            }));
    }

    [Test]
    public void ReachConstraintTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("melee_warrior", maxHitpoints: 100, initiative: 50, damage: 10) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("melee_warrior"), initiative: 50, damage: 10, accuracy: 100, reach: UnitAttackReach.Adjacent)
        };

        UnitDefinition defenderFrontDefinition = TestHelpers.SimpleUnitDefinition("front_scout", maxHitpoints: 10, initiative: 40, damage: 5);
        UnitDefinition defenderBackDefinition = TestHelpers.SimpleUnitDefinition("back_mage", maxHitpoints: 10, initiative: 30, damage: 5);

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 100);

        BattleUnit defenderFront = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, defenderFrontDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleUnit defenderBack = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, defenderBackDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(defenderFrontDefinition)
            .WithDefinition(defenderBackDefinition)
            .WithAttacker(attacker, new GridPosition(0, 0))
            .WithDefender(defenderFront, new GridPosition(0, 0))
            .WithDefender(defenderBack, new GridPosition(1, 0))
            .Build();

        engine.CheckCommandError(
            new BattleAttackCommand(attacker.Id, new BattleAttackUnitTarget(defenderBack.Id)),
            BattleCommandError.TargetNotReachable
        );

        engine.CheckCommand(
            new BattleAttackCommand(attacker.Id, new BattleAttackUnitTarget(defenderFront.Id)),
            [
                new BattleUnitAttackEvent(attacker.Id, new BattleAttackUnitTarget(defenderFront.Id), [new UnitAttackDefinitionId("melee_warrior")]),
                new BattleUnitAttackedEvent(attacker.Id, defenderFront.Id, new UnitAttackDefinitionId("melee_warrior")),
                new BattleUnitAttackHitEvent(attacker.Id, defenderFront.Id, new UnitAttackDefinitionId("melee_warrior"), 10),
                new BattleUnitDiedEvent(UnitId: defenderFront.Id),
                new BattleUnitTurnEndingEvent(attacker.Id),
                new BattleUnitTurnEndedEvent(attacker.Id),
                new BattleUnitTurnStartedEvent(new BattleUnitTurn(defenderBack.Id, BattleUnitTurnType.Normal))
            ]
        );

        engine.CheckCommand(
            new BattleSkipCommand(defenderBack.Id),
            [
                new BattleUnitTurnSkippedEvent(defenderBack.Id),
                new BattleUnitTurnEndingEvent(defenderBack.Id),
                new BattleUnitTurnEndedEvent(defenderBack.Id),
                new BattleRoundEndedEvent(),
                new BattleRoundStartedEvent(BattleRound.Normal(2), [new BattleUnitTurn(attacker.Id, BattleUnitTurnType.Normal), new BattleUnitTurn(defenderBack.Id, BattleUnitTurnType.Normal)]),
                new BattleUnitTurnStartedEvent(new BattleUnitTurn(attacker.Id, BattleUnitTurnType.Normal))
            ]
        );

        engine.CheckCommand(
            new BattleAttackCommand(attacker.Id, new BattleAttackUnitTarget(defenderBack.Id)),
            [
                new BattleUnitAttackEvent(attacker.Id, new BattleAttackUnitTarget(defenderBack.Id), [new UnitAttackDefinitionId("melee_warrior")]),
                new BattleUnitAttackedEvent(attacker.Id, defenderBack.Id, new UnitAttackDefinitionId("melee_warrior")),
                new BattleUnitAttackHitEvent(attacker.Id, defenderBack.Id, new UnitAttackDefinitionId("melee_warrior"), 10),
                new BattleUnitDiedEvent(UnitId: defenderBack.Id),
                new BattleUnitTurnEndingEvent(attacker.Id),
                new BattleRoundEndedEvent(),
                new BattleEndedEvent(WinningSide: BattleSide.Attacker),
                new BattleUnitExperienceGainedEvent(attacker.Id, 1)
            ]
        );

        UnitGrid<BattleUnit> expectedDefenderGrid = new UnitGrid<BattleUnit>.Builder()
            .Place(defenderFront with { Hitpoints = 0 }, new GridPosition(0, 0), false)
            .Place(defenderBack with { Hitpoints = 0 }, new GridPosition(1, 0), false)
            .Build();

        Assert.That(engine.State, Is.EqualTo(
            engine.State with
            {
                DefenderGrid = expectedDefenderGrid,
                CurrentUnitTurn = new BattleUnitTurn(attacker.Id, BattleUnitTurnType.Normal),
                CurrentRound = BattleRound.Normal(2),
                Outcome = new BattleOutcome(BattleSide.Attacker)
            }));
    }

    [Test]
    public void ReachAllTest()
    {
        UnitDefinition wizardDefinition = TestHelpers.SimpleUnitDefinition("wizard", maxHitpoints: 30, initiative: 50, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("wizard"), 50, 5, accuracy: 100, reach: UnitAttackReach.All),
            AttacksTwice = false
        };
        UnitDefinition firstDefenderDefinition = TestHelpers.SimpleUnitDefinition("first", maxHitpoints: 10, initiative: 40, damage: 5);
        UnitDefinition secondDefenderDefinition = TestHelpers.SimpleUnitDefinition("second", maxHitpoints: 10, initiative: 30, damage: 5);

        BattleUnit wizard = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, wizardDefinition.Id, BattleSide.Attacker, hitpoints: 30);
        BattleUnit firstDefender = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, firstDefenderDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit secondDefender = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, secondDefenderDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(wizardDefinition)
            .WithDefinition(firstDefenderDefinition)
            .WithDefinition(secondDefenderDefinition)
            .WithAttacker(wizard, GridPosition.FrontBottom)
            .WithDefender(firstDefender, GridPosition.FrontBottom)
            .WithDefender(secondDefender, GridPosition.FrontCenter)
            .Build();

        engine.CheckCommand(new BattleAttackCommand(wizard.Id, new BattleAttackUnitTarget(firstDefender.Id)), [
            new BattleUnitAttackEvent(wizard.Id, new BattleAttackUnitTarget(firstDefender.Id), [new UnitAttackDefinitionId("wizard")]),
            new BattleUnitAttackedEvent(wizard.Id, secondDefender.Id, new UnitAttackDefinitionId("wizard")),
            new BattleUnitAttackHitEvent(wizard.Id, secondDefender.Id, new UnitAttackDefinitionId("wizard"), 5),
            new BattleUnitAttackedEvent(wizard.Id, firstDefender.Id, new UnitAttackDefinitionId("wizard")),
            new BattleUnitAttackHitEvent(wizard.Id, firstDefender.Id, new UnitAttackDefinitionId("wizard"), 5),
            new BattleUnitTurnEndingEvent(wizard.Id),
            new BattleUnitTurnEndedEvent(wizard.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(firstDefender.Id, BattleUnitTurnType.Normal))
        ]);

        Assert.That(engine.State, Is.EqualTo(
            engine.State with
            {
                AttackerGrid = new UnitGrid<BattleUnit>.Builder()
                    .Place(wizard, GridPosition.FrontBottom, false)
                    .Build(),
                DefenderGrid = new UnitGrid<BattleUnit>.Builder()
                    .Place(firstDefender with { Hitpoints = 5 }, GridPosition.FrontBottom, false)
                    .Place(secondDefender with { Hitpoints = 5 }, GridPosition.FrontCenter, false)
                    .Build(),
                CurrentUnitTurn = new BattleUnitTurn(firstDefender.Id, BattleUnitTurnType.Normal),
                CurrentRound = BattleRound.Normal(1)
            }));
    }

    [Test]
    public void UncoveredCoverTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("archer", maxHitpoints: 10, initiative: 50, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(
                new UnitAttackDefinitionId("archer"),
                initiative: 50,
                damage: 5,
                accuracy: 100,
                reach: new UnitAttackReach(false, UnitAttackRange.Uncovered, UnitAttackArea.Target, 1, null, null))
        };
        UnitDefinition defenderBackDefinition = TestHelpers.SimpleUnitDefinition("enemy_back", maxHitpoints: 10, initiative: 40, damage: 5);
        UnitDefinition defenderFrontDefinition = TestHelpers.SimpleUnitDefinition("enemy_front", maxHitpoints: 10, initiative: 30, damage: 5);

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 10);
        BattleUnit defenderBack = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, defenderBackDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit defenderFront = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, defenderFrontDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(defenderBackDefinition)
            .WithDefinition(defenderFrontDefinition)
            .WithAttacker(attacker, GridPosition.FrontBottom)
            .WithDefender(defenderBack, GridPosition.BackTop)
            .WithDefender(defenderFront, GridPosition.FrontTop)
            .Build();

        engine.CheckCommandError(
            new BattleAttackCommand(attacker.Id, new BattleAttackUnitTarget(defenderBack.Id)),
            BattleCommandError.TargetNotReachable
        );
    }

    [Test]
    public void UncoveredBackLineTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("archer", maxHitpoints: 10, initiative: 50, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(
                new UnitAttackDefinitionId("archer"),
                initiative: 50,
                damage: 5,
                accuracy: 100,
                reach: new UnitAttackReach(false, UnitAttackRange.Uncovered, UnitAttackArea.Target, 1, null, null))
        };
        UnitDefinition defenderBackDefinition = TestHelpers.SimpleUnitDefinition("enemy_back", maxHitpoints: 10, initiative: 40, damage: 5);
        UnitDefinition defenderFrontDefinition = TestHelpers.SimpleUnitDefinition("enemy_front", maxHitpoints: 10, initiative: 30, damage: 5);

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 10);
        BattleUnit defenderBack = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, defenderBackDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit defenderFront = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, defenderFrontDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(defenderBackDefinition)
            .WithDefinition(defenderFrontDefinition)
            .WithAttacker(attacker, GridPosition.FrontBottom)
            .WithDefender(defenderBack, GridPosition.BackTop)
            .WithDefender(defenderFront, GridPosition.FrontCenter)
            .Build();

        engine.CheckCommand(new BattleAttackCommand(attacker.Id, new BattleAttackUnitTarget(defenderBack.Id)), [
            new BattleUnitAttackEvent(attacker.Id, new BattleAttackUnitTarget(defenderBack.Id), [attackerDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(attacker.Id, defenderBack.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, defenderBack.Id, attackerDefinition.Attack.Id, 5),
            new BattleUnitTurnEndingEvent(attacker.Id),
            new BattleUnitTurnEndedEvent(attacker.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(defenderBack.Id, BattleUnitTurnType.Normal))
        ]);

        Assert.That(engine.State, Is.EqualTo(new BattleState(
            AttackerGrid: new UnitGrid<BattleUnit>.Builder()
                .Place(attacker, GridPosition.FrontBottom, false)
                .Build(),
            DefenderGrid: new UnitGrid<BattleUnit>.Builder()
                .Place(defenderBack with { Hitpoints = 5 }, GridPosition.BackTop, false)
                .Place(defenderFront, GridPosition.FrontCenter, false)
                .Build(),
            CurrentUnitTurn: new BattleUnitTurn(defenderBack.Id, BattleUnitTurnType.Normal),
            TurnQueue: [new BattleUnitTurn(defenderFront.Id, BattleUnitTurnType.Normal)],
            WaitingQueue: [],
            Items: [],
            CurrentRound: BattleRound.Normal(1),
            Outcome: null,
            Modifiers: BattleModifiers.None,
            Info: TestHelpers.SimpleBattleInfo())));
    }

    [Test]
    public void AdjacentUncoveredBackLineTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("hydra", maxHitpoints: 10, initiative: 50, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(
                new UnitAttackDefinitionId("hydra"),
                initiative: 50,
                damage: 5,
                accuracy: 100,
                reach: new UnitAttackReach(true, UnitAttackRange.AdjacentUncovered, UnitAttackArea.Target, 1, null, null))
        };
        UnitDefinition allyDefinition = TestHelpers.SimpleUnitDefinition("ally", maxHitpoints: 10, initiative: 20, damage: 5);
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("enemy", maxHitpoints: 10, initiative: 40, damage: 5);

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 10);
        BattleUnit ally = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, allyDefinition.Id, BattleSide.Attacker, hitpoints: 10);
        BattleUnit defender = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(allyDefinition)
            .WithDefinition(defenderDefinition)
            .WithAttacker(attacker, GridPosition.BackBottom)
            .WithAttacker(ally, GridPosition.FrontTop)
            .WithDefender(defender, GridPosition.FrontBottom)
            .Build();

        engine.CheckCommandError(
            new BattleAttackCommand(attacker.Id, new BattleAttackUnitTarget(defender.Id)),
            BattleCommandError.TargetNotReachable
        );
    }

    [Test]
    public void AdjacentUncoveredFlankClearTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("hydra", maxHitpoints: 10, initiative: 50, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(
                new UnitAttackDefinitionId("hydra"),
                initiative: 50,
                damage: 5,
                accuracy: 100,
                reach: new UnitAttackReach(true, UnitAttackRange.AdjacentUncovered, UnitAttackArea.Target, 1, null, null))
        };
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("enemy", maxHitpoints: 10, initiative: 40, damage: 5);

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 10);
        BattleUnit defender = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(defenderDefinition)
            .WithAttacker(attacker, GridPosition.FrontBottom)
            .WithDefender(defender, GridPosition.BackTop)
            .Build();

        engine.CheckCommand(new BattleAttackCommand(attacker.Id, new BattleAttackUnitTarget(defender.Id)), [
            new BattleUnitAttackEvent(attacker.Id, new BattleAttackUnitTarget(defender.Id), [attackerDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(attacker.Id, defender.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, defender.Id, attackerDefinition.Attack.Id, 5),
            new BattleUnitTurnEndingEvent(attacker.Id),
            new BattleUnitTurnEndedEvent(attacker.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(defender.Id, BattleUnitTurnType.Normal))
        ]);

        Assert.That(engine.State, Is.EqualTo(new BattleState(
            AttackerGrid: new UnitGrid<BattleUnit>.Builder()
                .Place(attacker, GridPosition.FrontBottom, false)
                .Build(),
            DefenderGrid: new UnitGrid<BattleUnit>.Builder()
                .Place(defender with { Hitpoints = 5 }, GridPosition.BackTop, false)
                .Build(),
            CurrentUnitTurn: new BattleUnitTurn(defender.Id, BattleUnitTurnType.Normal),
            TurnQueue: [],
            WaitingQueue: [],
            Items: [],
            CurrentRound: BattleRound.Normal(1),
            Outcome: null,
            Modifiers: BattleModifiers.None,
            Info: TestHelpers.SimpleBattleInfo())));
    }

    [Test]
    public void PierceTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("piercer", maxHitpoints: 10, initiative: 50, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(
                new UnitAttackDefinitionId("piercer"),
                initiative: 50,
                damage: 5,
                accuracy: 100,
                reach: new UnitAttackReach(false, UnitAttackRange.Any, new UnitAttackArea.Pierce(50, UnitAttackArea.Target), 2, null, null))
        };
        UnitDefinition defenderFrontDefinition = TestHelpers.SimpleUnitDefinition("enemy_front", maxHitpoints: 10, initiative: 40, damage: 5);
        UnitDefinition defenderBackDefinition = TestHelpers.SimpleUnitDefinition("enemy_back", maxHitpoints: 10, initiative: 30, damage: 5);

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 10);
        BattleUnit defenderFront = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, defenderFrontDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit defenderBack = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, defenderBackDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(defenderFrontDefinition)
            .WithDefinition(defenderBackDefinition)
            .WithAttacker(attacker, GridPosition.FrontBottom)
            .WithDefender(defenderFront, GridPosition.FrontBottom)
            .WithDefender(defenderBack, GridPosition.BackBottom)
            .WithRandom(new TestSequenceRandomProvider(49, 1, 1, 1, 1, 1, 1))
            .Build();

        engine.CheckCommand(new BattleAttackCommand(attacker.Id, new BattleAttackUnitTarget(defenderBack.Id)), [
            new BattleUnitAttackEvent(attacker.Id, new BattleAttackUnitTarget(defenderBack.Id), [attackerDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(attacker.Id, defenderBack.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, defenderBack.Id, attackerDefinition.Attack.Id, 5),
            new BattleUnitAttackedEvent(attacker.Id, defenderFront.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, defenderFront.Id, attackerDefinition.Attack.Id, 5),
            new BattleUnitTurnEndingEvent(attacker.Id),
            new BattleUnitTurnEndedEvent(attacker.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(defenderFront.Id, BattleUnitTurnType.Normal))
        ]);

        Assert.That(engine.State, Is.EqualTo(new BattleState(
            AttackerGrid: new UnitGrid<BattleUnit>.Builder()
                .Place(attacker, GridPosition.FrontBottom, false)
                .Build(),
            DefenderGrid: new UnitGrid<BattleUnit>.Builder()
                .Place(defenderFront with { Hitpoints = 5 }, GridPosition.FrontBottom, false)
                .Place(defenderBack with { Hitpoints = 5 }, GridPosition.BackBottom, false)
                .Build(),
            CurrentUnitTurn: new BattleUnitTurn(defenderFront.Id, BattleUnitTurnType.Normal),
            TurnQueue: [new BattleUnitTurn(defenderBack.Id, BattleUnitTurnType.Normal)],
            WaitingQueue: [],
            Items: [],
            CurrentRound: BattleRound.Normal(1),
            Outcome: null,
            Modifiers: BattleModifiers.None,
            Info: TestHelpers.SimpleBattleInfo())));
    }

    [Test]
    public void PierceMissTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("piercer", maxHitpoints: 10, initiative: 50, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(
                new UnitAttackDefinitionId("piercer"),
                initiative: 50,
                damage: 5,
                accuracy: 100,
                reach: new UnitAttackReach(false, UnitAttackRange.Any, new UnitAttackArea.Pierce(50, UnitAttackArea.Target), 2, null, null))
        };
        UnitDefinition defenderFrontDefinition = TestHelpers.SimpleUnitDefinition("enemy_front", maxHitpoints: 10, initiative: 40, damage: 5);
        UnitDefinition defenderBackDefinition = TestHelpers.SimpleUnitDefinition("enemy_back", maxHitpoints: 10, initiative: 30, damage: 5);

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 10);
        BattleUnit defenderFront = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, defenderFrontDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit defenderBack = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, defenderBackDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(defenderFrontDefinition)
            .WithDefinition(defenderBackDefinition)
            .WithAttacker(attacker, GridPosition.FrontBottom)
            .WithDefender(defenderFront, GridPosition.FrontBottom)
            .WithDefender(defenderBack, GridPosition.BackBottom)
            .WithRandom(new TestSequenceRandomProvider(50, 1, 1, 1, 1))
            .Build();

        engine.CheckCommand(new BattleAttackCommand(attacker.Id, new BattleAttackUnitTarget(defenderBack.Id)), [
            new BattleUnitAttackEvent(attacker.Id, new BattleAttackUnitTarget(defenderBack.Id), [attackerDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(attacker.Id, defenderBack.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, defenderBack.Id, attackerDefinition.Attack.Id, 5),
            new BattleUnitTurnEndingEvent(attacker.Id),
            new BattleUnitTurnEndedEvent(attacker.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(defenderFront.Id, BattleUnitTurnType.Normal))
        ]);

        Assert.That(engine.State, Is.EqualTo(new BattleState(
            AttackerGrid: new UnitGrid<BattleUnit>.Builder()
                .Place(attacker, GridPosition.FrontBottom, false)
                .Build(),
            DefenderGrid: new UnitGrid<BattleUnit>.Builder()
                .Place(defenderFront, GridPosition.FrontBottom, false)
                .Place(defenderBack with { Hitpoints = 5 }, GridPosition.BackBottom, false)
                .Build(),
            CurrentUnitTurn: new BattleUnitTurn(defenderFront.Id, BattleUnitTurnType.Normal),
            TurnQueue: [new BattleUnitTurn(defenderBack.Id, BattleUnitTurnType.Normal)],
            WaitingQueue: [],
            Items: [],
            CurrentRound: BattleRound.Normal(1),
            Outcome: null,
            Modifiers: BattleModifiers.None,
            Info: TestHelpers.SimpleBattleInfo())));
    }

    [Test]
    public void AllReachablePierceTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("hydra", maxHitpoints: 10, initiative: 50, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(
                new UnitAttackDefinitionId("hydra"),
                initiative: 50,
                damage: 5,
                accuracy: 100,
                reach: new UnitAttackReach(true, UnitAttackRange.AdjacentUncovered, new UnitAttackArea.Pierce(50, new UnitAttackArea.AllReachable()), 6, null, null))
        };
        UnitDefinition bottomFrontDefinition = TestHelpers.SimpleUnitDefinition("bottom_front", maxHitpoints: 10, initiative: 40, damage: 5);
        UnitDefinition centerFrontDefinition = TestHelpers.SimpleUnitDefinition("center_front", maxHitpoints: 10, initiative: 30, damage: 5);
        UnitDefinition bottomBackDefinition = TestHelpers.SimpleUnitDefinition("bottom_back", maxHitpoints: 10, initiative: 20, damage: 5);
        UnitDefinition centerBackDefinition = TestHelpers.SimpleUnitDefinition("center_back", maxHitpoints: 10, initiative: 10, damage: 5);

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 10);
        BattleUnit bottomFront = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, bottomFrontDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit centerFront = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, centerFrontDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit bottomBack = TestHelpers.SimpleBattleUnit(new BattleUnitId(3), null, bottomBackDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit centerBack = TestHelpers.SimpleBattleUnit(new BattleUnitId(4), null, centerBackDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(bottomFrontDefinition)
            .WithDefinition(centerFrontDefinition)
            .WithDefinition(bottomBackDefinition)
            .WithDefinition(centerBackDefinition)
            .WithAttacker(attacker, GridPosition.FrontBottom)
            .WithDefender(bottomFront, GridPosition.FrontBottom)
            .WithDefender(centerFront, GridPosition.FrontCenter)
            .WithDefender(bottomBack, GridPosition.BackBottom)
            .WithDefender(centerBack, GridPosition.BackCenter)
            .WithRandom(new TestSequenceRandomProvider(50, 49, 1, 1, 1, 1, 1, 1, 1, 1))
            .Build();

        engine.CheckCommand(new BattleAttackCommand(attacker.Id, new BattleAttackUnitTarget(bottomFront.Id)), [
            new BattleUnitAttackEvent(attacker.Id, new BattleAttackUnitTarget(bottomFront.Id), [attackerDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(attacker.Id, bottomFront.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, bottomFront.Id, attackerDefinition.Attack.Id, 5),
            new BattleUnitAttackedEvent(attacker.Id, centerFront.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, centerFront.Id, attackerDefinition.Attack.Id, 5),
            new BattleUnitAttackedEvent(attacker.Id, centerBack.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, centerBack.Id, attackerDefinition.Attack.Id, 5),
            new BattleUnitTurnEndingEvent(attacker.Id),
            new BattleUnitTurnEndedEvent(attacker.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(bottomFront.Id, BattleUnitTurnType.Normal))
        ]);

        Assert.That(engine.State, Is.EqualTo(new BattleState(
            AttackerGrid: new UnitGrid<BattleUnit>.Builder()
                .Place(attacker, GridPosition.FrontBottom, false)
                .Build(),
            DefenderGrid: new UnitGrid<BattleUnit>.Builder()
                .Place(bottomFront with { Hitpoints = 5 }, GridPosition.FrontBottom, false)
                .Place(centerFront with { Hitpoints = 5 }, GridPosition.FrontCenter, false)
                .Place(bottomBack, GridPosition.BackBottom, false)
                .Place(centerBack with { Hitpoints = 5 }, GridPosition.BackCenter, false)
                .Build(),
            CurrentUnitTurn: new BattleUnitTurn(bottomFront.Id, BattleUnitTurnType.Normal),
            TurnQueue:
            [
                new BattleUnitTurn(centerFront.Id, BattleUnitTurnType.Normal),
                new BattleUnitTurn(bottomBack.Id, BattleUnitTurnType.Normal),
                new BattleUnitTurn(centerBack.Id, BattleUnitTurnType.Normal)
            ],
            WaitingQueue: [],
            Items: [],
            CurrentRound: BattleRound.Normal(1),
            Outcome: null,
            Modifiers: BattleModifiers.None,
            Info: TestHelpers.SimpleBattleInfo())));
    }

    [Test]
    public void AdjacentFromAnyLineTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("lancer", maxHitpoints: 10, initiative: 50, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(
                new UnitAttackDefinitionId("lancer"),
                initiative: 50,
                damage: 5,
                accuracy: 100,
                reach: new UnitAttackReach(true, UnitAttackRange.AdjacentFromAnyLine, UnitAttackArea.Target, 1, null, null))
        };
        UnitDefinition allyDefinition = TestHelpers.SimpleUnitDefinition("ally", maxHitpoints: 10, initiative: 20, damage: 5);
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("enemy", maxHitpoints: 10, initiative: 40, damage: 5);

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 10);
        BattleUnit ally = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, allyDefinition.Id, BattleSide.Attacker, hitpoints: 10);
        BattleUnit defender = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(allyDefinition)
            .WithDefinition(defenderDefinition)
            .WithAttacker(attacker, GridPosition.BackBottom)
            .WithAttacker(ally, GridPosition.FrontBottom)
            .WithDefender(defender, GridPosition.FrontCenter)
            .Build();

        engine.CheckCommand(new BattleAttackCommand(attacker.Id, new BattleAttackUnitTarget(defender.Id)), [
            new BattleUnitAttackEvent(attacker.Id, new BattleAttackUnitTarget(defender.Id), [attackerDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(attacker.Id, defender.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, defender.Id, attackerDefinition.Attack.Id, 5),
            new BattleUnitTurnEndingEvent(attacker.Id),
            new BattleUnitTurnEndedEvent(attacker.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(defender.Id, BattleUnitTurnType.Normal))
        ]);
    }

    [Test]
    public void AdjacentFromAnyLineFarFlankTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("lancer", maxHitpoints: 10, initiative: 50, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(
                new UnitAttackDefinitionId("lancer"),
                initiative: 50,
                damage: 5,
                accuracy: 100,
                reach: new UnitAttackReach(true, UnitAttackRange.AdjacentFromAnyLine, UnitAttackArea.Target, 1, null, null))
        };
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("enemy", maxHitpoints: 10, initiative: 40, damage: 5);

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 10);
        BattleUnit nearDefender = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit farDefender = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(defenderDefinition)
            .WithAttacker(attacker, GridPosition.BackBottom)
            .WithDefender(nearDefender, GridPosition.FrontCenter)
            .WithDefender(farDefender, GridPosition.FrontTop)
            .Build();

        engine.CheckCommandError(
            new BattleAttackCommand(attacker.Id, new BattleAttackUnitTarget(farDefender.Id)),
            BattleCommandError.TargetNotReachable
        );
    }

    [Test]
    public void AnyFromFrontLineTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("slinger", maxHitpoints: 10, initiative: 50, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(
                new UnitAttackDefinitionId("slinger"),
                initiative: 50,
                damage: 5,
                accuracy: 100,
                reach: new UnitAttackReach(false, UnitAttackRange.AnyFromFrontLine, UnitAttackArea.Target, 1, null, null))
        };
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("enemy", maxHitpoints: 10, initiative: 40, damage: 5);

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 10);
        BattleUnit frontDefender = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit backDefender = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(defenderDefinition)
            .WithAttacker(attacker, GridPosition.FrontBottom)
            .WithDefender(frontDefender, GridPosition.FrontTop)
            .WithDefender(backDefender, GridPosition.BackTop)
            .Build();

        engine.CheckCommand(new BattleAttackCommand(attacker.Id, new BattleAttackUnitTarget(backDefender.Id)), [
            new BattleUnitAttackEvent(attacker.Id, new BattleAttackUnitTarget(backDefender.Id), [attackerDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(attacker.Id, backDefender.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, backDefender.Id, attackerDefinition.Attack.Id, 5),
            new BattleUnitTurnEndingEvent(attacker.Id),
            new BattleUnitTurnEndedEvent(attacker.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(frontDefender.Id, BattleUnitTurnType.Normal))
        ]);
    }

    [Test]
    public void AnyFromFrontLineBackLineTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("slinger", maxHitpoints: 10, initiative: 50, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(
                new UnitAttackDefinitionId("slinger"),
                initiative: 50,
                damage: 5,
                accuracy: 100,
                reach: new UnitAttackReach(false, UnitAttackRange.AnyFromFrontLine, UnitAttackArea.Target, 1, null, null))
        };
        UnitDefinition allyDefinition = TestHelpers.SimpleUnitDefinition("ally", maxHitpoints: 10, initiative: 20, damage: 5);
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("enemy", maxHitpoints: 10, initiative: 40, damage: 5);

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 10);
        BattleUnit ally = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, allyDefinition.Id, BattleSide.Attacker, hitpoints: 10);
        BattleUnit defender = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(allyDefinition)
            .WithDefinition(defenderDefinition)
            .WithAttacker(attacker, GridPosition.BackBottom)
            .WithAttacker(ally, GridPosition.FrontTop)
            .WithDefender(defender, GridPosition.FrontBottom)
            .Build();

        engine.CheckCommandError(
            new BattleAttackCommand(attacker.Id, new BattleAttackUnitTarget(defender.Id)),
            BattleCommandError.TargetNotReachable
        );
    }

    [Test]
    public void RandomPickTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("cleaver", maxHitpoints: 10, initiative: 50, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(
                new UnitAttackDefinitionId("cleaver"),
                initiative: 50,
                damage: 5,
                accuracy: 100,
                reach: new UnitAttackReach(
                    false,
                    UnitAttackRange.Any,
                    new UnitAttackArea.RandomPick(UnitAttackPickType.LineNeighbor, 1, null, false, 1),
                    2,
                    null,
                    null))
        };
        UnitDefinition defenderBottomDefinition = TestHelpers.SimpleUnitDefinition("enemy_bottom", maxHitpoints: 10, initiative: 40, damage: 5);
        UnitDefinition defenderCenterDefinition = TestHelpers.SimpleUnitDefinition("enemy_center", maxHitpoints: 10, initiative: 30, damage: 5);
        UnitDefinition defenderTopDefinition = TestHelpers.SimpleUnitDefinition("enemy_top", maxHitpoints: 10, initiative: 20, damage: 5);

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 10);
        BattleUnit defenderBottom = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, defenderBottomDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit defenderCenter = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, defenderCenterDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit defenderTop = TestHelpers.SimpleBattleUnit(new BattleUnitId(3), null, defenderTopDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(defenderBottomDefinition)
            .WithDefinition(defenderCenterDefinition)
            .WithDefinition(defenderTopDefinition)
            .WithAttacker(attacker, GridPosition.FrontBottom)
            .WithDefender(defenderBottom, GridPosition.FrontBottom)
            .WithDefender(defenderCenter, GridPosition.FrontCenter)
            .WithDefender(defenderTop, GridPosition.FrontTop)
            .WithRandom(new TestSequenceRandomProvider(1, 1, 1, 1, 1, 1, 1))
            .Build();

        var preview = engine.DispatchCommand(new BattleGetAttackInfoCommand(attacker.Id) { IncludeChances = true }, dryRun: true);
        var chances = preview.Data!.AttackInfos.Single(info => info.Target == new BattleAttackUnitTarget(defenderCenter.Id)).Chances;
        Assert.That(chances.Single().TargetId, Is.EqualTo(defenderCenter.Id));

        engine.CheckCommand(new BattleAttackCommand(attacker.Id, new BattleAttackUnitTarget(defenderCenter.Id)), [
            new BattleUnitAttackEvent(attacker.Id, new BattleAttackUnitTarget(defenderCenter.Id), [attackerDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(attacker.Id, defenderCenter.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, defenderCenter.Id, attackerDefinition.Attack.Id, 5),
            new BattleUnitAttackedEvent(attacker.Id, defenderTop.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, defenderTop.Id, attackerDefinition.Attack.Id, 5),
            new BattleUnitTurnEndingEvent(attacker.Id),
            new BattleUnitTurnEndedEvent(attacker.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(defenderBottom.Id, BattleUnitTurnType.Normal))
        ]);

        Assert.That(engine.State, Is.EqualTo(new BattleState(
            AttackerGrid: new UnitGrid<BattleUnit>.Builder()
                .Place(attacker, GridPosition.FrontBottom, false)
                .Build(),
            DefenderGrid: new UnitGrid<BattleUnit>.Builder()
                .Place(defenderBottom, GridPosition.FrontBottom, false)
                .Place(defenderCenter with { Hitpoints = 5 }, GridPosition.FrontCenter, false)
                .Place(defenderTop with { Hitpoints = 5 }, GridPosition.FrontTop, false)
                .Build(),
            CurrentUnitTurn: new BattleUnitTurn(defenderBottom.Id, BattleUnitTurnType.Normal),
            TurnQueue: [new BattleUnitTurn(defenderCenter.Id, BattleUnitTurnType.Normal), new BattleUnitTurn(defenderTop.Id, BattleUnitTurnType.Normal)],
            WaitingQueue: [],
            Items: [],
            CurrentRound: BattleRound.Normal(1),
            Outcome: null,
            Modifiers: BattleModifiers.None,
            Info: TestHelpers.SimpleBattleInfo())));
    }

    [Test]
    public void ChainedRandomPickTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("chain", maxHitpoints: 10, initiative: 50, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(
                new UnitAttackDefinitionId("chain"),
                initiative: 50,
                damage: 5,
                accuracy: 100,
                reach: new UnitAttackReach(
                    false,
                    UnitAttackRange.Any,
                    new UnitAttackArea.RandomPick(UnitAttackPickType.Neighbor, 2, null, true, 2),
                    3,
                    null,
                    null))
        };
        UnitDefinition defenderBottomDefinition = TestHelpers.SimpleUnitDefinition("enemy_bottom", maxHitpoints: 10, initiative: 40, damage: 5);
        UnitDefinition defenderCenterDefinition = TestHelpers.SimpleUnitDefinition("enemy_center", maxHitpoints: 10, initiative: 30, damage: 5);
        UnitDefinition defenderTopDefinition = TestHelpers.SimpleUnitDefinition("enemy_top", maxHitpoints: 10, initiative: 20, damage: 5);

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 10);
        BattleUnit defenderBottom = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, defenderBottomDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit defenderCenter = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, defenderCenterDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit defenderTop = TestHelpers.SimpleBattleUnit(new BattleUnitId(3), null, defenderTopDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(defenderBottomDefinition)
            .WithDefinition(defenderCenterDefinition)
            .WithDefinition(defenderTopDefinition)
            .WithAttacker(attacker, GridPosition.FrontBottom)
            .WithDefender(defenderBottom, GridPosition.FrontBottom)
            .WithDefender(defenderCenter, GridPosition.FrontCenter)
            .WithDefender(defenderTop, GridPosition.FrontTop)
            .WithRandom(new TestSequenceRandomProvider(0, 0, 1, 1, 1, 1, 1, 1, 1, 1))
            .Build();

        engine.CheckCommand(new BattleAttackCommand(attacker.Id, new BattleAttackUnitTarget(defenderBottom.Id)), [
            new BattleUnitAttackEvent(attacker.Id, new BattleAttackUnitTarget(defenderBottom.Id), [attackerDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(attacker.Id, defenderBottom.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, defenderBottom.Id, attackerDefinition.Attack.Id, 5),
            new BattleUnitAttackedEvent(attacker.Id, defenderCenter.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, defenderCenter.Id, attackerDefinition.Attack.Id, 5),
            new BattleUnitAttackedEvent(attacker.Id, defenderTop.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, defenderTop.Id, attackerDefinition.Attack.Id, 5),
            new BattleUnitTurnEndingEvent(attacker.Id),
            new BattleUnitTurnEndedEvent(attacker.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(defenderBottom.Id, BattleUnitTurnType.Normal))
        ]);

        Assert.That(engine.State, Is.EqualTo(new BattleState(
            AttackerGrid: new UnitGrid<BattleUnit>.Builder()
                .Place(attacker, GridPosition.FrontBottom, false)
                .Build(),
            DefenderGrid: new UnitGrid<BattleUnit>.Builder()
                .Place(defenderBottom with { Hitpoints = 5 }, GridPosition.FrontBottom, false)
                .Place(defenderCenter with { Hitpoints = 5 }, GridPosition.FrontCenter, false)
                .Place(defenderTop with { Hitpoints = 5 }, GridPosition.FrontTop, false)
                .Build(),
            CurrentUnitTurn: new BattleUnitTurn(defenderBottom.Id, BattleUnitTurnType.Normal),
            TurnQueue: [new BattleUnitTurn(defenderCenter.Id, BattleUnitTurnType.Normal), new BattleUnitTurn(defenderTop.Id, BattleUnitTurnType.Normal)],
            WaitingQueue: [],
            Items: [],
            CurrentRound: BattleRound.Normal(1),
            Outcome: null,
            Modifiers: BattleModifiers.None,
            Info: TestHelpers.SimpleBattleInfo())));
    }

    [Test]
    public void LargeUnitRandomPickTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("storm", maxHitpoints: 10, initiative: 50, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(
                new UnitAttackDefinitionId("storm"),
                initiative: 50,
                damage: 5,
                accuracy: 100,
                reach: new UnitAttackReach(
                    false,
                    UnitAttackRange.Any,
                    new UnitAttackArea.RandomPick(UnitAttackPickType.Neighbor, 1, null, false, 2),
                    2,
                    null,
                    null))
        };
        UnitDefinition defenderCenterDefinition = TestHelpers.SimpleUnitDefinition("enemy_center", maxHitpoints: 10, initiative: 40, damage: 5);
        UnitDefinition giantDefinition = TestHelpers.SimpleUnitDefinition("giant", maxHitpoints: 100, initiative: 30, damage: 5) with
        {
            IsLarge = true
        };
        UnitDefinition defenderTopDefinition = TestHelpers.SimpleUnitDefinition("enemy_top", maxHitpoints: 10, initiative: 20, damage: 5);
        UnitDefinition defenderBackDefinition = TestHelpers.SimpleUnitDefinition("enemy_back", maxHitpoints: 10, initiative: 10, damage: 5);

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 10);
        BattleUnit defenderCenter = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, defenderCenterDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit giant = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, giantDefinition.Id, BattleSide.Defender, hitpoints: 100);
        BattleUnit defenderTop = TestHelpers.SimpleBattleUnit(new BattleUnitId(3), null, defenderTopDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit defenderBack = TestHelpers.SimpleBattleUnit(new BattleUnitId(4), null, defenderBackDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(defenderCenterDefinition)
            .WithDefinition(giantDefinition)
            .WithDefinition(defenderTopDefinition)
            .WithDefinition(defenderBackDefinition)
            .WithAttacker(attacker, GridPosition.FrontBottom)
            .WithDefender(defenderCenter, GridPosition.FrontCenter)
            .WithDefender(giant, GridPosition.FrontBottom)
            .WithDefender(defenderTop, GridPosition.FrontTop)
            .WithDefender(defenderBack, GridPosition.BackTop)
            .WithRandom(new TestSequenceRandomProvider(1, 1, 1, 1, 1, 1, 1))
            .Build();

        engine.CheckCommand(new BattleAttackCommand(attacker.Id, new BattleAttackUnitTarget(defenderCenter.Id)), [
            new BattleUnitAttackEvent(attacker.Id, new BattleAttackUnitTarget(defenderCenter.Id), [attackerDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(attacker.Id, defenderCenter.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, defenderCenter.Id, attackerDefinition.Attack.Id, 5),
            new BattleUnitAttackedEvent(attacker.Id, giant.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, giant.Id, attackerDefinition.Attack.Id, 5),
            new BattleUnitTurnEndingEvent(attacker.Id),
            new BattleUnitTurnEndedEvent(attacker.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(defenderCenter.Id, BattleUnitTurnType.Normal))
        ]);

        Assert.That(engine.State, Is.EqualTo(new BattleState(
            AttackerGrid: new UnitGrid<BattleUnit>.Builder()
                .Place(attacker, GridPosition.FrontBottom, false)
                .Build(),
            DefenderGrid: new UnitGrid<BattleUnit>.Builder()
                .Place(defenderCenter with { Hitpoints = 5 }, GridPosition.FrontCenter, false)
                .Place(giant with { Hitpoints = 95 }, GridPosition.FrontBottom, true)
                .Place(defenderTop, GridPosition.FrontTop, false)
                .Place(defenderBack, GridPosition.BackTop, false)
                .Build(),
            CurrentUnitTurn: new BattleUnitTurn(defenderCenter.Id, BattleUnitTurnType.Normal),
            TurnQueue:
            [
                new BattleUnitTurn(giant.Id, BattleUnitTurnType.Normal),
                new BattleUnitTurn(defenderTop.Id, BattleUnitTurnType.Normal),
                new BattleUnitTurn(defenderBack.Id, BattleUnitTurnType.Normal)
            ],
            WaitingQueue: [],
            Items: [],
            CurrentRound: BattleRound.Normal(1),
            Outcome: null,
            Modifiers: BattleModifiers.None,
            Info: TestHelpers.SimpleBattleInfo())));
    }

    [Test]
    public void NearNeighborTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("cleaver", maxHitpoints: 10, initiative: 50, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(
                new UnitAttackDefinitionId("cleaver"),
                initiative: 50,
                damage: 5,
                accuracy: 100,
                reach: new UnitAttackReach(
                    false,
                    UnitAttackRange.Any,
                    new UnitAttackArea.NearNeighbor(),
                    2,
                    null,
                    null))
        };
        UnitDefinition defenderCenterDefinition = TestHelpers.SimpleUnitDefinition("enemy_center", maxHitpoints: 10, initiative: 30, damage: 5);
        UnitDefinition defenderTopDefinition = TestHelpers.SimpleUnitDefinition("enemy_top", maxHitpoints: 10, initiative: 20, damage: 5);

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 10);
        BattleUnit defenderCenter = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, defenderCenterDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit defenderTop = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, defenderTopDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(defenderCenterDefinition)
            .WithDefinition(defenderTopDefinition)
            .WithAttacker(attacker, GridPosition.FrontCenter)
            .WithDefender(defenderCenter, GridPosition.FrontCenter)
            .WithDefender(defenderTop, GridPosition.FrontTop)
            .Build();

        engine.CheckCommand(new BattleAttackCommand(attacker.Id, new BattleAttackUnitTarget(defenderCenter.Id)), [
            new BattleUnitAttackEvent(attacker.Id, new BattleAttackUnitTarget(defenderCenter.Id), [attackerDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(attacker.Id, defenderCenter.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, defenderCenter.Id, attackerDefinition.Attack.Id, 5),
            new BattleUnitAttackedEvent(attacker.Id, defenderTop.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, defenderTop.Id, attackerDefinition.Attack.Id, 5),
            new BattleUnitTurnEndingEvent(attacker.Id),
            new BattleUnitTurnEndedEvent(attacker.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(defenderCenter.Id, BattleUnitTurnType.Normal))
        ]);

        Assert.That(engine.State, Is.EqualTo(new BattleState(
            AttackerGrid: new UnitGrid<BattleUnit>.Builder()
                .Place(attacker, GridPosition.FrontCenter, false)
                .Build(),
            DefenderGrid: new UnitGrid<BattleUnit>.Builder()
                .Place(defenderCenter with { Hitpoints = 5 }, GridPosition.FrontCenter, false)
                .Place(defenderTop with { Hitpoints = 5 }, GridPosition.FrontTop, false)
                .Build(),
            CurrentUnitTurn: new BattleUnitTurn(defenderCenter.Id, BattleUnitTurnType.Normal),
            TurnQueue: [new BattleUnitTurn(defenderTop.Id, BattleUnitTurnType.Normal)],
            WaitingQueue: [],
            Items: [],
            CurrentRound: BattleRound.Normal(1),
            Outcome: null,
            Modifiers: BattleModifiers.None,
            Info: TestHelpers.SimpleBattleInfo())));
    }

    [Test]
    public void BackLineFirstRandomPickTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("cleaver", maxHitpoints: 10, initiative: 50, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(
                new UnitAttackDefinitionId("cleaver"),
                initiative: 50,
                damage: 5,
                accuracy: 100,
                reach: new UnitAttackReach(
                    false,
                    UnitAttackRange.Any,
                    new UnitAttackArea.RandomPick(UnitAttackPickType.BackLineFirst, 1, null, false, 1),
                    2,
                    null,
                    null))
        };
        UnitDefinition defenderBottomDefinition = TestHelpers.SimpleUnitDefinition("enemy_bottom", maxHitpoints: 10, initiative: 40, damage: 5);
        UnitDefinition defenderCenterDefinition = TestHelpers.SimpleUnitDefinition("enemy_center", maxHitpoints: 10, initiative: 30, damage: 5);
        UnitDefinition defenderTopDefinition = TestHelpers.SimpleUnitDefinition("enemy_top", maxHitpoints: 10, initiative: 20, damage: 5);

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 10);
        BattleUnit defenderBottom = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, defenderBottomDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit defenderCenter = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, defenderCenterDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit defenderTop = TestHelpers.SimpleBattleUnit(new BattleUnitId(3), null, defenderTopDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(defenderBottomDefinition)
            .WithDefinition(defenderCenterDefinition)
            .WithDefinition(defenderTopDefinition)
            .WithAttacker(attacker, GridPosition.FrontBottom)
            .WithDefender(defenderBottom, GridPosition.FrontBottom)
            .WithDefender(defenderCenter, GridPosition.FrontCenter)
            .WithDefender(defenderTop, GridPosition.BackTop)
            .WithRandom(new TestSequenceRandomProvider(0, 1, 1, 1, 1, 1, 1))
            .Build();

        engine.CheckCommand(new BattleAttackCommand(attacker.Id, new BattleAttackUnitTarget(defenderCenter.Id)), [
            new BattleUnitAttackEvent(attacker.Id, new BattleAttackUnitTarget(defenderCenter.Id), [attackerDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(attacker.Id, defenderCenter.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, defenderCenter.Id, attackerDefinition.Attack.Id, 5),
            new BattleUnitAttackedEvent(attacker.Id, defenderTop.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, defenderTop.Id, attackerDefinition.Attack.Id, 5),
            new BattleUnitTurnEndingEvent(attacker.Id),
            new BattleUnitTurnEndedEvent(attacker.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(defenderBottom.Id, BattleUnitTurnType.Normal))
        ]);

        Assert.That(engine.State, Is.EqualTo(new BattleState(
            AttackerGrid: new UnitGrid<BattleUnit>.Builder()
                .Place(attacker, GridPosition.FrontBottom, false)
                .Build(),
            DefenderGrid: new UnitGrid<BattleUnit>.Builder()
                .Place(defenderBottom, GridPosition.FrontBottom, false)
                .Place(defenderCenter with { Hitpoints = 5 }, GridPosition.FrontCenter, false)
                .Place(defenderTop with { Hitpoints = 5 }, GridPosition.BackTop, false)
                .Build(),
            CurrentUnitTurn: new BattleUnitTurn(defenderBottom.Id, BattleUnitTurnType.Normal),
            TurnQueue: [new BattleUnitTurn(defenderCenter.Id, BattleUnitTurnType.Normal), new BattleUnitTurn(defenderTop.Id, BattleUnitTurnType.Normal)],
            WaitingQueue: [],
            Items: [],
            CurrentRound: BattleRound.Normal(1),
            Outcome: null,
            Modifiers: BattleModifiers.None,
            Info: TestHelpers.SimpleBattleInfo())));
    }

    [Test]
    public void UnweightedRandomPickTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("storm", maxHitpoints: 10, initiative: 50, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(
                new UnitAttackDefinitionId("storm"),
                initiative: 50,
                damage: 5,
                accuracy: 100,
                reach: new UnitAttackReach(
                    false,
                    UnitAttackRange.Any,
                    new UnitAttackArea.RandomPick(UnitAttackPickType.Neighbor, 1, null, false, 1),
                    2,
                    null,
                    null))
        };
        UnitDefinition defenderCenterDefinition = TestHelpers.SimpleUnitDefinition("enemy_center", maxHitpoints: 10, initiative: 40, damage: 5);
        UnitDefinition giantDefinition = TestHelpers.SimpleUnitDefinition("giant", maxHitpoints: 100, initiative: 30, damage: 5) with
        {
            IsLarge = true
        };
        UnitDefinition defenderTopDefinition = TestHelpers.SimpleUnitDefinition("enemy_top", maxHitpoints: 10, initiative: 20, damage: 5);
        UnitDefinition defenderBackDefinition = TestHelpers.SimpleUnitDefinition("enemy_back", maxHitpoints: 10, initiative: 10, damage: 5);

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 10);
        BattleUnit defenderCenter = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, defenderCenterDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit giant = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, giantDefinition.Id, BattleSide.Defender, hitpoints: 100);
        BattleUnit defenderTop = TestHelpers.SimpleBattleUnit(new BattleUnitId(3), null, defenderTopDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit defenderBack = TestHelpers.SimpleBattleUnit(new BattleUnitId(4), null, defenderBackDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(defenderCenterDefinition)
            .WithDefinition(giantDefinition)
            .WithDefinition(defenderTopDefinition)
            .WithDefinition(defenderBackDefinition)
            .WithAttacker(attacker, GridPosition.FrontBottom)
            .WithDefender(defenderCenter, GridPosition.FrontCenter)
            .WithDefender(giant, GridPosition.FrontBottom)
            .WithDefender(defenderTop, GridPosition.FrontTop)
            .WithDefender(defenderBack, GridPosition.BackTop)
            .WithRandom(new TestSequenceRandomProvider(1, 1, 1, 1, 1, 1, 1))
            .Build();

        engine.CheckCommand(new BattleAttackCommand(attacker.Id, new BattleAttackUnitTarget(defenderCenter.Id)), [
            new BattleUnitAttackEvent(attacker.Id, new BattleAttackUnitTarget(defenderCenter.Id), [attackerDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(attacker.Id, defenderCenter.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, defenderCenter.Id, attackerDefinition.Attack.Id, 5),
            new BattleUnitAttackedEvent(attacker.Id, defenderTop.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, defenderTop.Id, attackerDefinition.Attack.Id, 5),
            new BattleUnitTurnEndingEvent(attacker.Id),
            new BattleUnitTurnEndedEvent(attacker.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(defenderCenter.Id, BattleUnitTurnType.Normal))
        ]);

        Assert.That(engine.State, Is.EqualTo(new BattleState(
            AttackerGrid: new UnitGrid<BattleUnit>.Builder()
                .Place(attacker, GridPosition.FrontBottom, false)
                .Build(),
            DefenderGrid: new UnitGrid<BattleUnit>.Builder()
                .Place(defenderCenter with { Hitpoints = 5 }, GridPosition.FrontCenter, false)
                .Place(giant, GridPosition.FrontBottom, true)
                .Place(defenderTop with { Hitpoints = 5 }, GridPosition.FrontTop, false)
                .Place(defenderBack, GridPosition.BackTop, false)
                .Build(),
            CurrentUnitTurn: new BattleUnitTurn(defenderCenter.Id, BattleUnitTurnType.Normal),
            TurnQueue:
            [
                new BattleUnitTurn(giant.Id, BattleUnitTurnType.Normal),
                new BattleUnitTurn(defenderTop.Id, BattleUnitTurnType.Normal),
                new BattleUnitTurn(defenderBack.Id, BattleUnitTurnType.Normal)
            ],
            WaitingQueue: [],
            Items: [],
            CurrentRound: BattleRound.Normal(1),
            Outcome: null,
            Modifiers: BattleModifiers.None,
            Info: TestHelpers.SimpleBattleInfo())));
    }

    [Test]
    public void AnyExceptAttackerRandomPickTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("cleaver", maxHitpoints: 10, initiative: 50, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(
                new UnitAttackDefinitionId("cleaver"),
                initiative: 50,
                damage: 5,
                accuracy: 100,
                reach: new UnitAttackReach(
                    false,
                    UnitAttackRange.Any,
                    new UnitAttackArea.RandomPick(UnitAttackPickType.AnyExceptAttacker, 1, null, false, 1),
                    2,
                    null,
                    null))
        };
        UnitDefinition defenderBottomDefinition = TestHelpers.SimpleUnitDefinition("enemy_bottom", maxHitpoints: 10, initiative: 40, damage: 5);
        UnitDefinition defenderCenterDefinition = TestHelpers.SimpleUnitDefinition("enemy_center", maxHitpoints: 10, initiative: 30, damage: 5);
        UnitDefinition defenderTopDefinition = TestHelpers.SimpleUnitDefinition("enemy_top", maxHitpoints: 10, initiative: 20, damage: 5);

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 10);
        BattleUnit defenderBottom = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, defenderBottomDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit defenderCenter = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, defenderCenterDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit defenderTop = TestHelpers.SimpleBattleUnit(new BattleUnitId(3), null, defenderTopDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(defenderBottomDefinition)
            .WithDefinition(defenderCenterDefinition)
            .WithDefinition(defenderTopDefinition)
            .WithAttacker(attacker, GridPosition.FrontBottom)
            .WithDefender(defenderBottom, GridPosition.FrontBottom)
            .WithDefender(defenderCenter, GridPosition.FrontCenter)
            .WithDefender(defenderTop, GridPosition.FrontTop)
            .WithRandom(new TestSequenceRandomProvider(1, 1, 1, 1, 1, 1, 1))
            .Build();

        engine.CheckCommand(new BattleAttackCommand(attacker.Id, new BattleAttackUnitTarget(defenderCenter.Id)), [
            new BattleUnitAttackEvent(attacker.Id, new BattleAttackUnitTarget(defenderCenter.Id), [attackerDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(attacker.Id, defenderCenter.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, defenderCenter.Id, attackerDefinition.Attack.Id, 5),
            new BattleUnitAttackedEvent(attacker.Id, defenderTop.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, defenderTop.Id, attackerDefinition.Attack.Id, 5),
            new BattleUnitTurnEndingEvent(attacker.Id),
            new BattleUnitTurnEndedEvent(attacker.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(defenderBottom.Id, BattleUnitTurnType.Normal))
        ]);

        Assert.That(engine.State, Is.EqualTo(new BattleState(
            AttackerGrid: new UnitGrid<BattleUnit>.Builder()
                .Place(attacker, GridPosition.FrontBottom, false)
                .Build(),
            DefenderGrid: new UnitGrid<BattleUnit>.Builder()
                .Place(defenderBottom, GridPosition.FrontBottom, false)
                .Place(defenderCenter with { Hitpoints = 5 }, GridPosition.FrontCenter, false)
                .Place(defenderTop with { Hitpoints = 5 }, GridPosition.FrontTop, false)
                .Build(),
            CurrentUnitTurn: new BattleUnitTurn(defenderBottom.Id, BattleUnitTurnType.Normal),
            TurnQueue: [new BattleUnitTurn(defenderCenter.Id, BattleUnitTurnType.Normal), new BattleUnitTurn(defenderTop.Id, BattleUnitTurnType.Normal)],
            WaitingQueue: [],
            Items: [],
            CurrentRound: BattleRound.Normal(1),
            Outcome: null,
            Modifiers: BattleModifiers.None,
            Info: TestHelpers.SimpleBattleInfo())));
    }

    [Test]
    public void RandomPickLevelsPerCountTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("storm", maxHitpoints: 10, initiative: 50, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(
                new UnitAttackDefinitionId("storm"),
                initiative: 50,
                damage: 5,
                accuracy: 100,
                reach: new UnitAttackReach(
                    false,
                    UnitAttackRange.Any,
                    new UnitAttackArea.RandomPick(UnitAttackPickType.Any, 1, 3, false, 1),
                    2,
                    null,
                    null))
        };
        UnitDefinition defenderCenterDefinition = TestHelpers.SimpleUnitDefinition("enemy_center", maxHitpoints: 10, initiative: 40, damage: 5);
        UnitDefinition giantDefinition = TestHelpers.SimpleUnitDefinition("giant", maxHitpoints: 100, initiative: 30, damage: 5) with
        {
            IsLarge = true
        };
        UnitDefinition defenderTopDefinition = TestHelpers.SimpleUnitDefinition("enemy_top", maxHitpoints: 10, initiative: 20, damage: 5);
        UnitDefinition defenderBackDefinition = TestHelpers.SimpleUnitDefinition("enemy_back", maxHitpoints: 10, initiative: 10, damage: 5);

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 10) with
        {
            Level = 7
        };
        BattleUnit defenderCenter = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, defenderCenterDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit giant = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, giantDefinition.Id, BattleSide.Defender, hitpoints: 100);
        BattleUnit defenderTop = TestHelpers.SimpleBattleUnit(new BattleUnitId(3), null, defenderTopDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit defenderBack = TestHelpers.SimpleBattleUnit(new BattleUnitId(4), null, defenderBackDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(new UnitDynamicUpgradeDefinition(attackerDefinition.Id, UpgradeChangeLevel: 10, UnitDynamicUpgrade.Empty, UnitDynamicUpgrade.Empty))
            .WithDefinition(defenderCenterDefinition)
            .WithDefinition(giantDefinition)
            .WithDefinition(defenderTopDefinition)
            .WithDefinition(defenderBackDefinition)
            .WithAttacker(attacker, GridPosition.FrontBottom)
            .WithDefender(defenderCenter, GridPosition.FrontCenter)
            .WithDefender(giant, GridPosition.FrontBottom)
            .WithDefender(defenderTop, GridPosition.FrontTop)
            .WithDefender(defenderBack, GridPosition.BackTop)
            .WithRandom(new TestSequenceRandomProvider(1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1))
            .Build();

        engine.CheckCommand(new BattleAttackCommand(attacker.Id, new BattleAttackUnitTarget(defenderCenter.Id)), [
            new BattleUnitAttackEvent(attacker.Id, new BattleAttackUnitTarget(defenderCenter.Id), [attackerDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(attacker.Id, defenderCenter.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, defenderCenter.Id, attackerDefinition.Attack.Id, 5),
            new BattleUnitAttackedEvent(attacker.Id, defenderTop.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, defenderTop.Id, attackerDefinition.Attack.Id, 5),
            new BattleUnitAttackedEvent(attacker.Id, defenderBack.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, defenderBack.Id, attackerDefinition.Attack.Id, 5),
            new BattleUnitTurnEndingEvent(attacker.Id),
            new BattleUnitTurnEndedEvent(attacker.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(defenderCenter.Id, BattleUnitTurnType.Normal))
        ]);

        Assert.That(engine.State, Is.EqualTo(new BattleState(
            AttackerGrid: new UnitGrid<BattleUnit>.Builder()
                .Place(attacker, GridPosition.FrontBottom, false)
                .Build(),
            DefenderGrid: new UnitGrid<BattleUnit>.Builder()
                .Place(defenderCenter with { Hitpoints = 5 }, GridPosition.FrontCenter, false)
                .Place(giant, GridPosition.FrontBottom, true)
                .Place(defenderTop with { Hitpoints = 5 }, GridPosition.FrontTop, false)
                .Place(defenderBack with { Hitpoints = 5 }, GridPosition.BackTop, false)
                .Build(),
            CurrentUnitTurn: new BattleUnitTurn(defenderCenter.Id, BattleUnitTurnType.Normal),
            TurnQueue:
            [
                new BattleUnitTurn(giant.Id, BattleUnitTurnType.Normal),
                new BattleUnitTurn(defenderTop.Id, BattleUnitTurnType.Normal),
                new BattleUnitTurn(defenderBack.Id, BattleUnitTurnType.Normal)
            ],
            WaitingQueue: [],
            Items: [],
            CurrentRound: BattleRound.Normal(1),
            Outcome: null,
            Modifiers: BattleModifiers.None,
            Info: TestHelpers.SimpleBattleInfo())));
    }

    [Test]
    public void SlowerUnitsTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("wolf", maxHitpoints: 10, initiative: 50, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(
                new UnitAttackDefinitionId("wolf"),
                initiative: 50,
                damage: 5,
                accuracy: 100,
                reach: new UnitAttackReach(false, UnitAttackRange.Any, new UnitAttackArea.SlowerUnits(5, 50), 2, null, null))
        };
        UnitDefinition defenderFrontDefinition = TestHelpers.SimpleUnitDefinition("enemy_front", maxHitpoints: 10, initiative: 40, damage: 5);
        UnitDefinition defenderBackDefinition = TestHelpers.SimpleUnitDefinition("enemy_back", maxHitpoints: 10, initiative: 49, damage: 5);
        UnitDefinition defenderSlowDefinition = TestHelpers.SimpleUnitDefinition("enemy_slow", maxHitpoints: 10, initiative: 20, damage: 5);

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 10);
        BattleUnit defenderFront = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, defenderFrontDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit defenderBack = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, defenderBackDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit defenderSlow = TestHelpers.SimpleBattleUnit(new BattleUnitId(3), null, defenderSlowDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(defenderFrontDefinition)
            .WithDefinition(defenderBackDefinition)
            .WithDefinition(defenderSlowDefinition)
            .WithAttacker(attacker, GridPosition.FrontBottom)
            .WithDefender(defenderFront, GridPosition.FrontBottom)
            .WithDefender(defenderBack, GridPosition.BackBottom)
            .WithDefender(defenderSlow, GridPosition.FrontTop)
            .WithRandom(new TestSequenceRandomProvider(1, 1, 1, 1, 1, 1, 1, 1, 1))
            .Build();

        engine.CheckCommand(new BattleAttackCommand(attacker.Id, new BattleAttackUnitTarget(defenderFront.Id)), [
            new BattleUnitAttackEvent(attacker.Id, new BattleAttackUnitTarget(defenderFront.Id), [attackerDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(attacker.Id, defenderFront.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, defenderFront.Id, attackerDefinition.Attack.Id, 5),
            new BattleUnitAttackedEvent(attacker.Id, defenderSlow.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, defenderSlow.Id, attackerDefinition.Attack.Id, 5),
            new BattleUnitTurnEndingEvent(attacker.Id),
            new BattleUnitTurnEndedEvent(attacker.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(defenderBack.Id, BattleUnitTurnType.Normal))
        ]);

        Assert.That(engine.State, Is.EqualTo(new BattleState(
            AttackerGrid: new UnitGrid<BattleUnit>.Builder()
                .Place(attacker, GridPosition.FrontBottom, false)
                .Build(),
            DefenderGrid: new UnitGrid<BattleUnit>.Builder()
                .Place(defenderFront with { Hitpoints = 5 }, GridPosition.FrontBottom, false)
                .Place(defenderBack, GridPosition.BackBottom, false)
                .Place(defenderSlow with { Hitpoints = 5 }, GridPosition.FrontTop, false)
                .Build(),
            CurrentUnitTurn: new BattleUnitTurn(defenderBack.Id, BattleUnitTurnType.Normal),
            TurnQueue:
            [
                new BattleUnitTurn(defenderFront.Id, BattleUnitTurnType.Normal),
                new BattleUnitTurn(defenderSlow.Id, BattleUnitTurnType.Normal)
            ],
            WaitingQueue: [],
            Items: [],
            CurrentRound: BattleRound.Normal(1),
            Outcome: null,
            Modifiers: BattleModifiers.None,
            Info: TestHelpers.SimpleBattleInfo())));
    }

    [Test]
    public void SlowerUnitsMissTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("wolf", maxHitpoints: 10, initiative: 50, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(
                new UnitAttackDefinitionId("wolf"),
                initiative: 50,
                damage: 5,
                accuracy: 100,
                reach: new UnitAttackReach(false, UnitAttackRange.Any, new UnitAttackArea.SlowerUnits(5, 50), 2, null, null))
        };
        UnitDefinition defenderFrontDefinition = TestHelpers.SimpleUnitDefinition("enemy_front", maxHitpoints: 10, initiative: 40, damage: 5);
        UnitDefinition defenderBackDefinition = TestHelpers.SimpleUnitDefinition("enemy_back", maxHitpoints: 10, initiative: 49, damage: 5);
        UnitDefinition defenderSlowDefinition = TestHelpers.SimpleUnitDefinition("enemy_slow", maxHitpoints: 10, initiative: 20, damage: 5);

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 10);
        BattleUnit defenderFront = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, defenderFrontDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit defenderBack = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, defenderBackDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit defenderSlow = TestHelpers.SimpleBattleUnit(new BattleUnitId(3), null, defenderSlowDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(defenderFrontDefinition)
            .WithDefinition(defenderBackDefinition)
            .WithDefinition(defenderSlowDefinition)
            .WithAttacker(attacker, GridPosition.FrontBottom)
            .WithDefender(defenderFront, GridPosition.FrontBottom)
            .WithDefender(defenderBack, GridPosition.BackBottom)
            .WithDefender(defenderSlow, GridPosition.FrontTop)
            .WithRandom(new TestSequenceRandomProvider(30, 30, 1, 1, 1, 1, 1))
            .Build();

        engine.CheckCommand(new BattleAttackCommand(attacker.Id, new BattleAttackUnitTarget(defenderFront.Id)), [
            new BattleUnitAttackEvent(attacker.Id, new BattleAttackUnitTarget(defenderFront.Id), [attackerDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(attacker.Id, defenderFront.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, defenderFront.Id, attackerDefinition.Attack.Id, 5),
            new BattleUnitTurnEndingEvent(attacker.Id),
            new BattleUnitTurnEndedEvent(attacker.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(defenderBack.Id, BattleUnitTurnType.Normal))
        ]);

        Assert.That(engine.State, Is.EqualTo(new BattleState(
            AttackerGrid: new UnitGrid<BattleUnit>.Builder()
                .Place(attacker, GridPosition.FrontBottom, false)
                .Build(),
            DefenderGrid: new UnitGrid<BattleUnit>.Builder()
                .Place(defenderFront with { Hitpoints = 5 }, GridPosition.FrontBottom, false)
                .Place(defenderBack, GridPosition.BackBottom, false)
                .Place(defenderSlow, GridPosition.FrontTop, false)
                .Build(),
            CurrentUnitTurn: new BattleUnitTurn(defenderBack.Id, BattleUnitTurnType.Normal),
            TurnQueue:
            [
                new BattleUnitTurn(defenderFront.Id, BattleUnitTurnType.Normal),
                new BattleUnitTurn(defenderSlow.Id, BattleUnitTurnType.Normal)
            ],
            WaitingQueue: [],
            Items: [],
            CurrentRound: BattleRound.Normal(1),
            Outcome: null,
            Modifiers: BattleModifiers.None,
            Info: TestHelpers.SimpleBattleInfo())));
    }

    [Test]
    public void ModifierStatusUnitsTest()
    {
        UnitModifierDefinition modifier = TestHelpers.SimpleModifier("modifier") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { AttackStatusUnits = [new UnitAttackStatusUnits(UnitAttackType.Poison, 100)] }
        };
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("hunter", maxHitpoints: 10, initiative: 50, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("hunter"), initiative: 50, damage: 5, accuracy: 100, reach: UnitAttackReach.Any)
        };
        UnitDefinition defenderBottomDefinition = TestHelpers.SimpleUnitDefinition("enemy_bottom", maxHitpoints: 10, initiative: 40, damage: 5);
        UnitDefinition defenderCenterDefinition = TestHelpers.SimpleUnitDefinition("enemy_center", maxHitpoints: 10, initiative: 30, damage: 5);
        UnitDefinition defenderTopDefinition = TestHelpers.SimpleUnitDefinition("enemy_top", maxHitpoints: 10, initiative: 20, damage: 5);

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 10) with
        {
            Modifiers = [UnitModifier.Permanent(modifier.Id)]
        };
        BattleUnit defenderBottom = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, defenderBottomDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit defenderCenter = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, defenderCenterDefinition.Id, BattleSide.Defender, hitpoints: 10) with
        {
            StatusEffects = [new BattlePoisonStatusEffect(2, 3)]
        };
        BattleUnit defenderTop = TestHelpers.SimpleBattleUnit(new BattleUnitId(3), null, defenderTopDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(defenderBottomDefinition)
            .WithDefinition(defenderCenterDefinition)
            .WithDefinition(defenderTopDefinition)
            .WithDefinition(modifier)
            .WithAttacker(attacker, GridPosition.FrontBottom)
            .WithDefender(defenderBottom, GridPosition.FrontBottom)
            .WithDefender(defenderCenter, GridPosition.FrontCenter)
            .WithDefender(defenderTop, GridPosition.FrontTop)
            .WithRandom(new TestSequenceRandomProvider(1, 1, 1, 1, 1, 1, 1))
            .Build();

        engine.CheckCommand(new BattleAttackCommand(attacker.Id, new BattleAttackUnitTarget(defenderBottom.Id)), [
            new BattleUnitAttackEvent(attacker.Id, new BattleAttackUnitTarget(defenderBottom.Id), [attackerDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(attacker.Id, defenderBottom.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, defenderBottom.Id, attackerDefinition.Attack.Id, 5),
            new BattleUnitAttackedEvent(attacker.Id, defenderCenter.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, defenderCenter.Id, attackerDefinition.Attack.Id, 5),
            new BattleUnitTurnEndingEvent(attacker.Id),
            new BattleUnitTurnEndedEvent(attacker.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(defenderBottom.Id, BattleUnitTurnType.Normal))
        ]);

        Assert.That(engine.State, Is.EqualTo(new BattleState(
            AttackerGrid: new UnitGrid<BattleUnit>.Builder()
                .Place(attacker, GridPosition.FrontBottom, false)
                .Build(),
            DefenderGrid: new UnitGrid<BattleUnit>.Builder()
                .Place(defenderBottom with { Hitpoints = 5 }, GridPosition.FrontBottom, false)
                .Place(defenderCenter with { Hitpoints = 5 }, GridPosition.FrontCenter, false)
                .Place(defenderTop, GridPosition.FrontTop, false)
                .Build(),
            CurrentUnitTurn: new BattleUnitTurn(defenderBottom.Id, BattleUnitTurnType.Normal),
            TurnQueue: [new BattleUnitTurn(defenderCenter.Id, BattleUnitTurnType.Normal), new BattleUnitTurn(defenderTop.Id, BattleUnitTurnType.Normal)],
            WaitingQueue: [],
            Items: [],
            CurrentRound: BattleRound.Normal(1),
            Outcome: null,
            Modifiers: BattleModifiers.None,
            Info: TestHelpers.SimpleBattleInfo())));
    }

    [Test]
    public void ModifierStatusUnitsChanceTest()
    {
        UnitModifierDefinition modifier = TestHelpers.SimpleModifier("modifier") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { AttackStatusUnits = [new UnitAttackStatusUnits(UnitAttackType.Poison, 50)] }
        };
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("hunter", maxHitpoints: 10, initiative: 50, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("hunter"), initiative: 50, damage: 5, accuracy: 100, reach: UnitAttackReach.Any)
        };
        UnitDefinition defenderBottomDefinition = TestHelpers.SimpleUnitDefinition("enemy_bottom", maxHitpoints: 10, initiative: 40, damage: 5);
        UnitDefinition defenderCenterDefinition = TestHelpers.SimpleUnitDefinition("enemy_center", maxHitpoints: 10, initiative: 30, damage: 5);
        UnitDefinition defenderTopDefinition = TestHelpers.SimpleUnitDefinition("enemy_top", maxHitpoints: 10, initiative: 20, damage: 5);

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 10) with
        {
            Modifiers = [UnitModifier.Permanent(modifier.Id)]
        };
        BattleUnit defenderBottom = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, defenderBottomDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit defenderCenter = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, defenderCenterDefinition.Id, BattleSide.Defender, hitpoints: 10) with
        {
            StatusEffects = [new BattlePoisonStatusEffect(2, 3)]
        };
        BattleUnit defenderTop = TestHelpers.SimpleBattleUnit(new BattleUnitId(3), null, defenderTopDefinition.Id, BattleSide.Defender, hitpoints: 10) with
        {
            StatusEffects = [new BattlePoisonStatusEffect(2, 3)]
        };

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(defenderBottomDefinition)
            .WithDefinition(defenderCenterDefinition)
            .WithDefinition(defenderTopDefinition)
            .WithDefinition(modifier)
            .WithAttacker(attacker, GridPosition.FrontBottom)
            .WithDefender(defenderBottom, GridPosition.FrontBottom)
            .WithDefender(defenderCenter, GridPosition.FrontCenter)
            .WithDefender(defenderTop, GridPosition.FrontTop)
            .WithRandom(new TestSequenceRandomProvider(49, 50, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1))
            .Build();

        engine.CheckCommand(new BattleAttackCommand(attacker.Id, new BattleAttackUnitTarget(defenderBottom.Id)), [
            new BattleUnitAttackEvent(attacker.Id, new BattleAttackUnitTarget(defenderBottom.Id), [attackerDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(attacker.Id, defenderBottom.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, defenderBottom.Id, attackerDefinition.Attack.Id, 5),
            new BattleUnitAttackedEvent(attacker.Id, defenderCenter.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, defenderCenter.Id, attackerDefinition.Attack.Id, 5),
            new BattleUnitTurnEndingEvent(attacker.Id),
            new BattleUnitTurnEndedEvent(attacker.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(defenderBottom.Id, BattleUnitTurnType.Normal))
        ]);

        Assert.That(engine.State, Is.EqualTo(new BattleState(
            AttackerGrid: new UnitGrid<BattleUnit>.Builder()
                .Place(attacker, GridPosition.FrontBottom, false)
                .Build(),
            DefenderGrid: new UnitGrid<BattleUnit>.Builder()
                .Place(defenderBottom with { Hitpoints = 5 }, GridPosition.FrontBottom, false)
                .Place(defenderCenter with { Hitpoints = 5 }, GridPosition.FrontCenter, false)
                .Place(defenderTop, GridPosition.FrontTop, false)
                .Build(),
            CurrentUnitTurn: new BattleUnitTurn(defenderBottom.Id, BattleUnitTurnType.Normal),
            TurnQueue: [new BattleUnitTurn(defenderCenter.Id, BattleUnitTurnType.Normal), new BattleUnitTurn(defenderTop.Id, BattleUnitTurnType.Normal)],
            WaitingQueue: [],
            Items: [],
            CurrentRound: BattleRound.Normal(1),
            Outcome: null,
            Modifiers: BattleModifiers.None,
            Info: TestHelpers.SimpleBattleInfo())));
    }

    [Test]
    public void ModifierChancePickTest()
    {
        UnitModifierDefinition modifier = TestHelpers.SimpleModifier("modifier") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { AttackChancePickPercent = 100, AttackWoundChancePickPercent = 2 }
        };
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("hunter", maxHitpoints: 40, initiative: 50, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("hunter"), initiative: 50, damage: 5, accuracy: 100, reach: UnitAttackReach.Any)
        };
        UnitDefinition defenderBottomDefinition = TestHelpers.SimpleUnitDefinition("enemy_bottom", maxHitpoints: 10, initiative: 40, damage: 5);
        UnitDefinition defenderCenterDefinition = TestHelpers.SimpleUnitDefinition("enemy_center", maxHitpoints: 10, initiative: 30, damage: 5) with
        {
            IsLarge = true
        };
        UnitDefinition defenderTopDefinition = TestHelpers.SimpleUnitDefinition("enemy_top", maxHitpoints: 10, initiative: 20, damage: 5);

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 30) with
        {
            Modifiers = [UnitModifier.Permanent(modifier.Id)]
        };
        BattleUnit defenderBottom = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, defenderBottomDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit defenderCenter = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, defenderCenterDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit defenderTop = TestHelpers.SimpleBattleUnit(new BattleUnitId(3), null, defenderTopDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(defenderBottomDefinition)
            .WithDefinition(defenderCenterDefinition)
            .WithDefinition(defenderTopDefinition)
            .WithDefinition(modifier)
            .WithAttacker(attacker, GridPosition.FrontBottom)
            .WithDefender(defenderBottom, GridPosition.FrontBottom)
            .WithDefender(defenderCenter, GridPosition.FrontCenter)
            .WithDefender(defenderTop, GridPosition.FrontTop)
            .WithRandom(new TestSequenceRandomProvider(49, 1, 0, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1))
            .Build();

        engine.CheckCommand(new BattleAttackCommand(attacker.Id, new BattleAttackUnitTarget(defenderBottom.Id)), [
            new BattleUnitAttackEvent(attacker.Id, new BattleAttackUnitTarget(defenderBottom.Id), [attackerDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(attacker.Id, defenderBottom.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, defenderBottom.Id, attackerDefinition.Attack.Id, 5),
            new BattleUnitAttackedEvent(attacker.Id, defenderCenter.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, defenderCenter.Id, attackerDefinition.Attack.Id, 5),
            new BattleUnitAttackedEvent(attacker.Id, defenderTop.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, defenderTop.Id, attackerDefinition.Attack.Id, 5),
            new BattleUnitTurnEndingEvent(attacker.Id),
            new BattleUnitTurnEndedEvent(attacker.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(defenderBottom.Id, BattleUnitTurnType.Normal))
        ]);

        Assert.That(engine.State, Is.EqualTo(new BattleState(
            AttackerGrid: new UnitGrid<BattleUnit>.Builder()
                .Place(attacker, GridPosition.FrontBottom, false)
                .Build(),
            DefenderGrid: new UnitGrid<BattleUnit>.Builder()
                .Place(defenderBottom with { Hitpoints = 5 }, GridPosition.FrontBottom, false)
                .Place(defenderCenter with { Hitpoints = 5 }, GridPosition.FrontCenter, true)
                .Place(defenderTop with { Hitpoints = 5 }, GridPosition.FrontTop, false)
                .Build(),
            CurrentUnitTurn: new BattleUnitTurn(defenderBottom.Id, BattleUnitTurnType.Normal),
            TurnQueue: [new BattleUnitTurn(defenderCenter.Id, BattleUnitTurnType.Normal), new BattleUnitTurn(defenderTop.Id, BattleUnitTurnType.Normal)],
            WaitingQueue: [],
            Items: [],
            CurrentRound: BattleRound.Normal(1),
            Outcome: null,
            Modifiers: BattleModifiers.None,
            Info: TestHelpers.SimpleBattleInfo())));
    }

    [Test]
    public void NearLineTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("volley", maxHitpoints: 10, initiative: 50, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(
                new UnitAttackDefinitionId("volley"),
                initiative: 50,
                damage: 5,
                accuracy: 100,
                reach: new UnitAttackReach(
                    false,
                    UnitAttackRange.NearFlank,
                    new UnitAttackArea.NearLine(),
                    3,
                    null,
                    null))
        };
        UnitDefinition defenderBottomDefinition = TestHelpers.SimpleUnitDefinition("enemy_bottom", maxHitpoints: 10, initiative: 40, damage: 5);
        UnitDefinition defenderCenterDefinition = TestHelpers.SimpleUnitDefinition("enemy_center", maxHitpoints: 10, initiative: 30, damage: 5);
        UnitDefinition defenderTopDefinition = TestHelpers.SimpleUnitDefinition("enemy_top", maxHitpoints: 10, initiative: 20, damage: 5);
        UnitDefinition defenderBackDefinition = TestHelpers.SimpleUnitDefinition("enemy_back", maxHitpoints: 10, initiative: 10, damage: 5);

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 10);
        BattleUnit defenderBottom = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, defenderBottomDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit defenderCenter = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, defenderCenterDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit defenderTop = TestHelpers.SimpleBattleUnit(new BattleUnitId(3), null, defenderTopDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit defenderBack = TestHelpers.SimpleBattleUnit(new BattleUnitId(4), null, defenderBackDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(defenderBottomDefinition)
            .WithDefinition(defenderCenterDefinition)
            .WithDefinition(defenderTopDefinition)
            .WithDefinition(defenderBackDefinition)
            .WithAttacker(attacker, GridPosition.FrontBottom)
            .WithDefender(defenderBottom, GridPosition.FrontBottom)
            .WithDefender(defenderCenter, GridPosition.FrontCenter)
            .WithDefender(defenderTop, GridPosition.FrontTop)
            .WithDefender(defenderBack, GridPosition.BackCenter)
            .Build();

        engine.CheckCommand(new BattleAttackCommand(attacker.Id, new BattleAttackUnitTarget(defenderCenter.Id)), [
            new BattleUnitAttackEvent(attacker.Id, new BattleAttackUnitTarget(defenderCenter.Id), [attackerDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(attacker.Id, defenderCenter.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, defenderCenter.Id, attackerDefinition.Attack.Id, 5),
            new BattleUnitAttackedEvent(attacker.Id, defenderBottom.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, defenderBottom.Id, attackerDefinition.Attack.Id, 5),
            new BattleUnitTurnEndingEvent(attacker.Id),
            new BattleUnitTurnEndedEvent(attacker.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(defenderBottom.Id, BattleUnitTurnType.Normal))
        ]);

        Assert.That(engine.State, Is.EqualTo(new BattleState(
            AttackerGrid: new UnitGrid<BattleUnit>.Builder()
                .Place(attacker, GridPosition.FrontBottom, false)
                .Build(),
            DefenderGrid: new UnitGrid<BattleUnit>.Builder()
                .Place(defenderBottom with { Hitpoints = 5 }, GridPosition.FrontBottom, false)
                .Place(defenderCenter with { Hitpoints = 5 }, GridPosition.FrontCenter, false)
                .Place(defenderTop, GridPosition.FrontTop, false)
                .Place(defenderBack, GridPosition.BackCenter, false)
                .Build(),
            CurrentUnitTurn: new BattleUnitTurn(defenderBottom.Id, BattleUnitTurnType.Normal),
            TurnQueue:
            [
                new BattleUnitTurn(defenderCenter.Id, BattleUnitTurnType.Normal),
                new BattleUnitTurn(defenderTop.Id, BattleUnitTurnType.Normal),
                new BattleUnitTurn(defenderBack.Id, BattleUnitTurnType.Normal)
            ],
            WaitingQueue: [],
            Items: [],
            CurrentRound: BattleRound.Normal(1),
            Outcome: null,
            Modifiers: BattleModifiers.None,
            Info: TestHelpers.SimpleBattleInfo())));
    }

    [Test]
    public void NearestLineOrAllTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("barrage", maxHitpoints: 10, initiative: 50, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(
                new UnitAttackDefinitionId("barrage"),
                initiative: 50,
                damage: 5,
                accuracy: 100,
                reach: new UnitAttackReach(
                    false,
                    UnitAttackRange.Any,
                    new UnitAttackArea.NearestLineOrAll(),
                    6,
                    null,
                    null))
        };
        UnitDefinition allyDefinition = TestHelpers.SimpleUnitDefinition("ally", maxHitpoints: 10, initiative: 45, damage: 5);
        UnitDefinition defenderFrontDefinition = TestHelpers.SimpleUnitDefinition("enemy_front", maxHitpoints: 10, initiative: 40, damage: 5);
        UnitDefinition defenderCenterDefinition = TestHelpers.SimpleUnitDefinition("enemy_center", maxHitpoints: 10, initiative: 30, damage: 5);
        UnitDefinition defenderTopDefinition = TestHelpers.SimpleUnitDefinition("enemy_top", maxHitpoints: 10, initiative: 20, damage: 5);

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 10);
        BattleUnit ally = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, allyDefinition.Id, BattleSide.Attacker, hitpoints: 10);
        BattleUnit defenderFront = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, defenderFrontDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit defenderCenter = TestHelpers.SimpleBattleUnit(new BattleUnitId(3), null, defenderCenterDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit defenderTop = TestHelpers.SimpleBattleUnit(new BattleUnitId(4), null, defenderTopDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(allyDefinition)
            .WithDefinition(defenderFrontDefinition)
            .WithDefinition(defenderCenterDefinition)
            .WithDefinition(defenderTopDefinition)
            .WithAttacker(attacker, GridPosition.BackBottom)
            .WithAttacker(ally, GridPosition.FrontBottom)
            .WithDefender(defenderFront, GridPosition.FrontBottom)
            .WithDefender(defenderCenter, GridPosition.BackCenter)
            .WithDefender(defenderTop, GridPosition.BackTop)
            .Build();

        engine.CheckCommand(new BattleAttackCommand(attacker.Id, new BattleAttackUnitTarget(defenderTop.Id)), [
            new BattleUnitAttackEvent(attacker.Id, new BattleAttackUnitTarget(defenderTop.Id), [attackerDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(attacker.Id, defenderTop.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, defenderTop.Id, attackerDefinition.Attack.Id, 5),
            new BattleUnitAttackedEvent(attacker.Id, defenderFront.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, defenderFront.Id, attackerDefinition.Attack.Id, 5),
            new BattleUnitTurnEndingEvent(attacker.Id),
            new BattleUnitTurnEndedEvent(attacker.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(ally.Id, BattleUnitTurnType.Normal))
        ]);

        Assert.That(engine.State, Is.EqualTo(new BattleState(
            AttackerGrid: new UnitGrid<BattleUnit>.Builder()
                .Place(attacker, GridPosition.BackBottom, false)
                .Place(ally, GridPosition.FrontBottom, false)
                .Build(),
            DefenderGrid: new UnitGrid<BattleUnit>.Builder()
                .Place(defenderFront with { Hitpoints = 5 }, GridPosition.FrontBottom, false)
                .Place(defenderCenter, GridPosition.BackCenter, false)
                .Place(defenderTop with { Hitpoints = 5 }, GridPosition.BackTop, false)
                .Build(),
            CurrentUnitTurn: new BattleUnitTurn(ally.Id, BattleUnitTurnType.Normal),
            TurnQueue:
            [
                new BattleUnitTurn(defenderFront.Id, BattleUnitTurnType.Normal),
                new BattleUnitTurn(defenderCenter.Id, BattleUnitTurnType.Normal),
                new BattleUnitTurn(defenderTop.Id, BattleUnitTurnType.Normal)
            ],
            WaitingQueue: [],
            Items: [],
            CurrentRound: BattleRound.Normal(1),
            Outcome: null,
            Modifiers: BattleModifiers.None,
            Info: TestHelpers.SimpleBattleInfo())));
    }

    [Test]
    public void NearestLineOrAllFrontLineTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("barrage", maxHitpoints: 10, initiative: 50, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(
                new UnitAttackDefinitionId("barrage"),
                initiative: 50,
                damage: 5,
                accuracy: 100,
                reach: new UnitAttackReach(
                    false,
                    UnitAttackRange.Any,
                    new UnitAttackArea.NearestLineOrAll(),
                    6,
                    null,
                    null))
        };
        UnitDefinition defenderFrontDefinition = TestHelpers.SimpleUnitDefinition("enemy_front", maxHitpoints: 10, initiative: 40, damage: 5);
        UnitDefinition defenderCenterDefinition = TestHelpers.SimpleUnitDefinition("enemy_center", maxHitpoints: 10, initiative: 30, damage: 5);
        UnitDefinition defenderTopDefinition = TestHelpers.SimpleUnitDefinition("enemy_top", maxHitpoints: 10, initiative: 20, damage: 5);

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 10);
        BattleUnit defenderFront = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, defenderFrontDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit defenderCenter = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, defenderCenterDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit defenderTop = TestHelpers.SimpleBattleUnit(new BattleUnitId(3), null, defenderTopDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(defenderFrontDefinition)
            .WithDefinition(defenderCenterDefinition)
            .WithDefinition(defenderTopDefinition)
            .WithAttacker(attacker, GridPosition.FrontBottom)
            .WithDefender(defenderFront, GridPosition.FrontBottom)
            .WithDefender(defenderCenter, GridPosition.BackCenter)
            .WithDefender(defenderTop, GridPosition.BackTop)
            .Build();

        engine.CheckCommand(new BattleAttackCommand(attacker.Id, new BattleAttackUnitTarget(defenderTop.Id)), [
            new BattleUnitAttackEvent(attacker.Id, new BattleAttackUnitTarget(defenderTop.Id), [attackerDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(attacker.Id, defenderTop.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, defenderTop.Id, attackerDefinition.Attack.Id, 5),
            new BattleUnitAttackedEvent(attacker.Id, defenderFront.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, defenderFront.Id, attackerDefinition.Attack.Id, 5),
            new BattleUnitAttackedEvent(attacker.Id, defenderCenter.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, defenderCenter.Id, attackerDefinition.Attack.Id, 5),
            new BattleUnitTurnEndingEvent(attacker.Id),
            new BattleUnitTurnEndedEvent(attacker.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(defenderFront.Id, BattleUnitTurnType.Normal))
        ]);

        Assert.That(engine.State, Is.EqualTo(new BattleState(
            AttackerGrid: new UnitGrid<BattleUnit>.Builder()
                .Place(attacker, GridPosition.FrontBottom, false)
                .Build(),
            DefenderGrid: new UnitGrid<BattleUnit>.Builder()
                .Place(defenderFront with { Hitpoints = 5 }, GridPosition.FrontBottom, false)
                .Place(defenderCenter with { Hitpoints = 5 }, GridPosition.BackCenter, false)
                .Place(defenderTop with { Hitpoints = 5 }, GridPosition.BackTop, false)
                .Build(),
            CurrentUnitTurn: new BattleUnitTurn(defenderFront.Id, BattleUnitTurnType.Normal),
            TurnQueue: [new BattleUnitTurn(defenderCenter.Id, BattleUnitTurnType.Normal), new BattleUnitTurn(defenderTop.Id, BattleUnitTurnType.Normal)],
            WaitingQueue: [],
            Items: [],
            CurrentRound: BattleRound.Normal(1),
            Outcome: null,
            Modifiers: BattleModifiers.None,
            Info: TestHelpers.SimpleBattleInfo())));
    }

    [Test]
    public void BothLinesRandomPickTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("storm", maxHitpoints: 10, initiative: 50, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(
                new UnitAttackDefinitionId("storm"),
                initiative: 50,
                damage: 5,
                accuracy: 100,
                reach: new UnitAttackReach(
                    false,
                    UnitAttackRange.Any,
                    new UnitAttackArea.RandomPick(UnitAttackPickType.LineNeighborBothLines, 1, null, false, 1),
                    2,
                    null,
                    null))
        };
        UnitDefinition giantDefinition = TestHelpers.SimpleUnitDefinition("giant", maxHitpoints: 100, initiative: 30, damage: 5) with
        {
            IsLarge = true
        };
        UnitDefinition defenderBackDefinition = TestHelpers.SimpleUnitDefinition("enemy_back", maxHitpoints: 10, initiative: 20, damage: 5);
        UnitDefinition defenderTopDefinition = TestHelpers.SimpleUnitDefinition("enemy_top", maxHitpoints: 10, initiative: 10, damage: 5);

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 10);
        BattleUnit giant = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, giantDefinition.Id, BattleSide.Defender, hitpoints: 100);
        BattleUnit defenderBack = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, defenderBackDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit defenderTop = TestHelpers.SimpleBattleUnit(new BattleUnitId(3), null, defenderTopDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(giantDefinition)
            .WithDefinition(defenderBackDefinition)
            .WithDefinition(defenderTopDefinition)
            .WithAttacker(attacker, GridPosition.FrontBottom)
            .WithDefender(giant, GridPosition.FrontBottom)
            .WithDefender(defenderBack, GridPosition.BackCenter)
            .WithDefender(defenderTop, GridPosition.FrontTop)
            .WithRandom(new TestSequenceRandomProvider(0, 1, 1, 1, 1, 1, 1))
            .Build();

        engine.CheckCommand(new BattleAttackCommand(attacker.Id, new BattleAttackUnitTarget(giant.Id)), [
            new BattleUnitAttackEvent(attacker.Id, new BattleAttackUnitTarget(giant.Id), [attackerDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(attacker.Id, giant.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, giant.Id, attackerDefinition.Attack.Id, 5),
            new BattleUnitAttackedEvent(attacker.Id, defenderBack.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, defenderBack.Id, attackerDefinition.Attack.Id, 5),
            new BattleUnitTurnEndingEvent(attacker.Id),
            new BattleUnitTurnEndedEvent(attacker.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(giant.Id, BattleUnitTurnType.Normal))
        ]);

        Assert.That(engine.State, Is.EqualTo(new BattleState(
            AttackerGrid: new UnitGrid<BattleUnit>.Builder()
                .Place(attacker, GridPosition.FrontBottom, false)
                .Build(),
            DefenderGrid: new UnitGrid<BattleUnit>.Builder()
                .Place(giant with { Hitpoints = 95 }, GridPosition.FrontBottom, true)
                .Place(defenderBack with { Hitpoints = 5 }, GridPosition.BackCenter, false)
                .Place(defenderTop, GridPosition.FrontTop, false)
                .Build(),
            CurrentUnitTurn: new BattleUnitTurn(giant.Id, BattleUnitTurnType.Normal),
            TurnQueue: [new BattleUnitTurn(defenderBack.Id, BattleUnitTurnType.Normal), new BattleUnitTurn(defenderTop.Id, BattleUnitTurnType.Normal)],
            WaitingQueue: [],
            Items: [],
            CurrentRound: BattleRound.Normal(1),
            Outcome: null,
            Modifiers: BattleModifiers.None,
            Info: TestHelpers.SimpleBattleInfo())));
    }

    [Test]
    public void BothLinesRandomPickSmallTargetTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("storm", maxHitpoints: 10, initiative: 50, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(
                new UnitAttackDefinitionId("storm"),
                initiative: 50,
                damage: 5,
                accuracy: 100,
                reach: new UnitAttackReach(
                    false,
                    UnitAttackRange.Any,
                    new UnitAttackArea.RandomPick(UnitAttackPickType.LineNeighborBothLines, 1, null, false, 1),
                    2,
                    null,
                    null))
        };
        UnitDefinition defenderBottomDefinition = TestHelpers.SimpleUnitDefinition("enemy_bottom", maxHitpoints: 10, initiative: 30, damage: 5);
        UnitDefinition defenderBackDefinition = TestHelpers.SimpleUnitDefinition("enemy_back", maxHitpoints: 10, initiative: 20, damage: 5);
        UnitDefinition defenderTopDefinition = TestHelpers.SimpleUnitDefinition("enemy_top", maxHitpoints: 10, initiative: 10, damage: 5);

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 10);
        BattleUnit defenderBottom = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, defenderBottomDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit defenderBack = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, defenderBackDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit defenderTop = TestHelpers.SimpleBattleUnit(new BattleUnitId(3), null, defenderTopDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(defenderBottomDefinition)
            .WithDefinition(defenderBackDefinition)
            .WithDefinition(defenderTopDefinition)
            .WithAttacker(attacker, GridPosition.FrontBottom)
            .WithDefender(defenderBottom, GridPosition.FrontBottom)
            .WithDefender(defenderBack, GridPosition.BackCenter)
            .WithDefender(defenderTop, GridPosition.FrontTop)
            .WithRandom(new TestSequenceRandomProvider(1, 1, 1, 1, 1, 1, 1))
            .Build();

        engine.CheckCommand(new BattleAttackCommand(attacker.Id, new BattleAttackUnitTarget(defenderBottom.Id)), [
            new BattleUnitAttackEvent(attacker.Id, new BattleAttackUnitTarget(defenderBottom.Id), [attackerDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(attacker.Id, defenderBottom.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, defenderBottom.Id, attackerDefinition.Attack.Id, 5),
            new BattleUnitTurnEndingEvent(attacker.Id),
            new BattleUnitTurnEndedEvent(attacker.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(defenderBottom.Id, BattleUnitTurnType.Normal))
        ]);

        Assert.That(engine.State, Is.EqualTo(new BattleState(
            AttackerGrid: new UnitGrid<BattleUnit>.Builder()
                .Place(attacker, GridPosition.FrontBottom, false)
                .Build(),
            DefenderGrid: new UnitGrid<BattleUnit>.Builder()
                .Place(defenderBottom with { Hitpoints = 5 }, GridPosition.FrontBottom, false)
                .Place(defenderBack, GridPosition.BackCenter, false)
                .Place(defenderTop, GridPosition.FrontTop, false)
                .Build(),
            CurrentUnitTurn: new BattleUnitTurn(defenderBottom.Id, BattleUnitTurnType.Normal),
            TurnQueue: [new BattleUnitTurn(defenderBack.Id, BattleUnitTurnType.Normal), new BattleUnitTurn(defenderTop.Id, BattleUnitTurnType.Normal)],
            WaitingQueue: [],
            Items: [],
            CurrentRound: BattleRound.Normal(1),
            Outcome: null,
            Modifiers: BattleModifiers.None,
            Info: TestHelpers.SimpleBattleInfo())));
    }
}
