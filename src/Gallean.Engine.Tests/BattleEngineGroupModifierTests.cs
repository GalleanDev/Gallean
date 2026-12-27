using System.Collections.Immutable;

namespace Gallean.Engine.Tests;

public sealed class BattleEngineGroupModifierTests
{
    [Test]
    public void UnitDiedTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("attacker", maxHitpoints: 100, initiative: 60, damage: 20);
        UnitDefinition giantDefinition = TestHelpers.SimpleUnitDefinition("giant", maxHitpoints: 10, initiative: 40, damage: 5);
        UnitDefinition guardDefinition = TestHelpers.SimpleUnitDefinition("guard", maxHitpoints: 100, initiative: 30, damage: 5);

        UnitModifierDefinition shield = TestHelpers.SimpleModifier("shield") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { Armor = new UnitStatModifier(10, 0, 0) }
        };
        UnitModifierDefinition aura = TestHelpers.SimpleModifier("aura") with { GroupModifiers = [new UnitGroupModifier(UnitGroupModifierType.All, shield.Id, [new UnitModifierCondition.Hitpoints(UnitModifierCondition.ComparisonType.Greater, 0)])] };

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 100);
        BattleUnit giant = new(new BattleUnitId(1), null, giantDefinition.Id, BattleSide.Defender, 10, 0, 0, 1, [UnitModifier.Permanent(aura.Id)], [], null, [], null, false);
        BattleUnit guard = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, guardDefinition.Id, BattleSide.Defender, hitpoints: 100);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(giantDefinition)
            .WithDefinition(guardDefinition)
            .WithDefinition(shield)
            .WithDefinition(aura)
            .WithAttacker(attacker, GridPosition.FrontBottom)
            .WithDefender(giant, GridPosition.FrontBottom)
            .WithDefender(guard, GridPosition.FrontCenter)
            .Build();

        Assert.That(engine.State.DefenderGrid, Is.EqualTo(new UnitGrid<BattleUnit>.Builder()
            .Place(giant with { Modifiers = [UnitModifier.Permanent(aura.Id), UnitModifier.FromGroup(shield.Id)] }, GridPosition.FrontBottom, false)
            .Place(guard with { Modifiers = [UnitModifier.FromGroup(shield.Id)] }, GridPosition.FrontCenter, false)
            .Build()));

        engine.CheckCommand(new BattleAttackCommand(attacker.Id, new BattleAttackUnitTarget(giant.Id)), [
            new BattleUnitAttackEvent(attacker.Id, new BattleAttackUnitTarget(giant.Id), [new UnitAttackDefinitionId("attacker")]),
            new BattleUnitAttackedEvent(attacker.Id, giant.Id, new UnitAttackDefinitionId("attacker")),
            new BattleUnitAttackHitEvent(attacker.Id, giant.Id, new UnitAttackDefinitionId("attacker"), 18, 0),
            new BattleUnitDiedEvent(giant.Id),
            new BattleUnitTurnEndingEvent(attacker.Id),
            new BattleUnitTurnEndedEvent(attacker.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(guard.Id, BattleUnitTurnType.Normal))
        ]);

        Assert.That(engine.State.DefenderGrid, Is.EqualTo(new UnitGrid<BattleUnit>.Builder()
            .Place(giant with { Hitpoints = 0 }, GridPosition.FrontBottom, false)
            .Place(guard, GridPosition.FrontCenter, false)
            .Build()));
    }

    [Test]
    public void SummonTest()
    {
        UnitModifierDefinition shield = TestHelpers.SimpleModifier("shield") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { Armor = new UnitStatModifier(10, 0, 0) }
        };
        UnitModifierDefinition aura = TestHelpers.SimpleModifier("aura") with { GroupModifiers = [new UnitGroupModifier(UnitGroupModifierType.All, shield.Id, [new UnitModifierCondition.Hitpoints(UnitModifierCondition.ComparisonType.Greater, 0)])] };

        UnitDefinition impDefinition = TestHelpers.SimpleUnitDefinition("imp", maxHitpoints: 20, initiative: 35, damage: 8);
        UnitDefinition summonerDefinition = TestHelpers.SimpleUnitDefinition("summoner", maxHitpoints: 30, initiative: 50, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("summoner"), initiative: 50, damage: 5, accuracy: 100, reach: UnitAttackReach.Any) with
            {
                Type = UnitAttackType.Summon,
                SummonUnitIds = [impDefinition.Id]
            }
        };
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 10, initiative: 40, damage: 5);

        BattleUnit summoner = new(new BattleUnitId(0), null, summonerDefinition.Id, BattleSide.Attacker, 30, 0, 0, 1, [UnitModifier.Permanent(aura.Id)], [], null, [], null, false);
        BattleUnit defender = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(summonerDefinition)
            .WithDefinition(impDefinition)
            .WithDefinition(defenderDefinition)
            .WithDefinition(shield)
            .WithDefinition(aura)
            .WithAttacker(summoner, GridPosition.FrontBottom)
            .WithDefender(defender, GridPosition.FrontBottom)
            .Build();

        BattleUnitId summonId = new(2);
        BattleUnit summon = new(summonId, null, impDefinition.Id, BattleSide.Attacker, 20, 0, 0, 1, [UnitModifier.FromGroup(shield.Id)], [], summoner.Id, [], null, false);

        engine.CheckCommand(new BattleAttackCommand(summoner.Id, new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontCenter)), [
            new BattleUnitAttackEvent(summoner.Id, new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontCenter), [new UnitAttackDefinitionId("summoner")]),
            new BattleUnitSummonedEvent(summonId, impDefinition.Id, BattleSide.Attacker, GridPosition.FrontCenter, 20, 1, summoner.Id),
            new BattleUnitTurnEndingEvent(summoner.Id),
            new BattleUnitTurnEndedEvent(summoner.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(defender.Id, BattleUnitTurnType.Normal))
        ]);

        Assert.That(engine.State, Is.EqualTo(new BattleState(
            AttackerGrid: new UnitGrid<BattleUnit>.Builder()
                .Place(summoner with { Modifiers = [UnitModifier.Permanent(aura.Id), UnitModifier.FromGroup(shield.Id)] }, GridPosition.FrontBottom, false)
                .PlaceOverlay(summon, GridPosition.FrontCenter, false)
                .Build(),
            DefenderGrid: new UnitGrid<BattleUnit>.Builder().Place(defender, GridPosition.FrontBottom, false).Build(),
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
    public void TypeTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("attacker", maxHitpoints: 100, initiative: 60, damage: 20);
        UnitDefinition giantDefinition = TestHelpers.SimpleUnitDefinition("giant", maxHitpoints: 10, initiative: 40, damage: 5);
        UnitDefinition guardDefinition = TestHelpers.SimpleUnitDefinition("guard", maxHitpoints: 100, initiative: 30, damage: 5);

        UnitModifierDefinition cover = TestHelpers.SimpleModifier("cover") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { Armor = new UnitStatModifier(10, 0, 0) }
        };
        UnitModifierDefinition flank = TestHelpers.SimpleModifier("flank") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { Armor = new UnitStatModifier(5, 0, 0) }
        };
        UnitModifierDefinition revenge = TestHelpers.SimpleModifier("revenge") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { Initiative = new UnitStatModifier(5, 0, 0) }
        };
        UnitModifierDefinition aura = TestHelpers.SimpleModifier("aura") with
        {
            GroupModifiers =
            [
                new UnitGroupModifier(UnitGroupModifierType.Behind, cover.Id, [new UnitModifierCondition.Hitpoints(UnitModifierCondition.ComparisonType.Greater, 0)]),
                new UnitGroupModifier(UnitGroupModifierType.LineNeighbor, flank.Id, [new UnitModifierCondition.Hitpoints(UnitModifierCondition.ComparisonType.Greater, 0)]),
                new UnitGroupModifier(UnitGroupModifierType.All, revenge.Id, [new UnitModifierCondition.Hitpoints(UnitModifierCondition.ComparisonType.LessOrEqual, 0)])
            ]
        };

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 100);
        BattleUnit giant = new(new BattleUnitId(1), null, giantDefinition.Id, BattleSide.Defender, 10, 0, 0, 1, [UnitModifier.Permanent(aura.Id)], [], null, [], null, false);
        BattleUnit behind = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, guardDefinition.Id, BattleSide.Defender, hitpoints: 100);
        BattleUnit beside = TestHelpers.SimpleBattleUnit(new BattleUnitId(3), null, guardDefinition.Id, BattleSide.Defender, hitpoints: 100);
        BattleUnit far = TestHelpers.SimpleBattleUnit(new BattleUnitId(4), null, guardDefinition.Id, BattleSide.Defender, hitpoints: 100);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(giantDefinition)
            .WithDefinition(guardDefinition)
            .WithDefinition(cover)
            .WithDefinition(flank)
            .WithDefinition(revenge)
            .WithDefinition(aura)
            .WithAttacker(attacker, GridPosition.FrontBottom)
            .WithDefender(giant, GridPosition.FrontBottom)
            .WithDefender(behind, GridPosition.BackBottom)
            .WithDefender(beside, GridPosition.FrontCenter)
            .WithDefender(far, GridPosition.BackCenter)
            .Build();

        Assert.That(engine.State.DefenderGrid, Is.EqualTo(new UnitGrid<BattleUnit>.Builder()
            .Place(giant, GridPosition.FrontBottom, false)
            .Place(behind with { Modifiers = [UnitModifier.FromGroup(cover.Id)] }, GridPosition.BackBottom, false)
            .Place(beside with { Modifiers = [UnitModifier.FromGroup(flank.Id)] }, GridPosition.FrontCenter, false)
            .Place(far, GridPosition.BackCenter, false)
            .Build()));

        engine.CheckCommand(new BattleAttackCommand(attacker.Id, new BattleAttackUnitTarget(giant.Id)), [
            new BattleUnitAttackEvent(attacker.Id, new BattleAttackUnitTarget(giant.Id), [new UnitAttackDefinitionId("attacker")]),
            new BattleUnitAttackedEvent(attacker.Id, giant.Id, new UnitAttackDefinitionId("attacker")),
            new BattleUnitAttackHitEvent(attacker.Id, giant.Id, new UnitAttackDefinitionId("attacker"), 20, 0),
            new BattleUnitDiedEvent(giant.Id),
            new BattleUnitTurnEndingEvent(attacker.Id),
            new BattleUnitTurnEndedEvent(attacker.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(behind.Id, BattleUnitTurnType.Normal))
        ]);

        Assert.That(engine.State.DefenderGrid, Is.EqualTo(new UnitGrid<BattleUnit>.Builder()
            .Place(giant with { Hitpoints = 0 }, GridPosition.FrontBottom, false)
            .Place(behind with { Modifiers = [UnitModifier.FromGroup(revenge.Id)] }, GridPosition.BackBottom, false)
            .Place(beside with { Modifiers = [UnitModifier.FromGroup(revenge.Id)] }, GridPosition.FrontCenter, false)
            .Place(far with { Modifiers = [UnitModifier.FromGroup(revenge.Id)] }, GridPosition.BackCenter, false)
            .Build()));
    }

    [Test]
    public void WorldModifierTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("attacker", maxHitpoints: 100, initiative: 60, damage: 20);
        UnitDefinition giantDefinition = TestHelpers.SimpleUnitDefinition("giant", maxHitpoints: 10, initiative: 40, damage: 5);
        UnitDefinition guardDefinition = TestHelpers.SimpleUnitDefinition("guard", maxHitpoints: 100, initiative: 30, damage: 5);

        UnitModifierDefinition shield = TestHelpers.SimpleModifier("shield") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { Armor = new UnitStatModifier(10, 0, 0) }
        };
        UnitModifierDefinition frontLine = TestHelpers.SimpleModifier("frontLine") with { GroupModifiers = [new UnitGroupModifier(UnitGroupModifierType.All, shield.Id, [new UnitModifierCondition.Hitpoints(UnitModifierCondition.ComparisonType.Greater, 0)])] };

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 100);
        BattleUnit giant = new(new BattleUnitId(1), null, giantDefinition.Id, BattleSide.Defender, 10, 0, 0, 1, [UnitModifier.FromWorld(frontLine.Id)], [], null, [], null, false);
        BattleUnit guard = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, guardDefinition.Id, BattleSide.Defender, hitpoints: 100);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(giantDefinition)
            .WithDefinition(guardDefinition)
            .WithDefinition(shield)
            .WithDefinition(frontLine)
            .WithAttacker(attacker, GridPosition.FrontBottom)
            .WithDefender(giant, GridPosition.FrontBottom)
            .WithDefender(guard, GridPosition.FrontCenter)
            .Build();

        Assert.That(engine.State.DefenderGrid, Is.EqualTo(new UnitGrid<BattleUnit>.Builder()
            .Place(giant with { Modifiers = [UnitModifier.FromWorld(frontLine.Id), UnitModifier.FromGroup(shield.Id)] }, GridPosition.FrontBottom, false)
            .Place(guard with { Modifiers = [UnitModifier.FromGroup(shield.Id)] }, GridPosition.FrontCenter, false)
            .Build()));

        engine.CheckCommand(new BattleAttackCommand(attacker.Id, new BattleAttackUnitTarget(giant.Id)), [
            new BattleUnitAttackEvent(attacker.Id, new BattleAttackUnitTarget(giant.Id), [new UnitAttackDefinitionId("attacker")]),
            new BattleUnitAttackedEvent(attacker.Id, giant.Id, new UnitAttackDefinitionId("attacker")),
            new BattleUnitAttackHitEvent(attacker.Id, giant.Id, new UnitAttackDefinitionId("attacker"), 18, 0),
            new BattleUnitDiedEvent(giant.Id),
            new BattleUnitTurnEndingEvent(attacker.Id),
            new BattleUnitTurnEndedEvent(attacker.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(guard.Id, BattleUnitTurnType.Normal))
        ]);

        Assert.That(engine.State.DefenderGrid, Is.EqualTo(new UnitGrid<BattleUnit>.Builder()
            .Place(giant with { Hitpoints = 0 }, GridPosition.FrontBottom, false)
            .Place(guard, GridPosition.FrontCenter, false)
            .Build()));
    }

    [Test]
    public void LevelGainedTest()
    {
        UnitModifierDefinition hymn = TestHelpers.SimpleModifier("hymn") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { Initiative = new UnitStatModifier(5, 0, 0) }
        };
        UnitModifierDefinition ballad = TestHelpers.SimpleModifier("ballad") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { Initiative = new UnitStatModifier(8, 0, 0) }
        };
        UnitModifierDefinition anthem = TestHelpers.SimpleModifier("anthem") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { Initiative = new UnitStatModifier(15, 0, 0) }
        };
        UnitModifierDefinition aura = TestHelpers.SimpleModifier("aura") with
        {
            GroupModifiers =
            [
                new UnitGroupModifier(UnitGroupModifierType.All, hymn.Id, [new UnitModifierCondition.Hitpoints(UnitModifierCondition.ComparisonType.Greater, 0), new UnitModifierCondition.Level(UnitModifierCondition.ComparisonType.Less, 5)]),
                new UnitGroupModifier(UnitGroupModifierType.All, ballad.Id, [new UnitModifierCondition.Hitpoints(UnitModifierCondition.ComparisonType.Greater, 0), new UnitModifierCondition.Level(UnitModifierCondition.ComparisonType.GreaterOrEqual, 5), new UnitModifierCondition.Level(UnitModifierCondition.ComparisonType.Less, 12)]),
                new UnitGroupModifier(UnitGroupModifierType.All, anthem.Id, [new UnitModifierCondition.Hitpoints(UnitModifierCondition.ComparisonType.Greater, 0), new UnitModifierCondition.Level(UnitModifierCondition.ComparisonType.GreaterOrEqual, 12)])
            ]
        };

        UnitDefinition bardDefinition = TestHelpers.SimpleUnitDefinition("bard", maxHitpoints: 50, initiative: 60, damage: 20) with { ExperienceNextLevel = 10 };
        UnitDefinition guardDefinition = TestHelpers.SimpleUnitDefinition("guard", maxHitpoints: 100, initiative: 30, damage: 5);
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 10, initiative: 40, damage: 5) with { ExperienceKilled = 10 };

        BattleUnit bard = new(new BattleUnitId(0), null, bardDefinition.Id, BattleSide.Attacker, 50, 5, 0, 4, [UnitModifier.Permanent(aura.Id)], [], null, [], null, false);
        BattleUnit guard = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, guardDefinition.Id, BattleSide.Attacker, hitpoints: 100);
        BattleUnit defender = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(bardDefinition)
            .WithDefinition(guardDefinition)
            .WithDefinition(defenderDefinition)
            .WithDefinition(new UnitDynamicUpgradeDefinition(bardDefinition.Id, UpgradeChangeLevel: 10, UnitDynamicUpgrade.Empty, UnitDynamicUpgrade.Empty))
            .WithDefinition(hymn)
            .WithDefinition(ballad)
            .WithDefinition(anthem)
            .WithDefinition(aura)
            .WithUpgradeResolver(new TestBattleUnitUpgradeResolver().WithUpgrade(bardDefinition.Id, new BattleUnitUpgrade(bardDefinition.Id, 5, 50, 50)))
            .WithAttacker(bard, GridPosition.FrontBottom)
            .WithAttacker(guard, GridPosition.FrontCenter)
            .WithDefender(defender, GridPosition.FrontBottom)
            .Build();

        engine.CheckCommand(new BattleAttackCommand(bard.Id, new BattleAttackUnitTarget(defender.Id)), [
            new BattleUnitAttackEvent(bard.Id, new BattleAttackUnitTarget(defender.Id), [new UnitAttackDefinitionId("bard")]),
            new BattleUnitAttackedEvent(bard.Id, defender.Id, new UnitAttackDefinitionId("bard")),
            new BattleUnitAttackHitEvent(bard.Id, defender.Id, new UnitAttackDefinitionId("bard"), 20, 0),
            new BattleUnitDiedEvent(defender.Id),
            new BattleUnitExperienceGainedEvent(bard.Id, 5),
            new BattleUnitExperienceGainedEvent(guard.Id, 5),
            new BattleUnitTurnEndingEvent(bard.Id),
            new BattleRoundEndedEvent(),
            new BattleEndedEvent(BattleSide.Attacker),
            new BattleUnitUpgradedEvent(bard.Id, bardDefinition.Id, bardDefinition.Id, 5, 50, 50, 0),
            new BattleUnitExperienceGainedEvent(guard.Id, 5)
        ]);

        Assert.That(engine.State.AttackerGrid, Is.EqualTo(new UnitGrid<BattleUnit>.Builder()
            .Place(bard with { Level = 5, Experience = 0, Modifiers = [UnitModifier.Permanent(aura.Id), UnitModifier.FromGroup(ballad.Id)] }, GridPosition.FrontBottom, false)
            .Place(guard with { ExperienceGained = 5, Modifiers = [UnitModifier.FromGroup(ballad.Id)] }, GridPosition.FrontCenter, false)
            .Build()));
    }

    [Test]
    public void LevelDrainTest()
    {
        UnitModifierDefinition hymn = TestHelpers.SimpleModifier("hymn") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { Initiative = new UnitStatModifier(5, 0, 0) }
        };
        UnitModifierDefinition ballad = TestHelpers.SimpleModifier("ballad") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { Initiative = new UnitStatModifier(8, 0, 0) }
        };
        UnitModifierDefinition anthem = TestHelpers.SimpleModifier("anthem") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { Initiative = new UnitStatModifier(15, 0, 0) }
        };
        UnitModifierDefinition aura = TestHelpers.SimpleModifier("aura") with
        {
            GroupModifiers =
            [
                new UnitGroupModifier(UnitGroupModifierType.All, hymn.Id, [new UnitModifierCondition.Hitpoints(UnitModifierCondition.ComparisonType.Greater, 0), new UnitModifierCondition.Level(UnitModifierCondition.ComparisonType.Less, 5)]),
                new UnitGroupModifier(UnitGroupModifierType.All, ballad.Id, [new UnitModifierCondition.Hitpoints(UnitModifierCondition.ComparisonType.Greater, 0), new UnitModifierCondition.Level(UnitModifierCondition.ComparisonType.GreaterOrEqual, 5), new UnitModifierCondition.Level(UnitModifierCondition.ComparisonType.Less, 12)]),
                new UnitGroupModifier(UnitGroupModifierType.All, anthem.Id, [new UnitModifierCondition.Hitpoints(UnitModifierCondition.ComparisonType.Greater, 0), new UnitModifierCondition.Level(UnitModifierCondition.ComparisonType.GreaterOrEqual, 12)])
            ]
        };

        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("attacker", maxHitpoints: 100, initiative: 60, damage: 0) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("attacker"), initiative: 60, damage: 0, accuracy: 100, reach: UnitAttackReach.Any) with
            {
                Type = UnitAttackType.ReduceLevel,
                IsInfinite = true
            }
        };
        UnitDefinition bardDefinition = TestHelpers.SimpleUnitDefinition("bard", maxHitpoints: 50, initiative: 40, damage: 5);
        UnitDefinition guardDefinition = TestHelpers.SimpleUnitDefinition("guard", maxHitpoints: 100, initiative: 30, damage: 5);

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 100);
        BattleUnit bard = new(new BattleUnitId(1), null, bardDefinition.Id, BattleSide.Defender, 50, 0, 0, 5, [UnitModifier.Permanent(aura.Id)], [], null, [], null, false);
        BattleUnit guard = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, guardDefinition.Id, BattleSide.Defender, hitpoints: 100);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(bardDefinition)
            .WithDefinition(guardDefinition)
            .WithDefinition(new UnitDynamicUpgradeDefinition(bardDefinition.Id, UpgradeChangeLevel: 10, UnitDynamicUpgrade.Empty, UnitDynamicUpgrade.Empty))
            .WithDefinition(hymn)
            .WithDefinition(ballad)
            .WithDefinition(anthem)
            .WithDefinition(aura)
            .WithAttacker(attacker, GridPosition.FrontBottom)
            .WithDefender(bard, GridPosition.FrontBottom)
            .WithDefender(guard, GridPosition.FrontCenter)
            .Build();

        Assert.That(engine.State.DefenderGrid, Is.EqualTo(new UnitGrid<BattleUnit>.Builder()
            .Place(bard with { Modifiers = [UnitModifier.Permanent(aura.Id), UnitModifier.FromGroup(ballad.Id)] }, GridPosition.FrontBottom, false)
            .Place(guard with { Modifiers = [UnitModifier.FromGroup(ballad.Id)] }, GridPosition.FrontCenter, false)
            .Build()));

        engine.CheckCommand(new BattleAttackCommand(attacker.Id, new BattleAttackUnitTarget(bard.Id)), [
            new BattleUnitAttackEvent(attacker.Id, new BattleAttackUnitTarget(bard.Id), [new UnitAttackDefinitionId("attacker")]),
            new BattleUnitAttackedEvent(attacker.Id, bard.Id, new UnitAttackDefinitionId("attacker")),
            new BattleUnitAttackHitEvent(attacker.Id, bard.Id, new UnitAttackDefinitionId("attacker"), 0, 0),
            new BattleUnitTransformAppliedEvent(attacker.Id, bard.Id, BattleTransformType.LevelDrain, bardDefinition.Id, 4, 50, 50, null),
            new BattleUnitTurnEndingEvent(attacker.Id),
            new BattleUnitTurnEndedEvent(attacker.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(bard.Id, BattleUnitTurnType.Normal))
        ]);

        Assert.That(engine.State.DefenderGrid, Is.EqualTo(new UnitGrid<BattleUnit>.Builder()
            .Place(bard with
            {
                Level = 4,
                Modifiers = [UnitModifier.Permanent(aura.Id), UnitModifier.FromGroup(hymn.Id)],
                StatusEffects = [new BattleTransformStatusEffect(BattleTransformType.LevelDrain, bardDefinition.Id, 5, null)]
            }, GridPosition.FrontBottom, false)
            .Place(guard with { Modifiers = [UnitModifier.FromGroup(hymn.Id)] }, GridPosition.FrontCenter, false)
            .Build()));
    }

    [Test]
    public void SelfBehindFrontLinePositionTest()
    {
        UnitModifierDefinition penalty = TestHelpers.SimpleModifier("penalty");
        UnitModifierDefinition shy = TestHelpers.SimpleModifier("shy") with { GroupModifiers = [new UnitGroupModifier(UnitGroupModifierType.Self, penalty.Id, [new UnitModifierCondition.BehindFrontLine()])] };

        UnitDefinition archerDefinition = TestHelpers.SimpleUnitDefinition("archer", maxHitpoints: 100, initiative: 50, damage: 40);
        UnitDefinition giantDefinition = TestHelpers.SimpleUnitDefinition("giant", maxHitpoints: 100, initiative: 40, damage: 20) with { IsLarge = true };

        BattleUnit front = new(new BattleUnitId(0), null, archerDefinition.Id, BattleSide.Attacker, 100, 0, 0, 1, [UnitModifier.Permanent(shy.Id)], [], null, [], null, false);
        BattleUnit back = new(new BattleUnitId(1), null, archerDefinition.Id, BattleSide.Attacker, 100, 0, 0, 1, [UnitModifier.Permanent(shy.Id)], [], null, [], null, false);
        BattleUnit giant = new(new BattleUnitId(2), null, giantDefinition.Id, BattleSide.Attacker, 100, 0, 0, 1, [UnitModifier.Permanent(shy.Id)], [], null, [], null, false);
        BattleUnit deadFront = new(new BattleUnitId(3), null, archerDefinition.Id, BattleSide.Defender, 0, 0, 0, 1, [UnitModifier.Permanent(shy.Id)], [], null, [], null, false);
        BattleUnit uncovered = new(new BattleUnitId(4), null, archerDefinition.Id, BattleSide.Defender, 100, 0, 0, 1, [UnitModifier.Permanent(shy.Id)], [], null, [], null, false);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(archerDefinition)
            .WithDefinition(giantDefinition)
            .WithDefinition(penalty)
            .WithDefinition(shy)
            .WithAttacker(front, GridPosition.FrontBottom)
            .WithAttacker(back, GridPosition.BackCenter)
            .WithAttacker(giant, GridPosition.FrontTop)
            .WithDefender(deadFront, GridPosition.FrontBottom)
            .WithDefender(uncovered, GridPosition.BackBottom)
            .Build();

        Assert.That(engine.State.AttackerGrid, Is.EqualTo(new UnitGrid<BattleUnit>.Builder()
            .Place(front, GridPosition.FrontBottom, false)
            .Place(back with { Modifiers = [UnitModifier.Permanent(shy.Id), UnitModifier.FromGroup(penalty.Id)] }, GridPosition.BackCenter, false)
            .Place(giant, GridPosition.FrontTop, true)
            .Build()));
        Assert.That(engine.State.DefenderGrid, Is.EqualTo(new UnitGrid<BattleUnit>.Builder()
            .Place(deadFront, GridPosition.FrontBottom, false)
            .Place(uncovered, GridPosition.BackBottom, false)
            .Build()));
    }

    [Test]
    public void SelfBehindFrontLineDamageTest()
    {
        UnitModifierDefinition penalty = TestHelpers.SimpleModifier("penalty") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { Damage = new UnitStatModifier(0, 0, -50) }
        };
        UnitModifierDefinition shy = TestHelpers.SimpleModifier("shy") with { GroupModifiers = [new UnitGroupModifier(UnitGroupModifierType.Self, penalty.Id, [new UnitModifierCondition.BehindFrontLine()])] };
        UnitModifierDefinition rage = TestHelpers.SimpleModifier("rage") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { Damage = new UnitStatModifier(0, 25, 0) }
        };

        UnitDefinition ogreDefinition = TestHelpers.SimpleUnitDefinition("ogre", maxHitpoints: 500, initiative: 60, damage: 20);
        UnitDefinition archerDefinition = TestHelpers.SimpleUnitDefinition("archer", maxHitpoints: 100, initiative: 50, damage: 40);
        UnitDefinition priestDefinition = TestHelpers.SimpleUnitDefinition("priest", maxHitpoints: 100, initiative: 40, damage: 0) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("priest"), initiative: 40, damage: 0, accuracy: 100, reach: UnitAttackReach.Any) with
            {
                Type = UnitAttackType.Revive
            }
        };
        UnitDefinition guardDefinition = TestHelpers.SimpleUnitDefinition("guard", maxHitpoints: 20, initiative: 30, damage: 5);

        BattleUnit archer = new(new BattleUnitId(0), null, archerDefinition.Id, BattleSide.Attacker, 100, 0, 0, 1, [UnitModifier.Permanent(shy.Id), UnitModifier.Permanent(rage.Id)], [], null, [], null, false);
        BattleUnit priest = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, priestDefinition.Id, BattleSide.Attacker, hitpoints: 100);
        BattleUnit guard = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, guardDefinition.Id, BattleSide.Attacker, hitpoints: 20);
        BattleUnit ogre = TestHelpers.SimpleBattleUnit(new BattleUnitId(3), null, ogreDefinition.Id, BattleSide.Defender, hitpoints: 500);

        GlobalVariables globals = new() { BattleInitiativeVariance = 0, BattleDamageVariance = 0 };

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithGlobals(globals with { ModifierStacking = globals.ModifierStacking with { Damage = UnitModifierStackingType.Sum } })
            .WithDefinition(ogreDefinition)
            .WithDefinition(archerDefinition)
            .WithDefinition(priestDefinition)
            .WithDefinition(guardDefinition)
            .WithDefinition(penalty)
            .WithDefinition(shy)
            .WithDefinition(rage)
            .WithAttacker(archer, GridPosition.BackBottom)
            .WithAttacker(priest, GridPosition.BackCenter)
            .WithAttacker(guard, GridPosition.FrontTop)
            .WithDefender(ogre, GridPosition.FrontBottom)
            .Build();

        BattleUnit weakArcher = archer with { Modifiers = [UnitModifier.Permanent(shy.Id), UnitModifier.Permanent(rage.Id), UnitModifier.FromGroup(penalty.Id)] };

        Assert.That(engine.State.AttackerGrid, Is.EqualTo(new UnitGrid<BattleUnit>.Builder()
            .Place(weakArcher, GridPosition.BackBottom, false)
            .Place(priest, GridPosition.BackCenter, false)
            .Place(guard, GridPosition.FrontTop, false)
            .Build()));

        engine.CheckCommand(new BattleAttackCommand(ogre.Id, new BattleAttackUnitTarget(guard.Id)), [
            new BattleUnitAttackEvent(ogre.Id, new BattleAttackUnitTarget(guard.Id), [new UnitAttackDefinitionId("ogre")]),
            new BattleUnitAttackedEvent(ogre.Id, guard.Id, new UnitAttackDefinitionId("ogre")),
            new BattleUnitAttackHitEvent(ogre.Id, guard.Id, new UnitAttackDefinitionId("ogre"), 20, 0),
            new BattleUnitDiedEvent(guard.Id),
            new BattleUnitTurnEndingEvent(ogre.Id),
            new BattleUnitTurnEndedEvent(ogre.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(archer.Id, BattleUnitTurnType.Normal))
        ]);

        Assert.That(engine.State.AttackerGrid, Is.EqualTo(new UnitGrid<BattleUnit>.Builder()
            .Place(archer, GridPosition.BackBottom, false)
            .Place(priest, GridPosition.BackCenter, false)
            .Place(guard with { Hitpoints = 0 }, GridPosition.FrontTop, false)
            .Build()));

        engine.CheckCommand(new BattleAttackCommand(archer.Id, new BattleAttackUnitTarget(ogre.Id)), [
            new BattleUnitAttackEvent(archer.Id, new BattleAttackUnitTarget(ogre.Id), [new UnitAttackDefinitionId("archer")]),
            new BattleUnitAttackedEvent(archer.Id, ogre.Id, new UnitAttackDefinitionId("archer")),
            new BattleUnitAttackHitEvent(archer.Id, ogre.Id, new UnitAttackDefinitionId("archer"), 50, 0),
            new BattleUnitTurnEndingEvent(archer.Id),
            new BattleUnitTurnEndedEvent(archer.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(priest.Id, BattleUnitTurnType.Normal))
        ]);

        engine.CheckCommand(new BattleAttackCommand(priest.Id, new BattleAttackUnitTarget(guard.Id)), [
            new BattleUnitAttackEvent(priest.Id, new BattleAttackUnitTarget(guard.Id), [new UnitAttackDefinitionId("priest")]),
            new BattleUnitAttackedEvent(priest.Id, guard.Id, new UnitAttackDefinitionId("priest")),
            new BattleUnitAttackHitEvent(priest.Id, guard.Id, new UnitAttackDefinitionId("priest"), 0, 0),
            new BattleUnitRevivedEvent(guard.Id, 10),
            new BattleUnitTurnEndingEvent(priest.Id),
            new BattleUnitTurnEndedEvent(priest.Id),
            new BattleRoundEndedEvent(),
            new BattleRoundStartedEvent(BattleRound.Normal(2), [
                new BattleUnitTurn(ogre.Id, BattleUnitTurnType.Normal),
                new BattleUnitTurn(archer.Id, BattleUnitTurnType.Normal),
                new BattleUnitTurn(priest.Id, BattleUnitTurnType.Normal),
                new BattleUnitTurn(guard.Id, BattleUnitTurnType.Normal)
            ]),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(ogre.Id, BattleUnitTurnType.Normal))
        ]);

        Assert.That(engine.State.AttackerGrid, Is.EqualTo(new UnitGrid<BattleUnit>.Builder()
            .Place(weakArcher, GridPosition.BackBottom, false)
            .Place(priest, GridPosition.BackCenter, false)
            .Place(guard with { Hitpoints = 10, IsRevived = true }, GridPosition.FrontTop, false)
            .Build()));

        _ = engine.DispatchCommand(new BattleAttackCommand(ogre.Id, new BattleAttackUnitTarget(priest.Id)));

        engine.CheckCommand(new BattleAttackCommand(archer.Id, new BattleAttackUnitTarget(ogre.Id)), [
            new BattleUnitAttackEvent(archer.Id, new BattleAttackUnitTarget(ogre.Id), [new UnitAttackDefinitionId("archer")]),
            new BattleUnitAttackedEvent(archer.Id, ogre.Id, new UnitAttackDefinitionId("archer")),
            new BattleUnitAttackHitEvent(archer.Id, ogre.Id, new UnitAttackDefinitionId("archer"), 25, 0),
            new BattleUnitTurnEndingEvent(archer.Id),
            new BattleUnitTurnEndedEvent(archer.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(priest.Id, BattleUnitTurnType.Normal))
        ]);
    }

    [Test]
    public void SelfBehindFrontLineHealTest()
    {
        UnitModifierDefinition penalty = TestHelpers.SimpleModifier("penalty") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { Heal = new UnitStatModifier(0, 0, -50) }
        };
        UnitModifierDefinition shy = TestHelpers.SimpleModifier("shy") with { GroupModifiers = [new UnitGroupModifier(UnitGroupModifierType.Self, penalty.Id, [new UnitModifierCondition.BehindFrontLine()])] };
        UnitModifierDefinition mercy = TestHelpers.SimpleModifier("mercy") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { Heal = new UnitStatModifier(0, 25, 0) }
        };

        UnitDefinition clericDefinition = TestHelpers.SimpleUnitDefinition("cleric", maxHitpoints: 100, initiative: 60, damage: 0) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("cleric"), initiative: 60, damage: 0, accuracy: 100, reach: UnitAttackReach.Any) with
            {
                Type = UnitAttackType.Heal,
                Heal = 40
            }
        };
        UnitDefinition guardDefinition = TestHelpers.SimpleUnitDefinition("guard", maxHitpoints: 200, initiative: 40, damage: 5);
        UnitDefinition ogreDefinition = TestHelpers.SimpleUnitDefinition("ogre", maxHitpoints: 100, initiative: 30, damage: 20);

        ImmutableArray<UnitModifier> clericModifiers = [UnitModifier.Permanent(shy.Id), UnitModifier.Permanent(mercy.Id)];

        BattleUnit backCleric = new(new BattleUnitId(0), null, clericDefinition.Id, BattleSide.Attacker, 100, 0, 0, 1, clericModifiers, [], null, [], null, false);
        BattleUnit frontCleric = new(new BattleUnitId(1), null, clericDefinition.Id, BattleSide.Attacker, 100, 0, 0, 1, clericModifiers, [], null, [], null, false);
        BattleUnit guard = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, guardDefinition.Id, BattleSide.Attacker, hitpoints: 10);
        BattleUnit ogre = TestHelpers.SimpleBattleUnit(new BattleUnitId(3), null, ogreDefinition.Id, BattleSide.Defender, hitpoints: 100);

        GlobalVariables globals = new() { BattleInitiativeVariance = 0, BattleDamageVariance = 0 };

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithGlobals(globals with { ModifierStacking = globals.ModifierStacking with { Heal = UnitModifierStackingType.Sum } })
            .WithDefinition(clericDefinition)
            .WithDefinition(guardDefinition)
            .WithDefinition(ogreDefinition)
            .WithDefinition(penalty)
            .WithDefinition(shy)
            .WithDefinition(mercy)
            .WithAttacker(backCleric, GridPosition.BackBottom)
            .WithAttacker(frontCleric, GridPosition.FrontCenter)
            .WithAttacker(guard, GridPosition.FrontTop)
            .WithDefender(ogre, GridPosition.FrontBottom)
            .Build();

        engine.CheckCommand(new BattleAttackCommand(backCleric.Id, new BattleAttackUnitTarget(guard.Id)), [
            new BattleUnitAttackEvent(backCleric.Id, new BattleAttackUnitTarget(guard.Id), [new UnitAttackDefinitionId("cleric")]),
            new BattleUnitAttackedEvent(backCleric.Id, guard.Id, new UnitAttackDefinitionId("cleric")),
            new BattleUnitAttackHitEvent(backCleric.Id, guard.Id, new UnitAttackDefinitionId("cleric"), 0, 0),
            new BattleUnitHealedEvent(guard.Id, 35),
            new BattleUnitTurnEndingEvent(backCleric.Id),
            new BattleUnitTurnEndedEvent(backCleric.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(frontCleric.Id, BattleUnitTurnType.Normal))
        ]);

        engine.CheckCommand(new BattleAttackCommand(frontCleric.Id, new BattleAttackUnitTarget(guard.Id)), [
            new BattleUnitAttackEvent(frontCleric.Id, new BattleAttackUnitTarget(guard.Id), [new UnitAttackDefinitionId("cleric")]),
            new BattleUnitAttackedEvent(frontCleric.Id, guard.Id, new UnitAttackDefinitionId("cleric")),
            new BattleUnitAttackHitEvent(frontCleric.Id, guard.Id, new UnitAttackDefinitionId("cleric"), 0, 0),
            new BattleUnitHealedEvent(guard.Id, 85),
            new BattleUnitTurnEndingEvent(frontCleric.Id),
            new BattleUnitTurnEndedEvent(frontCleric.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(guard.Id, BattleUnitTurnType.Normal))
        ]);
    }

    [Test]
    public void TransformedSelfBehindFrontLineTest()
    {
        UnitModifierDefinition penalty = TestHelpers.SimpleModifier("penalty") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { Initiative = new UnitStatModifier(0, -90, 0) }
        };
        UnitModifierDefinition clumsy = TestHelpers.SimpleModifier("clumsy") with
        {
            GroupModifiers = [new UnitGroupModifier(UnitGroupModifierType.Self, penalty.Id, [new UnitModifierCondition.BehindFrontLine(), new UnitModifierCondition.Transformed()])]
        };
        UnitModifierDefinition haste = TestHelpers.SimpleModifier("haste") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { Initiative = new UnitStatModifier(0, 10, 0) }
        };

        UnitDefinition doppelgangerDefinition = TestHelpers.SimpleUnitDefinition("doppelganger", maxHitpoints: 100, initiative: 50, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("doppelganger"), initiative: 50, damage: 5, accuracy: 100, reach: UnitAttackReach.Any) with
            {
                Type = UnitAttackType.Doppelganger,
                IsInfinite = true
            },
            NativeModifierIds = [clumsy.Id]
        };
        UnitDefinition knightDefinition = TestHelpers.SimpleUnitDefinition("knight", maxHitpoints: 100, initiative: 40, damage: 25);
        UnitDefinition guardDefinition = TestHelpers.SimpleUnitDefinition("guard", maxHitpoints: 25, initiative: 20, damage: 5);

        BattleUnit doppelganger = new(new BattleUnitId(0), null, doppelgangerDefinition.Id, BattleSide.Attacker, 100, 0, 0, 1, [UnitModifier.Native(clumsy.Id), UnitModifier.Permanent(haste.Id)], [], null, [], null, false);
        BattleUnit guard = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, guardDefinition.Id, BattleSide.Attacker, hitpoints: 25);
        BattleUnit knight = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, knightDefinition.Id, BattleSide.Defender, hitpoints: 100);

        GlobalVariables globals = new() { BattleInitiativeVariance = 0, BattleDamageVariance = 0 };

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithGlobals(globals with { ModifierStacking = globals.ModifierStacking with { Initiative = UnitModifierStackingType.Sum } })
            .WithDefinition(doppelgangerDefinition)
            .WithDefinition(knightDefinition)
            .WithDefinition(guardDefinition)
            .WithDefinition(penalty)
            .WithDefinition(clumsy)
            .WithDefinition(haste)
            .WithAttacker(doppelganger, GridPosition.BackBottom)
            .WithAttacker(guard, GridPosition.FrontCenter)
            .WithDefender(knight, GridPosition.FrontBottom)
            .Build();

        Assert.That(engine.State.AttackerGrid, Is.EqualTo(new UnitGrid<BattleUnit>.Builder()
            .Place(doppelganger, GridPosition.BackBottom, false)
            .Place(guard, GridPosition.FrontCenter, false)
            .Build()));

        engine.CheckCommand(new BattleAttackCommand(doppelganger.Id, new BattleAttackUnitTarget(knight.Id)), [
            new BattleUnitAttackEvent(doppelganger.Id, new BattleAttackUnitTarget(knight.Id), [new UnitAttackDefinitionId("doppelganger")]),
            new BattleUnitTransformAppliedEvent(doppelganger.Id, doppelganger.Id, BattleTransformType.Doppelganger, knightDefinition.Id, 1, 100, 100, null),
            new BattleUnitTurnEndingEvent(doppelganger.Id),
            new BattleUnitTurnEndedEvent(doppelganger.Id),
            new BattleRoundEndedEvent(),
            new BattleRoundStartedEvent(BattleRound.Normal(1), [
                new BattleUnitTurn(knight.Id, BattleUnitTurnType.Normal),
                new BattleUnitTurn(guard.Id, BattleUnitTurnType.Normal),
                new BattleUnitTurn(doppelganger.Id, BattleUnitTurnType.Normal)
            ]),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(knight.Id, BattleUnitTurnType.Normal))
        ]);

        BattleUnit transformed = doppelganger with
        {
            DefinitionId = knightDefinition.Id,
            Modifiers = [UnitModifier.Permanent(haste.Id)],
            StatusEffects = [new BattleTransformStatusEffect(BattleTransformType.Doppelganger, doppelgangerDefinition.Id, 1, null)]
        };

        Assert.That(engine.State.AttackerGrid, Is.EqualTo(new UnitGrid<BattleUnit>.Builder()
            .Place(transformed with { Modifiers = [UnitModifier.Permanent(haste.Id), UnitModifier.FromGroup(penalty.Id)] }, GridPosition.BackBottom, false)
            .Place(guard, GridPosition.FrontCenter, false)
            .Build()));

        engine.CheckCommand(new BattleAttackCommand(knight.Id, new BattleAttackUnitTarget(guard.Id)), [
            new BattleUnitAttackEvent(knight.Id, new BattleAttackUnitTarget(guard.Id), [new UnitAttackDefinitionId("knight")]),
            new BattleUnitAttackedEvent(knight.Id, guard.Id, new UnitAttackDefinitionId("knight")),
            new BattleUnitAttackHitEvent(knight.Id, guard.Id, new UnitAttackDefinitionId("knight"), 25, 0),
            new BattleUnitDiedEvent(guard.Id),
            new BattleUnitTurnEndingEvent(knight.Id),
            new BattleUnitTurnEndedEvent(knight.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(doppelganger.Id, BattleUnitTurnType.Normal))
        ]);

        Assert.That(engine.State.AttackerGrid, Is.EqualTo(new UnitGrid<BattleUnit>.Builder()
            .Place(transformed, GridPosition.BackBottom, false)
            .Place(guard with { Hitpoints = 0 }, GridPosition.FrontCenter, false)
            .Build()));

        engine.CheckCommand(new BattleAttackCommand(doppelganger.Id, new BattleAttackUnitTarget(knight.Id)), [
            new BattleUnitAttackEvent(doppelganger.Id, new BattleAttackUnitTarget(knight.Id), [new UnitAttackDefinitionId("knight")]),
            new BattleUnitAttackedEvent(doppelganger.Id, knight.Id, new UnitAttackDefinitionId("knight")),
            new BattleUnitAttackHitEvent(doppelganger.Id, knight.Id, new UnitAttackDefinitionId("knight"), 25, 0),
            new BattleUnitTurnEndingEvent(doppelganger.Id),
            new BattleUnitTurnEndedEvent(doppelganger.Id),
            new BattleRoundEndedEvent(),
            new BattleRoundStartedEvent(BattleRound.Normal(2), [
                new BattleUnitTurn(doppelganger.Id, BattleUnitTurnType.Normal),
                new BattleUnitTurn(knight.Id, BattleUnitTurnType.Normal)
            ]),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(doppelganger.Id, BattleUnitTurnType.Normal))
        ]);
    }

    [Test]
    public void SelfBehindFrontLineConditionTest()
    {
        UnitModifierDefinition penalty = TestHelpers.SimpleModifier("penalty");
        UnitModifierDefinition clumsiness = TestHelpers.SimpleModifier("clumsiness");
        UnitModifierDefinition shy = TestHelpers.SimpleModifier("shy") with
        {
            GroupModifiers =
            [
                new UnitGroupModifier(UnitGroupModifierType.Self, penalty.Id, [new UnitModifierCondition.BehindFrontLine(), new UnitModifierCondition.Level(UnitModifierCondition.ComparisonType.GreaterOrEqual, 3)]),
                new UnitGroupModifier(UnitGroupModifierType.Self, clumsiness.Id, [new UnitModifierCondition.BehindFrontLine(), new UnitModifierCondition.Transformed(), new UnitModifierCondition.Level(UnitModifierCondition.ComparisonType.GreaterOrEqual, 3)])
            ]
        };

        UnitDefinition guardDefinition = TestHelpers.SimpleUnitDefinition("guard", maxHitpoints: 100, initiative: 20, damage: 5);
        UnitDefinition archerDefinition = TestHelpers.SimpleUnitDefinition("archer", maxHitpoints: 100, initiative: 50, damage: 40) with { NativeModifierIds = [shy.Id] };
        UnitDefinition impDefinition = TestHelpers.SimpleUnitDefinition("imp", maxHitpoints: 100, initiative: 30, damage: 5);

        BattleUnit guard = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, guardDefinition.Id, BattleSide.Attacker, hitpoints: 100);
        BattleUnit recruit = new(new BattleUnitId(1), null, archerDefinition.Id, BattleSide.Attacker, 100, 0, 0, 1, [UnitModifier.Native(shy.Id)], [], null, [], null, false);
        BattleUnit veteran = new(new BattleUnitId(2), null, archerDefinition.Id, BattleSide.Attacker, 100, 0, 0, 3, [UnitModifier.Native(shy.Id)], [], null, [], null, false);
        BattleUnit otherGuard = TestHelpers.SimpleBattleUnit(new BattleUnitId(3), null, guardDefinition.Id, BattleSide.Defender, hitpoints: 100);
        BattleUnit transformedRecruit = new(new BattleUnitId(4), null, impDefinition.Id, BattleSide.Defender, 100, 0, 0, 3, [], [], null, [], null, false)
        {
            StatusEffects = [new BattleTransformStatusEffect(BattleTransformType.Transform, archerDefinition.Id, 1, null)]
        };
        BattleUnit transformedVeteran = new(new BattleUnitId(5), null, impDefinition.Id, BattleSide.Defender, 100, 0, 0, 1, [], [], null, [], null, false)
        {
            StatusEffects = [new BattleTransformStatusEffect(BattleTransformType.Transform, archerDefinition.Id, 3, null)]
        };

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(guardDefinition)
            .WithDefinition(archerDefinition)
            .WithDefinition(impDefinition)
            .WithDefinition(new UnitDynamicUpgradeDefinition(archerDefinition.Id, UpgradeChangeLevel: 10, UnitDynamicUpgrade.Empty, UnitDynamicUpgrade.Empty))
            .WithDefinition(new UnitDynamicUpgradeDefinition(impDefinition.Id, UpgradeChangeLevel: 10, UnitDynamicUpgrade.Empty, UnitDynamicUpgrade.Empty))
            .WithDefinition(penalty)
            .WithDefinition(clumsiness)
            .WithDefinition(shy)
            .WithAttacker(guard, GridPosition.FrontCenter)
            .WithAttacker(recruit, GridPosition.BackTop)
            .WithAttacker(veteran, GridPosition.BackBottom)
            .WithDefender(otherGuard, GridPosition.FrontCenter)
            .WithDefender(transformedRecruit, GridPosition.BackTop)
            .WithDefender(transformedVeteran, GridPosition.BackBottom)
            .Build();

        Assert.That(engine.State.AttackerGrid, Is.EqualTo(new UnitGrid<BattleUnit>.Builder()
            .Place(guard, GridPosition.FrontCenter, false)
            .Place(recruit, GridPosition.BackTop, false)
            .Place(veteran with { Modifiers = [UnitModifier.Native(shy.Id), UnitModifier.FromGroup(penalty.Id)] }, GridPosition.BackBottom, false)
            .Build()));
        Assert.That(engine.State.DefenderGrid, Is.EqualTo(new UnitGrid<BattleUnit>.Builder()
            .Place(otherGuard, GridPosition.FrontCenter, false)
            .Place(transformedRecruit, GridPosition.BackTop, false)
            .Place(transformedVeteran with { Modifiers = [UnitModifier.FromGroup(clumsiness.Id)] }, GridPosition.BackBottom, false)
            .Build()));
    }

    [Test]
    public void GroupModifierFromBehindFrontLineTest()
    {
        UnitModifierDefinition song = TestHelpers.SimpleModifier("song");
        UnitModifierDefinition echo = TestHelpers.SimpleModifier("echo");
        UnitModifierDefinition aura = TestHelpers.SimpleModifier("aura") with
        {
            GroupModifiers =
            [
                new UnitGroupModifier(UnitGroupModifierType.All, song.Id, [new UnitModifierCondition.BehindFrontLine()]),
                new UnitGroupModifier(UnitGroupModifierType.All, echo.Id, [new UnitModifierCondition.Transformed()])
            ]
        };

        UnitDefinition bardDefinition = TestHelpers.SimpleUnitDefinition("bard", maxHitpoints: 100, initiative: 50, damage: 5) with { NativeModifierIds = [aura.Id] };
        UnitDefinition impDefinition = TestHelpers.SimpleUnitDefinition("imp", maxHitpoints: 100, initiative: 30, damage: 5);

        BattleUnit frontBard = new(new BattleUnitId(0), null, bardDefinition.Id, BattleSide.Attacker, 100, 0, 0, 1, [UnitModifier.Native(aura.Id)], [], null, [], null, false);
        BattleUnit backBard = new(new BattleUnitId(1), null, bardDefinition.Id, BattleSide.Attacker, 100, 0, 0, 1, [UnitModifier.Native(aura.Id)], [], null, [], null, false);
        BattleUnit imp = new(new BattleUnitId(2), null, impDefinition.Id, BattleSide.Defender, 100, 0, 0, 1, [], [], null, [], null, false);
        BattleUnit transformedBard = new(new BattleUnitId(3), null, impDefinition.Id, BattleSide.Defender, 100, 0, 0, 1, [], [], null, [], null, false)
        {
            StatusEffects = [new BattleTransformStatusEffect(BattleTransformType.Transform, bardDefinition.Id, 1, null)]
        };

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(bardDefinition)
            .WithDefinition(impDefinition)
            .WithDefinition(song)
            .WithDefinition(echo)
            .WithDefinition(aura)
            .WithAttacker(frontBard, GridPosition.FrontCenter)
            .WithAttacker(backBard, GridPosition.BackCenter)
            .WithDefender(imp, GridPosition.FrontCenter)
            .WithDefender(transformedBard, GridPosition.BackCenter)
            .Build();

        Assert.That(engine.State.AttackerGrid, Is.EqualTo(new UnitGrid<BattleUnit>.Builder()
            .Place(frontBard with { Modifiers = [UnitModifier.Native(aura.Id), UnitModifier.FromGroup(song.Id)] }, GridPosition.FrontCenter, false)
            .Place(backBard with { Modifiers = [UnitModifier.Native(aura.Id), UnitModifier.FromGroup(song.Id)] }, GridPosition.BackCenter, false)
            .Build()));
        Assert.That(engine.State.DefenderGrid, Is.EqualTo(new UnitGrid<BattleUnit>.Builder()
            .Place(imp with { Modifiers = [UnitModifier.FromGroup(echo.Id)] }, GridPosition.FrontCenter, false)
            .Place(transformedBard with { Modifiers = [UnitModifier.FromGroup(echo.Id)] }, GridPosition.BackCenter, false)
            .Build()));
    }
}
