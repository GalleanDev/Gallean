namespace Gallean.Engine.Tests;

public sealed class BattleEngineDoppelgangerAttackTests
{
    private static UnitDefinition DoppelgangerDefinition()
    {
        return TestHelpers.SimpleUnitDefinition("doppelganger", maxHitpoints: 60, initiative: 50, damage: 5) with
        {
            Level = 3,
            Attack = TestHelpers.SimpleAttack(
                    new UnitAttackDefinitionId("doppelganger"),
                    initiative: 50,
                    damage: 5,
                    accuracy: 100,
                    reach: UnitAttackReach.Any) with
                {
                    Type = UnitAttackType.Doppelganger,
                    IsInfinite = true
                }
        };
    }

    [Test]
    public void TransformsIntoTargetTest()
    {
        UnitDefinition doppelgangerDefinition = DoppelgangerDefinition();
        UnitDefinition knightDefinition = TestHelpers.SimpleUnitDefinition("knight", maxHitpoints: 120, initiative: 40, damage: 25) with
        {
            Level = 2
        };

        BattleUnit doppelganger = new(new BattleUnitId(0), null, doppelgangerDefinition.Id, BattleSide.Attacker, 30, 0, 0, 3, [], [], null, [], null, false);
        BattleUnit knight = new(new BattleUnitId(1), null, knightDefinition.Id, BattleSide.Defender, 120, 0, 0, 2, [], [], null, [], null, false);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(doppelgangerDefinition)
            .WithDefinition(knightDefinition)
            .WithAttacker(doppelganger, GridPosition.FrontBottom)
            .WithDefender(knight, GridPosition.FrontBottom)
            .Build();

        Assert.That(engine.State, Is.EqualTo(
            engine.State with
            {
                AttackerGrid = new UnitGrid<BattleUnit>.Builder()
                    .Place(doppelganger, GridPosition.FrontBottom, false)
                    .Build(),
                DefenderGrid = new UnitGrid<BattleUnit>.Builder()
                    .Place(knight, GridPosition.FrontBottom, false)
                    .Build(),
                CurrentUnitTurn = new BattleUnitTurn(doppelganger.Id, BattleUnitTurnType.Doppelganger),
                TurnQueue = [],
                CurrentRound = BattleRound.Opening(1)
            }));

        engine.CheckCommand(new BattleAttackCommand(doppelganger.Id, new BattleAttackUnitTarget(knight.Id)),
        [
            new BattleUnitAttackEvent(doppelganger.Id, new BattleAttackUnitTarget(knight.Id), [doppelgangerDefinition.Attack.Id]),
            new BattleUnitTransformAppliedEvent(doppelganger.Id, doppelganger.Id, BattleTransformType.Doppelganger, knightDefinition.Id, 2, 60, 120, null),
            new BattleUnitTurnEndingEvent(doppelganger.Id),
            new BattleUnitTurnEndedEvent(doppelganger.Id),
            new BattleRoundEndedEvent(),
            new BattleRoundStartedEvent(BattleRound.Normal(1), [new BattleUnitTurn(doppelganger.Id, BattleUnitTurnType.Normal), new BattleUnitTurn(knight.Id, BattleUnitTurnType.Normal)]),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(doppelganger.Id, BattleUnitTurnType.Normal))
        ]);

        BattleUnit transformed = doppelganger with
        {
            DefinitionId = knightDefinition.Id,
            Hitpoints = 60,
            Level = 2,
            StatusEffects = [new BattleTransformStatusEffect(BattleTransformType.Doppelganger, doppelgangerDefinition.Id, 3, null)]
        };

        Assert.That(engine.State, Is.EqualTo(
            engine.State with
            {
                AttackerGrid = new UnitGrid<BattleUnit>.Builder()
                    .Place(transformed, GridPosition.FrontBottom, false)
                    .Build(),
                DefenderGrid = new UnitGrid<BattleUnit>.Builder()
                    .Place(knight, GridPosition.FrontBottom, false)
                    .Build(),
                CurrentUnitTurn = new BattleUnitTurn(doppelganger.Id, BattleUnitTurnType.Normal)
            }));

        engine.CheckCommand(new BattleAttackCommand(doppelganger.Id, new BattleAttackUnitTarget(knight.Id)),
        [
            new BattleUnitAttackEvent(doppelganger.Id, new BattleAttackUnitTarget(knight.Id), [knightDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(doppelganger.Id, knight.Id, knightDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(doppelganger.Id, knight.Id, knightDefinition.Attack.Id, 25, 0),
            new BattleUnitTurnEndingEvent(doppelganger.Id),
            new BattleUnitTurnEndedEvent(doppelganger.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(knight.Id, BattleUnitTurnType.Normal))
        ]);
    }

    [Test]
    public void TransformsIntoAllyTest()
    {
        UnitDefinition doppelgangerDefinition = DoppelgangerDefinition();
        UnitDefinition healerDefinition = TestHelpers.SimpleUnitDefinition("healer", maxHitpoints: 40, initiative: 30, damage: 0) with
        {
            Level = 2
        };
        UnitDefinition enemyDefinition = TestHelpers.SimpleUnitDefinition("enemy", maxHitpoints: 100, initiative: 20, damage: 5);

        BattleUnit doppelganger = new(new BattleUnitId(0), null, doppelgangerDefinition.Id, BattleSide.Attacker, 60, 0, 0, 3, [], [], null, [], null, false);
        BattleUnit healer = new(new BattleUnitId(1), null, healerDefinition.Id, BattleSide.Attacker, 40, 0, 0, 2, [], [], null, [], null, false);
        BattleUnit enemy = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, enemyDefinition.Id, BattleSide.Defender, hitpoints: 100);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(doppelgangerDefinition)
            .WithDefinition(healerDefinition)
            .WithDefinition(enemyDefinition)
            .WithAttacker(doppelganger, GridPosition.FrontBottom)
            .WithAttacker(healer, GridPosition.BackBottom)
            .WithDefender(enemy, GridPosition.FrontBottom)
            .Build();

        engine.CheckCommand(new BattleAttackCommand(doppelganger.Id, new BattleAttackUnitTarget(healer.Id)),
        [
            new BattleUnitAttackEvent(doppelganger.Id, new BattleAttackUnitTarget(healer.Id), [doppelgangerDefinition.Attack.Id]),
            new BattleUnitTransformAppliedEvent(doppelganger.Id, doppelganger.Id, BattleTransformType.Doppelganger, healerDefinition.Id, 2, 40, 40, null),
            new BattleUnitTurnEndingEvent(doppelganger.Id),
            new BattleUnitTurnEndedEvent(doppelganger.Id),
            new BattleRoundEndedEvent(),
            new BattleRoundStartedEvent(BattleRound.Normal(1), [new BattleUnitTurn(doppelganger.Id, BattleUnitTurnType.Normal), new BattleUnitTurn(healer.Id, BattleUnitTurnType.Normal), new BattleUnitTurn(enemy.Id, BattleUnitTurnType.Normal)]),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(doppelganger.Id, BattleUnitTurnType.Normal))
        ]);

        BattleUnit transformed = doppelganger with
        {
            DefinitionId = healerDefinition.Id,
            Hitpoints = 40,
            Level = 2,
            StatusEffects = [new BattleTransformStatusEffect(BattleTransformType.Doppelganger, doppelgangerDefinition.Id, 3, null)]
        };

        Assert.That(engine.State, Is.EqualTo(
            engine.State with
            {
                AttackerGrid = new UnitGrid<BattleUnit>.Builder()
                    .Place(transformed, GridPosition.FrontBottom, false)
                    .Place(healer, GridPosition.BackBottom, false)
                    .Build(),
                DefenderGrid = new UnitGrid<BattleUnit>.Builder()
                    .Place(enemy, GridPosition.FrontBottom, false)
                    .Build(),
                CurrentUnitTurn = new BattleUnitTurn(doppelganger.Id, BattleUnitTurnType.Normal)
            }));
    }

    [Test]
    public void InvalidTargetsTest()
    {
        UnitDefinition doppelgangerDefinition = DoppelgangerDefinition();
        UnitDefinition guardianDefinition = TestHelpers.SimpleUnitDefinition("guardian", maxHitpoints: 200, initiative: 20, damage: 30) with
        {
            Category = UnitCategory.Guardian
        };
        UnitDefinition giantDefinition = TestHelpers.SimpleUnitDefinition("giant", maxHitpoints: 300, initiative: 30, damage: 40) with
        {
            IsLarge = true
        };

        BattleUnit doppelganger = new(new BattleUnitId(0), null, doppelgangerDefinition.Id, BattleSide.Attacker, 60, 0, 0, 3, [], [], null, [], null, false);
        BattleUnit twin = new(new BattleUnitId(1), null, doppelgangerDefinition.Id, BattleSide.Attacker, 60, 0, 0, 3, [], [], null, [], null, false);
        BattleUnit guardian = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, guardianDefinition.Id, BattleSide.Defender, hitpoints: 200);
        BattleUnit giant = TestHelpers.SimpleBattleUnit(new BattleUnitId(3), null, giantDefinition.Id, BattleSide.Defender, hitpoints: 300);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(doppelgangerDefinition)
            .WithDefinition(guardianDefinition)
            .WithDefinition(giantDefinition)
            .WithAttacker(doppelganger, GridPosition.FrontBottom)
            .WithAttacker(twin, GridPosition.BackBottom)
            .WithDefender(guardian, GridPosition.FrontBottom)
            .WithDefender(giant, GridPosition.FrontTop)
            .Build();

        engine.CheckCommandError(
            new BattleAttackCommand(doppelganger.Id, new BattleAttackUnitTarget(guardian.Id)),
            BattleCommandError.DoppelgangerTargetInvalid);
        engine.CheckCommandError(
            new BattleAttackCommand(doppelganger.Id, new BattleAttackUnitTarget(giant.Id)),
            BattleCommandError.DoppelgangerTargetInvalid);
        engine.CheckCommandError(
            new BattleAttackCommand(doppelganger.Id, new BattleAttackUnitTarget(twin.Id)),
            BattleCommandError.DoppelgangerTargetInvalid);
        engine.CheckCommandError(
            new BattleAttackCommand(doppelganger.Id, new BattleAttackUnitTarget(doppelganger.Id)),
            BattleCommandError.DoppelgangerTargetInvalid);
    }

    [Test]
    public void OpeningTurnTest()
    {
        UnitDefinition doppelgangerDefinition = DoppelgangerDefinition();
        UnitDefinition knightDefinition = TestHelpers.SimpleUnitDefinition("knight", maxHitpoints: 120, initiative: 90, damage: 25) with
        {
            Level = 2
        };

        BattleUnit doppelganger = new(new BattleUnitId(0), null, doppelgangerDefinition.Id, BattleSide.Attacker, 60, 0, 0, 3, [], [], null, [], null, false);
        BattleUnit knight = new(new BattleUnitId(1), null, knightDefinition.Id, BattleSide.Defender, 120, 0, 0, 2, [], [], null, [], null, false);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(doppelgangerDefinition)
            .WithDefinition(knightDefinition)
            .WithAttacker(doppelganger, GridPosition.FrontBottom)
            .WithDefender(knight, GridPosition.FrontBottom)
            .Build();

        Assert.That(engine.State, Is.EqualTo(
            engine.State with
            {
                AttackerGrid = new UnitGrid<BattleUnit>.Builder()
                    .Place(doppelganger, GridPosition.FrontBottom, false)
                    .Build(),
                DefenderGrid = new UnitGrid<BattleUnit>.Builder()
                    .Place(knight, GridPosition.FrontBottom, false)
                    .Build(),
                CurrentUnitTurn = new BattleUnitTurn(doppelganger.Id, BattleUnitTurnType.Doppelganger),
                TurnQueue = [],
                CurrentRound = BattleRound.Opening(1)
            }));

        engine.CheckCommandError(new BattleWaitCommand(doppelganger.Id), BattleCommandError.ActionNotAvailable);
        engine.CheckCommandError(new BattleRetreatCommand(doppelganger.Id), BattleCommandError.ActionNotAvailable);

        _ = engine.DispatchCommand(new BattleSkipCommand(doppelganger.Id));

        Assert.That(engine.State, Is.EqualTo(
            engine.State with
            {
                AttackerGrid = new UnitGrid<BattleUnit>.Builder()
                    .Place(doppelganger, GridPosition.FrontBottom, false)
                    .Build(),
                DefenderGrid = new UnitGrid<BattleUnit>.Builder()
                    .Place(knight, GridPosition.FrontBottom, false)
                    .Build(),
                CurrentUnitTurn = new BattleUnitTurn(knight.Id, BattleUnitTurnType.Normal),
                TurnQueue = [new BattleUnitTurn(doppelganger.Id, BattleUnitTurnType.Normal)],
                CurrentRound = BattleRound.Normal(1)
            }));
    }

    [Test]
    public void TransformedExperienceTest()
    {
        UnitDefinition doppelgangerDefinition = DoppelgangerDefinition() with
        {
            ExperienceKilled = 40
        };
        UnitDefinition knightDefinition = TestHelpers.SimpleUnitDefinition("knight", maxHitpoints: 10, initiative: 40, damage: 25) with
        {
            Level = 2,
            ExperienceKilled = 400
        };

        BattleUnit doppelganger = new(new BattleUnitId(0), null, doppelgangerDefinition.Id, BattleSide.Attacker, 60, 0, 0, 3, [], [], null, [], null, false);
        BattleUnit knight = new(new BattleUnitId(1), null, knightDefinition.Id, BattleSide.Defender, 10, 0, 0, 2, [], [], null, [], null, false);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(doppelgangerDefinition)
            .WithDefinition(knightDefinition)
            .WithAttacker(doppelganger, GridPosition.FrontBottom)
            .WithDefender(knight, GridPosition.FrontBottom)
            .Build();

        _ = engine.DispatchCommand(new BattleAttackCommand(doppelganger.Id, new BattleAttackUnitTarget(knight.Id)));

        engine.CheckCommand(new BattleAttackCommand(doppelganger.Id, new BattleAttackUnitTarget(knight.Id)),
        [
            new BattleUnitAttackEvent(doppelganger.Id, new BattleAttackUnitTarget(knight.Id), [knightDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(doppelganger.Id, knight.Id, knightDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(doppelganger.Id, knight.Id, knightDefinition.Attack.Id, 25, 0),
            new BattleUnitDiedEvent(knight.Id),
            new BattleUnitExperienceGainedEvent(doppelganger.Id, 400),
            new BattleUnitTurnEndingEvent(doppelganger.Id),
            new BattleRoundEndedEvent(),
            new BattleUnitTransformRestoredEvent(doppelganger.Id, BattleTransformType.Doppelganger, doppelgangerDefinition.Id, 60, 60),
            new BattleEndedEvent(BattleSide.Attacker),
            new BattleUnitExperienceGainedEvent(doppelganger.Id, 400)
        ]);

        BattleUnit restored = doppelganger with
        {
            Hitpoints = 60,
            ExperienceGained = 400
        };

        Assert.That(engine.State, Is.EqualTo(
            engine.State with
            {
                AttackerGrid = new UnitGrid<BattleUnit>.Builder()
                    .Place(restored, GridPosition.FrontBottom, false)
                    .Build(),
                DefenderGrid = new UnitGrid<BattleUnit>.Builder()
                    .Place(knight with { Hitpoints = 0 }, GridPosition.FrontBottom, false)
                    .Build(),
                Outcome = new BattleOutcome(BattleSide.Attacker)
            }));
    }

    [Test]
    public void KilledTransformedExperienceTest()
    {
        UnitDefinition doppelgangerDefinition = DoppelgangerDefinition() with
        {
            ExperienceKilled = 40
        };
        UnitDefinition knightDefinition = TestHelpers.SimpleUnitDefinition("knight", maxHitpoints: 20, initiative: 40, damage: 25) with
        {
            Level = 2,
            ExperienceKilled = 400
        };
        UnitDefinition archerDefinition = TestHelpers.SimpleUnitDefinition("archer", maxHitpoints: 100, initiative: 90, damage: 100);

        BattleUnit doppelganger = new(new BattleUnitId(0), null, doppelgangerDefinition.Id, BattleSide.Attacker, 60, 0, 0, 3, [], [], null, [], null, false);
        BattleUnit knight = new(new BattleUnitId(1), null, knightDefinition.Id, BattleSide.Defender, 20, 0, 0, 2, [], [], null, [], null, false);
        BattleUnit archer = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, archerDefinition.Id, BattleSide.Defender, hitpoints: 100);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(doppelgangerDefinition)
            .WithDefinition(knightDefinition)
            .WithDefinition(archerDefinition)
            .WithAttacker(doppelganger, GridPosition.FrontBottom)
            .WithDefender(knight, GridPosition.FrontBottom)
            .WithDefender(archer, GridPosition.BackBottom)
            .Build();

        _ = engine.DispatchCommand(new BattleAttackCommand(doppelganger.Id, new BattleAttackUnitTarget(knight.Id)));
        engine.CheckCommand(new BattleAttackCommand(archer.Id, new BattleAttackUnitTarget(doppelganger.Id)),
        [
            new BattleUnitAttackEvent(archer.Id, new BattleAttackUnitTarget(doppelganger.Id), [archerDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(archer.Id, doppelganger.Id, archerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(archer.Id, doppelganger.Id, archerDefinition.Attack.Id, 100, 0),
            new BattleUnitDiedEvent(doppelganger.Id),
            new BattleUnitExperienceGainedEvent(knight.Id, 20),
            new BattleUnitExperienceGainedEvent(archer.Id, 20),
            new BattleUnitTurnEndingEvent(archer.Id),
            new BattleRoundEndedEvent(),
            new BattleUnitTransformRestoredEvent(doppelganger.Id, BattleTransformType.Doppelganger, doppelgangerDefinition.Id, 0, 60),
            new BattleEndedEvent(BattleSide.Defender),
            new BattleUnitExperienceGainedEvent(knight.Id, 20),
            new BattleUnitExperienceGainedEvent(archer.Id, 20)
        ]);

        Assert.That(engine.State, Is.EqualTo(
            engine.State with
            {
                AttackerGrid = new UnitGrid<BattleUnit>.Builder()
                    .Place(doppelganger with { Hitpoints = 0 }, GridPosition.FrontBottom, false)
                    .Build(),
                DefenderGrid = new UnitGrid<BattleUnit>.Builder()
                    .Place(knight with { ExperienceGained = 20 }, GridPosition.FrontBottom, false)
                    .Place(archer with { ExperienceGained = 20 }, GridPosition.BackBottom, false)
                    .Build(),
                CurrentUnitTurn = new BattleUnitTurn(archer.Id, BattleUnitTurnType.Normal),
                TurnQueue = [new BattleUnitTurn(knight.Id, BattleUnitTurnType.Normal)],
                CurrentRound = BattleRound.Normal(1),
                Outcome = new BattleOutcome(BattleSide.Defender)
            }));
    }

    [Test]
    public void IllusionTargetTest()
    {
        UnitDefinition doppelgangerDefinition = DoppelgangerDefinition();
        UnitDefinition illusionDefinition = TestHelpers.SimpleUnitDefinition("illusion", maxHitpoints: 40, initiative: 20, damage: 10) with
        {
            Category = UnitCategory.Illusion
        };

        BattleUnit doppelganger = new(new BattleUnitId(0), null, doppelgangerDefinition.Id, BattleSide.Attacker, 60, 0, 0, 3, [], [], null, [], null, false);
        BattleUnit illusion = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, illusionDefinition.Id, BattleSide.Defender, hitpoints: 40);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(doppelgangerDefinition)
            .WithDefinition(illusionDefinition)
            .WithAttacker(doppelganger, GridPosition.FrontBottom)
            .WithDefender(illusion, GridPosition.FrontBottom)
            .Build();

        engine.CheckCommandError(
            new BattleAttackCommand(doppelganger.Id, new BattleAttackUnitTarget(illusion.Id)),
            BattleCommandError.DoppelgangerTargetInvalid);
    }

    [Test]
    public void AttackTargetTest()
    {
        UnitDefinition doppelgangerDefinition = DoppelgangerDefinition();
        UnitDefinition otherDoppelgangerDefinition = TestHelpers.SimpleUnitDefinition("other-doppelganger", maxHitpoints: 80, initiative: 40, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(
                    new UnitAttackDefinitionId("other-doppelganger-attack"),
                    initiative: 40,
                    damage: 5,
                    accuracy: 100,
                    reach: UnitAttackReach.Any) with
                {
                    Type = UnitAttackType.Doppelganger,
                    IsInfinite = true
                }
        };
        UnitDefinition secondaryDoppelgangerDefinition = TestHelpers.SimpleUnitDefinition("secondary-doppelganger", maxHitpoints: 90, initiative: 30, damage: 5) with
        {
            SecondaryAttack = TestHelpers.SimpleAttack(
                    new UnitAttackDefinitionId("secondary-doppelganger-attack"),
                    initiative: 30,
                    damage: 5,
                    accuracy: 100,
                    reach: UnitAttackReach.Any) with
                {
                    Type = UnitAttackType.Doppelganger,
                    IsInfinite = true
                }
        };

        BattleUnit doppelganger = new(new BattleUnitId(0), null, doppelgangerDefinition.Id, BattleSide.Attacker, 60, 0, 0, 3, [], [], null, [], null, false);
        BattleUnit otherDoppelganger = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, otherDoppelgangerDefinition.Id, BattleSide.Defender, hitpoints: 80);
        BattleUnit secondaryDoppelganger = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, secondaryDoppelgangerDefinition.Id, BattleSide.Defender, hitpoints: 90);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(doppelgangerDefinition)
            .WithDefinition(otherDoppelgangerDefinition)
            .WithDefinition(secondaryDoppelgangerDefinition)
            .WithAttacker(doppelganger, GridPosition.FrontBottom)
            .WithDefender(otherDoppelganger, GridPosition.FrontBottom)
            .WithDefender(secondaryDoppelganger, GridPosition.FrontTop)
            .Build();

        engine.CheckCommandError(
            new BattleAttackCommand(doppelganger.Id, new BattleAttackUnitTarget(otherDoppelganger.Id)),
            BattleCommandError.DoppelgangerTargetInvalid);

        engine.CheckCommand(new BattleAttackCommand(doppelganger.Id, new BattleAttackUnitTarget(secondaryDoppelganger.Id)),
        [
            new BattleUnitAttackEvent(doppelganger.Id, new BattleAttackUnitTarget(secondaryDoppelganger.Id), [doppelgangerDefinition.Attack.Id]),
            new BattleUnitTransformAppliedEvent(doppelganger.Id, doppelganger.Id, BattleTransformType.Doppelganger, secondaryDoppelgangerDefinition.Id, 1, 90, 90, null),
            new BattleUnitTurnEndingEvent(doppelganger.Id),
            new BattleUnitTurnEndedEvent(doppelganger.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(otherDoppelganger.Id, BattleUnitTurnType.Doppelganger))
        ]);
    }

    [Test]
    public void ImmuneTargetTest()
    {
        UnitDefinition doppelgangerDefinition = DoppelgangerDefinition();
        UnitDefinition immuneDefinition = TestHelpers.SimpleUnitDefinition("immune", maxHitpoints: 100, initiative: 40, damage: 10) with
        {
            Wards = [new UnitAttackClassWard(UnitAttackType.Doppelganger, UnitWardCategory.Always), new UnitAttackSourceWard(UnitAttackSource.Weapon, UnitWardCategory.Always)]
        };

        BattleUnit doppelganger = new(new BattleUnitId(0), null, doppelgangerDefinition.Id, BattleSide.Attacker, 60, 0, 0, 3, [], [], null, [], null, false);
        BattleUnit immune = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, immuneDefinition.Id, BattleSide.Defender, hitpoints: 100);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(doppelgangerDefinition)
            .WithDefinition(immuneDefinition)
            .WithAttacker(doppelganger, GridPosition.FrontBottom)
            .WithDefender(immune, GridPosition.FrontBottom)
            .Build();

        engine.CheckCommand(new BattleAttackCommand(doppelganger.Id, new BattleAttackUnitTarget(immune.Id)),
        [
            new BattleUnitAttackEvent(doppelganger.Id, new BattleAttackUnitTarget(immune.Id), [doppelgangerDefinition.Attack.Id]),
            new BattleUnitTransformAppliedEvent(doppelganger.Id, doppelganger.Id, BattleTransformType.Doppelganger, immuneDefinition.Id, 1, 100, 100, null),
            new BattleUnitTurnEndingEvent(doppelganger.Id),
            new BattleUnitTurnEndedEvent(doppelganger.Id),
            new BattleRoundEndedEvent(),
            new BattleRoundStartedEvent(BattleRound.Normal(1), [new BattleUnitTurn(doppelganger.Id, BattleUnitTurnType.Normal), new BattleUnitTurn(immune.Id, BattleUnitTurnType.Normal)]),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(doppelganger.Id, BattleUnitTurnType.Normal))
        ]);
    }

    [Test]
    public void UnrelatedWardTargetTest()
    {
        UnitDefinition doppelgangerDefinition = DoppelgangerDefinition();
        UnitDefinition knightDefinition = TestHelpers.SimpleUnitDefinition("knight", maxHitpoints: 120, initiative: 40, damage: 25) with
        {
            Level = 2,
            Wards = [new UnitAttackClassWard(UnitAttackType.Poison, UnitWardCategory.Always), new UnitAttackSourceWard(UnitAttackSource.Fire, UnitWardCategory.Always)]
        };

        BattleUnit doppelganger = new(new BattleUnitId(0), null, doppelgangerDefinition.Id, BattleSide.Attacker, 30, 0, 0, 3, [], [], null, [], null, false);
        BattleUnit knight = new(new BattleUnitId(1), null, knightDefinition.Id, BattleSide.Defender, 120, 0, 0, 2, [], [], null, [], null, false);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(doppelgangerDefinition)
            .WithDefinition(knightDefinition)
            .WithAttacker(doppelganger, GridPosition.FrontBottom)
            .WithDefender(knight, GridPosition.FrontBottom)
            .Build();

        engine.CheckCommand(new BattleAttackCommand(doppelganger.Id, new BattleAttackUnitTarget(knight.Id)),
        [
            new BattleUnitAttackEvent(doppelganger.Id, new BattleAttackUnitTarget(knight.Id), [doppelgangerDefinition.Attack.Id]),
            new BattleUnitTransformAppliedEvent(doppelganger.Id, doppelganger.Id, BattleTransformType.Doppelganger, knightDefinition.Id, 2, 60, 120, null),
            new BattleUnitTurnEndingEvent(doppelganger.Id),
            new BattleUnitTurnEndedEvent(doppelganger.Id),
            new BattleRoundEndedEvent(),
            new BattleRoundStartedEvent(BattleRound.Normal(1), [new BattleUnitTurn(doppelganger.Id, BattleUnitTurnType.Normal), new BattleUnitTurn(knight.Id, BattleUnitTurnType.Normal)]),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(doppelganger.Id, BattleUnitTurnType.Normal))
        ]);
    }

    [Test]
    public void ExcludedTargetsTest()
    {
        UnitDefinition doppelgangerDefinition = DoppelgangerDefinition();
        UnitDefinition drullianDefinition = TestHelpers.SimpleUnitDefinition("G000UU8003", maxHitpoints: 100, initiative: 40, damage: 10);
        UnitDefinition lachlanDefinition = TestHelpers.SimpleUnitDefinition("G000UU8006", maxHitpoints: 100, initiative: 40, damage: 10);
        UnitDefinition drullianUpgradedDefinition = TestHelpers.SimpleUnitDefinition("G000UU8103", maxHitpoints: 100, initiative: 40, damage: 10);
        UnitDefinition lachlanUpgradedDefinition = TestHelpers.SimpleUnitDefinition("G000UU8106", maxHitpoints: 100, initiative: 40, damage: 10);
        UnitDefinition allemonDefinition = TestHelpers.SimpleUnitDefinition("G000UU8150", maxHitpoints: 100, initiative: 40, damage: 10);

        BattleUnit doppelganger = new(new BattleUnitId(0), null, doppelgangerDefinition.Id, BattleSide.Attacker, 60, 0, 0, 3, [], [], null, [], null, false);
        BattleUnit drullian = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, drullianDefinition.Id, BattleSide.Defender, hitpoints: 100);
        BattleUnit lachlan = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, lachlanDefinition.Id, BattleSide.Defender, hitpoints: 100);
        BattleUnit drullianUpgraded = TestHelpers.SimpleBattleUnit(new BattleUnitId(3), null, drullianUpgradedDefinition.Id, BattleSide.Defender, hitpoints: 100);
        BattleUnit lachlanUpgraded = TestHelpers.SimpleBattleUnit(new BattleUnitId(4), null, lachlanUpgradedDefinition.Id, BattleSide.Defender, hitpoints: 100);
        BattleUnit allemon = TestHelpers.SimpleBattleUnit(new BattleUnitId(5), null, allemonDefinition.Id, BattleSide.Defender, hitpoints: 100);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(doppelgangerDefinition)
            .WithDefinition(drullianDefinition)
            .WithDefinition(lachlanDefinition)
            .WithDefinition(drullianUpgradedDefinition)
            .WithDefinition(lachlanUpgradedDefinition)
            .WithDefinition(allemonDefinition)
            .WithAttacker(doppelganger, GridPosition.FrontBottom)
            .WithDefender(drullian, GridPosition.FrontBottom)
            .WithDefender(lachlan, GridPosition.FrontCenter)
            .WithDefender(drullianUpgraded, GridPosition.FrontTop)
            .WithDefender(lachlanUpgraded, GridPosition.BackBottom)
            .WithDefender(allemon, GridPosition.BackCenter)
            .Build();

        engine.CheckCommandError(
            new BattleAttackCommand(doppelganger.Id, new BattleAttackUnitTarget(drullian.Id)),
            BattleCommandError.DoppelgangerTargetInvalid);
        engine.CheckCommandError(
            new BattleAttackCommand(doppelganger.Id, new BattleAttackUnitTarget(lachlan.Id)),
            BattleCommandError.DoppelgangerTargetInvalid);
        engine.CheckCommandError(
            new BattleAttackCommand(doppelganger.Id, new BattleAttackUnitTarget(drullianUpgraded.Id)),
            BattleCommandError.DoppelgangerTargetInvalid);
        engine.CheckCommandError(
            new BattleAttackCommand(doppelganger.Id, new BattleAttackUnitTarget(lachlanUpgraded.Id)),
            BattleCommandError.DoppelgangerTargetInvalid);
        engine.CheckCommandError(
            new BattleAttackCommand(doppelganger.Id, new BattleAttackUnitTarget(allemon.Id)),
            BattleCommandError.DoppelgangerTargetInvalid);
    }

    [Test]
    public void CureTest()
    {
        UnitDefinition cureDefinition = TestHelpers.SimpleUnitDefinition("cure", maxHitpoints: 10, initiative: 60, damage: 0) with
        {
            Attack = TestHelpers.SimpleAttack(
                    new UnitAttackDefinitionId("cure"),
                    initiative: 60,
                    damage: 0,
                    accuracy: 100,
                    reach: UnitAttackReach.Any) with
                {
                    Type = UnitAttackType.Cure
                }
        };
        UnitDefinition doppelgangerDefinition = DoppelgangerDefinition();
        UnitDefinition knightDefinition = TestHelpers.SimpleUnitDefinition("knight", maxHitpoints: 120, initiative: 40, damage: 25) with
        {
            Level = 2
        };
        UnitDefinition enemyDefinition = TestHelpers.SimpleUnitDefinition("enemy", maxHitpoints: 100, initiative: 20, damage: 5);

        BattleTransformStatusEffect transformEffect = new(BattleTransformType.Doppelganger, doppelgangerDefinition.Id, 3, null);
        BattleUnit cure = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, cureDefinition.Id, BattleSide.Attacker, hitpoints: 10);
        BattleUnit doppelganger = new(
            new BattleUnitId(1),
            null,
            knightDefinition.Id,
            BattleSide.Attacker,
            60,
            0,
            0,
            2,
            [],
            [transformEffect, new BattlePoisonStatusEffect(3, 10)],
            null,
            [],
            Name: null,
            IsTypeLocked: false);
        BattleUnit enemy = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, enemyDefinition.Id, BattleSide.Defender, hitpoints: 100);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(cureDefinition)
            .WithDefinition(doppelgangerDefinition)
            .WithDefinition(knightDefinition)
            .WithDefinition(enemyDefinition)
            .WithAttacker(cure, GridPosition.FrontBottom)
            .WithAttacker(doppelganger, GridPosition.FrontCenter)
            .WithDefender(enemy, GridPosition.FrontBottom)
            .Build();

        engine.CheckCommand(new BattleAttackCommand(cure.Id, new BattleAttackUnitTarget(doppelganger.Id)),
        [
            new BattleUnitAttackEvent(cure.Id, new BattleAttackUnitTarget(doppelganger.Id), [cureDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(cure.Id, doppelganger.Id, cureDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(cure.Id, doppelganger.Id, cureDefinition.Attack.Id, 0, 0),
            new BattleUnitCuredEvent(doppelganger.Id),
            new BattleUnitTurnEndingEvent(cure.Id),
            new BattleUnitTurnEndedEvent(cure.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(doppelganger.Id, BattleUnitTurnType.Normal))
        ]);

        Assert.That(engine.State, Is.EqualTo(
            engine.State with
            {
                AttackerGrid = new UnitGrid<BattleUnit>.Builder()
                    .Place(cure, GridPosition.FrontBottom, false)
                    .Place(doppelganger with { StatusEffects = [transformEffect, new BattleCureStatusEffect()] }, GridPosition.FrontCenter, false)
                    .Build(),
                DefenderGrid = new UnitGrid<BattleUnit>.Builder()
                    .Place(enemy, GridPosition.FrontBottom, false)
                    .Build(),
                CurrentUnitTurn = new BattleUnitTurn(doppelganger.Id, BattleUnitTurnType.Normal)
            }));
    }

    [Test]
    public void InheritLevelTest()
    {
        UnitDefinition doppelgangerDefinition = DoppelgangerDefinition();
        UnitDefinition knightDefinition = TestHelpers.SimpleUnitDefinition("knight", maxHitpoints: 120, initiative: 40, damage: 25) with
        {
            Level = 2
        };

        BattleUnit doppelganger = new(new BattleUnitId(0), null, doppelgangerDefinition.Id, BattleSide.Attacker, 60, 0, 0, 4, [], [], null, [], null, false);
        BattleUnit knight = new(new BattleUnitId(1), null, knightDefinition.Id, BattleSide.Defender, 180, 0, 0, 6, [], [], null, [], null, false);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithGlobals(new GlobalVariables
            {
                BattleInitiativeVariance = 0,
                BattleDamageVariance = 0,
                DoppelgangerLevelInheritance = new BattleUnitLevelInheritance.Level()
            })
            .WithDefinition(doppelgangerDefinition)
            .WithDefinition(new UnitDynamicUpgradeDefinition(
                doppelgangerDefinition.Id,
                UpgradeChangeLevel: 10,
                LowLevelUpgrade: UnitDynamicUpgrade.Empty,
                HighLevelUpgrade: UnitDynamicUpgrade.Empty))
            .WithDefinition(knightDefinition)
            .WithDefinition(new UnitDynamicUpgradeDefinition(
                knightDefinition.Id,
                UpgradeChangeLevel: 4,
                LowLevelUpgrade: UnitDynamicUpgrade.Empty with { MaxHitpoints = 10 },
                HighLevelUpgrade: UnitDynamicUpgrade.Empty with { MaxHitpoints = 20 }))
            .WithAttacker(doppelganger, GridPosition.FrontBottom)
            .WithDefender(knight, GridPosition.FrontBottom)
            .Build();

        engine.CheckCommand(new BattleAttackCommand(doppelganger.Id, new BattleAttackUnitTarget(knight.Id)),
        [
            new BattleUnitAttackEvent(doppelganger.Id, new BattleAttackUnitTarget(knight.Id), [doppelgangerDefinition.Attack.Id]),
            new BattleUnitTransformAppliedEvent(doppelganger.Id, doppelganger.Id, BattleTransformType.Doppelganger, knightDefinition.Id, 4, 140, 140, null),
            new BattleUnitTurnEndingEvent(doppelganger.Id),
            new BattleUnitTurnEndedEvent(doppelganger.Id),
            new BattleRoundEndedEvent(),
            new BattleRoundStartedEvent(BattleRound.Normal(1), [new BattleUnitTurn(doppelganger.Id, BattleUnitTurnType.Normal), new BattleUnitTurn(knight.Id, BattleUnitTurnType.Normal)]),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(doppelganger.Id, BattleUnitTurnType.Normal))
        ]);

        BattleUnit transformed = doppelganger with
        {
            DefinitionId = knightDefinition.Id,
            Hitpoints = 140,
            Level = 4,
            StatusEffects = [new BattleTransformStatusEffect(BattleTransformType.Doppelganger, doppelgangerDefinition.Id, 4, null)]
        };

        Assert.That(engine.State, Is.EqualTo(new BattleState(
            AttackerGrid: new UnitGrid<BattleUnit>.Builder().Place(transformed, GridPosition.FrontBottom, false).Build(),
            DefenderGrid: new UnitGrid<BattleUnit>.Builder().Place(knight, GridPosition.FrontBottom, false).Build(),
            CurrentUnitTurn: new BattleUnitTurn(doppelganger.Id, BattleUnitTurnType.Normal),
            TurnQueue: [new BattleUnitTurn(knight.Id, BattleUnitTurnType.Normal)],
            WaitingQueue: [],
            Items: [],
            CurrentRound: BattleRound.Normal(1),
            Outcome: null,
            Modifiers: BattleModifiers.None,
            Info: TestHelpers.SimpleBattleInfo())));
    }

    [Test]
    public void InheritLevelAboveTargetTest()
    {
        UnitDefinition doppelgangerDefinition = DoppelgangerDefinition();
        UnitDefinition knightDefinition = TestHelpers.SimpleUnitDefinition("knight", maxHitpoints: 120, initiative: 40, damage: 25) with
        {
            Level = 2
        };

        BattleUnit doppelganger = new(new BattleUnitId(0), null, doppelgangerDefinition.Id, BattleSide.Attacker, 60, 0, 0, 5, [], [], null, [], null, false);
        BattleUnit knight = new(new BattleUnitId(1), null, knightDefinition.Id, BattleSide.Defender, 130, 0, 0, 3, [], [], null, [], null, false);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithGlobals(new GlobalVariables
            {
                BattleInitiativeVariance = 0,
                BattleDamageVariance = 0,
                DoppelgangerLevelInheritance = new BattleUnitLevelInheritance.Level()
            })
            .WithDefinition(doppelgangerDefinition)
            .WithDefinition(new UnitDynamicUpgradeDefinition(
                doppelgangerDefinition.Id,
                UpgradeChangeLevel: 10,
                LowLevelUpgrade: UnitDynamicUpgrade.Empty,
                HighLevelUpgrade: UnitDynamicUpgrade.Empty))
            .WithDefinition(knightDefinition)
            .WithDefinition(new UnitDynamicUpgradeDefinition(
                knightDefinition.Id,
                UpgradeChangeLevel: 4,
                LowLevelUpgrade: UnitDynamicUpgrade.Empty with { MaxHitpoints = 10 },
                HighLevelUpgrade: UnitDynamicUpgrade.Empty with { MaxHitpoints = 20 }))
            .WithAttacker(doppelganger, GridPosition.FrontBottom)
            .WithDefender(knight, GridPosition.FrontBottom)
            .Build();

        engine.CheckCommand(new BattleAttackCommand(doppelganger.Id, new BattleAttackUnitTarget(knight.Id)),
        [
            new BattleUnitAttackEvent(doppelganger.Id, new BattleAttackUnitTarget(knight.Id), [doppelgangerDefinition.Attack.Id]),
            new BattleUnitTransformAppliedEvent(doppelganger.Id, doppelganger.Id, BattleTransformType.Doppelganger, knightDefinition.Id, 3, 130, 130, null),
            new BattleUnitTurnEndingEvent(doppelganger.Id),
            new BattleUnitTurnEndedEvent(doppelganger.Id),
            new BattleRoundEndedEvent(),
            new BattleRoundStartedEvent(BattleRound.Normal(1), [new BattleUnitTurn(doppelganger.Id, BattleUnitTurnType.Normal), new BattleUnitTurn(knight.Id, BattleUnitTurnType.Normal)]),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(doppelganger.Id, BattleUnitTurnType.Normal))
        ]);

        BattleUnit transformed = doppelganger with
        {
            DefinitionId = knightDefinition.Id,
            Hitpoints = 130,
            Level = 3,
            StatusEffects = [new BattleTransformStatusEffect(BattleTransformType.Doppelganger, doppelgangerDefinition.Id, 5, null)]
        };

        Assert.That(engine.State, Is.EqualTo(new BattleState(
            AttackerGrid: new UnitGrid<BattleUnit>.Builder().Place(transformed, GridPosition.FrontBottom, false).Build(),
            DefenderGrid: new UnitGrid<BattleUnit>.Builder().Place(knight, GridPosition.FrontBottom, false).Build(),
            CurrentUnitTurn: new BattleUnitTurn(doppelganger.Id, BattleUnitTurnType.Normal),
            TurnQueue: [new BattleUnitTurn(knight.Id, BattleUnitTurnType.Normal)],
            WaitingQueue: [],
            Items: [],
            CurrentRound: BattleRound.Normal(1),
            Outcome: null,
            Modifiers: BattleModifiers.None,
            Info: TestHelpers.SimpleBattleInfo())));
    }

    [Test]
    public void InheritExperienceTest()
    {
        UnitDefinition doppelgangerDefinition = DoppelgangerDefinition() with
        {
            ExperienceNextLevel = 100
        };
        UnitDefinition knightDefinition = TestHelpers.SimpleUnitDefinition("knight", maxHitpoints: 120, initiative: 40, damage: 25) with
        {
            Level = 2,
            ExperienceNextLevel = 60
        };

        BattleUnit doppelganger = new(new BattleUnitId(0), null, doppelgangerDefinition.Id, BattleSide.Attacker, 60, 30, 0, 5, [], [], null, [], null, false);
        BattleUnit knight = new(new BattleUnitId(1), null, knightDefinition.Id, BattleSide.Defender, 120, 0, 0, 2, [], [], null, [], null, false);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithGlobals(new GlobalVariables
            {
                BattleInitiativeVariance = 0,
                BattleDamageVariance = 0,
                DoppelgangerLevelInheritance = new BattleUnitLevelInheritance.Experience(Percent: 75, MaxLevel: 76)
            })
            .WithDefinition(doppelgangerDefinition)
            .WithDefinition(new UnitDynamicUpgradeDefinition(
                doppelgangerDefinition.Id,
                UpgradeChangeLevel: 10,
                LowLevelUpgrade: UnitDynamicUpgrade.Empty with { ExperienceNextLevel = 50 },
                HighLevelUpgrade: UnitDynamicUpgrade.Empty with { ExperienceNextLevel = 20 }))
            .WithDefinition(knightDefinition)
            .WithDefinition(new UnitDynamicUpgradeDefinition(
                knightDefinition.Id,
                UpgradeChangeLevel: 4,
                LowLevelUpgrade: UnitDynamicUpgrade.Empty with { MaxHitpoints = 10, ExperienceNextLevel = 20 },
                HighLevelUpgrade: UnitDynamicUpgrade.Empty with { MaxHitpoints = 20, ExperienceNextLevel = 40 }))
            .WithAttacker(doppelganger, GridPosition.FrontBottom)
            .WithDefender(knight, GridPosition.FrontBottom)
            .Build();

        engine.CheckCommand(new BattleAttackCommand(doppelganger.Id, new BattleAttackUnitTarget(knight.Id)),
        [
            new BattleUnitAttackEvent(doppelganger.Id, new BattleAttackUnitTarget(knight.Id), [doppelgangerDefinition.Attack.Id]),
            new BattleUnitTransformAppliedEvent(doppelganger.Id, doppelganger.Id, BattleTransformType.Doppelganger, knightDefinition.Id, 4, 140, 140, null),
            new BattleUnitTurnEndingEvent(doppelganger.Id),
            new BattleUnitTurnEndedEvent(doppelganger.Id),
            new BattleRoundEndedEvent(),
            new BattleRoundStartedEvent(BattleRound.Normal(1), [new BattleUnitTurn(doppelganger.Id, BattleUnitTurnType.Normal), new BattleUnitTurn(knight.Id, BattleUnitTurnType.Normal)]),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(doppelganger.Id, BattleUnitTurnType.Normal))
        ]);

        BattleUnit transformed = doppelganger with
        {
            DefinitionId = knightDefinition.Id,
            Hitpoints = 140,
            Level = 4,
            StatusEffects = [new BattleTransformStatusEffect(BattleTransformType.Doppelganger, doppelgangerDefinition.Id, 5, null)]
        };

        Assert.That(engine.State, Is.EqualTo(new BattleState(
            AttackerGrid: new UnitGrid<BattleUnit>.Builder().Place(transformed, GridPosition.FrontBottom, false).Build(),
            DefenderGrid: new UnitGrid<BattleUnit>.Builder().Place(knight, GridPosition.FrontBottom, false).Build(),
            CurrentUnitTurn: new BattleUnitTurn(doppelganger.Id, BattleUnitTurnType.Normal),
            TurnQueue: [new BattleUnitTurn(knight.Id, BattleUnitTurnType.Normal)],
            WaitingQueue: [],
            Items: [],
            CurrentRound: BattleRound.Normal(1),
            Outcome: null,
            Modifiers: BattleModifiers.None,
            Info: TestHelpers.SimpleBattleInfo())));
    }

    [Test]
    public void DefinitionLevelCategoryTest()
    {
        UnitDefinition doppelgangerDefinition = DoppelgangerDefinition() with
        {
            ExperienceNextLevel = 100
        };
        UnitDefinition golemDefinition = TestHelpers.SimpleUnitDefinition("golem", maxHitpoints: 120, initiative: 40, damage: 25) with
        {
            Category = UnitCategory.Summon,
            Level = 2,
            ExperienceNextLevel = 60
        };

        BattleUnit doppelganger = new(new BattleUnitId(0), null, doppelgangerDefinition.Id, BattleSide.Attacker, 60, 30, 0, 5, [], [], null, [], null, false);
        BattleUnit golem = new(new BattleUnitId(1), null, golemDefinition.Id, BattleSide.Defender, 140, 0, 0, 4, [], [], null, [], null, false);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithGlobals(new GlobalVariables
            {
                BattleInitiativeVariance = 0,
                BattleDamageVariance = 0,
                DoppelgangerDefinitionLevelCategories = [UnitCategory.Thief, UnitCategory.Summon, UnitCategory.Guardian],
                DoppelgangerLevelInheritance = new BattleUnitLevelInheritance.Experience(Percent: 75, MaxLevel: 76)
            })
            .WithDefinition(doppelgangerDefinition)
            .WithDefinition(new UnitDynamicUpgradeDefinition(
                doppelgangerDefinition.Id,
                UpgradeChangeLevel: 10,
                LowLevelUpgrade: UnitDynamicUpgrade.Empty with { ExperienceNextLevel = 50 },
                HighLevelUpgrade: UnitDynamicUpgrade.Empty with { ExperienceNextLevel = 20 }))
            .WithDefinition(golemDefinition)
            .WithDefinition(new UnitDynamicUpgradeDefinition(
                golemDefinition.Id,
                UpgradeChangeLevel: 4,
                LowLevelUpgrade: UnitDynamicUpgrade.Empty with { MaxHitpoints = 10, ExperienceNextLevel = 20 },
                HighLevelUpgrade: UnitDynamicUpgrade.Empty with { MaxHitpoints = 20, ExperienceNextLevel = 40 }))
            .WithAttacker(doppelganger, GridPosition.FrontBottom)
            .WithDefender(golem, GridPosition.FrontBottom)
            .Build();

        engine.CheckCommand(new BattleAttackCommand(doppelganger.Id, new BattleAttackUnitTarget(golem.Id)),
        [
            new BattleUnitAttackEvent(doppelganger.Id, new BattleAttackUnitTarget(golem.Id), [doppelgangerDefinition.Attack.Id]),
            new BattleUnitTransformAppliedEvent(doppelganger.Id, doppelganger.Id, BattleTransformType.Doppelganger, golemDefinition.Id, 2, 120, 120, null),
            new BattleUnitTurnEndingEvent(doppelganger.Id),
            new BattleUnitTurnEndedEvent(doppelganger.Id),
            new BattleRoundEndedEvent(),
            new BattleRoundStartedEvent(BattleRound.Normal(1), [new BattleUnitTurn(doppelganger.Id, BattleUnitTurnType.Normal), new BattleUnitTurn(golem.Id, BattleUnitTurnType.Normal)]),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(doppelganger.Id, BattleUnitTurnType.Normal))
        ]);

        BattleUnit transformed = doppelganger with
        {
            DefinitionId = golemDefinition.Id,
            Hitpoints = 120,
            Level = 2,
            StatusEffects = [new BattleTransformStatusEffect(BattleTransformType.Doppelganger, doppelgangerDefinition.Id, 5, null)]
        };

        Assert.That(engine.State, Is.EqualTo(new BattleState(
            AttackerGrid: new UnitGrid<BattleUnit>.Builder().Place(transformed, GridPosition.FrontBottom, false).Build(),
            DefenderGrid: new UnitGrid<BattleUnit>.Builder().Place(golem, GridPosition.FrontBottom, false).Build(),
            CurrentUnitTurn: new BattleUnitTurn(doppelganger.Id, BattleUnitTurnType.Normal),
            TurnQueue: [new BattleUnitTurn(golem.Id, BattleUnitTurnType.Normal)],
            WaitingQueue: [],
            Items: [],
            CurrentRound: BattleRound.Normal(1),
            Outcome: null,
            Modifiers: BattleModifiers.None,
            Info: TestHelpers.SimpleBattleInfo())));
    }

    [Test]
    public void NativeModifiersTest()
    {
        UnitModifierDefinition doppelgangerModifier = TestHelpers.SimpleModifier("doppelganger-native");
        UnitModifierDefinition knightModifier = TestHelpers.SimpleModifier("knight-native") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { Hitpoints = new UnitStatModifier(30, 0, 0) }
        };
        UnitModifierDefinition potionModifier = TestHelpers.SimpleModifier("potion");

        UnitDefinition doppelgangerDefinition = DoppelgangerDefinition() with
        {
            NativeModifierIds = [doppelgangerModifier.Id]
        };
        UnitDefinition knightDefinition = TestHelpers.SimpleUnitDefinition("knight", maxHitpoints: 120, initiative: 40, damage: 25) with
        {
            Level = 2,
            NativeModifierIds = [knightModifier.Id]
        };

        BattleUnit doppelganger = new(new BattleUnitId(0), null, doppelgangerDefinition.Id, BattleSide.Attacker, 30, 0, 0, 3, [UnitModifier.Native(doppelgangerModifier.Id), UnitModifier.Permanent(potionModifier.Id)], [], null, [], null, false);
        BattleUnit knight = new(new BattleUnitId(1), null, knightDefinition.Id, BattleSide.Defender, 150, 0, 0, 2, [UnitModifier.Native(knightModifier.Id)], [], null, [], null, false);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(doppelgangerDefinition)
            .WithDefinition(knightDefinition)
            .WithDefinition(doppelgangerModifier)
            .WithDefinition(knightModifier)
            .WithDefinition(potionModifier)
            .WithAttacker(doppelganger, GridPosition.FrontBottom)
            .WithDefender(knight, GridPosition.FrontBottom)
            .Build();

        engine.CheckCommand(new BattleAttackCommand(doppelganger.Id, new BattleAttackUnitTarget(knight.Id)),
        [
            new BattleUnitAttackEvent(doppelganger.Id, new BattleAttackUnitTarget(knight.Id), [doppelgangerDefinition.Attack.Id]),
            new BattleUnitTransformAppliedEvent(doppelganger.Id, doppelganger.Id, BattleTransformType.Doppelganger, knightDefinition.Id, 2, 75, 150, null),
            new BattleUnitTurnEndingEvent(doppelganger.Id),
            new BattleUnitTurnEndedEvent(doppelganger.Id),
            new BattleRoundEndedEvent(),
            new BattleRoundStartedEvent(BattleRound.Normal(1), [new BattleUnitTurn(doppelganger.Id, BattleUnitTurnType.Normal), new BattleUnitTurn(knight.Id, BattleUnitTurnType.Normal)]),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(doppelganger.Id, BattleUnitTurnType.Normal))
        ]);

        BattleUnit transformed = doppelganger with
        {
            DefinitionId = knightDefinition.Id,
            Hitpoints = 75,
            Level = 2,
            Modifiers = [UnitModifier.Native(knightModifier.Id), UnitModifier.Permanent(potionModifier.Id)],
            StatusEffects = [new BattleTransformStatusEffect(BattleTransformType.Doppelganger, doppelgangerDefinition.Id, 3, null)]
        };

        Assert.That(engine.State, Is.EqualTo(
            engine.State with
            {
                AttackerGrid = new UnitGrid<BattleUnit>.Builder()
                    .Place(transformed, GridPosition.FrontBottom, false)
                    .Build(),
                DefenderGrid = new UnitGrid<BattleUnit>.Builder()
                    .Place(knight, GridPosition.FrontBottom, false)
                    .Build(),
                CurrentUnitTurn = new BattleUnitTurn(doppelganger.Id, BattleUnitTurnType.Normal)
            }));
    }

    [Test]
    public void WardedAllyTest()
    {
        UnitDefinition doppelgangerDefinition = DoppelgangerDefinition();
        UnitDefinition wardedDefinition = TestHelpers.SimpleUnitDefinition("warded", maxHitpoints: 110, initiative: 30, damage: 10) with
        {
            Wards = [new UnitAttackSourceWard(UnitAttackSource.Weapon, UnitWardCategory.Once)]
        };
        UnitDefinition enemyDefinition = TestHelpers.SimpleUnitDefinition("enemy", maxHitpoints: 100, initiative: 20, damage: 5);

        BattleUnit doppelganger = new(new BattleUnitId(0), null, doppelgangerDefinition.Id, BattleSide.Attacker, 60, 0, 0, 3, [], [], null, [], null, false);
        BattleUnit warded = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, wardedDefinition.Id, BattleSide.Attacker, hitpoints: 110);
        BattleUnit enemy = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, enemyDefinition.Id, BattleSide.Defender, hitpoints: 100);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(doppelgangerDefinition)
            .WithDefinition(wardedDefinition)
            .WithDefinition(enemyDefinition)
            .WithAttacker(doppelganger, GridPosition.FrontBottom)
            .WithAttacker(warded, GridPosition.BackBottom)
            .WithDefender(enemy, GridPosition.FrontBottom)
            .Build();

        engine.CheckCommand(new BattleAttackCommand(doppelganger.Id, new BattleAttackUnitTarget(warded.Id)),
        [
            new BattleUnitAttackEvent(doppelganger.Id, new BattleAttackUnitTarget(warded.Id), [doppelgangerDefinition.Attack.Id]),
            new BattleUnitTransformAppliedEvent(doppelganger.Id, doppelganger.Id, BattleTransformType.Doppelganger, wardedDefinition.Id, 1, 110, 110, null),
            new BattleUnitTurnEndingEvent(doppelganger.Id),
            new BattleUnitTurnEndedEvent(doppelganger.Id),
            new BattleRoundEndedEvent(),
            new BattleRoundStartedEvent(BattleRound.Normal(1), [new BattleUnitTurn(doppelganger.Id, BattleUnitTurnType.Normal), new BattleUnitTurn(warded.Id, BattleUnitTurnType.Normal), new BattleUnitTurn(enemy.Id, BattleUnitTurnType.Normal)]),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(doppelganger.Id, BattleUnitTurnType.Normal))
        ]);

        BattleUnit transformed = doppelganger with
        {
            DefinitionId = wardedDefinition.Id,
            Hitpoints = 110,
            Level = 1,
            StatusEffects = [new BattleTransformStatusEffect(BattleTransformType.Doppelganger, doppelgangerDefinition.Id, 3, null)]
        };

        Assert.That(engine.State, Is.EqualTo(
            engine.State with
            {
                AttackerGrid = new UnitGrid<BattleUnit>.Builder()
                    .Place(transformed, GridPosition.FrontBottom, false)
                    .Place(warded, GridPosition.BackBottom, false)
                    .Build(),
                DefenderGrid = new UnitGrid<BattleUnit>.Builder()
                    .Place(enemy, GridPosition.FrontBottom, false)
                    .Build(),
                CurrentUnitTurn = new BattleUnitTurn(doppelganger.Id, BattleUnitTurnType.Normal)
            }));
    }

    [Test]
    public void LevelModifierTest()
    {
        UnitModifierDefinition modifier = TestHelpers.SimpleModifier("mimicry") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { DoppelgangerLevelBonus = 2 }
        };
        UnitDefinition doppelgangerDefinition = DoppelgangerDefinition();
        UnitDefinition knightDefinition = TestHelpers.SimpleUnitDefinition("knight", maxHitpoints: 120, initiative: 40, damage: 25) with
        {
            Level = 2
        };

        BattleUnit doppelganger = new(new BattleUnitId(0), null, doppelgangerDefinition.Id, BattleSide.Attacker, 30, 0, 0, 3, [UnitModifier.Permanent(modifier.Id)], [], null, [], null, false);
        BattleUnit knight = new(new BattleUnitId(1), null, knightDefinition.Id, BattleSide.Defender, 120, 0, 0, 2, [], [], null, [], null, false);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(doppelgangerDefinition)
            .WithDefinition(knightDefinition)
            .WithDefinition(new UnitDynamicUpgradeDefinition(knightDefinition.Id, UpgradeChangeLevel: 10, UnitDynamicUpgrade.Empty with { MaxHitpoints = 10 }, UnitDynamicUpgrade.Empty))
            .WithDefinition(modifier)
            .WithAttacker(doppelganger, GridPosition.FrontBottom)
            .WithDefender(knight, GridPosition.FrontBottom)
            .Build();

        engine.CheckCommand(new BattleAttackCommand(doppelganger.Id, new BattleAttackUnitTarget(knight.Id)),
        [
            new BattleUnitAttackEvent(doppelganger.Id, new BattleAttackUnitTarget(knight.Id), [doppelgangerDefinition.Attack.Id]),
            new BattleUnitTransformAppliedEvent(doppelganger.Id, doppelganger.Id, BattleTransformType.Doppelganger, knightDefinition.Id, 4, 70, 140, null),
            new BattleUnitTurnEndingEvent(doppelganger.Id),
            new BattleUnitTurnEndedEvent(doppelganger.Id),
            new BattleRoundEndedEvent(),
            new BattleRoundStartedEvent(BattleRound.Normal(1), [new BattleUnitTurn(doppelganger.Id, BattleUnitTurnType.Normal), new BattleUnitTurn(knight.Id, BattleUnitTurnType.Normal)]),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(doppelganger.Id, BattleUnitTurnType.Normal))
        ]);

        BattleUnit transformed = doppelganger with
        {
            DefinitionId = knightDefinition.Id,
            Hitpoints = 70,
            Level = 4,
            StatusEffects = [new BattleTransformStatusEffect(BattleTransformType.Doppelganger, doppelgangerDefinition.Id, 3, null)]
        };

        Assert.That(engine.State, Is.EqualTo(
            engine.State with
            {
                AttackerGrid = new UnitGrid<BattleUnit>.Builder()
                    .Place(transformed, GridPosition.FrontBottom, false)
                    .Build(),
                DefenderGrid = new UnitGrid<BattleUnit>.Builder()
                    .Place(knight, GridPosition.FrontBottom, false)
                    .Build(),
                CurrentUnitTurn = new BattleUnitTurn(doppelganger.Id, BattleUnitTurnType.Normal)
            }));
    }

    [Test]
    public void ExperienceModifierTest()
    {
        UnitModifierDefinition modifier = TestHelpers.SimpleModifier("mimicry") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { DoppelgangerExperiencePercent = -35 }
        };
        UnitDefinition doppelgangerDefinition = DoppelgangerDefinition() with
        {
            ExperienceNextLevel = 100
        };
        UnitDefinition knightDefinition = TestHelpers.SimpleUnitDefinition("knight", maxHitpoints: 120, initiative: 40, damage: 25) with
        {
            Level = 2,
            ExperienceNextLevel = 60
        };

        BattleUnit doppelganger = new(new BattleUnitId(0), null, doppelgangerDefinition.Id, BattleSide.Attacker, 60, 30, 0, 5, [UnitModifier.Permanent(modifier.Id)], [], null, [], null, false);
        BattleUnit knight = new(new BattleUnitId(1), null, knightDefinition.Id, BattleSide.Defender, 120, 0, 0, 2, [], [], null, [], null, false);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithGlobals(new GlobalVariables
            {
                BattleInitiativeVariance = 0,
                BattleDamageVariance = 0,
                DoppelgangerLevelInheritance = new BattleUnitLevelInheritance.Experience(Percent: 75, MaxLevel: 76)
            })
            .WithDefinition(doppelgangerDefinition)
            .WithDefinition(new UnitDynamicUpgradeDefinition(
                doppelgangerDefinition.Id,
                UpgradeChangeLevel: 10,
                LowLevelUpgrade: UnitDynamicUpgrade.Empty with { ExperienceNextLevel = 50 },
                HighLevelUpgrade: UnitDynamicUpgrade.Empty with { ExperienceNextLevel = 20 }))
            .WithDefinition(knightDefinition)
            .WithDefinition(new UnitDynamicUpgradeDefinition(
                knightDefinition.Id,
                UpgradeChangeLevel: 4,
                LowLevelUpgrade: UnitDynamicUpgrade.Empty with { MaxHitpoints = 10, ExperienceNextLevel = 20 },
                HighLevelUpgrade: UnitDynamicUpgrade.Empty with { MaxHitpoints = 20, ExperienceNextLevel = 40 }))
            .WithDefinition(modifier)
            .WithAttacker(doppelganger, GridPosition.FrontBottom)
            .WithDefender(knight, GridPosition.FrontBottom)
            .Build();

        engine.CheckCommand(new BattleAttackCommand(doppelganger.Id, new BattleAttackUnitTarget(knight.Id)),
        [
            new BattleUnitAttackEvent(doppelganger.Id, new BattleAttackUnitTarget(knight.Id), [doppelgangerDefinition.Attack.Id]),
            new BattleUnitTransformAppliedEvent(doppelganger.Id, doppelganger.Id, BattleTransformType.Doppelganger, knightDefinition.Id, 3, 130, 130, null),
            new BattleUnitTurnEndingEvent(doppelganger.Id),
            new BattleUnitTurnEndedEvent(doppelganger.Id),
            new BattleRoundEndedEvent(),
            new BattleRoundStartedEvent(BattleRound.Normal(1), [new BattleUnitTurn(doppelganger.Id, BattleUnitTurnType.Normal), new BattleUnitTurn(knight.Id, BattleUnitTurnType.Normal)]),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(doppelganger.Id, BattleUnitTurnType.Normal))
        ]);

        BattleUnit transformed = doppelganger with
        {
            DefinitionId = knightDefinition.Id,
            Hitpoints = 130,
            Level = 3,
            StatusEffects = [new BattleTransformStatusEffect(BattleTransformType.Doppelganger, doppelgangerDefinition.Id, 5, null)]
        };

        Assert.That(engine.State, Is.EqualTo(new BattleState(
            AttackerGrid: new UnitGrid<BattleUnit>.Builder().Place(transformed, GridPosition.FrontBottom, false).Build(),
            DefenderGrid: new UnitGrid<BattleUnit>.Builder().Place(knight, GridPosition.FrontBottom, false).Build(),
            CurrentUnitTurn: new BattleUnitTurn(doppelganger.Id, BattleUnitTurnType.Normal),
            TurnQueue: [new BattleUnitTurn(knight.Id, BattleUnitTurnType.Normal)],
            WaitingQueue: [],
            Items: [],
            CurrentRound: BattleRound.Normal(1),
            Outcome: null,
            Modifiers: BattleModifiers.None,
            Info: TestHelpers.SimpleBattleInfo())));
    }

    [Test]
    public void InfiniteChanceTest()
    {
        UnitModifierDefinition modifier = TestHelpers.SimpleModifier("chance") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { AttackInfiniteChancePercent = 50 }
        };
        UnitDefinition doppelgangerDefinition = DoppelgangerDefinition();
        doppelgangerDefinition = doppelgangerDefinition with { Attack = doppelgangerDefinition.Attack with { IsInfinite = false } };
        UnitDefinition knightDefinition = TestHelpers.SimpleUnitDefinition("knight", maxHitpoints: 120, initiative: 40, damage: 25) with
        {
            Level = 3
        };

        BattleUnit doppelganger = new(new BattleUnitId(0), null, doppelgangerDefinition.Id, BattleSide.Attacker, 30, 0, 0, 3, [UnitModifier.Permanent(modifier.Id)], [], null, [], null, false);
        BattleUnit knight = new(new BattleUnitId(1), null, knightDefinition.Id, BattleSide.Defender, 120, 0, 0, 3, [], [], null, [], null, false);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(doppelgangerDefinition)
            .WithDefinition(knightDefinition)
            .WithDefinition(modifier)
            .WithAttacker(doppelganger, GridPosition.FrontBottom)
            .WithDefender(knight, GridPosition.FrontBottom)
            .WithRandom(new TestSequenceRandomProvider(49, 49, 49))
            .Build();

        engine.CheckCommand(new BattleAttackCommand(doppelganger.Id, new BattleAttackUnitTarget(knight.Id)),
        [
            new BattleUnitAttackEvent(doppelganger.Id, new BattleAttackUnitTarget(knight.Id), [doppelgangerDefinition.Attack.Id]),
            new BattleUnitTransformAppliedEvent(doppelganger.Id, doppelganger.Id, BattleTransformType.Doppelganger, knightDefinition.Id, 3, 60, 120, null),
            new BattleUnitTurnEndingEvent(doppelganger.Id),
            new BattleUnitTurnEndedEvent(doppelganger.Id),
            new BattleRoundEndedEvent(),
            new BattleRoundStartedEvent(BattleRound.Normal(1), [new BattleUnitTurn(doppelganger.Id, BattleUnitTurnType.Normal), new BattleUnitTurn(knight.Id, BattleUnitTurnType.Normal)]),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(doppelganger.Id, BattleUnitTurnType.Normal))
        ]);

        BattleUnit transformed = doppelganger with
        {
            DefinitionId = knightDefinition.Id,
            Hitpoints = 60,
            StatusEffects = [new BattleTransformStatusEffect(BattleTransformType.Doppelganger, doppelgangerDefinition.Id, 3, null)]
        };

        Assert.That(engine.State, Is.EqualTo(
            engine.State with
            {
                AttackerGrid = new UnitGrid<BattleUnit>.Builder()
                    .Place(transformed, GridPosition.FrontBottom, false)
                    .Build(),
                DefenderGrid = new UnitGrid<BattleUnit>.Builder()
                    .Place(knight, GridPosition.FrontBottom, false)
                    .Build(),
                CurrentUnitTurn = new BattleUnitTurn(doppelganger.Id, BattleUnitTurnType.Normal)
            }));
    }

    [Test]
    public void EnabledImmunityTest()
    {
        UnitDefinition doppelgangerDefinition = DoppelgangerDefinition();
        UnitDefinition classWardDefinition = TestHelpers.SimpleUnitDefinition("class-warded", maxHitpoints: 100, initiative: 40, damage: 10) with
        {
            Wards = [new UnitAttackClassWard(UnitAttackType.Doppelganger, UnitWardCategory.Always)]
        };
        UnitDefinition sourceWardDefinition = TestHelpers.SimpleUnitDefinition("source-warded", maxHitpoints: 110, initiative: 30, damage: 10) with
        {
            Wards = [new UnitAttackSourceWard(UnitAttackSource.Weapon, UnitWardCategory.Always)]
        };

        BattleUnit doppelganger = new(new BattleUnitId(0), null, doppelgangerDefinition.Id, BattleSide.Attacker, 60, 0, 0, 3, [], [], null, [], null, false);
        BattleUnit classWarded = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, classWardDefinition.Id, BattleSide.Defender, hitpoints: 100);
        BattleUnit sourceWarded = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, sourceWardDefinition.Id, BattleSide.Defender, hitpoints: 110);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithGlobals(new GlobalVariables
            {
                BattleInitiativeVariance = 0,
                BattleDamageVariance = 0,
                EnableDoppelgangerImmunity = true
            })
            .WithDefinition(doppelgangerDefinition)
            .WithDefinition(classWardDefinition)
            .WithDefinition(sourceWardDefinition)
            .WithAttacker(doppelganger, GridPosition.FrontBottom)
            .WithDefender(classWarded, GridPosition.FrontBottom)
            .WithDefender(sourceWarded, GridPosition.FrontTop)
            .Build();

        engine.CheckCommandError(
            new BattleAttackCommand(doppelganger.Id, new BattleAttackUnitTarget(classWarded.Id)),
            BattleCommandError.DoppelgangerTargetInvalid);
        engine.CheckCommandError(
            new BattleAttackCommand(doppelganger.Id, new BattleAttackUnitTarget(sourceWarded.Id)),
            BattleCommandError.DoppelgangerTargetInvalid);
    }

    [Test]
    public void EnabledWardTest()
    {
        UnitDefinition doppelgangerDefinition = DoppelgangerDefinition();
        UnitDefinition wardedDefinition = TestHelpers.SimpleUnitDefinition("warded", maxHitpoints: 110, initiative: 30, damage: 10) with
        {
            Wards = [new UnitAttackSourceWard(UnitAttackSource.Weapon, UnitWardCategory.Once)]
        };

        BattleUnit doppelganger = new(new BattleUnitId(0), null, doppelgangerDefinition.Id, BattleSide.Attacker, 60, 0, 0, 3, [], [], null, [], null, false);
        BattleUnit warded = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, wardedDefinition.Id, BattleSide.Defender, hitpoints: 110);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithGlobals(new GlobalVariables
            {
                BattleInitiativeVariance = 0,
                BattleDamageVariance = 0,
                EnableDoppelgangerImmunity = true
            })
            .WithDefinition(doppelgangerDefinition)
            .WithDefinition(wardedDefinition)
            .WithAttacker(doppelganger, GridPosition.FrontBottom)
            .WithDefender(warded, GridPosition.FrontBottom)
            .Build();

        engine.CheckCommand(new BattleAttackCommand(doppelganger.Id, new BattleAttackUnitTarget(warded.Id)),
        [
            new BattleUnitAttackEvent(doppelganger.Id, new BattleAttackUnitTarget(warded.Id), [doppelgangerDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(doppelganger.Id, warded.Id, doppelgangerDefinition.Attack.Id),
            new BattleUnitAttackBlockedEvent(doppelganger.Id, warded.Id, doppelgangerDefinition.Attack.Id, new UnitAttackSourceWard(UnitAttackSource.Weapon, UnitWardCategory.Once)),
            new BattleUnitWardConsumedEvent(warded.Id, new UnitAttackSourceWard(UnitAttackSource.Weapon, UnitWardCategory.Once)),
            new BattleUnitTurnEndingEvent(doppelganger.Id),
            new BattleUnitTurnEndedEvent(doppelganger.Id),
            new BattleRoundEndedEvent(),
            new BattleRoundStartedEvent(BattleRound.Normal(1), [new BattleUnitTurn(doppelganger.Id, BattleUnitTurnType.Normal), new BattleUnitTurn(warded.Id, BattleUnitTurnType.Normal)]),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(doppelganger.Id, BattleUnitTurnType.Normal))
        ]);
    }

    [Test]
    public void TransformSelfTest()
    {
        UnitDefinition doppelgangerDefinition = DoppelgangerDefinition();
        UnitDefinition wolfDefinition = TestHelpers.SimpleUnitDefinition("wolf", maxHitpoints: 90, initiative: 60, damage: 30);
        UnitDefinition werewolfDefinition = TestHelpers.SimpleUnitDefinition("werewolf", maxHitpoints: 70, initiative: 40, damage: 0) with
        {
            Level = 2,
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("werewolf-transform"), initiative: 40, damage: 0, accuracy: 100, reach: UnitAttackReach.Any) with
            {
                Type = UnitAttackType.TransformSelf,
                Source = UnitAttackSource.Mind,
                IsInfinite = true,
                TransformUnitIds = [wolfDefinition.Id]
            }
        };
        UnitDefinition enemyDefinition = TestHelpers.SimpleUnitDefinition("enemy", maxHitpoints: 100, initiative: 20, damage: 5);

        BattleUnit doppelganger = new(new BattleUnitId(0), null, doppelgangerDefinition.Id, BattleSide.Attacker, 60, 0, 0, 3, [], [], null, [], null, false);
        BattleUnit werewolf = new(new BattleUnitId(1), null, werewolfDefinition.Id, BattleSide.Attacker, 70, 0, 0, 2, [], [], null, [], null, false);
        BattleUnit enemy = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, enemyDefinition.Id, BattleSide.Defender, hitpoints: 100);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(doppelgangerDefinition)
            .WithDefinition(wolfDefinition)
            .WithDefinition(werewolfDefinition)
            .WithDefinition(enemyDefinition)
            .WithAttacker(doppelganger, GridPosition.FrontBottom)
            .WithAttacker(werewolf, GridPosition.FrontCenter)
            .WithDefender(enemy, GridPosition.FrontBottom)
            .Build();

        _ = engine.DispatchCommand(new BattleAttackCommand(doppelganger.Id, new BattleAttackUnitTarget(werewolf.Id)));

        engine.CheckCommandError(
            new BattleAttackCommand(doppelganger.Id, new BattleAttackUnitTarget(doppelganger.Id)),
            BattleCommandError.TargetIncorrect);
    }

    [Test]
    public void SecondaryAfterDamageTest()
    {
        UnitAttackDefinition slashAttack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("slash"), initiative: 50, damage: 30, accuracy: 100, reach: UnitAttackReach.Any);
        UnitAttackDefinition doppelgangerAttack = DoppelgangerDefinition().Attack with
        {
            AlternativeAttackId = slashAttack.Id
        };
        UnitDefinition shapeshifterDefinition = TestHelpers.SimpleUnitDefinition("shapeshifter", maxHitpoints: 60, initiative: 50, damage: 20) with
        {
            Level = 3,
            SecondaryAttack = doppelgangerAttack
        };
        UnitDefinition knightDefinition = TestHelpers.SimpleUnitDefinition("knight", maxHitpoints: 120, initiative: 40, damage: 25) with
        {
            Level = 2
        };

        BattleUnit shapeshifter = new(new BattleUnitId(0), null, shapeshifterDefinition.Id, BattleSide.Attacker, 30, 0, 0, 3, [], [], null, [], null, false);
        BattleUnit knight = new(new BattleUnitId(1), null, knightDefinition.Id, BattleSide.Defender, 120, 0, 0, 2, [], [], null, [], null, false);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(shapeshifterDefinition)
            .WithDefinition(knightDefinition)
            .WithDefinition(slashAttack)
            .WithAttacker(shapeshifter, GridPosition.FrontBottom)
            .WithDefender(knight, GridPosition.FrontBottom)
            .Build();

        engine.CheckCommand(new BattleAttackCommand(shapeshifter.Id, new BattleAttackUnitTarget(knight.Id)),
        [
            new BattleUnitAttackEvent(shapeshifter.Id, new BattleAttackUnitTarget(knight.Id), [shapeshifterDefinition.Attack.Id, doppelgangerAttack.Id]),
            new BattleUnitAttackedEvent(shapeshifter.Id, knight.Id, shapeshifterDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(shapeshifter.Id, knight.Id, shapeshifterDefinition.Attack.Id, 20, 0),
            new BattleUnitTransformAppliedEvent(shapeshifter.Id, shapeshifter.Id, BattleTransformType.Doppelganger, knightDefinition.Id, 2, 60, 120, null),
            new BattleUnitTurnEndingEvent(shapeshifter.Id),
            new BattleUnitTurnEndedEvent(shapeshifter.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(knight.Id, BattleUnitTurnType.Normal))
        ]);

        BattleUnit transformed = shapeshifter with
        {
            DefinitionId = knightDefinition.Id,
            Hitpoints = 60,
            Level = 2,
            StatusEffects = [new BattleTransformStatusEffect(BattleTransformType.Doppelganger, shapeshifterDefinition.Id, 3, null)]
        };

        Assert.That(engine.State, Is.EqualTo(
            engine.State with
            {
                AttackerGrid = new UnitGrid<BattleUnit>.Builder()
                    .Place(transformed, GridPosition.FrontBottom, false)
                    .Build(),
                DefenderGrid = new UnitGrid<BattleUnit>.Builder()
                    .Place(knight with { Hitpoints = 100 }, GridPosition.FrontBottom, false)
                    .Build(),
                CurrentUnitTurn = new BattleUnitTurn(knight.Id, BattleUnitTurnType.Normal),
                CurrentRound = BattleRound.Normal(1)
            }));
    }

    [Test]
    public void SecondaryAfterFearTest()
    {
        UnitAttackDefinition slashAttack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("slash"), initiative: 50, damage: 30, accuracy: 100, reach: UnitAttackReach.Any);
        UnitAttackDefinition doppelgangerAttack = DoppelgangerDefinition().Attack with
        {
            AlternativeAttackId = slashAttack.Id
        };
        UnitDefinition baronessDefinition = TestHelpers.SimpleUnitDefinition("baroness", maxHitpoints: 60, initiative: 50, damage: 0) with
        {
            Level = 3,
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("baroness"), initiative: 50, damage: 0, accuracy: 100, reach: UnitAttackReach.Any) with
            {
                Type = UnitAttackType.Fear,
                Source = UnitAttackSource.Mind
            },
            SecondaryAttack = doppelgangerAttack
        };
        UnitDefinition knightDefinition = TestHelpers.SimpleUnitDefinition("knight", maxHitpoints: 120, initiative: 40, damage: 25) with
        {
            Level = 2
        };

        BattleUnit baroness = new(new BattleUnitId(0), null, baronessDefinition.Id, BattleSide.Attacker, 60, 0, 0, 3, [], [], null, [], null, false);
        BattleUnit knight = new(new BattleUnitId(1), null, knightDefinition.Id, BattleSide.Defender, 120, 0, 0, 2, [], [], null, [], null, false);
        BattleUnit squire = new(new BattleUnitId(2), null, knightDefinition.Id, BattleSide.Defender, 120, 0, 0, 2, [], [], null, [], null, false);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(baronessDefinition)
            .WithDefinition(knightDefinition)
            .WithDefinition(slashAttack)
            .WithAttacker(baroness, GridPosition.FrontBottom)
            .WithDefender(knight, GridPosition.FrontBottom)
            .WithDefender(squire, GridPosition.FrontTop)
            .Build();

        engine.CheckCommand(new BattleAttackCommand(baroness.Id, new BattleAttackUnitTarget(squire.Id)),
        [
            new BattleUnitAttackEvent(baroness.Id, new BattleAttackUnitTarget(squire.Id), [baronessDefinition.Attack.Id, doppelgangerAttack.Id]),
            new BattleUnitAttackedEvent(baroness.Id, squire.Id, baronessDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(baroness.Id, squire.Id, baronessDefinition.Attack.Id, 0, 0),
            new BattleUnitRetreatingEvent(squire.Id, 1),
            new BattleUnitTransformAppliedEvent(baroness.Id, baroness.Id, BattleTransformType.Doppelganger, knightDefinition.Id, 2, 120, 120, null),
            new BattleUnitTurnEndingEvent(baroness.Id),
            new BattleUnitTurnEndedEvent(baroness.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(knight.Id, BattleUnitTurnType.Normal))
        ]);
    }

    [Test]
    public void SecondaryAfterBlisterAttacksTwiceTest()
    {
        UnitAttackDefinition slashAttack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("slash"), initiative: 50, damage: 30, accuracy: 100, reach: UnitAttackReach.Any);
        UnitAttackDefinition doppelgangerAttack = DoppelgangerDefinition().Attack with
        {
            AlternativeAttackId = slashAttack.Id
        };
        UnitDefinition minionDefinition = TestHelpers.SimpleUnitDefinition("minion", maxHitpoints: 60, initiative: 50, damage: 15) with
        {
            Level = 3,
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("minion"), initiative: 50, damage: 15, accuracy: 100, reach: UnitAttackReach.Any) with
            {
                Type = UnitAttackType.Blister,
                Source = UnitAttackSource.Fire
            },
            AttacksTwice = true,
            SecondaryAttack = doppelgangerAttack
        };
        UnitDefinition knightDefinition = TestHelpers.SimpleUnitDefinition("knight", maxHitpoints: 120, initiative: 40, damage: 25) with
        {
            Level = 2
        };

        BattleUnit minion = new(new BattleUnitId(0), null, minionDefinition.Id, BattleSide.Attacker, 60, 0, 0, 3, [], [], null, [], null, false);
        BattleUnit knight = new(new BattleUnitId(1), null, knightDefinition.Id, BattleSide.Defender, 120, 0, 0, 2, [], [], null, [], null, false);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(minionDefinition)
            .WithDefinition(knightDefinition)
            .WithDefinition(slashAttack)
            .WithAttacker(minion, GridPosition.FrontBottom)
            .WithDefender(knight, GridPosition.FrontBottom)
            .Build();

        engine.CheckCommand(new BattleAttackCommand(minion.Id, new BattleAttackUnitTarget(knight.Id)),
        [
            new BattleUnitAttackEvent(minion.Id, new BattleAttackUnitTarget(knight.Id), [minionDefinition.Attack.Id, doppelgangerAttack.Id]),
            new BattleUnitAttackedEvent(minion.Id, knight.Id, minionDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(minion.Id, knight.Id, minionDefinition.Attack.Id, 0, 0),
            new BattleUnitEffectAppliedEvent(minion.Id, knight.Id, new BattleBlisterStatusEffect(1, 15)),
            new BattleUnitTransformAppliedEvent(minion.Id, minion.Id, BattleTransformType.Doppelganger, knightDefinition.Id, 2, 120, 120, null),
            new BattleUnitTurnEndingEvent(minion.Id),
            new BattleUnitTurnEndedEvent(minion.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(minion.Id, BattleUnitTurnType.SecondAttack))
        ]);

        engine.CheckCommand(new BattleAttackCommand(minion.Id, new BattleAttackUnitTarget(knight.Id)),
        [
            new BattleUnitAttackEvent(minion.Id, new BattleAttackUnitTarget(knight.Id), [knightDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(minion.Id, knight.Id, knightDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(minion.Id, knight.Id, knightDefinition.Attack.Id, 25, 0),
            new BattleUnitTurnEndingEvent(minion.Id),
            new BattleUnitTurnEndedEvent(minion.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(knight.Id, BattleUnitTurnType.Normal)),
            new BattleUnitDamagedByEffectEvent(knight.Id, new BattleBlisterStatusEffect(1, 15), 15, 80),
            new BattleUnitEffectDurationDecreasedEvent(knight.Id),
            new BattleUnitEffectExpiredEvent(knight.Id, new BattleBlisterStatusEffect(0, 15))
        ]);
    }

    [Test]
    public void SecondaryAfterMissTest()
    {
        UnitAttackDefinition slashAttack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("slash"), initiative: 50, damage: 30, accuracy: 100, reach: UnitAttackReach.Any);
        UnitAttackDefinition doppelgangerAttack = DoppelgangerDefinition().Attack with
        {
            AlternativeAttackId = slashAttack.Id
        };
        UnitDefinition shapeshifterDefinition = TestHelpers.SimpleUnitDefinition("shapeshifter", maxHitpoints: 60, initiative: 50, damage: 20) with
        {
            Level = 3,
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("shapeshifter"), initiative: 50, damage: 20, accuracy: 10, reach: UnitAttackReach.Any),
            SecondaryAttack = doppelgangerAttack
        };
        UnitDefinition knightDefinition = TestHelpers.SimpleUnitDefinition("knight", maxHitpoints: 120, initiative: 40, damage: 25) with
        {
            Level = 2
        };

        BattleUnit shapeshifter = new(new BattleUnitId(0), null, shapeshifterDefinition.Id, BattleSide.Attacker, 60, 0, 0, 3, [], [], null, [], null, false);
        BattleUnit knight = new(new BattleUnitId(1), null, knightDefinition.Id, BattleSide.Defender, 120, 0, 0, 2, [], [], null, [], null, false);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(shapeshifterDefinition)
            .WithDefinition(knightDefinition)
            .WithDefinition(slashAttack)
            .WithAttacker(shapeshifter, GridPosition.FrontBottom)
            .WithDefender(knight, GridPosition.FrontBottom)
            .WithRandom(new TestSequenceRandomProvider(1, 1, 1, 99, 99))
            .Build();

        engine.CheckCommand(new BattleAttackCommand(shapeshifter.Id, new BattleAttackUnitTarget(knight.Id)),
        [
            new BattleUnitAttackEvent(shapeshifter.Id, new BattleAttackUnitTarget(knight.Id), [shapeshifterDefinition.Attack.Id, doppelgangerAttack.Id]),
            new BattleUnitAttackedEvent(shapeshifter.Id, knight.Id, shapeshifterDefinition.Attack.Id),
            new BattleUnitAttackMissedEvent(shapeshifter.Id, knight.Id, shapeshifterDefinition.Attack.Id),
            new BattleUnitTurnEndingEvent(shapeshifter.Id),
            new BattleUnitTurnEndedEvent(shapeshifter.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(knight.Id, BattleUnitTurnType.Normal))
        ]);
    }

    [Test]
    public void SecondaryInvalidTargetTest()
    {
        UnitAttackDefinition slashAttack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("slash"), initiative: 50, damage: 30, accuracy: 100, reach: UnitAttackReach.Any);
        UnitAttackDefinition doppelgangerAttack = DoppelgangerDefinition().Attack with
        {
            AlternativeAttackId = slashAttack.Id
        };
        UnitDefinition shapeshifterDefinition = TestHelpers.SimpleUnitDefinition("shapeshifter", maxHitpoints: 60, initiative: 50, damage: 20) with
        {
            Level = 3,
            SecondaryAttack = doppelgangerAttack
        };
        UnitDefinition knightDefinition = TestHelpers.SimpleUnitDefinition("knight", maxHitpoints: 120, initiative: 40, damage: 25) with
        {
            Level = 2
        };
        UnitDefinition giantDefinition = TestHelpers.SimpleUnitDefinition("giant", maxHitpoints: 300, initiative: 30, damage: 40) with
        {
            IsLarge = true
        };

        BattleUnit shapeshifter = new(new BattleUnitId(0), null, shapeshifterDefinition.Id, BattleSide.Attacker, 60, 0, 0, 3, [], [], null, [], null, false);
        BattleUnit knight = new(new BattleUnitId(1), null, knightDefinition.Id, BattleSide.Attacker, 120, 0, 0, 2, [], [], null, [], null, false);
        BattleUnit giant = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, giantDefinition.Id, BattleSide.Defender, hitpoints: 300);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(shapeshifterDefinition)
            .WithDefinition(knightDefinition)
            .WithDefinition(giantDefinition)
            .WithDefinition(slashAttack)
            .WithAttacker(shapeshifter, GridPosition.FrontBottom)
            .WithAttacker(knight, GridPosition.FrontTop)
            .WithDefender(giant, GridPosition.FrontTop)
            .Build();

        engine.CheckCommandError(
            new BattleAttackCommand(shapeshifter.Id, new BattleAttackUnitTarget(knight.Id)),
            BattleCommandError.TargetIncorrect);

        engine.CheckCommand(new BattleAttackCommand(shapeshifter.Id, new BattleAttackUnitTarget(giant.Id)),
        [
            new BattleUnitAttackEvent(shapeshifter.Id, new BattleAttackUnitTarget(giant.Id), [shapeshifterDefinition.Attack.Id, doppelgangerAttack.Id]),
            new BattleUnitAttackedEvent(shapeshifter.Id, giant.Id, shapeshifterDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(shapeshifter.Id, giant.Id, shapeshifterDefinition.Attack.Id, 20, 0),
            new BattleUnitTurnEndingEvent(shapeshifter.Id),
            new BattleUnitTurnEndedEvent(shapeshifter.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(knight.Id, BattleUnitTurnType.Normal))
        ]);
    }

    [Test]
    public void SecondaryAlternativeAttackTest()
    {
        UnitAttackDefinition slashAttack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("slash"), initiative: 50, damage: 30, accuracy: 100, reach: UnitAttackReach.Any);
        UnitAttackDefinition doppelgangerAttack = DoppelgangerDefinition().Attack with
        {
            AlternativeAttackId = slashAttack.Id
        };
        UnitDefinition shapeshifterDefinition = TestHelpers.SimpleUnitDefinition("shapeshifter", maxHitpoints: 60, initiative: 50, damage: 20) with
        {
            Level = 3,
            Wards = [new UnitAttackClassWard(UnitAttackType.Doppelganger, UnitWardCategory.Always)],
            SecondaryAttack = doppelgangerAttack
        };
        UnitDefinition giantDefinition = TestHelpers.SimpleUnitDefinition("giant", maxHitpoints: 300, initiative: 30, damage: 40) with
        {
            IsLarge = true
        };

        UnitModifierDefinition weaponModifier = TestHelpers.SimpleModifier("weapon") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                Damage = new UnitStatModifier(0, 50, 0)
            }
        };

        BattleUnit shapeshifter = new(new BattleUnitId(0), null, shapeshifterDefinition.Id, BattleSide.Attacker, 60, 0, 0, 3, [UnitModifier.Permanent(weaponModifier.Id)], [], null, [], null, false);
        BattleUnit giant = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, giantDefinition.Id, BattleSide.Defender, hitpoints: 300);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithGlobals(new GlobalVariables
            {
                BattleInitiativeVariance = 0,
                BattleDamageVariance = 0,
                EnableDoppelgangerImmunity = true
            })
            .WithDefinition(shapeshifterDefinition)
            .WithDefinition(giantDefinition)
            .WithDefinition(weaponModifier)
            .WithDefinition(slashAttack)
            .WithAttacker(shapeshifter, GridPosition.FrontBottom)
            .WithDefender(giant, GridPosition.FrontTop)
            .Build();

        engine.CheckCommand(new BattleAttackCommand(shapeshifter.Id, new BattleAttackUnitTarget(giant.Id)),
        [
            new BattleUnitAttackEvent(shapeshifter.Id, new BattleAttackUnitTarget(giant.Id), [shapeshifterDefinition.Attack.Id, slashAttack.Id]),
            new BattleUnitAttackedEvent(shapeshifter.Id, giant.Id, shapeshifterDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(shapeshifter.Id, giant.Id, shapeshifterDefinition.Attack.Id, 30, 0),
            new BattleUnitAttackedEvent(shapeshifter.Id, giant.Id, slashAttack.Id),
            new BattleUnitAttackHitEvent(shapeshifter.Id, giant.Id, slashAttack.Id, 30, 0),
            new BattleUnitTurnEndingEvent(shapeshifter.Id),
            new BattleUnitTurnEndedEvent(shapeshifter.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(giant.Id, BattleUnitTurnType.Normal))
        ]);
    }

    [Test]
    public void SecondaryKilledTargetTest()
    {
        UnitAttackDefinition slashAttack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("slash"), initiative: 50, damage: 30, accuracy: 100, reach: UnitAttackReach.Any);
        UnitAttackDefinition doppelgangerAttack = DoppelgangerDefinition().Attack with
        {
            AlternativeAttackId = slashAttack.Id
        };
        UnitDefinition shapeshifterDefinition = TestHelpers.SimpleUnitDefinition("shapeshifter", maxHitpoints: 60, initiative: 50, damage: 20) with
        {
            Level = 3,
            SecondaryAttack = doppelgangerAttack
        };
        UnitDefinition knightDefinition = TestHelpers.SimpleUnitDefinition("knight", maxHitpoints: 120, initiative: 40, damage: 25) with
        {
            Level = 2
        };

        BattleUnit shapeshifter = new(new BattleUnitId(0), null, shapeshifterDefinition.Id, BattleSide.Attacker, 60, 0, 0, 3, [], [], null, [], null, false);
        BattleUnit knight = new(new BattleUnitId(1), null, knightDefinition.Id, BattleSide.Defender, 10, 0, 0, 2, [], [], null, [], null, false);
        BattleUnit squire = new(new BattleUnitId(2), null, knightDefinition.Id, BattleSide.Defender, 120, 0, 0, 2, [], [], null, [], null, false);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(shapeshifterDefinition)
            .WithDefinition(knightDefinition)
            .WithDefinition(slashAttack)
            .WithAttacker(shapeshifter, GridPosition.FrontBottom)
            .WithDefender(knight, GridPosition.FrontBottom)
            .WithDefender(squire, GridPosition.FrontTop)
            .Build();

        engine.CheckCommand(new BattleAttackCommand(shapeshifter.Id, new BattleAttackUnitTarget(knight.Id)),
        [
            new BattleUnitAttackEvent(shapeshifter.Id, new BattleAttackUnitTarget(knight.Id), [shapeshifterDefinition.Attack.Id, doppelgangerAttack.Id]),
            new BattleUnitAttackedEvent(shapeshifter.Id, knight.Id, shapeshifterDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(shapeshifter.Id, knight.Id, shapeshifterDefinition.Attack.Id, 20, 0),
            new BattleUnitDiedEvent(knight.Id),
            new BattleUnitTurnEndingEvent(shapeshifter.Id),
            new BattleUnitTurnEndedEvent(shapeshifter.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(squire.Id, BattleUnitTurnType.Normal))
        ]);
    }

    [Test]
    public void SecondaryEnabledWardTest()
    {
        UnitWard ward = new UnitAttackClassWard(UnitAttackType.Doppelganger, UnitWardCategory.Once);
        UnitAttackDefinition slashAttack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("slash"), initiative: 50, damage: 30, accuracy: 100, reach: UnitAttackReach.Any);
        UnitAttackDefinition doppelgangerAttack = DoppelgangerDefinition().Attack with
        {
            AlternativeAttackId = slashAttack.Id
        };
        UnitDefinition shapeshifterDefinition = TestHelpers.SimpleUnitDefinition("shapeshifter", maxHitpoints: 60, initiative: 50, damage: 20) with
        {
            Level = 3,
            SecondaryAttack = doppelgangerAttack
        };
        UnitDefinition knightDefinition = TestHelpers.SimpleUnitDefinition("knight", maxHitpoints: 120, initiative: 40, damage: 25) with
        {
            Level = 2,
            Wards = [ward]
        };

        BattleUnit shapeshifter = new(new BattleUnitId(0), null, shapeshifterDefinition.Id, BattleSide.Attacker, 60, 0, 0, 3, [], [], null, [], null, false);
        BattleUnit knight = new(new BattleUnitId(1), null, knightDefinition.Id, BattleSide.Defender, 120, 0, 0, 2, [], [], null, [], null, false);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithGlobals(new GlobalVariables
            {
                BattleInitiativeVariance = 0,
                BattleDamageVariance = 0,
                EnableDoppelgangerImmunity = true
            })
            .WithDefinition(shapeshifterDefinition)
            .WithDefinition(knightDefinition)
            .WithDefinition(slashAttack)
            .WithAttacker(shapeshifter, GridPosition.FrontBottom)
            .WithDefender(knight, GridPosition.FrontBottom)
            .Build();

        engine.CheckCommand(new BattleAttackCommand(shapeshifter.Id, new BattleAttackUnitTarget(knight.Id)),
        [
            new BattleUnitAttackEvent(shapeshifter.Id, new BattleAttackUnitTarget(knight.Id), [shapeshifterDefinition.Attack.Id, doppelgangerAttack.Id]),
            new BattleUnitAttackedEvent(shapeshifter.Id, knight.Id, shapeshifterDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(shapeshifter.Id, knight.Id, shapeshifterDefinition.Attack.Id, 20, 0),
            new BattleUnitAttackedEvent(shapeshifter.Id, knight.Id, doppelgangerAttack.Id),
            new BattleUnitAttackBlockedEvent(shapeshifter.Id, knight.Id, doppelgangerAttack.Id, ward),
            new BattleUnitWardConsumedEvent(knight.Id, ward),
            new BattleUnitTurnEndingEvent(shapeshifter.Id),
            new BattleUnitTurnEndedEvent(shapeshifter.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(knight.Id, BattleUnitTurnType.Normal))
        ]);
    }

    [Test]
    public void SecondaryTransformedAttackerTest()
    {
        UnitAttackDefinition slashAttack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("slash"), initiative: 50, damage: 30, accuracy: 100, reach: UnitAttackReach.Any);
        UnitAttackDefinition doppelgangerAttack = DoppelgangerDefinition().Attack with
        {
            AlternativeAttackId = slashAttack.Id
        };
        UnitDefinition shapeshifterDefinition = TestHelpers.SimpleUnitDefinition("shapeshifter", maxHitpoints: 60, initiative: 50, damage: 20) with
        {
            Level = 3,
            SecondaryAttack = doppelgangerAttack
        };
        UnitDefinition mimicDefinition = TestHelpers.SimpleUnitDefinition("mimic", maxHitpoints: 120, initiative: 40, damage: 25) with
        {
            Level = 2,
            SecondaryAttack = doppelgangerAttack
        };
        UnitDefinition archerDefinition = TestHelpers.SimpleUnitDefinition("archer", maxHitpoints: 30, initiative: 20, damage: 35);

        BattleUnit shapeshifter = new(new BattleUnitId(0), null, mimicDefinition.Id, BattleSide.Attacker, 120, 0, 0, 2, [], [new BattleTransformStatusEffect(BattleTransformType.Doppelganger, shapeshifterDefinition.Id, 3, null)], null, [], null, false);
        BattleUnit archer = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, archerDefinition.Id, BattleSide.Defender, hitpoints: 30);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(shapeshifterDefinition)
            .WithDefinition(mimicDefinition)
            .WithDefinition(archerDefinition)
            .WithDefinition(slashAttack)
            .WithAttacker(shapeshifter, GridPosition.FrontBottom)
            .WithDefender(archer, GridPosition.FrontBottom)
            .Build();

        engine.CheckCommand(new BattleAttackCommand(shapeshifter.Id, new BattleAttackUnitTarget(archer.Id)),
        [
            new BattleUnitAttackEvent(shapeshifter.Id, new BattleAttackUnitTarget(archer.Id), [mimicDefinition.Attack.Id, doppelgangerAttack.Id]),
            new BattleUnitAttackedEvent(shapeshifter.Id, archer.Id, mimicDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(shapeshifter.Id, archer.Id, mimicDefinition.Attack.Id, 25, 0),
            new BattleUnitTransformAppliedEvent(shapeshifter.Id, shapeshifter.Id, BattleTransformType.Doppelganger, archerDefinition.Id, 1, 30, 30, null),
            new BattleUnitTurnEndingEvent(shapeshifter.Id),
            new BattleUnitTurnEndedEvent(shapeshifter.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(archer.Id, BattleUnitTurnType.Normal))
        ]);

        BattleUnit transformed = shapeshifter with
        {
            DefinitionId = archerDefinition.Id,
            Hitpoints = 30,
            Level = 1,
            StatusEffects = [new BattleTransformStatusEffect(BattleTransformType.Doppelganger, shapeshifterDefinition.Id, 3, null)]
        };

        Assert.That(engine.State, Is.EqualTo(
            engine.State with
            {
                AttackerGrid = new UnitGrid<BattleUnit>.Builder()
                    .Place(transformed, GridPosition.FrontBottom, false)
                    .Build(),
                DefenderGrid = new UnitGrid<BattleUnit>.Builder()
                    .Place(archer with { Hitpoints = 5 }, GridPosition.FrontBottom, false)
                    .Build(),
                CurrentUnitTurn = new BattleUnitTurn(archer.Id, BattleUnitTurnType.Normal),
                CurrentRound = BattleRound.Normal(1)
            }));
    }

    [Test]
    public void SecondaryBattleEndTest()
    {
        UnitAttackDefinition slashAttack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("slash"), initiative: 50, damage: 30, accuracy: 100, reach: UnitAttackReach.Any);
        UnitAttackDefinition doppelgangerAttack = DoppelgangerDefinition().Attack with
        {
            AlternativeAttackId = slashAttack.Id
        };
        UnitDefinition shapeshifterDefinition = TestHelpers.SimpleUnitDefinition("shapeshifter", maxHitpoints: 60, initiative: 50, damage: 20) with
        {
            Level = 3,
            SecondaryAttack = doppelgangerAttack
        };
        UnitDefinition knightDefinition = TestHelpers.SimpleUnitDefinition("knight", maxHitpoints: 120, initiative: 40, damage: 25) with
        {
            Level = 2
        };

        BattleUnit shapeshifter = new(new BattleUnitId(0), null, shapeshifterDefinition.Id, BattleSide.Attacker, 60, 0, 0, 3, [], [], null, [], null, false);
        BattleUnit knight = new(new BattleUnitId(1), null, knightDefinition.Id, BattleSide.Defender, 40, 0, 0, 2, [], [], null, [], null, false);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(shapeshifterDefinition)
            .WithDefinition(knightDefinition)
            .WithDefinition(slashAttack)
            .WithAttacker(shapeshifter, GridPosition.FrontBottom)
            .WithDefender(knight, GridPosition.FrontBottom)
            .Build();

        _ = engine.DispatchCommand(new BattleAttackCommand(shapeshifter.Id, new BattleAttackUnitTarget(knight.Id)));
        _ = engine.DispatchCommand(new BattleSkipCommand(knight.Id));

        engine.CheckCommand(new BattleAttackCommand(shapeshifter.Id, new BattleAttackUnitTarget(knight.Id)),
        [
            new BattleUnitAttackEvent(shapeshifter.Id, new BattleAttackUnitTarget(knight.Id), [knightDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(shapeshifter.Id, knight.Id, knightDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(shapeshifter.Id, knight.Id, knightDefinition.Attack.Id, 25, 0),
            new BattleUnitDiedEvent(knight.Id),
            new BattleUnitTurnEndingEvent(shapeshifter.Id),
            new BattleRoundEndedEvent(),
            new BattleUnitTransformRestoredEvent(shapeshifter.Id, BattleTransformType.Doppelganger, shapeshifterDefinition.Id, 60, 60),
            new BattleEndedEvent(BattleSide.Attacker),
            new BattleUnitExperienceGainedEvent(shapeshifter.Id, 1)
        ]);

        Assert.That(engine.State, Is.EqualTo(
            engine.State with
            {
                AttackerGrid = new UnitGrid<BattleUnit>.Builder()
                    .Place(shapeshifter with { ExperienceGained = 1 }, GridPosition.FrontBottom, false)
                    .Build(),
                DefenderGrid = new UnitGrid<BattleUnit>.Builder()
                    .Place(knight with { Hitpoints = 0 }, GridPosition.FrontBottom, false)
                    .Build(),
                Outcome = new BattleOutcome(BattleSide.Attacker)
            }));
    }

    [Test]
    public void SecondaryAiActionTest()
    {
        UnitAttackDefinition slashAttack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("slash"), initiative: 50, damage: 30, accuracy: 100, reach: UnitAttackReach.Any);
        UnitAttackDefinition doppelgangerAttack = DoppelgangerDefinition().Attack with
        {
            AlternativeAttackId = slashAttack.Id
        };
        UnitDefinition shapeshifterDefinition = TestHelpers.SimpleUnitDefinition("shapeshifter", maxHitpoints: 60, initiative: 50, damage: 20) with
        {
            Level = 3,
            SecondaryAttack = doppelgangerAttack
        };
        UnitDefinition knightDefinition = TestHelpers.SimpleUnitDefinition("knight", maxHitpoints: 120, initiative: 40, damage: 25) with
        {
            Level = 2
        };

        BattleUnit shapeshifter = new(new BattleUnitId(0), null, shapeshifterDefinition.Id, BattleSide.Attacker, 60, 0, 0, 3, [], [], null, [], null, false);
        BattleUnit knight = new(new BattleUnitId(1), null, knightDefinition.Id, BattleSide.Defender, 120, 0, 0, 2, [], [], null, [], null, false);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(shapeshifterDefinition)
            .WithDefinition(knightDefinition)
            .WithDefinition(slashAttack)
            .WithAttacker(shapeshifter, GridPosition.FrontBottom)
            .WithDefender(knight, GridPosition.FrontBottom)
            .Build();

        engine.CheckCommand(new BattleAiActionCommand(CanUseItems: true),
        [
            new BattleUnitAttackEvent(shapeshifter.Id, new BattleAttackUnitTarget(knight.Id), [shapeshifterDefinition.Attack.Id, doppelgangerAttack.Id]),
            new BattleUnitAttackedEvent(shapeshifter.Id, knight.Id, shapeshifterDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(shapeshifter.Id, knight.Id, shapeshifterDefinition.Attack.Id, 20, 0),
            new BattleUnitTransformAppliedEvent(shapeshifter.Id, shapeshifter.Id, BattleTransformType.Doppelganger, knightDefinition.Id, 2, 120, 120, null),
            new BattleUnitTurnEndingEvent(shapeshifter.Id),
            new BattleUnitTurnEndedEvent(shapeshifter.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(knight.Id, BattleUnitTurnType.Normal))
        ]);
    }
}
