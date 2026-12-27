namespace Gallean.Engine.Tests;

public sealed class BattleEngineExperienceTests
{
    private static UnitDefinition Fighter(string id, int maxHitpoints, int initiative, int damage, int experienceNextLevel, int experienceKilled)
    {
        return TestHelpers.SimpleUnitDefinition(id, maxHitpoints, initiative, damage) with
        {
            ExperienceNextLevel = experienceNextLevel,
            ExperienceKilled = experienceKilled
        };
    }

    [Test]
    public void DistributeExperienceTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("attacker", maxHitpoints: 10, initiative: 50, damage: 10) with
        {
            PurchaseCost = WorldResourceSet.Empty
        };

        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 10, initiative: 40, damage: 1) with
        {
            PurchaseCost = WorldResourceSet.Empty,
            ExperienceKilled = 5
        };

        BattleUnit attacker1 = new(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, 10, 7, 0, 1, [], [], null, [], null, false);
        BattleUnit attacker2 = new(new BattleUnitId(1), null, attackerDefinition.Id, BattleSide.Attacker, 10, 11, 0, 1, [], [], null, [], null, false);
        BattleUnit defender = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(defenderDefinition)
            .WithAttacker(attacker1, GridPosition.FrontBottom)
            .WithAttacker(attacker2, GridPosition.FrontTop)
            .WithDefender(defender, GridPosition.FrontBottom)
            .Build();

        engine.CheckCommand(new BattleAttackCommand(attacker1.Id, new BattleAttackUnitTarget(defender.Id)), [
            new BattleUnitAttackEvent(attacker1.Id, new BattleAttackUnitTarget(defender.Id), [new UnitAttackDefinitionId("attacker")]),
            new BattleUnitAttackedEvent(attacker1.Id, defender.Id, new UnitAttackDefinitionId("attacker")),
            new BattleUnitAttackHitEvent(attacker1.Id, defender.Id, new UnitAttackDefinitionId("attacker"), 10, 0),
            new BattleUnitDiedEvent(defender.Id),
            new BattleUnitExperienceGainedEvent(attacker1.Id, 2),
            new BattleUnitExperienceGainedEvent(attacker2.Id, 2),
            new BattleUnitTurnEndingEvent(attacker1.Id),
            new BattleRoundEndedEvent(),
            new BattleEndedEvent(BattleSide.Attacker),
            new BattleUnitExperienceGainedEvent(attacker1.Id, 2),
            new BattleUnitExperienceGainedEvent(attacker2.Id, 2)
        ]);

        UnitGrid<BattleUnit> expectedAttackerGrid = new UnitGrid<BattleUnit>.Builder()
            .Place(attacker1 with { ExperienceGained = 2 }, GridPosition.FrontBottom, false)
            .Place(attacker2 with { ExperienceGained = 2 }, GridPosition.FrontTop, false)
            .Build();
        UnitGrid<BattleUnit> expectedDefenderGrid = new UnitGrid<BattleUnit>.Builder()
            .Place(defender with { Hitpoints = 0 }, GridPosition.FrontBottom, false)
            .Build();

        Assert.That(engine.State, Is.EqualTo(new BattleState(
            expectedAttackerGrid,
            expectedDefenderGrid,
            new BattleUnitTurn(attacker1.Id, BattleUnitTurnType.Normal),
            [new BattleUnitTurn(attacker2.Id, BattleUnitTurnType.Normal)],
            [],
            [],
            BattleRound.Normal(1),
            new BattleOutcome(BattleSide.Attacker),
            BattleModifiers.None,
            TestHelpers.SimpleBattleInfo())));
    }

    [Test]
    public void DeadUnitsTest()
    {
        UnitDefinition survivorDefinition = TestHelpers.SimpleUnitDefinition("survivor", maxHitpoints: 10, initiative: 50, damage: 10) with
        {
            PurchaseCost = WorldResourceSet.Empty
        };

        UnitDefinition doomedDefinition = TestHelpers.SimpleUnitDefinition("doomed", maxHitpoints: 10, initiative: 40, damage: 1) with
        {
            PurchaseCost = WorldResourceSet.Empty
        };

        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 10, initiative: 60, damage: 10) with
        {
            PurchaseCost = WorldResourceSet.Empty,
            ExperienceKilled = 6
        };

        BattleUnit survivor = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, survivorDefinition.Id, BattleSide.Attacker, hitpoints: 10);
        BattleUnit doomed = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, doomedDefinition.Id, BattleSide.Attacker, hitpoints: 10);
        BattleUnit defender = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(survivorDefinition)
            .WithDefinition(doomedDefinition)
            .WithDefinition(defenderDefinition)
            .WithAttacker(survivor, GridPosition.FrontBottom)
            .WithAttacker(doomed, GridPosition.FrontTop)
            .WithDefender(defender, GridPosition.FrontBottom)
            .Build();

        engine.CheckCommand(new BattleAttackCommand(defender.Id, new BattleAttackUnitTarget(doomed.Id)), [
            new BattleUnitAttackEvent(defender.Id, new BattleAttackUnitTarget(doomed.Id), [new UnitAttackDefinitionId("defender")]),
            new BattleUnitAttackedEvent(defender.Id, doomed.Id, new UnitAttackDefinitionId("defender")),
            new BattleUnitAttackHitEvent(defender.Id, doomed.Id, new UnitAttackDefinitionId("defender"), 10, 0),
            new BattleUnitDiedEvent(doomed.Id),
            new BattleUnitTurnEndingEvent(defender.Id),
            new BattleUnitTurnEndedEvent(defender.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(survivor.Id, BattleUnitTurnType.Normal))
        ]);

        engine.CheckCommand(new BattleAttackCommand(survivor.Id, new BattleAttackUnitTarget(defender.Id)), [
            new BattleUnitAttackEvent(survivor.Id, new BattleAttackUnitTarget(defender.Id), [new UnitAttackDefinitionId("survivor")]),
            new BattleUnitAttackedEvent(survivor.Id, defender.Id, new UnitAttackDefinitionId("survivor")),
            new BattleUnitAttackHitEvent(survivor.Id, defender.Id, new UnitAttackDefinitionId("survivor"), 10, 0),
            new BattleUnitDiedEvent(defender.Id),
            new BattleUnitExperienceGainedEvent(survivor.Id, 6),
            new BattleUnitTurnEndingEvent(survivor.Id),
            new BattleRoundEndedEvent(),
            new BattleEndedEvent(BattleSide.Attacker),
            new BattleUnitExperienceGainedEvent(survivor.Id, 6)
        ]);

        UnitGrid<BattleUnit> expectedAttackerGrid = new UnitGrid<BattleUnit>.Builder()
            .Place(survivor with { ExperienceGained = 6 }, GridPosition.FrontBottom, false)
            .Place(doomed with { Hitpoints = 0 }, GridPosition.FrontTop, false)
            .Build();
        UnitGrid<BattleUnit> expectedDefenderGrid = new UnitGrid<BattleUnit>.Builder()
            .Place(defender with { Hitpoints = 0 }, GridPosition.FrontBottom, false)
            .Build();

        Assert.That(engine.State, Is.EqualTo(new BattleState(
            expectedAttackerGrid,
            expectedDefenderGrid,
            new BattleUnitTurn(survivor.Id, BattleUnitTurnType.Normal),
            [],
            [],
            [],
            BattleRound.Normal(1),
            new BattleOutcome(BattleSide.Attacker),
            BattleModifiers.None,
            TestHelpers.SimpleBattleInfo())));
    }

    [Test]
    public void MultipleKillsTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("attacker", maxHitpoints: 10, initiative: 50, damage: 10) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("attacker"), 50, 10, accuracy: 100, reach: UnitAttackReach.All),
            PurchaseCost = WorldResourceSet.Empty
        };

        UnitDefinition firstDefenderDefinition = TestHelpers.SimpleUnitDefinition("first", maxHitpoints: 10, initiative: 40, damage: 1) with
        {
            PurchaseCost = WorldResourceSet.Empty,
            ExperienceKilled = 2
        };

        UnitDefinition secondDefenderDefinition = TestHelpers.SimpleUnitDefinition("second", maxHitpoints: 10, initiative: 30, damage: 1) with
        {
            PurchaseCost = WorldResourceSet.Empty,
            ExperienceKilled = 3
        };

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 10);
        BattleUnit firstDefender = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, firstDefenderDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit secondDefender = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, secondDefenderDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(firstDefenderDefinition)
            .WithDefinition(secondDefenderDefinition)
            .WithAttacker(attacker, GridPosition.FrontBottom)
            .WithDefender(firstDefender, GridPosition.FrontBottom)
            .WithDefender(secondDefender, GridPosition.FrontCenter)
            .Build();

        engine.CheckCommand(new BattleAttackCommand(attacker.Id, new BattleAttackUnitTarget(firstDefender.Id)), [
            new BattleUnitAttackEvent(attacker.Id, new BattleAttackUnitTarget(firstDefender.Id), [new UnitAttackDefinitionId("attacker")]),
            new BattleUnitAttackedEvent(attacker.Id, secondDefender.Id, new UnitAttackDefinitionId("attacker")),
            new BattleUnitAttackHitEvent(attacker.Id, secondDefender.Id, new UnitAttackDefinitionId("attacker"), 10, 0),
            new BattleUnitDiedEvent(secondDefender.Id),
            new BattleUnitExperienceGainedEvent(attacker.Id, 3),
            new BattleUnitAttackedEvent(attacker.Id, firstDefender.Id, new UnitAttackDefinitionId("attacker")),
            new BattleUnitAttackHitEvent(attacker.Id, firstDefender.Id, new UnitAttackDefinitionId("attacker"), 10, 0),
            new BattleUnitDiedEvent(firstDefender.Id),
            new BattleUnitExperienceGainedEvent(attacker.Id, 5),
            new BattleUnitTurnEndingEvent(attacker.Id),
            new BattleRoundEndedEvent(),
            new BattleEndedEvent(BattleSide.Attacker),
            new BattleUnitExperienceGainedEvent(attacker.Id, 5)

        ]);

        UnitGrid<BattleUnit> expectedAttackerGrid = new UnitGrid<BattleUnit>.Builder()
            .Place(attacker with { ExperienceGained = 5 }, GridPosition.FrontBottom, false)
            .Build();
        UnitGrid<BattleUnit> expectedDefenderGrid = new UnitGrid<BattleUnit>.Builder()
            .Place(firstDefender with { Hitpoints = 0 }, GridPosition.FrontBottom, false)
            .Place(secondDefender with { Hitpoints = 0 }, GridPosition.FrontCenter, false)
            .Build();

        Assert.That(engine.State, Is.EqualTo(new BattleState(
            expectedAttackerGrid,
            expectedDefenderGrid,
            new BattleUnitTurn(attacker.Id, BattleUnitTurnType.Normal),
            [],
            [],
            [],
            BattleRound.Normal(1),
            new BattleOutcome(BattleSide.Attacker),
            BattleModifiers.None,
            TestHelpers.SimpleBattleInfo())));
    }

    [Test]
    public void SummonedUnitsTest()
    {
        UnitDefinition summonDefinition = TestHelpers.SimpleUnitDefinition("summon", maxHitpoints: 10, initiative: 50, damage: 10) with
        {
            Category = UnitCategory.Summon,
            PurchaseCost = WorldResourceSet.Empty
        };

        UnitDefinition soldierDefinition = TestHelpers.SimpleUnitDefinition("soldier", maxHitpoints: 10, initiative: 45, damage: 10) with
        {
            PurchaseCost = WorldResourceSet.Empty
        };

        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 10, initiative: 40, damage: 1) with
        {
            PurchaseCost = WorldResourceSet.Empty,
            ExperienceKilled = 6
        };

        BattleUnit summon = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, summonDefinition.Id, BattleSide.Attacker, hitpoints: 10);
        BattleUnit soldier = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, soldierDefinition.Id, BattleSide.Attacker, hitpoints: 10);
        BattleUnit defender = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(summonDefinition)
            .WithDefinition(soldierDefinition)
            .WithDefinition(defenderDefinition)
            .WithAttacker(summon, GridPosition.FrontBottom)
            .WithAttacker(soldier, GridPosition.FrontTop)
            .WithDefender(defender, GridPosition.FrontBottom)
            .Build();

        engine.CheckCommand(new BattleAttackCommand(summon.Id, new BattleAttackUnitTarget(defender.Id)), [
            new BattleUnitAttackEvent(summon.Id, new BattleAttackUnitTarget(defender.Id), [new UnitAttackDefinitionId("summon")]),
            new BattleUnitAttackedEvent(summon.Id, defender.Id, new UnitAttackDefinitionId("summon")),
            new BattleUnitAttackHitEvent(summon.Id, defender.Id, new UnitAttackDefinitionId("summon"), 10, 0),
            new BattleUnitDiedEvent(defender.Id),
            new BattleUnitExperienceGainedEvent(soldier.Id, 3),
            new BattleUnitTurnEndingEvent(summon.Id),
            new BattleRoundEndedEvent(),
            new BattleEndedEvent(BattleSide.Attacker),
            new BattleUnitExperienceGainedEvent(soldier.Id, 3)
        ]);

        UnitGrid<BattleUnit> expectedAttackerGrid = new UnitGrid<BattleUnit>.Builder()
            .Place(summon, GridPosition.FrontBottom, false)
            .Place(soldier with { ExperienceGained = 3 }, GridPosition.FrontTop, false)
            .Build();
        UnitGrid<BattleUnit> expectedDefenderGrid = new UnitGrid<BattleUnit>.Builder()
            .Place(defender with { Hitpoints = 0 }, GridPosition.FrontBottom, false)
            .Build();

        Assert.That(engine.State, Is.EqualTo(new BattleState(
            expectedAttackerGrid,
            expectedDefenderGrid,
            new BattleUnitTurn(summon.Id, BattleUnitTurnType.Normal),
            [new BattleUnitTurn(soldier.Id, BattleUnitTurnType.Normal)],
            [],
            [],
            BattleRound.Normal(1),
            new BattleOutcome(BattleSide.Attacker),
            BattleModifiers.None,
            TestHelpers.SimpleBattleInfo())));
    }

    [Test]
    public void SummonKillTest()
    {
        UnitDefinition impDefinition = Fighter("imp", maxHitpoints: 10, initiative: 35, damage: 1, experienceNextLevel: 1000, experienceKilled: 6);
        UnitDefinition summonerDefinition = Fighter("summoner", maxHitpoints: 30, initiative: 50, damage: 5, experienceNextLevel: 1000, experienceKilled: 0) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("summoner"), initiative: 50, damage: 5, accuracy: 100, reach: UnitAttackReach.Any) with
            {
                Type = UnitAttackType.Summon,
                SummonUnitIds = [impDefinition.Id]
            }
        };
        UnitDefinition slayerDefinition = Fighter("slayer", maxHitpoints: 100, initiative: 40, damage: 10, experienceNextLevel: 1000, experienceKilled: 0) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("slayer"), initiative: 40, damage: 10, accuracy: 100, reach: UnitAttackReach.Any)
        };

        BattleUnit slayer = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, slayerDefinition.Id, BattleSide.Attacker, hitpoints: 100);
        BattleUnit summoner = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, summonerDefinition.Id, BattleSide.Defender, hitpoints: 30);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(impDefinition)
            .WithDefinition(summonerDefinition)
            .WithDefinition(slayerDefinition)
            .WithAttacker(slayer, GridPosition.FrontBottom)
            .WithDefender(summoner, GridPosition.FrontBottom)
            .Build();

        BattleUnitId impId = new(2);

        _ = engine.DispatchCommand(new BattleAttackCommand(summoner.Id, new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontCenter)));

        engine.CheckCommand(new BattleAttackCommand(slayer.Id, new BattleAttackUnitTarget(impId)), [
            new BattleUnitAttackEvent(slayer.Id, new BattleAttackUnitTarget(impId), [new UnitAttackDefinitionId("slayer")]),
            new BattleUnitAttackedEvent(slayer.Id, impId, new UnitAttackDefinitionId("slayer")),
            new BattleUnitAttackHitEvent(slayer.Id, impId, new UnitAttackDefinitionId("slayer"), 10, 0),
            new BattleUnitDiedEvent(impId),
            new BattleUnitExperienceGainedEvent(slayer.Id, 6),
            new BattleUnitTurnEndingEvent(slayer.Id),
            new BattleUnitUnsummonedEvent(impId),
            new BattleUnitTurnEndedEvent(slayer.Id),
            new BattleRoundEndedEvent(),
            new BattleRoundStartedEvent(BattleRound.Normal(2), [new BattleUnitTurn(summoner.Id, BattleUnitTurnType.Normal), new BattleUnitTurn(slayer.Id, BattleUnitTurnType.Normal)]),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(summoner.Id, BattleUnitTurnType.Normal))
        ]);

        UnitGrid<BattleUnit> expectedAttackerGrid = new UnitGrid<BattleUnit>.Builder()
            .Place(slayer with { ExperienceGained = 6 }, GridPosition.FrontBottom, false)
            .Build();
        UnitGrid<BattleUnit> expectedDefenderGrid = new UnitGrid<BattleUnit>.Builder()
            .Place(summoner, GridPosition.FrontBottom, false)
            .Build();

        Assert.That(engine.State, Is.EqualTo(new BattleState(
            expectedAttackerGrid,
            expectedDefenderGrid,
            new BattleUnitTurn(summoner.Id, BattleUnitTurnType.Normal),
            [new BattleUnitTurn(slayer.Id, BattleUnitTurnType.Normal)],
            [],
            [],
            BattleRound.Normal(2),
            null,
            BattleModifiers.None,
            TestHelpers.SimpleBattleInfo())));
    }

    [Test]
    public void ExperienceBonusesCompoundTest()
    {
        UnitDefinition leaderDefinition = Fighter("leader", maxHitpoints: 100, initiative: 50, damage: 10, experienceNextLevel: 1000, experienceKilled: 0) with
        {
            Category = UnitCategory.Leader,
            LeaderCategory = UnitLeaderCategory.Fighter,
            Leadership = 6,
            LeaderAbilities = LeaderAbility.WeaponMaster
        };
        UnitDefinition defenderDefinition = Fighter("defender", maxHitpoints: 10, initiative: 40, damage: 1, experienceNextLevel: 10, experienceKilled: 10);

        BattleUnit leader = new(new BattleUnitId(0), null, leaderDefinition.Id, BattleSide.Attacker, 100, 3, 0, 1, [], [], null, [], null, false);
        BattleUnit defender = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(leaderDefinition)
            .WithDefinition(defenderDefinition)
            .WithModifiers(new BattleModifiers(new BattleSideModifiers(ExperiencePercent: 20, AccuracyBonus: 0, RandomDamageBonus: 0, CanRetreat: true), BattleSideModifiers.None))
            .WithAttacker(leader, GridPosition.FrontBottom)
            .WithDefender(defender, GridPosition.FrontBottom)
            .Build();

        engine.CheckCommand(new BattleAttackCommand(leader.Id, new BattleAttackUnitTarget(defender.Id)), [
            new BattleUnitAttackEvent(leader.Id, new BattleAttackUnitTarget(defender.Id), [new UnitAttackDefinitionId("leader")]),
            new BattleUnitAttackedEvent(leader.Id, defender.Id, new UnitAttackDefinitionId("leader")),
            new BattleUnitAttackHitEvent(leader.Id, defender.Id, new UnitAttackDefinitionId("leader"), 10, 0),
            new BattleUnitDiedEvent(defender.Id),
            new BattleUnitExperienceGainedEvent(leader.Id, 10),
            new BattleUnitTurnEndingEvent(leader.Id),
            new BattleRoundEndedEvent(),
            new BattleEndedEvent(BattleSide.Attacker),
            new BattleUnitExperienceGainedEvent(leader.Id, 14)
        ]);

        Assert.That(engine.State.GetUnit(leader.Id), Is.EqualTo(leader with { ExperienceGained = 14 }));
    }

    [Test]
    public void ParticipationFloorTest()
    {
        UnitDefinition attackerDefinition = Fighter("attacker", maxHitpoints: 10, initiative: 50, damage: 10, experienceNextLevel: 1000, experienceKilled: 0);
        UnitDefinition allyDefinition = Fighter("ally", maxHitpoints: 10, initiative: 30, damage: 1, experienceNextLevel: 1000, experienceKilled: 0);
        UnitDefinition defenderDefinition = Fighter("defender", maxHitpoints: 10, initiative: 40, damage: 1, experienceNextLevel: 10, experienceKilled: 0);

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 10);
        BattleUnit ally = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, allyDefinition.Id, BattleSide.Attacker, hitpoints: 10);
        BattleUnit defender = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(allyDefinition)
            .WithDefinition(defenderDefinition)
            .WithUpgradeResolver(new TestBattleUnitUpgradeResolver())
            .WithAttacker(attacker, GridPosition.FrontBottom)
            .WithAttacker(ally, GridPosition.FrontTop)
            .WithDefender(defender, GridPosition.FrontBottom)
            .Build();

        engine.CheckCommand(new BattleAttackCommand(attacker.Id, new BattleAttackUnitTarget(defender.Id)), [
            new BattleUnitAttackEvent(attacker.Id, new BattleAttackUnitTarget(defender.Id), [new UnitAttackDefinitionId("attacker")]),
            new BattleUnitAttackedEvent(attacker.Id, defender.Id, new UnitAttackDefinitionId("attacker")),
            new BattleUnitAttackHitEvent(attacker.Id, defender.Id, new UnitAttackDefinitionId("attacker"), 10, 0),
            new BattleUnitDiedEvent(defender.Id),
            new BattleUnitTurnEndingEvent(attacker.Id),
            new BattleRoundEndedEvent(),
            new BattleEndedEvent(BattleSide.Attacker),
            new BattleUnitExperienceGainedEvent(attacker.Id, 1),
            new BattleUnitExperienceGainedEvent(ally.Id, 1)
        ]);

        Assert.That(engine.State.GetUnit(attacker.Id), Is.EqualTo(attacker with { ExperienceGained = 1 }));
        Assert.That(engine.State.GetUnit(ally.Id), Is.EqualTo(ally with { ExperienceGained = 1 }));
    }

    [Test]
    public void MaxLevelLeaderTest()
    {
        UnitDefinition leaderDefinition = Fighter("leader", maxHitpoints: 100, initiative: 50, damage: 10, experienceNextLevel: 1000, experienceKilled: 0) with
        {
            Category = UnitCategory.Leader,
            LeaderCategory = UnitLeaderCategory.Fighter,
            Leadership = 6
        };
        UnitDefinition allyDefinition = Fighter("ally", maxHitpoints: 10, initiative: 30, damage: 1, experienceNextLevel: 1000, experienceKilled: 0);
        UnitDefinition defenderDefinition = Fighter("defender", maxHitpoints: 10, initiative: 40, damage: 1, experienceNextLevel: 10, experienceKilled: 10);

        BattleUnit leader = new(new BattleUnitId(0), null, leaderDefinition.Id, BattleSide.Attacker, 100, 3, 0, 2, [], [], null, [], null, false);
        BattleUnit ally = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, allyDefinition.Id, BattleSide.Attacker, hitpoints: 10);
        BattleUnit defender = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(leaderDefinition)
            .WithDefinition(allyDefinition)
            .WithDefinition(defenderDefinition)
            .WithDefinition(new UnitDynamicUpgradeDefinition(leaderDefinition.Id, UpgradeChangeLevel: 3, UnitDynamicUpgrade.Empty, UnitDynamicUpgrade.Empty))
            .WithMaxLeaderLevel(2)
            .WithAttacker(leader, GridPosition.FrontBottom)
            .WithAttacker(ally, GridPosition.FrontTop)
            .WithDefender(defender, GridPosition.FrontBottom)
            .Build();

        engine.CheckCommand(new BattleAttackCommand(leader.Id, new BattleAttackUnitTarget(defender.Id)), [
            new BattleUnitAttackEvent(leader.Id, new BattleAttackUnitTarget(defender.Id), [new UnitAttackDefinitionId("leader")]),
            new BattleUnitAttackedEvent(leader.Id, defender.Id, new UnitAttackDefinitionId("leader")),
            new BattleUnitAttackHitEvent(leader.Id, defender.Id, new UnitAttackDefinitionId("leader"), 10, 0),
            new BattleUnitDiedEvent(defender.Id),
            new BattleUnitExperienceGainedEvent(ally.Id, 5),
            new BattleUnitTurnEndingEvent(leader.Id),
            new BattleRoundEndedEvent(),
            new BattleEndedEvent(BattleSide.Attacker),
            new BattleUnitExperienceGainedEvent(ally.Id, 5)
        ]);

        UnitGrid<BattleUnit> expectedAttackerGrid = new UnitGrid<BattleUnit>.Builder()
            .Place(leader, GridPosition.FrontBottom, false)
            .Place(ally with { ExperienceGained = 5 }, GridPosition.FrontTop, false)
            .Build();
        UnitGrid<BattleUnit> expectedDefenderGrid = new UnitGrid<BattleUnit>.Builder()
            .Place(defender with { Hitpoints = 0 }, GridPosition.FrontBottom, false)
            .Build();

        Assert.That(engine.State, Is.EqualTo(new BattleState(
            expectedAttackerGrid,
            expectedDefenderGrid,
            new BattleUnitTurn(leader.Id, BattleUnitTurnType.Normal),
            [new BattleUnitTurn(ally.Id, BattleUnitTurnType.Normal)],
            [],
            [],
            BattleRound.Normal(1),
            new BattleOutcome(BattleSide.Attacker),
            BattleModifiers.None,
            TestHelpers.SimpleBattleInfo())));
    }

    [Test]
    public void ThiefTest()
    {
        UnitDefinition thiefDefinition = Fighter("thief", maxHitpoints: 100, initiative: 50, damage: 10, experienceNextLevel: 1000, experienceKilled: 0) with
        {
            Category = UnitCategory.Thief,
            LeaderCategory = UnitLeaderCategory.Thief,
            Leadership = 1
        };
        UnitDefinition allyDefinition = Fighter("ally", maxHitpoints: 10, initiative: 30, damage: 1, experienceNextLevel: 1000, experienceKilled: 0);
        UnitDefinition defenderDefinition = Fighter("defender", maxHitpoints: 10, initiative: 40, damage: 1, experienceNextLevel: 10, experienceKilled: 10);

        BattleUnit thief = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, thiefDefinition.Id, BattleSide.Attacker, hitpoints: 100);
        BattleUnit ally = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, allyDefinition.Id, BattleSide.Attacker, hitpoints: 10);
        BattleUnit defender = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(thiefDefinition)
            .WithDefinition(allyDefinition)
            .WithDefinition(defenderDefinition)
            .WithAttacker(thief, GridPosition.FrontBottom)
            .WithAttacker(ally, GridPosition.FrontTop)
            .WithDefender(defender, GridPosition.FrontBottom)
            .Build();

        engine.CheckCommand(new BattleAttackCommand(thief.Id, new BattleAttackUnitTarget(defender.Id)), [
            new BattleUnitAttackEvent(thief.Id, new BattleAttackUnitTarget(defender.Id), [new UnitAttackDefinitionId("thief")]),
            new BattleUnitAttackedEvent(thief.Id, defender.Id, new UnitAttackDefinitionId("thief")),
            new BattleUnitAttackHitEvent(thief.Id, defender.Id, new UnitAttackDefinitionId("thief"), 10, 0),
            new BattleUnitDiedEvent(defender.Id),
            new BattleUnitExperienceGainedEvent(ally.Id, 5),
            new BattleUnitTurnEndingEvent(thief.Id),
            new BattleRoundEndedEvent(),
            new BattleEndedEvent(BattleSide.Attacker),
            new BattleUnitExperienceGainedEvent(ally.Id, 5)
        ]);

        UnitGrid<BattleUnit> expectedAttackerGrid = new UnitGrid<BattleUnit>.Builder()
            .Place(thief, GridPosition.FrontBottom, false)
            .Place(ally with { ExperienceGained = 5 }, GridPosition.FrontTop, false)
            .Build();
        UnitGrid<BattleUnit> expectedDefenderGrid = new UnitGrid<BattleUnit>.Builder()
            .Place(defender with { Hitpoints = 0 }, GridPosition.FrontBottom, false)
            .Build();

        Assert.That(engine.State, Is.EqualTo(new BattleState(
            expectedAttackerGrid,
            expectedDefenderGrid,
            new BattleUnitTurn(thief.Id, BattleUnitTurnType.Normal),
            [new BattleUnitTurn(ally.Id, BattleUnitTurnType.Normal)],
            [],
            [],
            BattleRound.Normal(1),
            new BattleOutcome(BattleSide.Attacker),
            BattleModifiers.None,
            TestHelpers.SimpleBattleInfo())));
    }

    [Test]
    public void RetreatedLeaderTest()
    {
        UnitDefinition leaderDefinition = Fighter("leader", maxHitpoints: 100, initiative: 50, damage: 10, experienceNextLevel: 1000, experienceKilled: 0) with
        {
            Category = UnitCategory.Leader,
            LeaderCategory = UnitLeaderCategory.Fighter,
            Leadership = 6,
            LeaderAbilities = LeaderAbility.WeaponMaster
        };
        UnitDefinition enemyDefinition = Fighter("enemy", maxHitpoints: 100, initiative: 30, damage: 20, experienceNextLevel: 1000, experienceKilled: 0);

        BattleUnit leader = new(new BattleUnitId(0), null, leaderDefinition.Id, BattleSide.Attacker, 100, 3, 10, 1, [], [], null, [], null, false);
        BattleUnit enemy = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, enemyDefinition.Id, BattleSide.Defender, hitpoints: 100);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(leaderDefinition)
            .WithDefinition(enemyDefinition)
            .WithModifiers(new BattleModifiers(new BattleSideModifiers(ExperiencePercent: 20, AccuracyBonus: 0, RandomDamageBonus: 0, CanRetreat: true), BattleSideModifiers.None))
            .WithAttacker(leader, GridPosition.FrontBottom)
            .WithDefender(enemy, GridPosition.FrontBottom)
            .Build();

        _ = engine.DispatchCommand(new BattleRetreatCommand(leader.Id));

        engine.CheckCommand(new BattleSkipCommand(enemy.Id), [
            new BattleUnitTurnSkippedEvent(enemy.Id),
            new BattleUnitTurnEndingEvent(enemy.Id),
            new BattleUnitTurnEndedEvent(enemy.Id),
            new BattleRoundEndedEvent(),
            new BattleRoundStartedEvent(BattleRound.Normal(2), [new BattleUnitTurn(leader.Id, BattleUnitTurnType.Normal), new BattleUnitTurn(enemy.Id, BattleUnitTurnType.Normal)]),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(leader.Id, BattleUnitTurnType.Normal)),
            new BattleUnitRetreatedEvent(leader.Id),
            new BattleUnitTurnEndingEvent(leader.Id),
            new BattleRoundEndedEvent(),
            new BattleEndedEvent(BattleSide.Defender),
            new BattleUnitExperienceGainedEvent(leader.Id, 14),
            new BattleUnitExperienceGainedEvent(enemy.Id, 1)
        ]);

        UnitGrid<BattleUnit> expectedAttackerGrid = new UnitGrid<BattleUnit>.Builder()
            .Place(leader with { ExperienceGained = 14, StatusEffects = [new BattleRetreatedStatusEffect()] }, GridPosition.FrontBottom, false)
            .Build();
        UnitGrid<BattleUnit> expectedDefenderGrid = new UnitGrid<BattleUnit>.Builder()
            .Place(enemy with { ExperienceGained = 1 }, GridPosition.FrontBottom, false)
            .Build();

        Assert.That(engine.State, Is.EqualTo(new BattleState(
            expectedAttackerGrid,
            expectedDefenderGrid,
            new BattleUnitTurn(leader.Id, BattleUnitTurnType.Normal),
            [new BattleUnitTurn(enemy.Id, BattleUnitTurnType.Normal)],
            [],
            [],
            BattleRound.Normal(2),
            new BattleOutcome(BattleSide.Defender),
            new BattleModifiers(new BattleSideModifiers(ExperiencePercent: 20, AccuracyBonus: 0, RandomDamageBonus: 0, CanRetreat: true), BattleSideModifiers.None),
            TestHelpers.SimpleBattleInfo())));
    }

    [Test]
    public void SummonKillExperiencePercentTest()
    {
        UnitDefinition impDefinition = Fighter("imp", maxHitpoints: 10, initiative: 35, damage: 1, experienceNextLevel: 1000, experienceKilled: 6);
        UnitDefinition summonerDefinition = Fighter("summoner", maxHitpoints: 30, initiative: 50, damage: 5, experienceNextLevel: 1000, experienceKilled: 0) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("summoner"), initiative: 50, damage: 5, accuracy: 100, reach: UnitAttackReach.Any) with
            {
                Type = UnitAttackType.Summon,
                SummonUnitIds = [impDefinition.Id]
            }
        };
        UnitDefinition slayerDefinition = Fighter("slayer", maxHitpoints: 100, initiative: 40, damage: 10, experienceNextLevel: 1000, experienceKilled: 0) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("slayer"), initiative: 40, damage: 10, accuracy: 100, reach: UnitAttackReach.Any)
        };

        BattleUnit slayer = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, slayerDefinition.Id, BattleSide.Attacker, hitpoints: 100);
        BattleUnit summoner = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, summonerDefinition.Id, BattleSide.Defender, hitpoints: 30);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(impDefinition)
            .WithDefinition(summonerDefinition)
            .WithDefinition(slayerDefinition)
            .WithGlobals(new GlobalVariables { BattleInitiativeVariance = 0, BattleDamageVariance = 0, SummonExperienceKilledPercent = 50 })
            .WithAttacker(slayer, GridPosition.FrontBottom)
            .WithDefender(summoner, GridPosition.FrontBottom)
            .Build();

        BattleUnitId impId = new(2);

        _ = engine.DispatchCommand(new BattleAttackCommand(summoner.Id, new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontCenter)));

        engine.CheckCommand(new BattleAttackCommand(slayer.Id, new BattleAttackUnitTarget(impId)), [
            new BattleUnitAttackEvent(slayer.Id, new BattleAttackUnitTarget(impId), [new UnitAttackDefinitionId("slayer")]),
            new BattleUnitAttackedEvent(slayer.Id, impId, new UnitAttackDefinitionId("slayer")),
            new BattleUnitAttackHitEvent(slayer.Id, impId, new UnitAttackDefinitionId("slayer"), 10, 0),
            new BattleUnitDiedEvent(impId),
            new BattleUnitExperienceGainedEvent(slayer.Id, 3),
            new BattleUnitTurnEndingEvent(slayer.Id),
            new BattleUnitUnsummonedEvent(impId),
            new BattleUnitTurnEndedEvent(slayer.Id),
            new BattleRoundEndedEvent(),
            new BattleRoundStartedEvent(BattleRound.Normal(2), [new BattleUnitTurn(summoner.Id, BattleUnitTurnType.Normal), new BattleUnitTurn(slayer.Id, BattleUnitTurnType.Normal)]),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(summoner.Id, BattleUnitTurnType.Normal))
        ]);

        UnitGrid<BattleUnit> expectedAttackerGrid = new UnitGrid<BattleUnit>.Builder()
            .Place(slayer with { ExperienceGained = 3 }, GridPosition.FrontBottom, false)
            .Build();
        UnitGrid<BattleUnit> expectedDefenderGrid = new UnitGrid<BattleUnit>.Builder()
            .Place(summoner, GridPosition.FrontBottom, false)
            .Build();

        Assert.That(engine.State, Is.EqualTo(new BattleState(
            expectedAttackerGrid,
            expectedDefenderGrid,
            new BattleUnitTurn(summoner.Id, BattleUnitTurnType.Normal),
            [new BattleUnitTurn(slayer.Id, BattleUnitTurnType.Normal)],
            [],
            [],
            BattleRound.Normal(2),
            null,
            BattleModifiers.None,
            TestHelpers.SimpleBattleInfo())));
    }

    [Test]
    public void ExperienceGainedPercentTest()
    {
        UnitDefinition attackerDefinition = Fighter("attacker", maxHitpoints: 100, initiative: 50, damage: 10, experienceNextLevel: 1000, experienceKilled: 0);
        UnitDefinition defenderDefinition = Fighter("defender", maxHitpoints: 10, initiative: 40, damage: 1, experienceNextLevel: 10, experienceKilled: 100);
        UnitModifierDefinition modifier = TestHelpers.SimpleModifier("modifier") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { ExperienceGainedPercent = -20 }
        };

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 100) with
        {
            Modifiers = [UnitModifier.Permanent(modifier.Id)]
        };
        BattleUnit defender = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(defenderDefinition)
            .WithDefinition(modifier)
            .WithAttacker(attacker, GridPosition.FrontBottom)
            .WithDefender(defender, GridPosition.FrontBottom)
            .Build();

        engine.CheckCommand(new BattleAttackCommand(attacker.Id, new BattleAttackUnitTarget(defender.Id)), [
            new BattleUnitAttackEvent(attacker.Id, new BattleAttackUnitTarget(defender.Id), [new UnitAttackDefinitionId("attacker")]),
            new BattleUnitAttackedEvent(attacker.Id, defender.Id, new UnitAttackDefinitionId("attacker")),
            new BattleUnitAttackHitEvent(attacker.Id, defender.Id, new UnitAttackDefinitionId("attacker"), 10, 0),
            new BattleUnitDiedEvent(defender.Id),
            new BattleUnitExperienceGainedEvent(attacker.Id, 100),
            new BattleUnitTurnEndingEvent(attacker.Id),
            new BattleRoundEndedEvent(),
            new BattleEndedEvent(BattleSide.Attacker),
            new BattleUnitExperienceGainedEvent(attacker.Id, 80)
        ]);

        Assert.That(engine.State.GetUnit(attacker.Id), Is.EqualTo(attacker with { ExperienceGained = 80 }));
    }
}
