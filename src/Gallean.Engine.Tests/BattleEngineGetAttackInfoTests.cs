namespace Gallean.Engine.Tests;

public sealed class BattleEngineGetAttackInfoTests
{
    [Test]
    public void AllReachTest()
    {
        UnitDefinition wizardDefinition = TestHelpers.SimpleUnitDefinition("wizard", maxHitpoints: 30, initiative: 60, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("wizard"), 60, 5, accuracy: 100, reach: UnitAttackReach.All)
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

        BattleGetAttackInfoCommand.Result result = engine.CheckCommand(new BattleGetAttackInfoCommand(wizard.Id), []);

        Assert.That(result, Is.EqualTo(new BattleGetAttackInfoCommand.Result(
        [
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(wizard.Id), [], BattleCommandError.TargetIncorrect),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(firstDefender.Id), [new BattleAttackUnitTarget(firstDefender.Id), new BattleAttackUnitTarget(secondDefender.Id)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(secondDefender.Id), [new BattleAttackUnitTarget(firstDefender.Id), new BattleAttackUnitTarget(secondDefender.Id)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontBottom), [], BattleCommandError.TargetIncorrect),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontCenter), [], BattleCommandError.TargetIncorrect),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontTop), [], BattleCommandError.TargetIncorrect),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackBottom), [], BattleCommandError.TargetIncorrect),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackCenter), [], BattleCommandError.TargetIncorrect),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackTop), [], BattleCommandError.TargetIncorrect),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontBottom), [new BattleAttackUnitTarget(firstDefender.Id), new BattleAttackUnitTarget(secondDefender.Id)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontCenter), [new BattleAttackUnitTarget(firstDefender.Id), new BattleAttackUnitTarget(secondDefender.Id)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontTop), [new BattleAttackUnitTarget(firstDefender.Id), new BattleAttackUnitTarget(secondDefender.Id)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackBottom), [new BattleAttackUnitTarget(firstDefender.Id), new BattleAttackUnitTarget(secondDefender.Id)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackCenter), [new BattleAttackUnitTarget(firstDefender.Id), new BattleAttackUnitTarget(secondDefender.Id)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackTop), [new BattleAttackUnitTarget(firstDefender.Id), new BattleAttackUnitTarget(secondDefender.Id)], null)
        ])));
    }

    [Test]
    public void HealAllReachTest()
    {
        UnitDefinition clericDefinition = TestHelpers.SimpleUnitDefinition("cleric", maxHitpoints: 100, initiative: 60, damage: 0) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("cleric"), 60, 0, accuracy: 100, reach: UnitAttackReach.All) with
            {
                Type = UnitAttackType.Heal,
                Heal = 30
            }
        };
        UnitDefinition allyDefinition = TestHelpers.SimpleUnitDefinition("ally", maxHitpoints: 100, initiative: 20, damage: 5);
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 100, initiative: 40, damage: 5);

        BattleUnit cleric = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, clericDefinition.Id, BattleSide.Attacker, hitpoints: 70);
        BattleUnit ally = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, allyDefinition.Id, BattleSide.Attacker, hitpoints: 50);
        BattleUnit defender = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 100);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(clericDefinition)
            .WithDefinition(allyDefinition)
            .WithDefinition(defenderDefinition)
            .WithAttacker(cleric, GridPosition.FrontBottom)
            .WithAttacker(ally, GridPosition.BackBottom)
            .WithDefender(defender, GridPosition.FrontBottom)
            .Build();

        BattleGetAttackInfoCommand.Result result = engine.CheckCommand(new BattleGetAttackInfoCommand(cleric.Id), []);

        Assert.That(result, Is.EqualTo(new BattleGetAttackInfoCommand.Result(
        [
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(cleric.Id), [new BattleAttackUnitTarget(cleric.Id), new BattleAttackUnitTarget(ally.Id)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(ally.Id), [new BattleAttackUnitTarget(cleric.Id), new BattleAttackUnitTarget(ally.Id)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(defender.Id), [], BattleCommandError.TargetIncorrect),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontBottom), [new BattleAttackUnitTarget(cleric.Id), new BattleAttackUnitTarget(ally.Id)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontCenter), [new BattleAttackUnitTarget(cleric.Id), new BattleAttackUnitTarget(ally.Id)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontTop), [new BattleAttackUnitTarget(cleric.Id), new BattleAttackUnitTarget(ally.Id)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackBottom), [new BattleAttackUnitTarget(cleric.Id), new BattleAttackUnitTarget(ally.Id)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackCenter), [new BattleAttackUnitTarget(cleric.Id), new BattleAttackUnitTarget(ally.Id)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackTop), [new BattleAttackUnitTarget(cleric.Id), new BattleAttackUnitTarget(ally.Id)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontBottom), [], BattleCommandError.TargetIncorrect),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontCenter), [], BattleCommandError.TargetIncorrect),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontTop), [], BattleCommandError.TargetIncorrect),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackBottom), [], BattleCommandError.TargetIncorrect),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackCenter), [], BattleCommandError.TargetIncorrect),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackTop), [], BattleCommandError.TargetIncorrect)
        ])));
    }

    [Test]
    public void SingleReachTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("attacker", maxHitpoints: 30, initiative: 60, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("attacker"), 60, 5, accuracy: 100, reach: UnitAttackReach.Any)
        };
        UnitDefinition firstDefenderDefinition = TestHelpers.SimpleUnitDefinition("first", maxHitpoints: 10, initiative: 40, damage: 5);
        UnitDefinition secondDefenderDefinition = TestHelpers.SimpleUnitDefinition("second", maxHitpoints: 10, initiative: 30, damage: 5);

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 30);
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

        BattleGetAttackInfoCommand.Result result = engine.CheckCommand(new BattleGetAttackInfoCommand(attacker.Id), []);

        Assert.That(result, Is.EqualTo(new BattleGetAttackInfoCommand.Result(
        [
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(attacker.Id), [], BattleCommandError.TargetIncorrect),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(firstDefender.Id), [new BattleAttackUnitTarget(firstDefender.Id)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(secondDefender.Id), [new BattleAttackUnitTarget(secondDefender.Id)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontTop), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackTop), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontTop), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackTop), [], BattleCommandError.AttackRequiresUnitTarget)
        ])));
    }

    [Test]
    public void SummonTileTest()
    {
        UnitDefinition impDefinition = TestHelpers.SimpleUnitDefinition("imp", maxHitpoints: 20, initiative: 35, damage: 8);
        UnitDefinition summonerDefinition = TestHelpers.SimpleUnitDefinition("summoner", maxHitpoints: 30, initiative: 50, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("summoner"), initiative: 50, damage: 5, accuracy: 100, reach: UnitAttackReach.Any) with
            {
                Type = UnitAttackType.Summon,
                SummonUnitIds = [impDefinition.Id]
            }
        };
        UnitDefinition allyDefinition = TestHelpers.SimpleUnitDefinition("ally", maxHitpoints: 40, initiative: 40, damage: 5);
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 10, initiative: 30, damage: 5);

        BattleUnit summoner = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, summonerDefinition.Id, BattleSide.Attacker, hitpoints: 30);
        BattleUnit corpse = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, allyDefinition.Id, BattleSide.Attacker, hitpoints: 0);
        BattleUnit defender = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(summonerDefinition)
            .WithDefinition(impDefinition)
            .WithDefinition(allyDefinition)
            .WithDefinition(defenderDefinition)
            .WithAttacker(summoner, GridPosition.FrontBottom)
            .WithAttacker(corpse, GridPosition.FrontCenter)
            .WithDefender(defender, GridPosition.FrontBottom)
            .Build();

        BattleGetAttackInfoCommand.Result result = engine.CheckCommand(new BattleGetAttackInfoCommand(summoner.Id), []);

        Assert.That(result, Is.EqualTo(new BattleGetAttackInfoCommand.Result(
        [
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(summoner.Id), [], BattleCommandError.SummonTargetOccupied),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(corpse.Id), [new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontCenter)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(defender.Id), [], BattleCommandError.SummonTargetInvalid),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontBottom), [], BattleCommandError.SummonTargetOccupied),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontCenter), [new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontCenter)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontTop), [new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontTop)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackBottom), [new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackBottom)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackCenter), [new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackCenter)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackTop), [new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackTop)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontBottom), [], BattleCommandError.SummonTargetInvalid),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontCenter), [], BattleCommandError.SummonTargetInvalid),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontTop), [], BattleCommandError.SummonTargetInvalid),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackBottom), [], BattleCommandError.SummonTargetInvalid),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackCenter), [], BattleCommandError.SummonTargetInvalid),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackTop), [], BattleCommandError.SummonTargetInvalid)
        ])));
    }

    [Test]
    public void LargeTargetTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("attacker", maxHitpoints: 30, initiative: 60, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("attacker"), 60, 5, accuracy: 100, reach: UnitAttackReach.Any)
        };
        UnitDefinition giantDefinition = TestHelpers.SimpleUnitDefinition("giant", maxHitpoints: 300, initiative: 30, damage: 40) with
        {
            IsLarge = true
        };

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 30);
        BattleUnit giant = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, giantDefinition.Id, BattleSide.Defender, hitpoints: 300);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(giantDefinition)
            .WithAttacker(attacker, GridPosition.FrontBottom)
            .WithDefender(giant, GridPosition.FrontTop)
            .Build();

        BattleGetAttackInfoCommand.Result result = engine.CheckCommand(new BattleGetAttackInfoCommand(attacker.Id), []);

        Assert.That(result, Is.EqualTo(new BattleGetAttackInfoCommand.Result(
        [
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(attacker.Id), [], BattleCommandError.TargetIncorrect),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(giant.Id), [new BattleAttackUnitTarget(giant.Id)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontTop), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackTop), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontTop), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackTop), [], BattleCommandError.AttackRequiresUnitTarget)
        ])));
    }

    [Test]
    public void NotUnitTurnTest()
    {
        UnitDefinition wizardDefinition = TestHelpers.SimpleUnitDefinition("wizard", maxHitpoints: 30, initiative: 60, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("wizard"), 60, 5, accuracy: 100, reach: UnitAttackReach.All)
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

        engine.CheckCommandError(new BattleGetAttackInfoCommand(firstDefender.Id), BattleCommandError.NotUnitTurn);
    }

    [Test]
    public void SummonOverLargeCorpseTest()
    {
        UnitDefinition impDefinition = TestHelpers.SimpleUnitDefinition("imp", maxHitpoints: 20, initiative: 35, damage: 8);
        UnitDefinition summonerDefinition = TestHelpers.SimpleUnitDefinition("summoner", maxHitpoints: 30, initiative: 50, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("summoner"), initiative: 50, damage: 5, accuracy: 100, reach: UnitAttackReach.Any) with
            {
                Type = UnitAttackType.Summon,
                SummonUnitIds = [impDefinition.Id]
            }
        };
        UnitDefinition giantDefinition = TestHelpers.SimpleUnitDefinition("giant", maxHitpoints: 60, initiative: 40, damage: 5) with
        {
            IsLarge = true
        };
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 10, initiative: 30, damage: 5);

        BattleUnit summoner = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, summonerDefinition.Id, BattleSide.Attacker, hitpoints: 30);
        BattleUnit corpse = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, giantDefinition.Id, BattleSide.Attacker, hitpoints: 0);
        BattleUnit defender = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(summonerDefinition)
            .WithDefinition(impDefinition)
            .WithDefinition(giantDefinition)
            .WithDefinition(defenderDefinition)
            .WithAttacker(summoner, GridPosition.FrontBottom)
            .WithAttacker(corpse, GridPosition.FrontCenter)
            .WithDefender(defender, GridPosition.FrontBottom)
            .Build();

        BattleGetAttackInfoCommand.Result result = engine.CheckCommand(new BattleGetAttackInfoCommand(summoner.Id), []);

        Assert.That(result, Is.EqualTo(new BattleGetAttackInfoCommand.Result(
        [
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(summoner.Id), [], BattleCommandError.SummonTargetOccupied),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(corpse.Id), [new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontCenter)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(defender.Id), [], BattleCommandError.SummonTargetInvalid),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontBottom), [], BattleCommandError.SummonTargetOccupied),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontCenter), [new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontCenter)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontTop), [new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontTop)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackBottom), [new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackBottom)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackCenter), [new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackCenter)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackTop), [new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackTop)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontBottom), [], BattleCommandError.SummonTargetInvalid),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontCenter), [], BattleCommandError.SummonTargetInvalid),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontTop), [], BattleCommandError.SummonTargetInvalid),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackBottom), [], BattleCommandError.SummonTargetInvalid),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackCenter), [], BattleCommandError.SummonTargetInvalid),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackTop), [], BattleCommandError.SummonTargetInvalid)
        ])));
    }

    [Test]
    public void PatternLineTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("attacker", maxHitpoints: 30, initiative: 60, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(
                new UnitAttackDefinitionId("attacker"),
                60,
                5,
                accuracy: 100,
                reach: new UnitAttackReach(false, UnitAttackRange.Any, new UnitAttackArea.Pattern([new UnitAttackAreaOffset(0, -2), new UnitAttackAreaOffset(0, -1), new UnitAttackAreaOffset(0, 1), new UnitAttackAreaOffset(0, 2)], false), 3, null, null))
        };
        UnitDefinition firstDefenderDefinition = TestHelpers.SimpleUnitDefinition("first", maxHitpoints: 10, initiative: 40, damage: 5);
        UnitDefinition secondDefenderDefinition = TestHelpers.SimpleUnitDefinition("second", maxHitpoints: 10, initiative: 30, damage: 5);
        UnitDefinition thirdDefenderDefinition = TestHelpers.SimpleUnitDefinition("third", maxHitpoints: 10, initiative: 20, damage: 5);

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 30);
        BattleUnit firstDefender = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, firstDefenderDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit secondDefender = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, secondDefenderDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit thirdDefender = TestHelpers.SimpleBattleUnit(new BattleUnitId(3), null, thirdDefenderDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(firstDefenderDefinition)
            .WithDefinition(secondDefenderDefinition)
            .WithDefinition(thirdDefenderDefinition)
            .WithAttacker(attacker, GridPosition.FrontBottom)
            .WithDefender(firstDefender, GridPosition.FrontBottom)
            .WithDefender(secondDefender, GridPosition.FrontTop)
            .WithDefender(thirdDefender, GridPosition.BackCenter)
            .Build();

        BattleGetAttackInfoCommand.Result result = engine.CheckCommand(new BattleGetAttackInfoCommand(attacker.Id), []);

        Assert.That(result, Is.EqualTo(new BattleGetAttackInfoCommand.Result(
        [
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(attacker.Id), [], BattleCommandError.TargetIncorrect),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(firstDefender.Id), [new BattleAttackUnitTarget(firstDefender.Id), new BattleAttackUnitTarget(secondDefender.Id)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(secondDefender.Id), [new BattleAttackUnitTarget(secondDefender.Id), new BattleAttackUnitTarget(firstDefender.Id)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(thirdDefender.Id), [new BattleAttackUnitTarget(thirdDefender.Id)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontTop), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackTop), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontTop), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackTop), [], BattleCommandError.AttackRequiresUnitTarget)
        ])));
    }

    [Test]
    public void PatternNeighborTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("attacker", maxHitpoints: 30, initiative: 60, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(
                new UnitAttackDefinitionId("attacker"),
                60,
                5,
                accuracy: 100,
                reach: new UnitAttackReach(false, UnitAttackRange.Any, new UnitAttackArea.Pattern([new UnitAttackAreaOffset(0, -1), new UnitAttackAreaOffset(0, 1)], false), 3, null, null))
        };
        UnitDefinition giantDefinition = TestHelpers.SimpleUnitDefinition("giant", maxHitpoints: 300, initiative: 30, damage: 40) with
        {
            IsLarge = true
        };
        UnitDefinition frontDefenderDefinition = TestHelpers.SimpleUnitDefinition("front", maxHitpoints: 10, initiative: 40, damage: 5);
        UnitDefinition backDefenderDefinition = TestHelpers.SimpleUnitDefinition("back", maxHitpoints: 10, initiative: 20, damage: 5);

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 30);
        BattleUnit giant = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, giantDefinition.Id, BattleSide.Defender, hitpoints: 300);
        BattleUnit frontDefender = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, frontDefenderDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit backDefender = TestHelpers.SimpleBattleUnit(new BattleUnitId(3), null, backDefenderDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(giantDefinition)
            .WithDefinition(frontDefenderDefinition)
            .WithDefinition(backDefenderDefinition)
            .WithAttacker(attacker, GridPosition.FrontBottom)
            .WithDefender(giant, GridPosition.FrontBottom)
            .WithDefender(frontDefender, GridPosition.FrontCenter)
            .WithDefender(backDefender, GridPosition.BackCenter)
            .Build();

        BattleGetAttackInfoCommand.Result result = engine.CheckCommand(new BattleGetAttackInfoCommand(attacker.Id), []);

        Assert.That(result, Is.EqualTo(new BattleGetAttackInfoCommand.Result(
        [
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(attacker.Id), [], BattleCommandError.TargetIncorrect),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(giant.Id), [new BattleAttackUnitTarget(giant.Id), new BattleAttackUnitTarget(frontDefender.Id)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(frontDefender.Id), [new BattleAttackUnitTarget(frontDefender.Id), new BattleAttackUnitTarget(giant.Id)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(backDefender.Id), [new BattleAttackUnitTarget(backDefender.Id), new BattleAttackUnitTarget(giant.Id)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontTop), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackTop), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontTop), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackTop), [], BattleCommandError.AttackRequiresUnitTarget)
        ])));
    }

    [Test]
    public void AllReachableTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("attacker", maxHitpoints: 30, initiative: 60, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(
                new UnitAttackDefinitionId("attacker"),
                60,
                5,
                accuracy: 100,
                reach: new UnitAttackReach(true, UnitAttackRange.AdjacentUncovered, new UnitAttackArea.Pierce(50, new UnitAttackArea.AllReachable()), 6, null, null))
        };
        UnitDefinition bottomFrontDefinition = TestHelpers.SimpleUnitDefinition("bottom_front", maxHitpoints: 10, initiative: 40, damage: 5);
        UnitDefinition topFrontDefinition = TestHelpers.SimpleUnitDefinition("top_front", maxHitpoints: 10, initiative: 30, damage: 5);
        UnitDefinition bottomBackDefinition = TestHelpers.SimpleUnitDefinition("bottom_back", maxHitpoints: 10, initiative: 20, damage: 5);
        UnitDefinition centerBackDefinition = TestHelpers.SimpleUnitDefinition("center_back", maxHitpoints: 10, initiative: 10, damage: 5);

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 30);
        BattleUnit bottomFront = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, bottomFrontDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit topFront = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, topFrontDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit bottomBack = TestHelpers.SimpleBattleUnit(new BattleUnitId(3), null, bottomBackDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit centerBack = TestHelpers.SimpleBattleUnit(new BattleUnitId(4), null, centerBackDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(bottomFrontDefinition)
            .WithDefinition(topFrontDefinition)
            .WithDefinition(bottomBackDefinition)
            .WithDefinition(centerBackDefinition)
            .WithAttacker(attacker, GridPosition.FrontBottom)
            .WithDefender(bottomFront, GridPosition.FrontBottom)
            .WithDefender(topFront, GridPosition.FrontTop)
            .WithDefender(bottomBack, GridPosition.BackBottom)
            .WithDefender(centerBack, GridPosition.BackCenter)
            .Build();

        BattleGetAttackInfoCommand.Result result = engine.CheckCommand(new BattleGetAttackInfoCommand(attacker.Id), []);

        Assert.That(result, Is.EqualTo(new BattleGetAttackInfoCommand.Result(
        [
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(attacker.Id), [], BattleCommandError.TargetIncorrect),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(bottomFront.Id), [new BattleAttackUnitTarget(bottomFront.Id), new BattleAttackUnitTarget(centerBack.Id)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(topFront.Id), [], BattleCommandError.TargetNotReachable),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(bottomBack.Id), [], BattleCommandError.TargetNotReachable),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(centerBack.Id), [new BattleAttackUnitTarget(centerBack.Id), new BattleAttackUnitTarget(bottomFront.Id)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontTop), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackTop), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontTop), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackTop), [], BattleCommandError.AttackRequiresUnitTarget)
        ])));
    }

    [Test]
    public void BlockTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("attacker", maxHitpoints: 30, initiative: 60, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(
                new UnitAttackDefinitionId("attacker"),
                60,
                5,
                accuracy: 100,
                reach: new UnitAttackReach(
                    false,
                    UnitAttackRange.Any,
                    new UnitAttackArea.Block(false),
                    4,
                    null,
                    null))
        };
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 10, initiative: 40, damage: 5);

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 30);
        BattleUnit frontBottom = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit frontCenter = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit frontTop = TestHelpers.SimpleBattleUnit(new BattleUnitId(3), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit backBottom = TestHelpers.SimpleBattleUnit(new BattleUnitId(4), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit backCenter = TestHelpers.SimpleBattleUnit(new BattleUnitId(5), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit backTop = TestHelpers.SimpleBattleUnit(new BattleUnitId(6), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(defenderDefinition)
            .WithAttacker(attacker, GridPosition.FrontBottom)
            .WithDefender(frontBottom, GridPosition.FrontBottom)
            .WithDefender(frontCenter, GridPosition.FrontCenter)
            .WithDefender(frontTop, GridPosition.FrontTop)
            .WithDefender(backBottom, GridPosition.BackBottom)
            .WithDefender(backCenter, GridPosition.BackCenter)
            .WithDefender(backTop, GridPosition.BackTop)
            .Build();

        BattleGetAttackInfoCommand.Result result = engine.CheckCommand(new BattleGetAttackInfoCommand(attacker.Id), []);

        Assert.That(result, Is.EqualTo(new BattleGetAttackInfoCommand.Result(
        [
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(attacker.Id), [], BattleCommandError.TargetIncorrect),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(frontBottom.Id), [new BattleAttackUnitTarget(frontBottom.Id), new BattleAttackUnitTarget(backBottom.Id), new BattleAttackUnitTarget(frontCenter.Id), new BattleAttackUnitTarget(backCenter.Id)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(frontCenter.Id), [new BattleAttackUnitTarget(frontCenter.Id), new BattleAttackUnitTarget(backCenter.Id), new BattleAttackUnitTarget(frontTop.Id), new BattleAttackUnitTarget(backTop.Id)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(frontTop.Id), [new BattleAttackUnitTarget(frontTop.Id), new BattleAttackUnitTarget(backTop.Id), new BattleAttackUnitTarget(frontCenter.Id), new BattleAttackUnitTarget(backCenter.Id)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(backBottom.Id), [new BattleAttackUnitTarget(backBottom.Id), new BattleAttackUnitTarget(frontBottom.Id), new BattleAttackUnitTarget(frontCenter.Id), new BattleAttackUnitTarget(backCenter.Id)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(backCenter.Id), [new BattleAttackUnitTarget(backCenter.Id), new BattleAttackUnitTarget(frontCenter.Id), new BattleAttackUnitTarget(frontTop.Id), new BattleAttackUnitTarget(backTop.Id)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(backTop.Id), [new BattleAttackUnitTarget(backTop.Id), new BattleAttackUnitTarget(frontTop.Id), new BattleAttackUnitTarget(frontCenter.Id), new BattleAttackUnitTarget(backCenter.Id)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontTop), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackTop), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontTop), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackTop), [], BattleCommandError.AttackRequiresUnitTarget)
        ])));
    }

    [Test]
    public void BlockFollowsAttackerTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("attacker", maxHitpoints: 30, initiative: 60, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(
                new UnitAttackDefinitionId("attacker"),
                60,
                5,
                accuracy: 100,
                reach: new UnitAttackReach(
                    false,
                    UnitAttackRange.Any,
                    new UnitAttackArea.Block(true),
                    4,
                    null,
                    null))
        };
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 10, initiative: 40, damage: 5);

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 30);
        BattleUnit frontBottom = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit frontCenter = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit frontTop = TestHelpers.SimpleBattleUnit(new BattleUnitId(3), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(defenderDefinition)
            .WithAttacker(attacker, GridPosition.FrontBottom)
            .WithDefender(frontBottom, GridPosition.FrontBottom)
            .WithDefender(frontCenter, GridPosition.FrontCenter)
            .WithDefender(frontTop, GridPosition.FrontTop)
            .Build();

        BattleGetAttackInfoCommand.Result result = engine.CheckCommand(new BattleGetAttackInfoCommand(attacker.Id), []);

        Assert.That(result, Is.EqualTo(new BattleGetAttackInfoCommand.Result(
        [
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(attacker.Id), [], BattleCommandError.TargetIncorrect),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(frontBottom.Id), [new BattleAttackUnitTarget(frontBottom.Id), new BattleAttackUnitTarget(frontCenter.Id)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(frontCenter.Id), [new BattleAttackUnitTarget(frontCenter.Id), new BattleAttackUnitTarget(frontBottom.Id)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(frontTop.Id), [new BattleAttackUnitTarget(frontTop.Id), new BattleAttackUnitTarget(frontCenter.Id)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontTop), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackTop), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontTop), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackTop), [], BattleCommandError.AttackRequiresUnitTarget)
        ])));
    }

    [Test]
    public void NearNeighborTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("attacker", maxHitpoints: 30, initiative: 60, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(
                new UnitAttackDefinitionId("attacker"),
                60,
                5,
                accuracy: 100,
                reach: new UnitAttackReach(
                    false,
                    UnitAttackRange.Any,
                    new UnitAttackArea.NearNeighbor(),
                    2,
                    null,
                    null))
        };
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 10, initiative: 40, damage: 5);

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 30);
        BattleUnit frontBottom = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit frontCenter = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit frontTop = TestHelpers.SimpleBattleUnit(new BattleUnitId(3), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(defenderDefinition)
            .WithAttacker(attacker, GridPosition.FrontCenter)
            .WithDefender(frontBottom, GridPosition.FrontBottom)
            .WithDefender(frontCenter, GridPosition.FrontCenter)
            .WithDefender(frontTop, GridPosition.FrontTop)
            .Build();

        BattleGetAttackInfoCommand.Result result = engine.CheckCommand(new BattleGetAttackInfoCommand(attacker.Id), []);

        Assert.That(result, Is.EqualTo(new BattleGetAttackInfoCommand.Result(
        [
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(attacker.Id), [], BattleCommandError.TargetIncorrect),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(frontBottom.Id), [new BattleAttackUnitTarget(frontBottom.Id), new BattleAttackUnitTarget(frontCenter.Id)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(frontCenter.Id), [new BattleAttackUnitTarget(frontCenter.Id), new BattleAttackUnitTarget(frontBottom.Id)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(frontTop.Id), [new BattleAttackUnitTarget(frontTop.Id), new BattleAttackUnitTarget(frontCenter.Id)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontTop), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackTop), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontTop), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackTop), [], BattleCommandError.AttackRequiresUnitTarget)
        ])));
    }

    [Test]
    public void NearFlankTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("attacker", maxHitpoints: 30, initiative: 60, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(
                new UnitAttackDefinitionId("attacker"),
                60,
                5,
                accuracy: 100,
                reach: new UnitAttackReach(
                    false,
                    UnitAttackRange.NearFlank,
                    UnitAttackArea.Target,
                    1,
                    null,
                    null))
        };
        UnitDefinition allyDefinition = TestHelpers.SimpleUnitDefinition("ally", maxHitpoints: 30, initiative: 20, damage: 5);
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 10, initiative: 40, damage: 5);

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 30);
        BattleUnit ally = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, allyDefinition.Id, BattleSide.Attacker, hitpoints: 30);
        BattleUnit frontBottom = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit frontTop = TestHelpers.SimpleBattleUnit(new BattleUnitId(3), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit backCenter = TestHelpers.SimpleBattleUnit(new BattleUnitId(4), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit backTop = TestHelpers.SimpleBattleUnit(new BattleUnitId(5), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(allyDefinition)
            .WithDefinition(defenderDefinition)
            .WithAttacker(attacker, GridPosition.BackBottom)
            .WithAttacker(ally, GridPosition.FrontBottom)
            .WithDefender(frontBottom, GridPosition.FrontBottom)
            .WithDefender(frontTop, GridPosition.FrontTop)
            .WithDefender(backCenter, GridPosition.BackCenter)
            .WithDefender(backTop, GridPosition.BackTop)
            .Build();

        BattleGetAttackInfoCommand.Result result = engine.CheckCommand(new BattleGetAttackInfoCommand(attacker.Id), []);

        Assert.That(result, Is.EqualTo(new BattleGetAttackInfoCommand.Result(
        [
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(ally.Id), [], BattleCommandError.TargetIncorrect),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(attacker.Id), [], BattleCommandError.TargetIncorrect),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(frontBottom.Id), [new BattleAttackUnitTarget(frontBottom.Id)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(frontTop.Id), [], BattleCommandError.TargetNotReachable),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(backCenter.Id), [new BattleAttackUnitTarget(backCenter.Id)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(backTop.Id), [], BattleCommandError.TargetNotReachable),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontTop), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackTop), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontTop), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackTop), [], BattleCommandError.AttackRequiresUnitTarget)
        ])));
    }

    [Test]
    public void NearestLineOrAnyTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("attacker", maxHitpoints: 30, initiative: 60, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(
                new UnitAttackDefinitionId("attacker"),
                60,
                5,
                accuracy: 100,
                reach: new UnitAttackReach(
                    false,
                    UnitAttackRange.NearestLineOrAny,
                    UnitAttackArea.Target,
                    1,
                    null,
                    null))
        };
        UnitDefinition allyDefinition = TestHelpers.SimpleUnitDefinition("ally", maxHitpoints: 30, initiative: 20, damage: 5);
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 10, initiative: 40, damage: 5);

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 30);
        BattleUnit ally = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, allyDefinition.Id, BattleSide.Attacker, hitpoints: 30);
        BattleUnit frontTop = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit backTop = TestHelpers.SimpleBattleUnit(new BattleUnitId(3), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(allyDefinition)
            .WithDefinition(defenderDefinition)
            .WithAttacker(attacker, GridPosition.BackBottom)
            .WithAttacker(ally, GridPosition.FrontBottom)
            .WithDefender(frontTop, GridPosition.FrontTop)
            .WithDefender(backTop, GridPosition.BackTop)
            .Build();

        BattleGetAttackInfoCommand.Result result = engine.CheckCommand(new BattleGetAttackInfoCommand(attacker.Id), []);

        Assert.That(result, Is.EqualTo(new BattleGetAttackInfoCommand.Result(
        [
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(ally.Id), [], BattleCommandError.TargetIncorrect),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(attacker.Id), [], BattleCommandError.TargetIncorrect),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(frontTop.Id), [new BattleAttackUnitTarget(frontTop.Id)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(backTop.Id), [], BattleCommandError.TargetNotReachable),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontTop), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackTop), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontTop), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackTop), [], BattleCommandError.AttackRequiresUnitTarget)
        ])));
    }

    [Test]
    public void NearestLineOrAnyFrontLineTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("attacker", maxHitpoints: 30, initiative: 60, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(
                new UnitAttackDefinitionId("attacker"),
                60,
                5,
                accuracy: 100,
                reach: new UnitAttackReach(
                    false,
                    UnitAttackRange.NearestLineOrAny,
                    UnitAttackArea.Target,
                    1,
                    null,
                    null))
        };
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 10, initiative: 40, damage: 5);

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 30);
        BattleUnit frontTop = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit backTop = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(defenderDefinition)
            .WithAttacker(attacker, GridPosition.FrontBottom)
            .WithDefender(frontTop, GridPosition.FrontTop)
            .WithDefender(backTop, GridPosition.BackTop)
            .Build();

        BattleGetAttackInfoCommand.Result result = engine.CheckCommand(new BattleGetAttackInfoCommand(attacker.Id), []);

        Assert.That(result, Is.EqualTo(new BattleGetAttackInfoCommand.Result(
        [
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(attacker.Id), [], BattleCommandError.TargetIncorrect),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(frontTop.Id), [new BattleAttackUnitTarget(frontTop.Id)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(backTop.Id), [new BattleAttackUnitTarget(backTop.Id)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontTop), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackTop), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontTop), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackTop), [], BattleCommandError.AttackRequiresUnitTarget)
        ])));
    }

    [Test]
    public void AdjacentAndUncoveredTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("attacker", maxHitpoints: 30, initiative: 60, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(
                new UnitAttackDefinitionId("attacker"),
                60,
                5,
                accuracy: 100,
                reach: new UnitAttackReach(
                    false,
                    UnitAttackRange.AdjacentAndUncovered,
                    UnitAttackArea.Target,
                    1,
                    null,
                    null))
        };
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 10, initiative: 40, damage: 5);

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 30);
        BattleUnit frontBottom = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit backBottom = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit backCenter = TestHelpers.SimpleBattleUnit(new BattleUnitId(3), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(defenderDefinition)
            .WithAttacker(attacker, GridPosition.FrontTop)
            .WithDefender(frontBottom, GridPosition.FrontBottom)
            .WithDefender(backBottom, GridPosition.BackBottom)
            .WithDefender(backCenter, GridPosition.BackCenter)
            .Build();

        BattleGetAttackInfoCommand.Result result = engine.CheckCommand(new BattleGetAttackInfoCommand(attacker.Id), []);

        Assert.That(result, Is.EqualTo(new BattleGetAttackInfoCommand.Result(
        [
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(attacker.Id), [], BattleCommandError.TargetIncorrect),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(frontBottom.Id), [new BattleAttackUnitTarget(frontBottom.Id)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(backBottom.Id), [], BattleCommandError.TargetNotReachable),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(backCenter.Id), [new BattleAttackUnitTarget(backCenter.Id)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontTop), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackTop), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontTop), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackTop), [], BattleCommandError.AttackRequiresUnitTarget)
        ])));
    }

    [Test]
    public void AdjacentPastSlowerLineTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("attacker", maxHitpoints: 30, initiative: 60, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(
                new UnitAttackDefinitionId("attacker"),
                60,
                5,
                accuracy: 100,
                reach: new UnitAttackReach(
                    false,
                    UnitAttackRange.AdjacentPastSlowerLine,
                    UnitAttackArea.Target,
                    1,
                    null,
                    null))
        };
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 10, initiative: 40, damage: 5);

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 30);
        BattleUnit frontBottom = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit backBottom = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit backCenter = TestHelpers.SimpleBattleUnit(new BattleUnitId(3), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit backTop = TestHelpers.SimpleBattleUnit(new BattleUnitId(4), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(defenderDefinition)
            .WithAttacker(attacker, GridPosition.FrontBottom)
            .WithDefender(frontBottom, GridPosition.FrontBottom)
            .WithDefender(backBottom, GridPosition.BackBottom)
            .WithDefender(backCenter, GridPosition.BackCenter)
            .WithDefender(backTop, GridPosition.BackTop)
            .Build();

        BattleGetAttackInfoCommand.Result result = engine.CheckCommand(new BattleGetAttackInfoCommand(attacker.Id), []);

        Assert.That(result, Is.EqualTo(new BattleGetAttackInfoCommand.Result(
        [
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(attacker.Id), [], BattleCommandError.TargetIncorrect),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(frontBottom.Id), [new BattleAttackUnitTarget(frontBottom.Id)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(backBottom.Id), [new BattleAttackUnitTarget(backBottom.Id)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(backCenter.Id), [new BattleAttackUnitTarget(backCenter.Id)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(backTop.Id), [], BattleCommandError.TargetNotReachable),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontTop), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackTop), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontTop), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackTop), [], BattleCommandError.AttackRequiresUnitTarget)
        ])));
    }

    [Test]
    public void AdjacentPastSlowerLineEqualInitiativeTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("attacker", maxHitpoints: 30, initiative: 60, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(
                new UnitAttackDefinitionId("attacker"),
                60,
                5,
                accuracy: 100,
                reach: new UnitAttackReach(
                    false,
                    UnitAttackRange.AdjacentPastSlowerLine,
                    UnitAttackArea.Target,
                    1,
                    null,
                    null))
        };
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 10, initiative: 60, damage: 5);

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 30);
        BattleUnit frontBottom = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit backBottom = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit backCenter = TestHelpers.SimpleBattleUnit(new BattleUnitId(3), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit backTop = TestHelpers.SimpleBattleUnit(new BattleUnitId(4), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(defenderDefinition)
            .WithAttacker(attacker, GridPosition.FrontBottom)
            .WithDefender(frontBottom, GridPosition.FrontBottom)
            .WithDefender(backBottom, GridPosition.BackBottom)
            .WithDefender(backCenter, GridPosition.BackCenter)
            .WithDefender(backTop, GridPosition.BackTop)
            .Build();

        BattleGetAttackInfoCommand.Result result = engine.CheckCommand(new BattleGetAttackInfoCommand(attacker.Id), []);

        Assert.That(result, Is.EqualTo(new BattleGetAttackInfoCommand.Result(
        [
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(attacker.Id), [], BattleCommandError.TargetIncorrect),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(frontBottom.Id), [new BattleAttackUnitTarget(frontBottom.Id)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(backBottom.Id), [], BattleCommandError.TargetNotReachable),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(backCenter.Id), [], BattleCommandError.TargetNotReachable),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(backTop.Id), [], BattleCommandError.TargetNotReachable),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontTop), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackTop), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontTop), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackTop), [], BattleCommandError.AttackRequiresUnitTarget)
        ])));
    }

    [Test]
    public void AdjacentAndBehindTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("attacker", maxHitpoints: 30, initiative: 60, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(
                new UnitAttackDefinitionId("attacker"),
                60,
                5,
                accuracy: 100,
                reach: new UnitAttackReach(
                    false,
                    UnitAttackRange.AdjacentAndBehind,
                    UnitAttackArea.Target,
                    1,
                    null,
                    null))
        };
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 10, initiative: 40, damage: 5);

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 30);
        BattleUnit frontBottom = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit frontTop = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit backBottom = TestHelpers.SimpleBattleUnit(new BattleUnitId(3), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit backTop = TestHelpers.SimpleBattleUnit(new BattleUnitId(4), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(defenderDefinition)
            .WithAttacker(attacker, GridPosition.FrontBottom)
            .WithDefender(frontBottom, GridPosition.FrontBottom)
            .WithDefender(frontTop, GridPosition.FrontTop)
            .WithDefender(backBottom, GridPosition.BackBottom)
            .WithDefender(backTop, GridPosition.BackTop)
            .Build();

        BattleGetAttackInfoCommand.Result result = engine.CheckCommand(new BattleGetAttackInfoCommand(attacker.Id), []);

        Assert.That(result, Is.EqualTo(new BattleGetAttackInfoCommand.Result(
        [
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(attacker.Id), [], BattleCommandError.TargetIncorrect),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(frontBottom.Id), [new BattleAttackUnitTarget(frontBottom.Id)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(frontTop.Id), [], BattleCommandError.TargetNotReachable),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(backBottom.Id), [new BattleAttackUnitTarget(backBottom.Id)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(backTop.Id), [], BattleCommandError.TargetNotReachable),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontTop), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackTop), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontTop), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackTop), [], BattleCommandError.AttackRequiresUnitTarget)
        ])));
    }

    [Test]
    public void NoneTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("attacker", maxHitpoints: 30, initiative: 60, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(
                new UnitAttackDefinitionId("attacker"),
                60,
                5,
                accuracy: 100,
                reach: new UnitAttackReach(
                    false,
                    UnitAttackRange.None,
                    UnitAttackArea.Target,
                    1,
                    null,
                    null))
        };
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 10, initiative: 40, damage: 5);

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 30);
        BattleUnit frontBottom = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(defenderDefinition)
            .WithAttacker(attacker, GridPosition.FrontBottom)
            .WithDefender(frontBottom, GridPosition.FrontBottom)
            .Build();

        BattleGetAttackInfoCommand.Result result = engine.CheckCommand(new BattleGetAttackInfoCommand(attacker.Id), []);

        Assert.That(result, Is.EqualTo(new BattleGetAttackInfoCommand.Result(
        [
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(attacker.Id), [], BattleCommandError.TargetIncorrect),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(frontBottom.Id), [], BattleCommandError.TargetNotReachable),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontTop), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackTop), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontTop), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackTop), [], BattleCommandError.AttackRequiresUnitTarget)
        ])));
    }

    [Test]
    public void AllAdjacentTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("attacker", maxHitpoints: 30, initiative: 60, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(
                new UnitAttackDefinitionId("attacker"),
                60,
                5,
                accuracy: 100,
                reach: new UnitAttackReach(
                    false,
                    UnitAttackRange.Adjacent,
                    new UnitAttackArea.All(),
                    6,
                    null,
                    null))
        };
        UnitDefinition allyDefinition = TestHelpers.SimpleUnitDefinition("ally", maxHitpoints: 30, initiative: 20, damage: 5);
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 10, initiative: 40, damage: 5);

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 30);
        BattleUnit ally = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, allyDefinition.Id, BattleSide.Attacker, hitpoints: 30);
        BattleUnit frontBottom = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit backBottom = TestHelpers.SimpleBattleUnit(new BattleUnitId(3), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(allyDefinition)
            .WithDefinition(defenderDefinition)
            .WithAttacker(attacker, GridPosition.BackBottom)
            .WithAttacker(ally, GridPosition.FrontBottom)
            .WithDefender(frontBottom, GridPosition.FrontBottom)
            .WithDefender(backBottom, GridPosition.BackBottom)
            .Build();

        BattleGetAttackInfoCommand.Result result = engine.CheckCommand(new BattleGetAttackInfoCommand(attacker.Id), []);

        Assert.That(result, Is.EqualTo(new BattleGetAttackInfoCommand.Result(
        [
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(ally.Id), [], BattleCommandError.TargetIncorrect),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(attacker.Id), [], BattleCommandError.TargetIncorrect),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(frontBottom.Id), [], BattleCommandError.TargetNotReachable),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(backBottom.Id), [], BattleCommandError.TargetNotReachable),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontBottom), [], BattleCommandError.TargetIncorrect),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontCenter), [], BattleCommandError.TargetIncorrect),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontTop), [], BattleCommandError.TargetIncorrect),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackBottom), [], BattleCommandError.TargetIncorrect),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackCenter), [], BattleCommandError.TargetIncorrect),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackTop), [], BattleCommandError.TargetIncorrect),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontBottom), [], BattleCommandError.TargetNotReachable),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontCenter), [], BattleCommandError.TargetNotReachable),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontTop), [], BattleCommandError.TargetNotReachable),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackBottom), [], BattleCommandError.TargetNotReachable),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackCenter), [], BattleCommandError.TargetNotReachable),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackTop), [], BattleCommandError.TargetNotReachable)
        ])));
    }

    [Test]
    public void NearPierceTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("attacker", maxHitpoints: 30, initiative: 60, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(
                new UnitAttackDefinitionId("attacker"),
                60,
                5,
                accuracy: 100,
                reach: new UnitAttackReach(
                    false,
                    UnitAttackRange.Any,
                    new UnitAttackArea.NearPierce(),
                    2,
                    null,
                    null))
        };
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 10, initiative: 40, damage: 5);

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 30);
        BattleUnit frontBottom = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit frontTop = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit backBottom = TestHelpers.SimpleBattleUnit(new BattleUnitId(3), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit backTop = TestHelpers.SimpleBattleUnit(new BattleUnitId(4), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(defenderDefinition)
            .WithAttacker(attacker, GridPosition.FrontBottom)
            .WithDefender(frontBottom, GridPosition.FrontBottom)
            .WithDefender(frontTop, GridPosition.FrontTop)
            .WithDefender(backBottom, GridPosition.BackBottom)
            .WithDefender(backTop, GridPosition.BackTop)
            .Build();

        BattleGetAttackInfoCommand.Result result = engine.CheckCommand(new BattleGetAttackInfoCommand(attacker.Id), []);

        Assert.That(result, Is.EqualTo(new BattleGetAttackInfoCommand.Result(
        [
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(attacker.Id), [], BattleCommandError.TargetIncorrect),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(frontBottom.Id), [new BattleAttackUnitTarget(frontBottom.Id), new BattleAttackUnitTarget(backBottom.Id)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(frontTop.Id), [new BattleAttackUnitTarget(frontTop.Id)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(backBottom.Id), [new BattleAttackUnitTarget(backBottom.Id), new BattleAttackUnitTarget(frontBottom.Id)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(backTop.Id), [new BattleAttackUnitTarget(backTop.Id)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontTop), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackTop), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontTop), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackTop), [], BattleCommandError.AttackRequiresUnitTarget)
        ])));
    }

    [Test]
    public void WhenWoundedTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("attacker", maxHitpoints: 30, initiative: 60, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(
                new UnitAttackDefinitionId("attacker"),
                60,
                5,
                accuracy: 100,
                reach: new UnitAttackReach(
                    false,
                    UnitAttackRange.Adjacent,
                    new UnitAttackArea.WhenWounded(50, new UnitAttackArea.AllReachable()),
                    3,
                    null,
                    null))
        };
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 10, initiative: 40, damage: 5);

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 14);
        BattleUnit frontBottom = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit frontCenter = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit frontTop = TestHelpers.SimpleBattleUnit(new BattleUnitId(3), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(defenderDefinition)
            .WithAttacker(attacker, GridPosition.FrontBottom)
            .WithDefender(frontBottom, GridPosition.FrontBottom)
            .WithDefender(frontCenter, GridPosition.FrontCenter)
            .WithDefender(frontTop, GridPosition.FrontTop)
            .Build();

        BattleGetAttackInfoCommand.Result result = engine.CheckCommand(new BattleGetAttackInfoCommand(attacker.Id), []);

        Assert.That(result, Is.EqualTo(new BattleGetAttackInfoCommand.Result(
        [
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(attacker.Id), [], BattleCommandError.TargetIncorrect),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(frontBottom.Id), [new BattleAttackUnitTarget(frontBottom.Id), new BattleAttackUnitTarget(frontCenter.Id)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(frontCenter.Id), [new BattleAttackUnitTarget(frontCenter.Id), new BattleAttackUnitTarget(frontBottom.Id)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(frontTop.Id), [], BattleCommandError.TargetNotReachable),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontTop), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackTop), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontTop), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackTop), [], BattleCommandError.AttackRequiresUnitTarget)
        ])));
    }

    [Test]
    public void WhenWoundedHalfHitpointsTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("attacker", maxHitpoints: 30, initiative: 60, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(
                new UnitAttackDefinitionId("attacker"),
                60,
                5,
                accuracy: 100,
                reach: new UnitAttackReach(
                    false,
                    UnitAttackRange.Adjacent,
                    new UnitAttackArea.WhenWounded(50, new UnitAttackArea.AllReachable()),
                    3,
                    null,
                    null))
        };
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 10, initiative: 40, damage: 5);

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 15);
        BattleUnit frontBottom = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit frontCenter = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit frontTop = TestHelpers.SimpleBattleUnit(new BattleUnitId(3), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(defenderDefinition)
            .WithAttacker(attacker, GridPosition.FrontBottom)
            .WithDefender(frontBottom, GridPosition.FrontBottom)
            .WithDefender(frontCenter, GridPosition.FrontCenter)
            .WithDefender(frontTop, GridPosition.FrontTop)
            .Build();

        BattleGetAttackInfoCommand.Result result = engine.CheckCommand(new BattleGetAttackInfoCommand(attacker.Id), []);

        Assert.That(result, Is.EqualTo(new BattleGetAttackInfoCommand.Result(
        [
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(attacker.Id), [], BattleCommandError.TargetIncorrect),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(frontBottom.Id), [new BattleAttackUnitTarget(frontBottom.Id)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(frontCenter.Id), [new BattleAttackUnitTarget(frontCenter.Id)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(frontTop.Id), [], BattleCommandError.TargetNotReachable),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontTop), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackTop), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontTop), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackTop), [], BattleCommandError.AttackRequiresUnitTarget)
        ])));
    }

    [Test]
    public void PatternBothLinesTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("attacker", maxHitpoints: 30, initiative: 60, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(
                new UnitAttackDefinitionId("attacker"),
                60,
                5,
                accuracy: 100,
                reach: new UnitAttackReach(
                    false,
                    UnitAttackRange.Any,
                    new UnitAttackArea.Pattern([new UnitAttackAreaOffset(0, 1)], true),
                    2,
                    null,
                    null))
        };
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 10, initiative: 40, damage: 5);
        UnitDefinition giantDefinition = TestHelpers.SimpleUnitDefinition("giant", maxHitpoints: 300, initiative: 30, damage: 40) with
        {
            IsLarge = true
        };

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 30);
        BattleUnit giant = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, giantDefinition.Id, BattleSide.Defender, hitpoints: 300);
        BattleUnit backCenter = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(defenderDefinition)
            .WithDefinition(giantDefinition)
            .WithAttacker(attacker, GridPosition.FrontBottom)
            .WithDefender(giant, GridPosition.FrontBottom)
            .WithDefender(backCenter, GridPosition.BackCenter)
            .Build();

        BattleGetAttackInfoCommand.Result result = engine.CheckCommand(new BattleGetAttackInfoCommand(attacker.Id), []);

        Assert.That(result, Is.EqualTo(new BattleGetAttackInfoCommand.Result(
        [
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(attacker.Id), [], BattleCommandError.TargetIncorrect),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(giant.Id), [new BattleAttackUnitTarget(giant.Id), new BattleAttackUnitTarget(backCenter.Id)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(backCenter.Id), [new BattleAttackUnitTarget(backCenter.Id)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontTop), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackTop), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontTop), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackTop), [], BattleCommandError.AttackRequiresUnitTarget)
        ])));
    }

    [Test]
    public void AnyExceptAttackerRandomPickTest()
    {
        UnitDefinition clericDefinition = TestHelpers.SimpleUnitDefinition("cleric", maxHitpoints: 30, initiative: 60, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(
                new UnitAttackDefinitionId("cleric"),
                60,
                5,
                accuracy: 100,
                reach: new UnitAttackReach(
                    false,
                    UnitAttackRange.Any,
                    new UnitAttackArea.RandomPick(UnitAttackPickType.AnyExceptAttacker, 1, null, false, 1),
                    2,
                    null,
                    null)) with
            {
                Type = UnitAttackType.Heal,
                Heal = 30
            }
        };
        UnitDefinition allyDefinition = TestHelpers.SimpleUnitDefinition("ally", maxHitpoints: 30, initiative: 20, damage: 5);
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 10, initiative: 40, damage: 5);

        BattleUnit cleric = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, clericDefinition.Id, BattleSide.Attacker, hitpoints: 30);
        BattleUnit allyBottom = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, allyDefinition.Id, BattleSide.Attacker, hitpoints: 20);
        BattleUnit allyBack = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, allyDefinition.Id, BattleSide.Attacker, hitpoints: 20);
        BattleUnit defender = TestHelpers.SimpleBattleUnit(new BattleUnitId(3), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(clericDefinition)
            .WithDefinition(allyDefinition)
            .WithDefinition(defenderDefinition)
            .WithAttacker(cleric, GridPosition.FrontCenter)
            .WithAttacker(allyBottom, GridPosition.FrontBottom)
            .WithAttacker(allyBack, GridPosition.BackTop)
            .WithDefender(defender, GridPosition.FrontBottom)
            .Build();

        BattleGetAttackInfoCommand.Result result = engine.CheckCommand(new BattleGetAttackInfoCommand(cleric.Id), []);

        Assert.That(result, Is.EqualTo(new BattleGetAttackInfoCommand.Result(
        [
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(allyBottom.Id), [new BattleAttackUnitTarget(allyBottom.Id)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(cleric.Id), [new BattleAttackUnitTarget(allyBottom.Id)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(allyBack.Id), [new BattleAttackUnitTarget(allyBack.Id)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(defender.Id), [], BattleCommandError.TargetIncorrect),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontTop), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackTop), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontTop), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackTop), [], BattleCommandError.AttackRequiresUnitTarget)
        ])));
    }

    [Test]
    public void SummonPatternTest()
    {
        UnitDefinition impDefinition = TestHelpers.SimpleUnitDefinition("imp", maxHitpoints: 20, initiative: 35, damage: 8);
        UnitDefinition summonerDefinition = TestHelpers.SimpleUnitDefinition("summoner", maxHitpoints: 30, initiative: 60, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(
                new UnitAttackDefinitionId("summoner"),
                60,
                5,
                accuracy: 100,
                reach: new UnitAttackReach(
                    false,
                    UnitAttackRange.Any,
                    new UnitAttackArea.Pattern([new UnitAttackAreaOffset(0, -2), new UnitAttackAreaOffset(0, -1), new UnitAttackAreaOffset(0, 1), new UnitAttackAreaOffset(0, 2)], false),
                    3,
                    null,
                    null)) with
            {
                Type = UnitAttackType.Summon,
                SummonUnitIds = [impDefinition.Id]
            }
        };
        UnitDefinition allyDefinition = TestHelpers.SimpleUnitDefinition("ally", maxHitpoints: 30, initiative: 20, damage: 5);
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 10, initiative: 40, damage: 5);

        BattleUnit summoner = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, summonerDefinition.Id, BattleSide.Attacker, hitpoints: 30);
        BattleUnit ally = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, allyDefinition.Id, BattleSide.Attacker, hitpoints: 30);
        BattleUnit defender = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(summonerDefinition)
            .WithDefinition(impDefinition)
            .WithDefinition(allyDefinition)
            .WithDefinition(defenderDefinition)
            .WithAttacker(summoner, GridPosition.FrontBottom)
            .WithAttacker(ally, GridPosition.BackCenter)
            .WithDefender(defender, GridPosition.FrontBottom)
            .Build();

        BattleGetAttackInfoCommand.Result result = engine.CheckCommand(new BattleGetAttackInfoCommand(summoner.Id), []);

        Assert.That(result, Is.EqualTo(new BattleGetAttackInfoCommand.Result(
        [
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(summoner.Id), [], BattleCommandError.SummonTargetOccupied),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(ally.Id), [], BattleCommandError.SummonTargetOccupied),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(defender.Id), [], BattleCommandError.SummonTargetInvalid),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontBottom), [], BattleCommandError.SummonTargetOccupied),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontCenter), [new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontCenter), new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontTop)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontTop), [new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontTop), new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontCenter)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackBottom), [new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackBottom), new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackTop)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackCenter), [], BattleCommandError.SummonTargetOccupied),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackTop), [new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackTop), new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackBottom)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontBottom), [], BattleCommandError.SummonTargetInvalid),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontCenter), [], BattleCommandError.SummonTargetInvalid),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontTop), [], BattleCommandError.SummonTargetInvalid),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackBottom), [], BattleCommandError.SummonTargetInvalid),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackCenter), [], BattleCommandError.SummonTargetInvalid),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackTop), [], BattleCommandError.SummonTargetInvalid)
        ])));
    }

    [Test]
    public void SummonNearNeighborTest()
    {
        UnitDefinition impDefinition = TestHelpers.SimpleUnitDefinition("imp", maxHitpoints: 20, initiative: 35, damage: 8);
        UnitDefinition summonerDefinition = TestHelpers.SimpleUnitDefinition("summoner", maxHitpoints: 30, initiative: 60, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(
                new UnitAttackDefinitionId("summoner"),
                60,
                5,
                accuracy: 100,
                reach: new UnitAttackReach(
                    false,
                    UnitAttackRange.Any,
                    new UnitAttackArea.NearNeighbor(),
                    2,
                    null,
                    null)) with
            {
                Type = UnitAttackType.Summon,
                SummonUnitIds = [impDefinition.Id]
            }
        };
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 10, initiative: 40, damage: 5);

        BattleUnit summoner = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, summonerDefinition.Id, BattleSide.Attacker, hitpoints: 30);
        BattleUnit defender = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(summonerDefinition)
            .WithDefinition(impDefinition)
            .WithDefinition(defenderDefinition)
            .WithAttacker(summoner, GridPosition.FrontBottom)
            .WithDefender(defender, GridPosition.FrontBottom)
            .Build();

        BattleGetAttackInfoCommand.Result result = engine.CheckCommand(new BattleGetAttackInfoCommand(summoner.Id), []);

        Assert.That(result, Is.EqualTo(new BattleGetAttackInfoCommand.Result(
        [
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(summoner.Id), [], BattleCommandError.SummonTargetOccupied),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(defender.Id), [], BattleCommandError.SummonTargetInvalid),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontBottom), [], BattleCommandError.SummonTargetOccupied),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontCenter), [new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontCenter)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontTop), [new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontTop), new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontCenter)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackBottom), [new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackBottom), new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackCenter)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackCenter), [new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackCenter), new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackBottom)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackTop), [new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackTop), new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackCenter)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontBottom), [], BattleCommandError.SummonTargetInvalid),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontCenter), [], BattleCommandError.SummonTargetInvalid),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontTop), [], BattleCommandError.SummonTargetInvalid),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackBottom), [], BattleCommandError.SummonTargetInvalid),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackCenter), [], BattleCommandError.SummonTargetInvalid),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackTop), [], BattleCommandError.SummonTargetInvalid)
        ])));
    }

    [Test]
    public void SummonBlockTest()
    {
        UnitDefinition impDefinition = TestHelpers.SimpleUnitDefinition("imp", maxHitpoints: 20, initiative: 35, damage: 8);
        UnitDefinition summonerDefinition = TestHelpers.SimpleUnitDefinition("summoner", maxHitpoints: 30, initiative: 60, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(
                new UnitAttackDefinitionId("summoner"),
                60,
                5,
                accuracy: 100,
                reach: new UnitAttackReach(
                    false,
                    UnitAttackRange.Any,
                    new UnitAttackArea.Block(false),
                    4,
                    null,
                    null)) with
            {
                Type = UnitAttackType.Summon,
                SummonUnitIds = [impDefinition.Id]
            }
        };
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 10, initiative: 40, damage: 5);

        BattleUnit summoner = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, summonerDefinition.Id, BattleSide.Attacker, hitpoints: 30);
        BattleUnit defender = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(summonerDefinition)
            .WithDefinition(impDefinition)
            .WithDefinition(defenderDefinition)
            .WithAttacker(summoner, GridPosition.FrontBottom)
            .WithDefender(defender, GridPosition.FrontBottom)
            .Build();

        BattleGetAttackInfoCommand.Result result = engine.CheckCommand(new BattleGetAttackInfoCommand(summoner.Id), []);

        Assert.That(result, Is.EqualTo(new BattleGetAttackInfoCommand.Result(
        [
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(summoner.Id), [], BattleCommandError.SummonTargetOccupied),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(defender.Id), [], BattleCommandError.SummonTargetInvalid),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontBottom), [], BattleCommandError.SummonTargetOccupied),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontCenter), [new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontCenter), new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackCenter), new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontTop), new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackTop)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontTop), [new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontTop), new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackTop), new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontCenter), new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackCenter)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackBottom), [new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackBottom), new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontCenter), new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackCenter)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackCenter), [new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackCenter), new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontCenter), new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontTop), new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackTop)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackTop), [new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackTop), new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontTop), new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontCenter), new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackCenter)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontBottom), [], BattleCommandError.SummonTargetInvalid),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontCenter), [], BattleCommandError.SummonTargetInvalid),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontTop), [], BattleCommandError.SummonTargetInvalid),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackBottom), [], BattleCommandError.SummonTargetInvalid),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackCenter), [], BattleCommandError.SummonTargetInvalid),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackTop), [], BattleCommandError.SummonTargetInvalid)
        ])));
    }

    [Test]
    public void AnyExceptAttackerRandomPickDistanceTest()
    {
        UnitDefinition clericDefinition = TestHelpers.SimpleUnitDefinition("cleric", maxHitpoints: 30, initiative: 60, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(
                new UnitAttackDefinitionId("cleric"),
                60,
                5,
                accuracy: 100,
                reach: new UnitAttackReach(
                    false,
                    UnitAttackRange.Any,
                    new UnitAttackArea.RandomPick(UnitAttackPickType.AnyExceptAttacker, 1, null, false, 1),
                    2,
                    null,
                    null)) with
            {
                Type = UnitAttackType.Heal,
                Heal = 30
            }
        };
        UnitDefinition allyDefinition = TestHelpers.SimpleUnitDefinition("ally", maxHitpoints: 30, initiative: 20, damage: 5);
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 10, initiative: 40, damage: 5);

        BattleUnit cleric = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, clericDefinition.Id, BattleSide.Attacker, hitpoints: 30);
        BattleUnit allyCenter = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, allyDefinition.Id, BattleSide.Attacker, hitpoints: 20);
        BattleUnit allyBack = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, allyDefinition.Id, BattleSide.Attacker, hitpoints: 20);
        BattleUnit defender = TestHelpers.SimpleBattleUnit(new BattleUnitId(3), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(clericDefinition)
            .WithDefinition(allyDefinition)
            .WithDefinition(defenderDefinition)
            .WithAttacker(cleric, GridPosition.FrontBottom)
            .WithAttacker(allyCenter, GridPosition.FrontCenter)
            .WithAttacker(allyBack, GridPosition.BackBottom)
            .WithDefender(defender, GridPosition.FrontBottom)
            .Build();

        BattleGetAttackInfoCommand.Result result = engine.CheckCommand(new BattleGetAttackInfoCommand(cleric.Id), []);

        Assert.That(result, Is.EqualTo(new BattleGetAttackInfoCommand.Result(
        [
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(cleric.Id), [new BattleAttackUnitTarget(allyCenter.Id)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(allyCenter.Id), [new BattleAttackUnitTarget(allyCenter.Id)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(allyBack.Id), [new BattleAttackUnitTarget(allyBack.Id)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(defender.Id), [], BattleCommandError.TargetIncorrect),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontTop), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackTop), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontTop), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackTop), [], BattleCommandError.AttackRequiresUnitTarget)
        ])));
    }

    [Test]
    public void SlowerUnitsTest()
    {
        UnitDefinition wolfDefinition = TestHelpers.SimpleUnitDefinition("wolf", maxHitpoints: 30, initiative: 60, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(
                new UnitAttackDefinitionId("wolf"),
                60,
                5,
                accuracy: 100,
                reach: new UnitAttackReach(false, UnitAttackRange.Any, new UnitAttackArea.SlowerUnits(5, 50), 2, null, null))
        };
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 10, initiative: 40, damage: 5);
        UnitDefinition defenderSlowDefinition = TestHelpers.SimpleUnitDefinition("defender_slow", maxHitpoints: 10, initiative: 10, damage: 5);
        UnitDefinition defenderTopDefinition = TestHelpers.SimpleUnitDefinition("defender_top", maxHitpoints: 10, initiative: 20, damage: 5);

        BattleUnit wolf = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, wolfDefinition.Id, BattleSide.Attacker, hitpoints: 30) with
        {
            Level = 12
        };
        BattleUnit defender = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit defenderSlow = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, defenderSlowDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit defenderTop = TestHelpers.SimpleBattleUnit(new BattleUnitId(3), null, defenderTopDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(wolfDefinition)
            .WithDefinition(new UnitDynamicUpgradeDefinition(wolfDefinition.Id, UpgradeChangeLevel: 20, UnitDynamicUpgrade.Empty, UnitDynamicUpgrade.Empty))
            .WithDefinition(defenderDefinition)
            .WithDefinition(defenderSlowDefinition)
            .WithDefinition(defenderTopDefinition)
            .WithAttacker(wolf, GridPosition.FrontBottom)
            .WithDefender(defender, GridPosition.FrontBottom)
            .WithDefender(defenderSlow, GridPosition.FrontCenter)
            .WithDefender(defenderTop, GridPosition.FrontTop)
            .Build();

        BattleGetAttackInfoCommand.Result result = engine.CheckCommand(new BattleGetAttackInfoCommand(wolf.Id), []);

        Assert.That(result, Is.EqualTo(new BattleGetAttackInfoCommand.Result(
        [
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(wolf.Id), [], BattleCommandError.TargetIncorrect),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(defender.Id), [new BattleAttackUnitTarget(defender.Id), new BattleAttackUnitTarget(defenderSlow.Id)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(defenderSlow.Id), [new BattleAttackUnitTarget(defenderSlow.Id)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(defenderTop.Id), [new BattleAttackUnitTarget(defenderTop.Id), new BattleAttackUnitTarget(defenderSlow.Id)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontTop), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackTop), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontTop), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackTop), [], BattleCommandError.AttackRequiresUnitTarget)
        ])));
    }

    [Test]
    public void NearLineTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("attacker", maxHitpoints: 30, initiative: 60, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(
                new UnitAttackDefinitionId("attacker"),
                60,
                5,
                accuracy: 100,
                reach: new UnitAttackReach(
                    false,
                    UnitAttackRange.Any,
                    new UnitAttackArea.NearLine(),
                    3,
                    null,
                    null))
        };
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 10, initiative: 40, damage: 5);

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 30);
        BattleUnit frontBottom = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit frontCenter = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit frontTop = TestHelpers.SimpleBattleUnit(new BattleUnitId(3), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(defenderDefinition)
            .WithAttacker(attacker, GridPosition.FrontBottom)
            .WithDefender(frontBottom, GridPosition.FrontBottom)
            .WithDefender(frontCenter, GridPosition.FrontCenter)
            .WithDefender(frontTop, GridPosition.FrontTop)
            .Build();

        BattleGetAttackInfoCommand.Result result = engine.CheckCommand(new BattleGetAttackInfoCommand(attacker.Id), []);

        Assert.That(result, Is.EqualTo(new BattleGetAttackInfoCommand.Result(
        [
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(attacker.Id), [], BattleCommandError.TargetIncorrect),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(frontBottom.Id), [new BattleAttackUnitTarget(frontBottom.Id), new BattleAttackUnitTarget(frontCenter.Id)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(frontCenter.Id), [new BattleAttackUnitTarget(frontCenter.Id), new BattleAttackUnitTarget(frontBottom.Id)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(frontTop.Id), [new BattleAttackUnitTarget(frontTop.Id), new BattleAttackUnitTarget(frontBottom.Id), new BattleAttackUnitTarget(frontCenter.Id)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontTop), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackTop), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontTop), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackBottom), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackCenter), [], BattleCommandError.AttackRequiresUnitTarget),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackTop), [], BattleCommandError.AttackRequiresUnitTarget)
        ])));
    }

    [Test]
    public void SummonNearLineTest()
    {
        UnitDefinition impDefinition = TestHelpers.SimpleUnitDefinition("imp", maxHitpoints: 20, initiative: 35, damage: 8);
        UnitDefinition summonerDefinition = TestHelpers.SimpleUnitDefinition("summoner", maxHitpoints: 30, initiative: 60, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(
                new UnitAttackDefinitionId("summoner"),
                60,
                5,
                accuracy: 100,
                reach: new UnitAttackReach(
                    false,
                    UnitAttackRange.Any,
                    new UnitAttackArea.NearLine(),
                    3,
                    null,
                    null)) with
            {
                Type = UnitAttackType.Summon,
                SummonUnitIds = [impDefinition.Id]
            }
        };
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 10, initiative: 40, damage: 5);

        BattleUnit summoner = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, summonerDefinition.Id, BattleSide.Attacker, hitpoints: 30);
        BattleUnit defender = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(summonerDefinition)
            .WithDefinition(impDefinition)
            .WithDefinition(defenderDefinition)
            .WithAttacker(summoner, GridPosition.FrontBottom)
            .WithDefender(defender, GridPosition.FrontBottom)
            .Build();

        BattleGetAttackInfoCommand.Result result = engine.CheckCommand(new BattleGetAttackInfoCommand(summoner.Id), []);

        Assert.That(result, Is.EqualTo(new BattleGetAttackInfoCommand.Result(
        [
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(summoner.Id), [], BattleCommandError.SummonTargetOccupied),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackUnitTarget(defender.Id), [], BattleCommandError.SummonTargetInvalid),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontBottom), [], BattleCommandError.SummonTargetOccupied),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontCenter), [new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontCenter)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontTop), [new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontTop), new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontCenter)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackBottom), [new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackBottom), new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackCenter)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackCenter), [new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackCenter), new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackBottom)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackTop), [new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackTop), new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackBottom), new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.BackCenter)], null),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontBottom), [], BattleCommandError.SummonTargetInvalid),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontCenter), [], BattleCommandError.SummonTargetInvalid),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.FrontTop), [], BattleCommandError.SummonTargetInvalid),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackBottom), [], BattleCommandError.SummonTargetInvalid),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackCenter), [], BattleCommandError.SummonTargetInvalid),
            new BattleGetAttackInfoCommand.AttackInfo(new BattleAttackTileTarget(BattleSide.Defender, GridPosition.BackTop), [], BattleCommandError.SummonTargetInvalid)
        ])));
    }
}
