using System.Collections.Immutable;

namespace Gallean.Engine.Tests;

public sealed class BattleEngineAiActionTests
{
    private static BattleUnit Unit(int id, UnitDefinitionId definitionId, BattleSide side, int hitpoints)
    {
        return TestHelpers.SimpleBattleUnit(new BattleUnitId(id), null, definitionId, side, hitpoints: hitpoints);
    }

    private static UnitDefinition SupportDefinition(string id, UnitAttackType type, int heal, UnitDefinitionId? summonUnitId)
    {
        ImmutableArray<UnitDefinitionId> summonUnitIds = [];

        if (summonUnitId is not null)
        {
            summonUnitIds = [summonUnitId.Value];
        }

        return TestHelpers.SimpleUnitDefinition(id, maxHitpoints: 30, initiative: 50, damage: 0) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId(id), initiative: 50, damage: 0, accuracy: 100, reach: UnitAttackReach.Any) with
            {
                Type = type,
                Heal = heal,
                Level = 1,
                SummonUnitIds = summonUnitIds
            }
        };
    }

    private static UnitDefinition ControlDefinition(string id, UnitAttackType type)
    {
        return TestHelpers.SimpleUnitDefinition(id, maxHitpoints: 30, initiative: 60, damage: 0) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId(id), initiative: 60, damage: 0, accuracy: 100, reach: UnitAttackReach.Any) with
            {
                Type = type,
                Source = UnitAttackSource.Mind,
                Level = 1
            }
        };
    }

    private static UnitDefinition TransformDefinition(string id, UnitDefinitionId transformUnitId)
    {
        return TestHelpers.SimpleUnitDefinition(id, maxHitpoints: 30, initiative: 60, damage: 0) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId(id), initiative: 60, damage: 0, accuracy: 100, reach: UnitAttackReach.Any) with
            {
                Type = UnitAttackType.TransformEnemy,
                Source = UnitAttackSource.Mind,
                Level = 1,
                TransformUnitIds = [transformUnitId]
            }
        };
    }

    private static UnitDefinition FireDefinition(string id, int damage)
    {
        return TestHelpers.SimpleUnitDefinition(id, maxHitpoints: 100, initiative: 50, damage: damage) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId(id), initiative: 50, damage: damage, accuracy: 100, reach: UnitAttackReach.Any) with
            {
                Source = UnitAttackSource.Fire
            }
        };
    }

    private static UnitDefinition LeaderDefinition(string id, int damage)
    {
        return TestHelpers.SimpleUnitDefinition(id, maxHitpoints: 100, initiative: 50, damage: damage) with
        {
            Category = UnitCategory.Leader,
            LeaderCategory = UnitLeaderCategory.Fighter,
            Leadership = 1
        };
    }

    private static ItemDefinition PotionDefinition(string id, ItemCategory category, ItemEffect effect)
    {
        return TestHelpers.SimpleItemDefinition(new ItemDefinitionId(id), category) with
        {
            Effect = effect
        };
    }

    private static ItemDefinition AttackItemDefinition(string id, ItemCategory category, UnitAttackDefinition attack)
    {
        return TestHelpers.SimpleItemDefinition(new ItemDefinitionId(id), category) with
        {
            Effect = new AttackItemEffect(attack.Id)
        };
    }

    [Test]
    public void SimpleTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("unit0", maxHitpoints: 20, initiative: 50, damage: 5);
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("unit1", maxHitpoints: 20, initiative: 40, damage: 5);

        BattleUnit attacker = Unit(0, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 20);
        BattleUnit defender = Unit(1, defenderDefinition.Id, BattleSide.Defender, hitpoints: 20);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(defenderDefinition)
            .WithAttacker(attacker, new GridPosition(0, 0))
            .WithDefender(defender, new GridPosition(0, 0))
            .Build();

        engine.CheckCommand(new BattleAiActionCommand(CanUseItems: true), [
            new BattleUnitAttackEvent(attacker.Id, new BattleAttackUnitTarget(defender.Id), [attackerDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(attacker.Id, defender.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, defender.Id, attackerDefinition.Attack.Id, 5, 0),
            new BattleUnitTurnEndingEvent(attacker.Id),
            new BattleUnitTurnEndedEvent(attacker.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(defender.Id, BattleUnitTurnType.Normal))
        ]);
    }

    [Test]
    public void TargetsLowestHitpointsTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("attacker", maxHitpoints: 100, initiative: 50, damage: 5);
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 50, initiative: 40, damage: 1);
        UnitDefinition woundedDefinition = TestHelpers.SimpleUnitDefinition("wounded", maxHitpoints: 10, initiative: 30, damage: 1);

        BattleUnit attacker = Unit(0, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 100);
        BattleUnit defender = Unit(1, defenderDefinition.Id, BattleSide.Defender, hitpoints: 50);
        BattleUnit wounded = Unit(2, woundedDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(defenderDefinition)
            .WithDefinition(woundedDefinition)
            .WithAttacker(attacker, new GridPosition(0, 0))
            .WithDefender(defender, new GridPosition(0, 0))
            .WithDefender(wounded, new GridPosition(0, 1))
            .Build();

        engine.CheckCommand(new BattleAiActionCommand(CanUseItems: true), [
            new BattleUnitAttackEvent(attacker.Id, new BattleAttackUnitTarget(wounded.Id), [attackerDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(attacker.Id, wounded.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, wounded.Id, attackerDefinition.Attack.Id, 5, 0),
            new BattleUnitTurnEndingEvent(attacker.Id),
            new BattleUnitTurnEndedEvent(attacker.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(defender.Id, BattleUnitTurnType.Normal))
        ]);
    }

    [Test]
    public void PrefersNonDefendingTargetTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("attacker", maxHitpoints: 100, initiative: 50, damage: 5);
        UnitDefinition defendingDefinition = TestHelpers.SimpleUnitDefinition("defending", maxHitpoints: 5, initiative: 40, damage: 1);
        UnitDefinition targetDefinition = TestHelpers.SimpleUnitDefinition("target", maxHitpoints: 30, initiative: 30, damage: 1);

        BattleUnit attacker = Unit(0, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 100);
        BattleUnit defending = Unit(1, defendingDefinition.Id, BattleSide.Defender, hitpoints: 5) with { StatusEffects = [new BattleDefendStatusEffect()] };
        BattleUnit target = Unit(2, targetDefinition.Id, BattleSide.Defender, hitpoints: 30);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(defendingDefinition)
            .WithDefinition(targetDefinition)
            .WithAttacker(attacker, new GridPosition(0, 0))
            .WithDefender(defending, new GridPosition(0, 0))
            .WithDefender(target, new GridPosition(0, 1))
            .Build();

        engine.CheckCommand(new BattleAiActionCommand(CanUseItems: true), [
            new BattleUnitAttackEvent(attacker.Id, new BattleAttackUnitTarget(target.Id), [attackerDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(attacker.Id, target.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, target.Id, attackerDefinition.Attack.Id, 5, 0),
            new BattleUnitTurnEndingEvent(attacker.Id),
            new BattleUnitTurnEndedEvent(attacker.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(defending.Id, BattleUnitTurnType.Normal))
        ]);
    }

    [Test]
    public void SkipsUnreachableTargetsTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("attacker", maxHitpoints: 100, initiative: 50, damage: 10) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("attacker"), initiative: 50, damage: 10, accuracy: 100, reach: UnitAttackReach.Adjacent)
        };
        UnitDefinition unreachableDefinition = TestHelpers.SimpleUnitDefinition("unreachable", maxHitpoints: 5, initiative: 40, damage: 1);
        UnitDefinition reachableDefinition = TestHelpers.SimpleUnitDefinition("reachable", maxHitpoints: 30, initiative: 30, damage: 1);

        BattleUnit attacker = Unit(0, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 100);
        BattleUnit unreachable = Unit(1, unreachableDefinition.Id, BattleSide.Defender, hitpoints: 5);
        BattleUnit reachable = Unit(2, reachableDefinition.Id, BattleSide.Defender, hitpoints: 30);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(unreachableDefinition)
            .WithDefinition(reachableDefinition)
            .WithAttacker(attacker, new GridPosition(0, 0))
            .WithDefender(unreachable, new GridPosition(1, 0))
            .WithDefender(reachable, new GridPosition(0, 0))
            .Build();

        engine.CheckCommand(new BattleAiActionCommand(CanUseItems: true), [
            new BattleUnitAttackEvent(attacker.Id, new BattleAttackUnitTarget(reachable.Id), [attackerDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(attacker.Id, reachable.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, reachable.Id, attackerDefinition.Attack.Id, 10, 0),
            new BattleUnitTurnEndingEvent(attacker.Id),
            new BattleUnitTurnEndedEvent(attacker.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(unreachable.Id, BattleUnitTurnType.Normal))
        ]);
    }

    [Test]
    public void DefendsWhenTargetsUnreachableTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("attacker", maxHitpoints: 100, initiative: 50, damage: 10) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("attacker"), initiative: 50, damage: 10, accuracy: 100, reach: UnitAttackReach.Adjacent)
        };
        UnitDefinition blockerDefinition = TestHelpers.SimpleUnitDefinition("blocker", maxHitpoints: 50, initiative: 30, damage: 1);
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 50, initiative: 40, damage: 1);

        BattleUnit attacker = Unit(0, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 100);
        BattleUnit blocker = Unit(1, blockerDefinition.Id, BattleSide.Attacker, hitpoints: 50);
        BattleUnit defender = Unit(2, defenderDefinition.Id, BattleSide.Defender, hitpoints: 50);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(blockerDefinition)
            .WithDefinition(defenderDefinition)
            .WithAttacker(attacker, new GridPosition(1, 0))
            .WithAttacker(blocker, new GridPosition(0, 0))
            .WithDefender(defender, new GridPosition(0, 0))
            .Build();

        engine.CheckCommand(new BattleAiActionCommand(CanUseItems: true), [
            new BattleUnitDefendedEvent(attacker.Id),
            new BattleUnitTurnEndingEvent(attacker.Id),
            new BattleUnitTurnEndedEvent(attacker.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(defender.Id, BattleUnitTurnType.Normal))
        ]);
    }

    [Test]
    public void HealsMostWoundedAllyTest()
    {
        UnitDefinition healerDefinition = SupportDefinition("healer", UnitAttackType.Heal, heal: 10, summonUnitId: null);
        UnitDefinition allyDefinition = TestHelpers.SimpleUnitDefinition("ally", maxHitpoints: 50, initiative: 40, damage: 5);
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 30, initiative: 10, damage: 5);

        BattleUnit healer = Unit(0, healerDefinition.Id, BattleSide.Attacker, hitpoints: 30);
        BattleUnit lightlyWounded = Unit(1, allyDefinition.Id, BattleSide.Attacker, hitpoints: 40);
        BattleUnit heavilyWounded = Unit(2, allyDefinition.Id, BattleSide.Attacker, hitpoints: 20);
        BattleUnit defender = Unit(3, defenderDefinition.Id, BattleSide.Defender, hitpoints: 30);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(healerDefinition)
            .WithDefinition(allyDefinition)
            .WithDefinition(defenderDefinition)
            .WithAttacker(healer, new GridPosition(0, 0))
            .WithAttacker(lightlyWounded, new GridPosition(0, 1))
            .WithAttacker(heavilyWounded, new GridPosition(0, 2))
            .WithDefender(defender, new GridPosition(0, 0))
            .Build();

        engine.CheckCommand(new BattleAiActionCommand(CanUseItems: true), [
            new BattleUnitAttackEvent(healer.Id, new BattleAttackUnitTarget(heavilyWounded.Id), [healerDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(healer.Id, heavilyWounded.Id, healerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(healer.Id, heavilyWounded.Id, healerDefinition.Attack.Id, 0, 0),
            new BattleUnitHealedEvent(heavilyWounded.Id, 30),
            new BattleUnitTurnEndingEvent(healer.Id),
            new BattleUnitTurnEndedEvent(healer.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(lightlyWounded.Id, BattleUnitTurnType.Normal))
        ]);
    }

    [Test]
    public void DefendsWhenNoAllyWoundedTest()
    {
        UnitDefinition healerDefinition = SupportDefinition("healer", UnitAttackType.Heal, heal: 10, summonUnitId: null);
        UnitDefinition allyDefinition = TestHelpers.SimpleUnitDefinition("ally", maxHitpoints: 50, initiative: 40, damage: 5);
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 30, initiative: 10, damage: 0);

        BattleUnit healer = Unit(0, healerDefinition.Id, BattleSide.Attacker, hitpoints: 30);
        BattleUnit ally = Unit(1, allyDefinition.Id, BattleSide.Attacker, hitpoints: 50);
        BattleUnit defender = Unit(2, defenderDefinition.Id, BattleSide.Defender, hitpoints: 30);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(healerDefinition)
            .WithDefinition(allyDefinition)
            .WithDefinition(defenderDefinition)
            .WithAttacker(healer, new GridPosition(0, 0))
            .WithAttacker(ally, new GridPosition(0, 1))
            .WithDefender(defender, new GridPosition(0, 0))
            .Build();

        engine.CheckCommand(new BattleAiActionCommand(CanUseItems: true), [
            new BattleUnitDefendedEvent(healer.Id),
            new BattleUnitTurnEndingEvent(healer.Id),
            new BattleUnitTurnEndedEvent(healer.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(ally.Id, BattleUnitTurnType.Normal))
        ]);
    }

    [Test]
    public void BoostsUnboostedDamageAllyTest()
    {
        UnitDefinition boosterDefinition = SupportDefinition("booster", UnitAttackType.IncreaseDamage, heal: 0, summonUnitId: null);
        UnitDefinition weakDefinition = TestHelpers.SimpleUnitDefinition("weak", maxHitpoints: 30, initiative: 40, damage: 5);
        UnitDefinition strongDefinition = TestHelpers.SimpleUnitDefinition("strong", maxHitpoints: 30, initiative: 30, damage: 15);
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 30, initiative: 10, damage: 5);

        BattleUnit booster = Unit(0, boosterDefinition.Id, BattleSide.Attacker, hitpoints: 30);
        BattleUnit unboosted = Unit(1, weakDefinition.Id, BattleSide.Attacker, hitpoints: 30);
        BattleUnit alreadyBoosted = Unit(2, strongDefinition.Id, BattleSide.Attacker, hitpoints: 30) with { StatusEffects = [new BattleIncreaseDamageStatusEffect(50, false)] };
        BattleUnit defender = Unit(3, defenderDefinition.Id, BattleSide.Defender, hitpoints: 30);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(boosterDefinition)
            .WithDefinition(weakDefinition)
            .WithDefinition(strongDefinition)
            .WithDefinition(defenderDefinition)
            .WithAttacker(booster, new GridPosition(0, 0))
            .WithAttacker(unboosted, new GridPosition(0, 1))
            .WithAttacker(alreadyBoosted, new GridPosition(0, 2))
            .WithDefender(defender, new GridPosition(0, 0))
            .Build();

        engine.CheckCommand(new BattleAiActionCommand(CanUseItems: true), [
            new BattleUnitAttackEvent(booster.Id, new BattleAttackUnitTarget(unboosted.Id), [boosterDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(booster.Id, unboosted.Id, boosterDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(booster.Id, unboosted.Id, boosterDefinition.Attack.Id, 0, 0),
            new BattleUnitEffectAppliedEvent(booster.Id, unboosted.Id, new BattleIncreaseDamageStatusEffect(25, false)),
            new BattleUnitTurnEndingEvent(booster.Id),
            new BattleUnitTurnEndedEvent(booster.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(unboosted.Id, BattleUnitTurnType.Normal))
        ]);
    }

    [Test]
    public void CuresAfflictedAllyTest()
    {
        UnitDefinition curerDefinition = SupportDefinition("curer", UnitAttackType.Cure, heal: 0, summonUnitId: null);
        UnitDefinition allyDefinition = TestHelpers.SimpleUnitDefinition("ally", maxHitpoints: 30, initiative: 40, damage: 5);
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 30, initiative: 10, damage: 5);

        BattleUnit curer = Unit(0, curerDefinition.Id, BattleSide.Attacker, hitpoints: 30);
        BattleUnit healthy = Unit(1, allyDefinition.Id, BattleSide.Attacker, hitpoints: 30) with { StatusEffects = [new BattleIncreaseDamageStatusEffect(50, false)] };
        BattleUnit poisoned = Unit(2, allyDefinition.Id, BattleSide.Attacker, hitpoints: 30) with { StatusEffects = [new BattlePoisonStatusEffect(3, 2)] };
        BattleUnit defender = Unit(3, defenderDefinition.Id, BattleSide.Defender, hitpoints: 30);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(curerDefinition)
            .WithDefinition(allyDefinition)
            .WithDefinition(defenderDefinition)
            .WithAttacker(curer, new GridPosition(0, 0))
            .WithAttacker(healthy, new GridPosition(0, 1))
            .WithAttacker(poisoned, new GridPosition(0, 2))
            .WithDefender(defender, new GridPosition(0, 0))
            .Build();

        engine.CheckCommand(new BattleAiActionCommand(CanUseItems: true), [
            new BattleUnitAttackEvent(curer.Id, new BattleAttackUnitTarget(poisoned.Id), [curerDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(curer.Id, poisoned.Id, curerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(curer.Id, poisoned.Id, curerDefinition.Attack.Id, 0, 0),
            new BattleUnitCuredEvent(poisoned.Id),
            new BattleUnitTurnEndingEvent(curer.Id),
            new BattleUnitTurnEndedEvent(curer.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(healthy.Id, BattleUnitTurnType.Normal))
        ]);
    }

    [Test]
    public void RevivesDeadAllyTest()
    {
        UnitDefinition reviverDefinition = SupportDefinition("reviver", UnitAttackType.Revive, heal: 10, summonUnitId: null);
        UnitDefinition allyDefinition = TestHelpers.SimpleUnitDefinition("ally", maxHitpoints: 30, initiative: 40, damage: 5);
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 30, initiative: 10, damage: 5);

        BattleUnit reviver = Unit(0, reviverDefinition.Id, BattleSide.Attacker, hitpoints: 30);
        BattleUnit living = Unit(1, allyDefinition.Id, BattleSide.Attacker, hitpoints: 30);
        BattleUnit corpse = Unit(2, allyDefinition.Id, BattleSide.Attacker, hitpoints: 0);
        BattleUnit defender = Unit(3, defenderDefinition.Id, BattleSide.Defender, hitpoints: 30);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(reviverDefinition)
            .WithDefinition(allyDefinition)
            .WithDefinition(defenderDefinition)
            .WithAttacker(reviver, new GridPosition(0, 0))
            .WithAttacker(living, new GridPosition(0, 1))
            .WithAttacker(corpse, new GridPosition(0, 2))
            .WithDefender(defender, new GridPosition(0, 0))
            .Build();

        engine.CheckCommand(new BattleAiActionCommand(CanUseItems: true), [
            new BattleUnitAttackEvent(reviver.Id, new BattleAttackUnitTarget(corpse.Id), [reviverDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(reviver.Id, corpse.Id, reviverDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(reviver.Id, corpse.Id, reviverDefinition.Attack.Id, 0, 0),
            new BattleUnitRevivedEvent(corpse.Id, 15),
            new BattleUnitTurnEndingEvent(reviver.Id),
            new BattleUnitTurnEndedEvent(reviver.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(living.Id, BattleUnitTurnType.Normal))
        ]);
    }

    [Test]
    public void SkipsAlreadyRevivedAllyTest()
    {
        UnitDefinition reviverDefinition = SupportDefinition("reviver", UnitAttackType.Revive, heal: 10, summonUnitId: null);
        UnitDefinition allyDefinition = TestHelpers.SimpleUnitDefinition("ally", maxHitpoints: 30, initiative: 40, damage: 5);
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 30, initiative: 10, damage: 5);

        BattleUnit reviver = Unit(0, reviverDefinition.Id, BattleSide.Attacker, hitpoints: 30);
        BattleUnit corpse = Unit(1, allyDefinition.Id, BattleSide.Attacker, hitpoints: 0) with { IsRevived = true };
        BattleUnit defender = Unit(2, defenderDefinition.Id, BattleSide.Defender, hitpoints: 30);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(reviverDefinition)
            .WithDefinition(allyDefinition)
            .WithDefinition(defenderDefinition)
            .WithInfo(new BattleInfo(new BattleSideInfo(IsNeutral: true), new BattleSideInfo(IsNeutral: false)))
            .WithAttacker(reviver, new GridPosition(0, 0))
            .WithAttacker(corpse, new GridPosition(0, 1))
            .WithDefender(defender, new GridPosition(0, 0))
            .Build();

        engine.CheckCommand(new BattleAiActionCommand(CanUseItems: true), [
            new BattleUnitDefendedEvent(reviver.Id),
            new BattleUnitTurnEndingEvent(reviver.Id),
            new BattleUnitTurnEndedEvent(reviver.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(defender.Id, BattleUnitTurnType.Normal))
        ]);
    }

    [Test]
    public void SummonsIntoFreeSlotTest()
    {
        UnitDefinition summonedDefinition = TestHelpers.SimpleUnitDefinition("summoned", maxHitpoints: 20, initiative: 40, damage: 5);
        UnitDefinition summonerDefinition = SupportDefinition("summoner", UnitAttackType.Summon, heal: 0, summonUnitId: summonedDefinition.Id);
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 30, initiative: 10, damage: 5);

        BattleUnit summoner = Unit(0, summonerDefinition.Id, BattleSide.Attacker, hitpoints: 30);
        BattleUnit defender = Unit(1, defenderDefinition.Id, BattleSide.Defender, hitpoints: 30);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(summonerDefinition)
            .WithDefinition(summonedDefinition)
            .WithDefinition(defenderDefinition)
            .WithAttacker(summoner, new GridPosition(0, 0))
            .WithDefender(defender, new GridPosition(0, 0))
            .Build();

        BattleUnitId summonedId = new(2);
        GridPosition summonPosition = new(0, 1);

        engine.CheckCommand(new BattleAiActionCommand(CanUseItems: true), [
            new BattleUnitAttackEvent(summoner.Id, new BattleAttackTileTarget(BattleSide.Attacker, summonPosition), [summonerDefinition.Attack.Id]),
            new BattleUnitSummonedEvent(summonedId, summonedDefinition.Id, BattleSide.Attacker, summonPosition, 20, 1, summoner.Id),
            new BattleUnitTurnEndingEvent(summoner.Id),
            new BattleUnitTurnEndedEvent(summoner.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(defender.Id, BattleUnitTurnType.Normal))
        ]);
    }

    [Test]
    public void TransformsSelfTest()
    {
        UnitDefinition beastDefinition = TestHelpers.SimpleUnitDefinition("beast", maxHitpoints: 50, initiative: 50, damage: 9);
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("attacker", maxHitpoints: 30, initiative: 50, damage: 0) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("attacker"), initiative: 50, damage: 0, accuracy: 100, reach: UnitAttackReach.Any) with
            {
                Type = UnitAttackType.TransformSelf,
                TransformUnitIds = [beastDefinition.Id]
            }
        };
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 20, initiative: 40, damage: 5);

        BattleUnit attacker = Unit(0, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 30);
        BattleUnit defender = Unit(1, defenderDefinition.Id, BattleSide.Defender, hitpoints: 20);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(beastDefinition)
            .WithDefinition(defenderDefinition)
            .WithAttacker(attacker, new GridPosition(0, 0))
            .WithDefender(defender, new GridPosition(0, 0))
            .Build();

        engine.CheckCommand(new BattleAiActionCommand(CanUseItems: true), [
            new BattleUnitAttackEvent(attacker.Id, new BattleAttackUnitTarget(attacker.Id), [attackerDefinition.Attack.Id]),
            new BattleUnitTransformAppliedEvent(attacker.Id, attacker.Id, BattleTransformType.TransformSelf, beastDefinition.Id, 1, 50, 50, null)
        ]);

        engine.CheckCommand(new BattleAiActionCommand(CanUseItems: true), [
            new BattleUnitAttackEvent(attacker.Id, new BattleAttackUnitTarget(defender.Id), [beastDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(attacker.Id, defender.Id, beastDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, defender.Id, beastDefinition.Attack.Id, 9, 0),
            new BattleUnitTurnEndingEvent(attacker.Id),
            new BattleUnitTurnEndedEvent(attacker.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(defender.Id, BattleUnitTurnType.Normal))
        ]);
    }

    [Test]
    public void ParalyzesStrongestEnemyTest()
    {
        UnitDefinition paralyzerDefinition = ControlDefinition("paralyzer", UnitAttackType.Paralyze);
        UnitDefinition weakDefinition = TestHelpers.SimpleUnitDefinition("weak", maxHitpoints: 10, initiative: 40, damage: 1);
        UnitDefinition strongDefinition = TestHelpers.SimpleUnitDefinition("strong", maxHitpoints: 50, initiative: 30, damage: 20);

        BattleUnit paralyzer = Unit(0, paralyzerDefinition.Id, BattleSide.Attacker, hitpoints: 30);
        BattleUnit weak = Unit(1, weakDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit strong = Unit(2, strongDefinition.Id, BattleSide.Defender, hitpoints: 50);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(paralyzerDefinition)
            .WithDefinition(weakDefinition)
            .WithDefinition(strongDefinition)
            .WithInfo(new BattleInfo(new BattleSideInfo(IsNeutral: true), new BattleSideInfo(IsNeutral: false)))
            .WithAttacker(paralyzer, new GridPosition(0, 0))
            .WithDefender(weak, new GridPosition(0, 0))
            .WithDefender(strong, new GridPosition(0, 1))
            .Build();

        engine.CheckCommand(new BattleAiActionCommand(CanUseItems: true), [
            new BattleUnitAttackEvent(paralyzer.Id, new BattleAttackUnitTarget(strong.Id), [paralyzerDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(paralyzer.Id, strong.Id, paralyzerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(paralyzer.Id, strong.Id, paralyzerDefinition.Attack.Id, 0, 0),
            new BattleUnitEffectAppliedEvent(paralyzer.Id, strong.Id, new BattleParalyzeStatusEffect(1)),
            new BattleUnitTurnEndingEvent(paralyzer.Id),
            new BattleUnitTurnEndedEvent(paralyzer.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(weak.Id, BattleUnitTurnType.Normal))
        ]);
    }

    [Test]
    public void SkipsAlreadyDisabledEnemyTest()
    {
        UnitDefinition paralyzerDefinition = ControlDefinition("paralyzer", UnitAttackType.Paralyze);
        UnitDefinition allyDefinition = TestHelpers.SimpleUnitDefinition("ally", maxHitpoints: 30, initiative: 50, damage: 1);
        UnitDefinition strongDefinition = TestHelpers.SimpleUnitDefinition("strong", maxHitpoints: 50, initiative: 20, damage: 20);
        UnitDefinition weakDefinition = TestHelpers.SimpleUnitDefinition("weak", maxHitpoints: 10, initiative: 10, damage: 1);

        BattleUnit paralyzer = Unit(0, paralyzerDefinition.Id, BattleSide.Attacker, hitpoints: 30);
        BattleUnit ally = Unit(1, allyDefinition.Id, BattleSide.Attacker, hitpoints: 30);
        BattleUnit strong = Unit(2, strongDefinition.Id, BattleSide.Defender, hitpoints: 50) with { StatusEffects = [new BattleParalyzeStatusEffect(1)] };
        BattleUnit weak = Unit(3, weakDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(paralyzerDefinition)
            .WithDefinition(allyDefinition)
            .WithDefinition(strongDefinition)
            .WithDefinition(weakDefinition)
            .WithAttacker(paralyzer, new GridPosition(0, 0))
            .WithAttacker(ally, new GridPosition(0, 1))
            .WithDefender(strong, new GridPosition(0, 0))
            .WithDefender(weak, new GridPosition(0, 1))
            .Build();

        engine.CheckCommand(new BattleAiActionCommand(CanUseItems: true), [
            new BattleUnitAttackEvent(paralyzer.Id, new BattleAttackUnitTarget(weak.Id), [paralyzerDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(paralyzer.Id, weak.Id, paralyzerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(paralyzer.Id, weak.Id, paralyzerDefinition.Attack.Id, 0, 0),
            new BattleUnitEffectAppliedEvent(paralyzer.Id, weak.Id, new BattleParalyzeStatusEffect(1)),
            new BattleUnitTurnEndingEvent(paralyzer.Id),
            new BattleUnitTurnEndedEvent(paralyzer.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(ally.Id, BattleUnitTurnType.Normal))
        ]);
    }

    [Test]
    public void GivesAdditionalAttackToStrongestAllyTest()
    {
        UnitDefinition alchemistDefinition = TestHelpers.SimpleUnitDefinition("alchemist", maxHitpoints: 30, initiative: 60, damage: 0) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("alchemist"), initiative: 60, damage: 0, accuracy: 100, reach: UnitAttackReach.Any) with
            {
                Type = UnitAttackType.GiveAdditionalAttack
            }
        };
        UnitDefinition weakDefinition = TestHelpers.SimpleUnitDefinition("weak", maxHitpoints: 30, initiative: 20, damage: 5);
        UnitDefinition strongDefinition = TestHelpers.SimpleUnitDefinition("strong", maxHitpoints: 30, initiative: 10, damage: 20);
        UnitDefinition enemyDefinition = TestHelpers.SimpleUnitDefinition("enemy", maxHitpoints: 30, initiative: 40, damage: 5);

        BattleUnit alchemist = Unit(0, alchemistDefinition.Id, BattleSide.Attacker, hitpoints: 30);
        BattleUnit weak = Unit(1, weakDefinition.Id, BattleSide.Attacker, hitpoints: 30);
        BattleUnit strong = Unit(2, strongDefinition.Id, BattleSide.Attacker, hitpoints: 30);
        BattleUnit enemy = Unit(3, enemyDefinition.Id, BattleSide.Defender, hitpoints: 30);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(alchemistDefinition)
            .WithDefinition(weakDefinition)
            .WithDefinition(strongDefinition)
            .WithDefinition(enemyDefinition)
            .WithAttacker(alchemist, new GridPosition(0, 0))
            .WithAttacker(weak, new GridPosition(0, 1))
            .WithAttacker(strong, new GridPosition(0, 2))
            .WithDefender(enemy, new GridPosition(0, 0))
            .Build();

        engine.CheckCommand(new BattleAiActionCommand(CanUseItems: true), [
            new BattleUnitAttackEvent(alchemist.Id, new BattleAttackUnitTarget(strong.Id), [alchemistDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(alchemist.Id, strong.Id, alchemistDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(alchemist.Id, strong.Id, alchemistDefinition.Attack.Id, 0, 0),
            new BattleUnitAttackGrantedEvent(strong.Id),
            new BattleUnitTurnEndingEvent(alchemist.Id),
            new BattleUnitTurnEndedEvent(alchemist.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(strong.Id, BattleUnitTurnType.GrantedAttack))
        ]);
    }

    [Test]
    public void SkipsImmuneTargetTest()
    {
        UnitDefinition attackerDefinition = FireDefinition("attacker", damage: 5);
        UnitDefinition immuneDefinition = TestHelpers.SimpleUnitDefinition("immune", maxHitpoints: 5, initiative: 10, damage: 1) with
        {
            Wards = [new UnitAttackSourceWard(UnitAttackSource.Fire, UnitWardCategory.Always)]
        };
        UnitDefinition normalDefinition = TestHelpers.SimpleUnitDefinition("normal", maxHitpoints: 30, initiative: 40, damage: 1);

        BattleUnit attacker = Unit(0, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 100);
        BattleUnit immune = Unit(1, immuneDefinition.Id, BattleSide.Defender, hitpoints: 5);
        BattleUnit normal = Unit(2, normalDefinition.Id, BattleSide.Defender, hitpoints: 30);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(immuneDefinition)
            .WithDefinition(normalDefinition)
            .WithAttacker(attacker, new GridPosition(0, 0))
            .WithDefender(immune, new GridPosition(0, 0))
            .WithDefender(normal, new GridPosition(0, 1))
            .Build();

        engine.CheckCommand(new BattleAiActionCommand(CanUseItems: true), [
            new BattleUnitAttackEvent(attacker.Id, new BattleAttackUnitTarget(normal.Id), [attackerDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(attacker.Id, normal.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, normal.Id, attackerDefinition.Attack.Id, 5, 0),
            new BattleUnitTurnEndingEvent(attacker.Id),
            new BattleUnitTurnEndedEvent(attacker.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(normal.Id, BattleUnitTurnType.Normal))
        ]);
    }

    [Test]
    public void PrefersUnwardedTargetTest()
    {
        UnitDefinition attackerDefinition = FireDefinition("attacker", damage: 5);
        UnitDefinition wardedDefinition = TestHelpers.SimpleUnitDefinition("warded", maxHitpoints: 5, initiative: 10, damage: 1) with
        {
            Wards = [new UnitAttackSourceWard(UnitAttackSource.Fire, UnitWardCategory.Once)]
        };
        UnitDefinition unwardedDefinition = TestHelpers.SimpleUnitDefinition("unwarded", maxHitpoints: 30, initiative: 40, damage: 1);

        BattleUnit attacker = Unit(0, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 100);
        BattleUnit warded = Unit(1, wardedDefinition.Id, BattleSide.Defender, hitpoints: 5);
        BattleUnit unwarded = Unit(2, unwardedDefinition.Id, BattleSide.Defender, hitpoints: 30);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(wardedDefinition)
            .WithDefinition(unwardedDefinition)
            .WithAttacker(attacker, new GridPosition(0, 0))
            .WithDefender(warded, new GridPosition(0, 0))
            .WithDefender(unwarded, new GridPosition(0, 1))
            .Build();

        engine.CheckCommand(new BattleAiActionCommand(CanUseItems: true), [
            new BattleUnitAttackEvent(attacker.Id, new BattleAttackUnitTarget(unwarded.Id), [attackerDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(attacker.Id, unwarded.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, unwarded.Id, attackerDefinition.Attack.Id, 5, 0),
            new BattleUnitTurnEndingEvent(attacker.Id),
            new BattleUnitTurnEndedEvent(attacker.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(unwarded.Id, BattleUnitTurnType.Normal))
        ]);
    }

    [Test]
    public void OnlyWardedTargetTest()
    {
        UnitWard ward = new UnitAttackSourceWard(UnitAttackSource.Fire, UnitWardCategory.Once);
        UnitDefinition attackerDefinition = FireDefinition("attacker", damage: 5);
        UnitDefinition wardedDefinition = TestHelpers.SimpleUnitDefinition("warded", maxHitpoints: 30, initiative: 40, damage: 1) with
        {
            Wards = [ward]
        };

        BattleUnit attacker = Unit(0, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 100);
        BattleUnit warded = Unit(1, wardedDefinition.Id, BattleSide.Defender, hitpoints: 30);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(wardedDefinition)
            .WithAttacker(attacker, new GridPosition(0, 0))
            .WithDefender(warded, new GridPosition(0, 0))
            .Build();

        engine.CheckCommand(new BattleAiActionCommand(CanUseItems: true), [
            new BattleUnitAttackEvent(attacker.Id, new BattleAttackUnitTarget(warded.Id), [attackerDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(attacker.Id, warded.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackBlockedEvent(attacker.Id, warded.Id, attackerDefinition.Attack.Id, ward),
            new BattleUnitWardConsumedEvent(warded.Id, ward),
            new BattleUnitTurnEndingEvent(attacker.Id),
            new BattleUnitTurnEndedEvent(attacker.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(warded.Id, BattleUnitTurnType.Normal))
        ]);
    }

    [Test]
    public void OnlyImmuneTargetTest()
    {
        UnitDefinition attackerDefinition = FireDefinition("attacker", damage: 5);
        UnitDefinition immuneDefinition = TestHelpers.SimpleUnitDefinition("immune", maxHitpoints: 30, initiative: 40, damage: 1) with
        {
            Wards = [new UnitAttackSourceWard(UnitAttackSource.Fire, UnitWardCategory.Always)]
        };

        BattleUnit attacker = Unit(0, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 100);
        BattleUnit immune = Unit(1, immuneDefinition.Id, BattleSide.Defender, hitpoints: 30);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(immuneDefinition)
            .WithAttacker(attacker, new GridPosition(0, 0))
            .WithDefender(immune, new GridPosition(0, 0))
            .Build();

        engine.CheckCommand(new BattleAiActionCommand(CanUseItems: true), [
            new BattleUnitRetreatingEvent(attacker.Id, 1),
            new BattleUnitTurnEndingEvent(attacker.Id),
            new BattleUnitTurnEndedEvent(attacker.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(immune.Id, BattleUnitTurnType.Normal))
        ]);
    }

    [Test]
    public void TransformsIntoStrongestUnitTest()
    {
        UnitDefinition doppelgangerDefinition = TestHelpers.SimpleUnitDefinition("doppelganger", maxHitpoints: 60, initiative: 50, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("doppelganger"), initiative: 50, damage: 5, accuracy: 100, reach: UnitAttackReach.Any) with
            {
                Type = UnitAttackType.Doppelganger,
                IsInfinite = true
            }
        };
        UnitDefinition militiaDefinition = TestHelpers.SimpleUnitDefinition("militia", maxHitpoints: 40, initiative: 30, damage: 10);
        UnitDefinition championDefinition = TestHelpers.SimpleUnitDefinition("champion", maxHitpoints: 200, initiative: 40, damage: 60);

        BattleUnit doppelganger = Unit(0, doppelgangerDefinition.Id, BattleSide.Attacker, hitpoints: 60);
        BattleUnit militia = Unit(1, militiaDefinition.Id, BattleSide.Defender, hitpoints: 40);
        BattleUnit champion = Unit(2, championDefinition.Id, BattleSide.Defender, hitpoints: 200);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(doppelgangerDefinition)
            .WithDefinition(militiaDefinition)
            .WithDefinition(championDefinition)
            .WithAttacker(doppelganger, new GridPosition(0, 0))
            .WithDefender(militia, new GridPosition(0, 0))
            .WithDefender(champion, new GridPosition(0, 1))
            .Build();

        engine.CheckCommand(new BattleAiActionCommand(CanUseItems: true), [
            new BattleUnitAttackEvent(doppelganger.Id, new BattleAttackUnitTarget(champion.Id), [doppelgangerDefinition.Attack.Id]),
            new BattleUnitTransformAppliedEvent(doppelganger.Id, doppelganger.Id, BattleTransformType.Doppelganger, championDefinition.Id, 1, 200, 200, null),
            new BattleUnitTurnEndingEvent(doppelganger.Id),
            new BattleUnitTurnEndedEvent(doppelganger.Id),
            new BattleRoundEndedEvent(),
            new BattleRoundStartedEvent(
                BattleRound.Normal(1),
                [
                    new BattleUnitTurn(doppelganger.Id, BattleUnitTurnType.Normal),
                    new BattleUnitTurn(champion.Id, BattleUnitTurnType.Normal),
                    new BattleUnitTurn(militia.Id, BattleUnitTurnType.Normal)
                ]),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(doppelganger.Id, BattleUnitTurnType.Normal))
        ]);
    }

    [Test]
    public void SkipsAlreadyTransformedEnemyTest()
    {
        UnitDefinition beastDefinition = TestHelpers.SimpleUnitDefinition("beast", maxHitpoints: 50, initiative: 40, damage: 20);
        UnitDefinition transformerDefinition = TransformDefinition("transformer", beastDefinition.Id);
        UnitDefinition strongDefinition = TestHelpers.SimpleUnitDefinition("strong", maxHitpoints: 50, initiative: 40, damage: 30);
        UnitDefinition weakDefinition = TestHelpers.SimpleUnitDefinition("weak", maxHitpoints: 10, initiative: 30, damage: 5);

        BattleUnit transformer = Unit(0, transformerDefinition.Id, BattleSide.Attacker, hitpoints: 30);
        BattleUnit strong = Unit(1, beastDefinition.Id, BattleSide.Defender, hitpoints: 50) with
        {
            StatusEffects = [new BattleTransformStatusEffect(BattleTransformType.Transform, strongDefinition.Id, 1, null)]
        };
        BattleUnit weak = Unit(2, weakDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(transformerDefinition)
            .WithDefinition(beastDefinition)
            .WithDefinition(strongDefinition)
            .WithDefinition(weakDefinition)
            .WithAttacker(transformer, new GridPosition(0, 0))
            .WithDefender(strong, new GridPosition(0, 0))
            .WithDefender(weak, new GridPosition(0, 1))
            .Build();

        engine.CheckCommand(new BattleAiActionCommand(CanUseItems: true), [
            new BattleUnitAttackEvent(transformer.Id, new BattleAttackUnitTarget(weak.Id), [transformerDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(transformer.Id, weak.Id, transformerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(transformer.Id, weak.Id, transformerDefinition.Attack.Id, 0, 0),
            new BattleUnitTransformAppliedEvent(transformer.Id, weak.Id, BattleTransformType.Transform, beastDefinition.Id, 1, 10, 10, null),
            new BattleUnitTurnEndingEvent(transformer.Id),
            new BattleUnitTurnEndedEvent(transformer.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(strong.Id, BattleUnitTurnType.Normal))
        ]);
    }

    [Test]
    public void TransformsReducedLevelEnemyTest()
    {
        UnitDefinition beastDefinition = TestHelpers.SimpleUnitDefinition("beast", maxHitpoints: 50, initiative: 40, damage: 20);
        UnitDefinition transformerDefinition = TransformDefinition("transformer", beastDefinition.Id);
        UnitDefinition veteranDefinition = TestHelpers.SimpleUnitDefinition("veteran", maxHitpoints: 80, initiative: 40, damage: 60);
        UnitDefinition strongDefinition = TestHelpers.SimpleUnitDefinition("strong", maxHitpoints: 50, initiative: 40, damage: 30);
        UnitDefinition weakDefinition = TestHelpers.SimpleUnitDefinition("weak", maxHitpoints: 10, initiative: 30, damage: 5);

        BattleUnit transformer = Unit(0, transformerDefinition.Id, BattleSide.Attacker, hitpoints: 30);
        BattleUnit strong = Unit(1, strongDefinition.Id, BattleSide.Defender, hitpoints: 50) with
        {
            StatusEffects = [new BattleTransformStatusEffect(BattleTransformType.LevelDrain, veteranDefinition.Id, 1, null)]
        };
        BattleUnit weak = Unit(2, weakDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(transformerDefinition)
            .WithDefinition(beastDefinition)
            .WithDefinition(veteranDefinition)
            .WithDefinition(strongDefinition)
            .WithDefinition(weakDefinition)
            .WithAttacker(transformer, new GridPosition(0, 0))
            .WithDefender(strong, new GridPosition(0, 0))
            .WithDefender(weak, new GridPosition(0, 1))
            .Build();

        engine.CheckCommand(new BattleAiActionCommand(CanUseItems: true), [
            new BattleUnitAttackEvent(transformer.Id, new BattleAttackUnitTarget(strong.Id), [transformerDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(transformer.Id, strong.Id, transformerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(transformer.Id, strong.Id, transformerDefinition.Attack.Id, 0, 0),
            new BattleUnitTransformAppliedEvent(transformer.Id, strong.Id, BattleTransformType.Transform, beastDefinition.Id, 1, 80, 80, null),
            new BattleUnitTurnEndingEvent(transformer.Id),
            new BattleUnitTurnEndedEvent(transformer.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(strong.Id, BattleUnitTurnType.Normal))
        ]);
    }

    [Test]
    public void AttacksHeavilyArmoredTargetTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("attacker", maxHitpoints: 100, initiative: 50, damage: 5);
        UnitDefinition armoredDefinition = TestHelpers.SimpleUnitDefinition("armored", maxHitpoints: 300, initiative: 40, damage: 1) with { Armor = 90 };

        BattleUnit attacker = Unit(0, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 100);
        BattleUnit armored = Unit(1, armoredDefinition.Id, BattleSide.Defender, hitpoints: 300);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(armoredDefinition)
            .WithAttacker(attacker, new GridPosition(0, 0))
            .WithDefender(armored, new GridPosition(0, 0))
            .Build();

        engine.CheckCommand(new BattleAiActionCommand(CanUseItems: true), [
            new BattleUnitAttackEvent(attacker.Id, new BattleAttackUnitTarget(armored.Id), [attackerDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(attacker.Id, armored.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, armored.Id, attackerDefinition.Attack.Id, 1, 0),
            new BattleUnitTurnEndingEvent(attacker.Id),
            new BattleUnitTurnEndedEvent(attacker.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(armored.Id, BattleUnitTurnType.Normal))
        ]);
    }

    [Test]
    public void HealPotionTest()
    {
        UnitDefinition leaderDefinition = LeaderDefinition("leader", damage: 10);
        UnitDefinition allyDefinition = TestHelpers.SimpleUnitDefinition("ally", maxHitpoints: 100, initiative: 30, damage: 10);
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 50, initiative: 40, damage: 5);
        ItemDefinition potion = PotionDefinition("potion", ItemCategory.PotionHeal, new HealItemEffect(50));

        BattleUnit leader = Unit(0, leaderDefinition.Id, BattleSide.Attacker, hitpoints: 100);
        BattleUnit healthy = Unit(1, allyDefinition.Id, BattleSide.Attacker, hitpoints: 40);
        BattleUnit wounded = Unit(2, allyDefinition.Id, BattleSide.Attacker, hitpoints: 20);
        BattleUnit defender = Unit(3, defenderDefinition.Id, BattleSide.Defender, hitpoints: 50);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(leaderDefinition)
            .WithDefinition(allyDefinition)
            .WithDefinition(defenderDefinition)
            .WithDefinition(potion)
            .WithAttacker(leader, GridPosition.FrontBottom)
            .WithAttacker(healthy, GridPosition.BackBottom)
            .WithAttacker(wounded, GridPosition.BackCenter)
            .WithDefender(defender, GridPosition.FrontBottom)
            .WithItem(new BattleItem(BattleSide.Attacker, LeaderEquipmentSlot.Battle1, potion.Id, Charges: null, Used: false))
            .Build();

        engine.CheckCommand(new BattleAiActionCommand(CanUseItems: true), [
            new BattleItemUsedEvent(BattleSide.Attacker, LeaderEquipmentSlot.Battle1, potion.Id, leader.Id, new BattleAttackUnitTarget(wounded.Id)),
            new BattleUnitHealedEvent(wounded.Id, 70),
            new BattleUnitTurnEndingEvent(leader.Id),
            new BattleUnitTurnEndedEvent(leader.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(defender.Id, BattleUnitTurnType.Normal))
        ]);
    }

    [Test]
    public void HealPotionForbiddenTest()
    {
        UnitDefinition leaderDefinition = LeaderDefinition("leader", damage: 10);
        UnitDefinition allyDefinition = TestHelpers.SimpleUnitDefinition("ally", maxHitpoints: 100, initiative: 30, damage: 10);
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 50, initiative: 40, damage: 5);
        ItemDefinition potion = PotionDefinition("potion", ItemCategory.PotionHeal, new HealItemEffect(50));

        BattleUnit leader = Unit(0, leaderDefinition.Id, BattleSide.Attacker, hitpoints: 100);
        BattleUnit healthy = Unit(1, allyDefinition.Id, BattleSide.Attacker, hitpoints: 40);
        BattleUnit wounded = Unit(2, allyDefinition.Id, BattleSide.Attacker, hitpoints: 20);
        BattleUnit defender = Unit(3, defenderDefinition.Id, BattleSide.Defender, hitpoints: 50);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(leaderDefinition)
            .WithDefinition(allyDefinition)
            .WithDefinition(defenderDefinition)
            .WithDefinition(potion)
            .WithAttacker(leader, GridPosition.FrontBottom)
            .WithAttacker(healthy, GridPosition.BackBottom)
            .WithAttacker(wounded, GridPosition.BackCenter)
            .WithDefender(defender, GridPosition.FrontBottom)
            .WithItem(new BattleItem(BattleSide.Attacker, LeaderEquipmentSlot.Battle1, potion.Id, Charges: null, Used: false))
            .Build();

        engine.CheckCommand(new BattleAiActionCommand(CanUseItems: false), [
            new BattleUnitAttackEvent(leader.Id, new BattleAttackUnitTarget(defender.Id), [leaderDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(leader.Id, defender.Id, leaderDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(leader.Id, defender.Id, leaderDefinition.Attack.Id, 10, 0),
            new BattleUnitTurnEndingEvent(leader.Id),
            new BattleUnitTurnEndedEvent(leader.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(defender.Id, BattleUnitTurnType.Normal))
        ]);
    }

    [Test]
    public void HealPotionSummonTest()
    {
        UnitDefinition leaderDefinition = LeaderDefinition("leader", damage: 10);
        UnitDefinition allyDefinition = TestHelpers.SimpleUnitDefinition("ally", maxHitpoints: 100, initiative: 30, damage: 10);
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 50, initiative: 40, damage: 5);
        ItemDefinition potion = PotionDefinition("potion", ItemCategory.PotionHeal, new HealItemEffect(50));

        BattleUnit leader = Unit(0, leaderDefinition.Id, BattleSide.Attacker, hitpoints: 100);
        BattleUnit summon = Unit(1, allyDefinition.Id, BattleSide.Attacker, hitpoints: 10) with { SummonerId = leader.Id };
        BattleUnit wounded = Unit(2, allyDefinition.Id, BattleSide.Attacker, hitpoints: 20);
        BattleUnit defender = Unit(3, defenderDefinition.Id, BattleSide.Defender, hitpoints: 50);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(leaderDefinition)
            .WithDefinition(allyDefinition)
            .WithDefinition(defenderDefinition)
            .WithDefinition(potion)
            .WithAttacker(leader, GridPosition.FrontBottom)
            .WithAttacker(summon, GridPosition.BackBottom)
            .WithAttacker(wounded, GridPosition.BackCenter)
            .WithDefender(defender, GridPosition.FrontBottom)
            .WithItem(new BattleItem(BattleSide.Attacker, LeaderEquipmentSlot.Battle1, potion.Id, Charges: null, Used: false))
            .Build();

        engine.CheckCommand(new BattleAiActionCommand(CanUseItems: true), [
            new BattleItemUsedEvent(BattleSide.Attacker, LeaderEquipmentSlot.Battle1, potion.Id, leader.Id, new BattleAttackUnitTarget(wounded.Id)),
            new BattleUnitHealedEvent(wounded.Id, 70),
            new BattleUnitTurnEndingEvent(leader.Id),
            new BattleUnitTurnEndedEvent(leader.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(defender.Id, BattleUnitTurnType.Normal))
        ]);
    }

    [Test]
    public void AttackBeforeHealTest()
    {
        UnitDefinition leaderDefinition = LeaderDefinition("leader", damage: 10);
        UnitDefinition allyDefinition = TestHelpers.SimpleUnitDefinition("ally", maxHitpoints: 100, initiative: 30, damage: 10);
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 50, initiative: 40, damage: 5);
        ItemDefinition potion = PotionDefinition("potion", ItemCategory.PotionHeal, new HealItemEffect(50));

        BattleUnit leader = Unit(0, leaderDefinition.Id, BattleSide.Attacker, hitpoints: 100);
        BattleUnit ally = Unit(1, allyDefinition.Id, BattleSide.Attacker, hitpoints: 95);
        BattleUnit defender = Unit(2, defenderDefinition.Id, BattleSide.Defender, hitpoints: 50);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(leaderDefinition)
            .WithDefinition(allyDefinition)
            .WithDefinition(defenderDefinition)
            .WithDefinition(potion)
            .WithAttacker(leader, GridPosition.FrontBottom)
            .WithAttacker(ally, GridPosition.BackBottom)
            .WithDefender(defender, GridPosition.FrontBottom)
            .WithItem(new BattleItem(BattleSide.Attacker, LeaderEquipmentSlot.Battle1, potion.Id, Charges: null, Used: false))
            .Build();

        engine.CheckCommand(new BattleAiActionCommand(CanUseItems: true), [
            new BattleUnitAttackEvent(leader.Id, new BattleAttackUnitTarget(defender.Id), [leaderDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(leader.Id, defender.Id, leaderDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(leader.Id, defender.Id, leaderDefinition.Attack.Id, 10, 0),
            new BattleUnitTurnEndingEvent(leader.Id),
            new BattleUnitTurnEndedEvent(leader.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(defender.Id, BattleUnitTurnType.Normal))
        ]);
    }

    [Test]
    public void AttackBeforeHealTest2()
    {
        UnitDefinition leaderDefinition = LeaderDefinition("leader", damage: 10);
        UnitDefinition allyDefinition = TestHelpers.SimpleUnitDefinition("ally", maxHitpoints: 100, initiative: 30, damage: 10);
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 50, initiative: 40, damage: 5);
        ItemDefinition potion = PotionDefinition("potion", ItemCategory.PotionHeal, new HealItemEffect(50));

        BattleUnit leader = Unit(0, leaderDefinition.Id, BattleSide.Attacker, hitpoints: 100);
        BattleUnit ally = Unit(1, allyDefinition.Id, BattleSide.Attacker, hitpoints: 60);
        BattleUnit defender = Unit(2, defenderDefinition.Id, BattleSide.Defender, hitpoints: 50);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(leaderDefinition)
            .WithDefinition(allyDefinition)
            .WithDefinition(defenderDefinition)
            .WithDefinition(potion)
            .WithAttacker(leader, GridPosition.FrontBottom)
            .WithAttacker(ally, GridPosition.BackBottom)
            .WithDefender(defender, GridPosition.FrontBottom)
            .WithItem(new BattleItem(BattleSide.Attacker, LeaderEquipmentSlot.Battle1, potion.Id, Charges: null, Used: false))
            .Build();

        engine.CheckCommand(new BattleAiActionCommand(CanUseItems: true), [
            new BattleUnitAttackEvent(leader.Id, new BattleAttackUnitTarget(defender.Id), [leaderDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(leader.Id, defender.Id, leaderDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(leader.Id, defender.Id, leaderDefinition.Attack.Id, 10, 0),
            new BattleUnitTurnEndingEvent(leader.Id),
            new BattleUnitTurnEndedEvent(leader.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(defender.Id, BattleUnitTurnType.Normal))
        ]);
    }

    [Test]
    public void KillBeforePotionTest()
    {
        UnitDefinition leaderDefinition = LeaderDefinition("leader", damage: 10);
        UnitDefinition allyDefinition = TestHelpers.SimpleUnitDefinition("ally", maxHitpoints: 100, initiative: 30, damage: 10);
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 50, initiative: 40, damage: 5);
        ItemDefinition potion = PotionDefinition("potion", ItemCategory.PotionHeal, new HealItemEffect(50));

        BattleUnit leader = Unit(0, leaderDefinition.Id, BattleSide.Attacker, hitpoints: 100);
        BattleUnit ally = Unit(1, allyDefinition.Id, BattleSide.Attacker, hitpoints: 20);
        BattleUnit defender = Unit(2, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);
        BattleUnit reserve = Unit(3, defenderDefinition.Id, BattleSide.Defender, hitpoints: 50);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(leaderDefinition)
            .WithDefinition(allyDefinition)
            .WithDefinition(defenderDefinition)
            .WithDefinition(potion)
            .WithAttacker(leader, GridPosition.FrontBottom)
            .WithAttacker(ally, GridPosition.BackBottom)
            .WithDefender(defender, GridPosition.FrontBottom)
            .WithDefender(reserve, GridPosition.FrontCenter)
            .WithItem(new BattleItem(BattleSide.Attacker, LeaderEquipmentSlot.Battle1, potion.Id, Charges: null, Used: false))
            .Build();

        engine.CheckCommand(new BattleAiActionCommand(CanUseItems: true), [
            new BattleUnitAttackEvent(leader.Id, new BattleAttackUnitTarget(defender.Id), [leaderDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(leader.Id, defender.Id, leaderDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(leader.Id, defender.Id, leaderDefinition.Attack.Id, 10, 0),
            new BattleUnitDiedEvent(defender.Id),
            new BattleUnitTurnEndingEvent(leader.Id),
            new BattleUnitTurnEndedEvent(leader.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(reserve.Id, BattleUnitTurnType.Normal))
        ]);
    }

    [Test]
    public void WardPotionTest()
    {
        UnitDefinition leaderDefinition = LeaderDefinition("leader", damage: 10);
        UnitDefinition dragonDefinition = FireDefinition("dragon", damage: 5);
        UnitModifierDefinition modifier = TestHelpers.SimpleModifier("fire-ward") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                Wards = [new UnitAttackSourceWard(UnitAttackSource.Fire, UnitWardCategory.Once)]
            }
        };
        ItemDefinition potion = PotionDefinition("potion", ItemCategory.PotionTemporaryBoost, new TemporaryBoostItemEffect(modifier.Id));

        BattleUnit leader = Unit(0, leaderDefinition.Id, BattleSide.Attacker, hitpoints: 100);
        BattleUnit dragon = Unit(1, dragonDefinition.Id, BattleSide.Defender, hitpoints: 100);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(leaderDefinition)
            .WithDefinition(dragonDefinition)
            .WithDefinition(modifier)
            .WithDefinition(potion)
            .WithAttacker(leader, GridPosition.FrontBottom)
            .WithDefender(dragon, GridPosition.FrontBottom)
            .WithItem(new BattleItem(BattleSide.Attacker, LeaderEquipmentSlot.Battle1, potion.Id, Charges: null, Used: false))
            .Build();

        engine.CheckCommand(new BattleAiActionCommand(CanUseItems: true), [
            new BattleUnitAttackEvent(leader.Id, new BattleAttackUnitTarget(dragon.Id), [leaderDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(leader.Id, dragon.Id, leaderDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(leader.Id, dragon.Id, leaderDefinition.Attack.Id, 10, 0),
            new BattleUnitTurnEndingEvent(leader.Id),
            new BattleUnitTurnEndedEvent(leader.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(dragon.Id, BattleUnitTurnType.Normal))
        ]);
    }

    [Test]
    public void RetreatSimpleTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("attacker", maxHitpoints: 50, initiative: 50, damage: 10);
        UnitDefinition enemyDefinition = TestHelpers.SimpleUnitDefinition("enemy", maxHitpoints: 300, initiative: 30, damage: 50);

        BattleUnit attacker = Unit(0, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 50);
        BattleUnit enemy = Unit(1, enemyDefinition.Id, BattleSide.Defender, hitpoints: 300);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(enemyDefinition)
            .WithAttacker(attacker, new GridPosition(0, 0))
            .WithDefender(enemy, new GridPosition(0, 0))
            .Build();

        engine.CheckCommand(new BattleAiActionCommand(CanUseItems: true), [
            new BattleUnitAttackEvent(attacker.Id, new BattleAttackUnitTarget(enemy.Id), [attackerDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(attacker.Id, enemy.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, enemy.Id, attackerDefinition.Attack.Id, 10, 0),
            new BattleUnitTurnEndingEvent(attacker.Id),
            new BattleUnitTurnEndedEvent(attacker.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(enemy.Id, BattleUnitTurnType.Normal))
        ]);
    }

    [Test]
    public void RetreatImmuneEnemyTest()
    {
        UnitDefinition leaderDefinition = LeaderDefinition("leader", damage: 10) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("leader"), initiative: 60, damage: 10, accuracy: 100, reach: UnitAttackReach.Any) with
            {
                Source = UnitAttackSource.Fire
            }
        };
        UnitDefinition healerDefinition = SupportDefinition("healer", UnitAttackType.Heal, heal: 20, summonUnitId: null);
        UnitDefinition immuneDefinition = TestHelpers.SimpleUnitDefinition("immune", maxHitpoints: 50, initiative: 40, damage: 5) with
        {
            Wards = [new UnitAttackSourceWard(UnitAttackSource.Fire, UnitWardCategory.Always)]
        };

        BattleUnit leader = Unit(0, leaderDefinition.Id, BattleSide.Attacker, hitpoints: 100);
        BattleUnit healer = Unit(1, healerDefinition.Id, BattleSide.Attacker, hitpoints: 30);
        BattleUnit immune = Unit(2, immuneDefinition.Id, BattleSide.Defender, hitpoints: 50);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(leaderDefinition)
            .WithDefinition(healerDefinition)
            .WithDefinition(immuneDefinition)
            .WithAttacker(leader, new GridPosition(0, 0))
            .WithAttacker(healer, new GridPosition(0, 1))
            .WithDefender(immune, new GridPosition(0, 0))
            .Build();

        engine.CheckCommand(new BattleAiActionCommand(CanUseItems: true), [
            new BattleUnitRetreatingEvent(leader.Id, 1),
            new BattleUnitTurnEndingEvent(leader.Id),
            new BattleUnitTurnEndedEvent(leader.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(healer.Id, BattleUnitTurnType.Normal))
        ]);
    }

    [Test]
    public void RetreatStrongEnemyTest()
    {
        UnitDefinition leaderDefinition = LeaderDefinition("leader", damage: 10);
        UnitDefinition allyDefinition = TestHelpers.SimpleUnitDefinition("ally", maxHitpoints: 50, initiative: 40, damage: 10);
        UnitDefinition enemyDefinition = TestHelpers.SimpleUnitDefinition("enemy", maxHitpoints: 600, initiative: 30, damage: 90);

        BattleUnit leader = Unit(0, leaderDefinition.Id, BattleSide.Attacker, hitpoints: 100);
        BattleUnit ally = Unit(1, allyDefinition.Id, BattleSide.Attacker, hitpoints: 50);
        BattleUnit enemy = Unit(2, enemyDefinition.Id, BattleSide.Defender, hitpoints: 600);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(leaderDefinition)
            .WithDefinition(allyDefinition)
            .WithDefinition(enemyDefinition)
            .WithAttacker(leader, new GridPosition(0, 0))
            .WithAttacker(ally, new GridPosition(0, 1))
            .WithDefender(enemy, new GridPosition(0, 0))
            .Build();

        engine.CheckCommand(new BattleAiActionCommand(CanUseItems: true), [
            new BattleUnitRetreatingEvent(leader.Id, 1),
            new BattleUnitTurnEndingEvent(leader.Id),
            new BattleUnitTurnEndedEvent(leader.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(ally.Id, BattleUnitTurnType.Normal))
        ]);
    }

    [Test]
    public void RetreatLethalEnemyTest()
    {
        UnitDefinition leaderDefinition = LeaderDefinition("leader", damage: 10);
        UnitDefinition allyDefinition = TestHelpers.SimpleUnitDefinition("ally", maxHitpoints: 50, initiative: 40, damage: 10);
        UnitDefinition enemyDefinition = TestHelpers.SimpleUnitDefinition("enemy", maxHitpoints: 600, initiative: 30, damage: 100);

        BattleUnit leader = Unit(0, leaderDefinition.Id, BattleSide.Attacker, hitpoints: 100);
        BattleUnit ally = Unit(1, allyDefinition.Id, BattleSide.Attacker, hitpoints: 50);
        BattleUnit enemy = Unit(2, enemyDefinition.Id, BattleSide.Defender, hitpoints: 600);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(leaderDefinition)
            .WithDefinition(allyDefinition)
            .WithDefinition(enemyDefinition)
            .WithAttacker(leader, new GridPosition(0, 0))
            .WithAttacker(ally, new GridPosition(0, 1))
            .WithDefender(enemy, new GridPosition(0, 0))
            .Build();

        engine.CheckCommand(new BattleAiActionCommand(CanUseItems: true), [
            new BattleUnitAttackEvent(leader.Id, new BattleAttackUnitTarget(enemy.Id), [leaderDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(leader.Id, enemy.Id, leaderDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(leader.Id, enemy.Id, leaderDefinition.Attack.Id, 10, 0),
            new BattleUnitTurnEndingEvent(leader.Id),
            new BattleUnitTurnEndedEvent(leader.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(ally.Id, BattleUnitTurnType.Normal))
        ]);
    }

    [Test]
    public void RetreatNeutralLeaderTest()
    {
        UnitDefinition leaderDefinition = LeaderDefinition("leader", damage: 10);
        UnitDefinition allyDefinition = TestHelpers.SimpleUnitDefinition("ally", maxHitpoints: 50, initiative: 40, damage: 10);
        UnitDefinition enemyDefinition = TestHelpers.SimpleUnitDefinition("enemy", maxHitpoints: 300, initiative: 30, damage: 50);

        BattleUnit leader = Unit(0, leaderDefinition.Id, BattleSide.Attacker, hitpoints: 100);
        BattleUnit ally = Unit(1, allyDefinition.Id, BattleSide.Attacker, hitpoints: 50);
        BattleUnit enemy = Unit(2, enemyDefinition.Id, BattleSide.Defender, hitpoints: 300);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(leaderDefinition)
            .WithDefinition(allyDefinition)
            .WithDefinition(enemyDefinition)
            .WithInfo(new BattleInfo(new BattleSideInfo(IsNeutral: true), new BattleSideInfo(IsNeutral: false)))
            .WithAttacker(leader, new GridPosition(0, 0))
            .WithAttacker(ally, new GridPosition(0, 1))
            .WithDefender(enemy, new GridPosition(0, 0))
            .Build();

        engine.CheckCommand(new BattleAiActionCommand(CanUseItems: true), [
            new BattleUnitAttackEvent(leader.Id, new BattleAttackUnitTarget(enemy.Id), [leaderDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(leader.Id, enemy.Id, leaderDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(leader.Id, enemy.Id, leaderDefinition.Attack.Id, 10, 0),
            new BattleUnitTurnEndingEvent(leader.Id),
            new BattleUnitTurnEndedEvent(leader.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(ally.Id, BattleUnitTurnType.Normal))
        ]);
    }

    [Test]
    public void RetreatSamePowerTest()
    {
        UnitDefinition leaderDefinition = LeaderDefinition("leader", damage: 10);
        UnitDefinition allyDefinition = TestHelpers.SimpleUnitDefinition("ally", maxHitpoints: 50, initiative: 40, damage: 10);
        UnitDefinition enemyDefinition = TestHelpers.SimpleUnitDefinition("enemy", maxHitpoints: 100, initiative: 30, damage: 20);

        BattleUnit leader = Unit(0, leaderDefinition.Id, BattleSide.Attacker, hitpoints: 100);
        BattleUnit ally = Unit(1, allyDefinition.Id, BattleSide.Attacker, hitpoints: 50);
        BattleUnit enemy = Unit(2, enemyDefinition.Id, BattleSide.Defender, hitpoints: 100);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(leaderDefinition)
            .WithDefinition(allyDefinition)
            .WithDefinition(enemyDefinition)
            .WithAttacker(leader, new GridPosition(0, 0))
            .WithAttacker(ally, new GridPosition(0, 1))
            .WithDefender(enemy, new GridPosition(0, 0))
            .Build();

        engine.CheckCommand(new BattleAiActionCommand(CanUseItems: true), [
            new BattleUnitAttackEvent(leader.Id, new BattleAttackUnitTarget(enemy.Id), [leaderDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(leader.Id, enemy.Id, leaderDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(leader.Id, enemy.Id, leaderDefinition.Attack.Id, 10, 0),
            new BattleUnitTurnEndingEvent(leader.Id),
            new BattleUnitTurnEndedEvent(leader.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(ally.Id, BattleUnitTurnType.Normal))
        ]);
    }

    [Test]
    public void RetreatNoPowerTest()
    {
        UnitDefinition leaderDefinition = LeaderDefinition("leader", damage: 0);
        UnitDefinition allyDefinition = TestHelpers.SimpleUnitDefinition("ally", maxHitpoints: 50, initiative: 40, damage: 0);
        UnitDefinition enemyDefinition = TestHelpers.SimpleUnitDefinition("enemy", maxHitpoints: 100, initiative: 30, damage: 0);

        BattleUnit leader = Unit(0, leaderDefinition.Id, BattleSide.Attacker, hitpoints: 100);
        BattleUnit ally = Unit(1, allyDefinition.Id, BattleSide.Attacker, hitpoints: 50);
        BattleUnit enemy = Unit(2, enemyDefinition.Id, BattleSide.Defender, hitpoints: 100);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(leaderDefinition)
            .WithDefinition(allyDefinition)
            .WithDefinition(enemyDefinition)
            .WithAttacker(leader, new GridPosition(0, 0))
            .WithAttacker(ally, new GridPosition(0, 1))
            .WithDefender(enemy, new GridPosition(0, 0))
            .Build();

        engine.CheckCommand(new BattleAiActionCommand(CanUseItems: true), [
            new BattleUnitAttackEvent(leader.Id, new BattleAttackUnitTarget(enemy.Id), [leaderDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(leader.Id, enemy.Id, leaderDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(leader.Id, enemy.Id, leaderDefinition.Attack.Id, 1, 0),
            new BattleUnitTurnEndingEvent(leader.Id),
            new BattleUnitTurnEndedEvent(leader.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(ally.Id, BattleUnitTurnType.Normal))
        ]);
    }

    [Test]
    public void WardHealAttackTest()
    {
        UnitWard ward = new UnitAttackSourceWard(UnitAttackSource.Fire, UnitWardCategory.Once);
        UnitModifierDefinition wardModifier = TestHelpers.SimpleModifier("fireward") with { Effects = TestHelpers.SimpleModifierEffects() with { Wards = [ward] } };
        UnitDefinition healerDefinition = TestHelpers.SimpleUnitDefinition("healer", maxHitpoints: 30, initiative: 50, damage: 0) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("healer-ward"), initiative: 50, damage: 0, accuracy: 100, reach: UnitAttackReach.Any) with
            {
                Type = UnitAttackType.GiveProtection,
                WardModifierIds = [wardModifier.Id]
            },
            SecondaryAttack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("healer-heal"), initiative: 50, damage: 0, accuracy: 100, reach: UnitAttackReach.Any) with
            {
                Type = UnitAttackType.Heal,
                Heal = 10
            },
            Wards = [ward]
        };
        UnitDefinition allyDefinition = TestHelpers.SimpleUnitDefinition("ally", maxHitpoints: 50, initiative: 40, damage: 5) with
        {
            Wards = [ward]
        };
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 30, initiative: 10, damage: 5);

        BattleUnit healer = Unit(0, healerDefinition.Id, BattleSide.Attacker, hitpoints: 30);
        BattleUnit ally = Unit(1, allyDefinition.Id, BattleSide.Attacker, hitpoints: 20);
        BattleUnit defender = Unit(2, defenderDefinition.Id, BattleSide.Defender, hitpoints: 30);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(healerDefinition)
            .WithDefinition(allyDefinition)
            .WithDefinition(defenderDefinition)
            .WithDefinition(wardModifier)
            .WithAttacker(healer, new GridPosition(0, 0))
            .WithAttacker(ally, new GridPosition(0, 1))
            .WithDefender(defender, new GridPosition(0, 0))
            .Build();

        engine.CheckCommand(new BattleAiActionCommand(CanUseItems: true), [
            new BattleUnitAttackEvent(healer.Id, new BattleAttackUnitTarget(ally.Id), [new UnitAttackDefinitionId("healer-ward"), new UnitAttackDefinitionId("healer-heal")]),
            new BattleUnitAttackedEvent(healer.Id, ally.Id, new UnitAttackDefinitionId("healer-heal")),
            new BattleUnitAttackHitEvent(healer.Id, ally.Id, new UnitAttackDefinitionId("healer-heal"), 0, 0),
            new BattleUnitHealedEvent(ally.Id, 30),
            new BattleUnitTurnEndingEvent(healer.Id),
            new BattleUnitTurnEndedEvent(healer.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(ally.Id, BattleUnitTurnType.Normal))
        ]);
    }

    [Test]
    public void WaitSimpleTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("attacker", maxHitpoints: 100, initiative: 60, damage: 15);
        UnitDefinition healerDefinition = SupportDefinition("healer", UnitAttackType.Heal, heal: 20, summonUnitId: null) with
        {
            Wards = [new UnitAttackSourceWard(UnitAttackSource.Weapon, UnitWardCategory.Always)]
        };
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 20, initiative: 40, damage: 5);

        BattleUnit attacker = Unit(0, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 100);
        BattleUnit healer = Unit(1, healerDefinition.Id, BattleSide.Defender, hitpoints: 30);
        BattleUnit defender = Unit(2, defenderDefinition.Id, BattleSide.Defender, hitpoints: 20);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(healerDefinition)
            .WithDefinition(defenderDefinition)
            .WithAttacker(attacker, new GridPosition(0, 0))
            .WithDefender(healer, new GridPosition(1, 0))
            .WithDefender(defender, new GridPosition(0, 0))
            .Build();

        engine.CheckCommand(new BattleAiActionCommand(CanUseItems: true), [
            new BattleUnitWaitedEvent(attacker.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(healer.Id, BattleUnitTurnType.Normal))
        ]);

        engine.CheckCommand(new BattleAiActionCommand(CanUseItems: true), [
            new BattleUnitWaitedEvent(healer.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(defender.Id, BattleUnitTurnType.Normal))
        ]);

        engine.CheckCommand(new BattleAiActionCommand(CanUseItems: true), [
            new BattleUnitAttackEvent(defender.Id, new BattleAttackUnitTarget(attacker.Id), [defenderDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(defender.Id, attacker.Id, defenderDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(defender.Id, attacker.Id, defenderDefinition.Attack.Id, 5, 0),
            new BattleUnitTurnEndingEvent(defender.Id),
            new BattleUnitTurnEndedEvent(defender.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(attacker.Id, BattleUnitTurnType.Resumed))
        ]);

        engine.CheckCommand(new BattleAiActionCommand(CanUseItems: true), [
            new BattleUnitAttackEvent(attacker.Id, new BattleAttackUnitTarget(defender.Id), [attackerDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(attacker.Id, defender.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, defender.Id, attackerDefinition.Attack.Id, 15, 0),
            new BattleUnitTurnEndingEvent(attacker.Id),
            new BattleUnitTurnEndedEvent(attacker.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(healer.Id, BattleUnitTurnType.Resumed))
        ]);

        engine.CheckCommand(new BattleAiActionCommand(CanUseItems: true), [
            new BattleUnitAttackEvent(healer.Id, new BattleAttackUnitTarget(defender.Id), [healerDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(healer.Id, defender.Id, healerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(healer.Id, defender.Id, healerDefinition.Attack.Id, 0, 0),
            new BattleUnitHealedEvent(defender.Id, 20),
            new BattleUnitTurnEndingEvent(healer.Id),
            new BattleUnitTurnEndedEvent(healer.Id),
            new BattleRoundEndedEvent(),
            new BattleRoundStartedEvent(BattleRound.Normal(2), [new BattleUnitTurn(attacker.Id, BattleUnitTurnType.Normal), new BattleUnitTurn(healer.Id, BattleUnitTurnType.Normal), new BattleUnitTurn(defender.Id, BattleUnitTurnType.Normal)]),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(attacker.Id, BattleUnitTurnType.Normal))
        ]);

        engine.CheckCommand(new BattleAiActionCommand(CanUseItems: true), [
            new BattleUnitWaitedEvent(attacker.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(healer.Id, BattleUnitTurnType.Normal))
        ]);
    }

    [Test]
    public void WaitLethalAttackTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("attacker", maxHitpoints: 100, initiative: 60, damage: 15);
        UnitDefinition healerDefinition = SupportDefinition("healer", UnitAttackType.Heal, heal: 10, summonUnitId: null);
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 20, initiative: 40, damage: 5);

        BattleUnit attacker = Unit(0, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 100);
        BattleUnit healer = Unit(1, healerDefinition.Id, BattleSide.Defender, hitpoints: 30);
        BattleUnit defender = Unit(2, defenderDefinition.Id, BattleSide.Defender, hitpoints: 15);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(healerDefinition)
            .WithDefinition(defenderDefinition)
            .WithAttacker(attacker, new GridPosition(0, 0))
            .WithDefender(healer, new GridPosition(1, 0))
            .WithDefender(defender, new GridPosition(0, 0))
            .Build();

        engine.CheckCommand(new BattleAiActionCommand(CanUseItems: true), [
            new BattleUnitAttackEvent(attacker.Id, new BattleAttackUnitTarget(defender.Id), [attackerDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(attacker.Id, defender.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, defender.Id, attackerDefinition.Attack.Id, 15, 0),
            new BattleUnitDiedEvent(defender.Id),
            new BattleUnitTurnEndingEvent(attacker.Id),
            new BattleUnitTurnEndedEvent(attacker.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(healer.Id, BattleUnitTurnType.Normal))
        ]);
    }

    [Test]
    public void WaitStrongTargetTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("attacker", maxHitpoints: 100, initiative: 60, damage: 10);
        UnitDefinition healerDefinition = SupportDefinition("healer", UnitAttackType.Heal, heal: 10, summonUnitId: null);
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 50, initiative: 40, damage: 5);

        BattleUnit attacker = Unit(0, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 100);
        BattleUnit healer = Unit(1, healerDefinition.Id, BattleSide.Defender, hitpoints: 30);
        BattleUnit defender = Unit(2, defenderDefinition.Id, BattleSide.Defender, hitpoints: 50);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(healerDefinition)
            .WithDefinition(defenderDefinition)
            .WithAttacker(attacker, new GridPosition(0, 0))
            .WithDefender(healer, new GridPosition(1, 0))
            .WithDefender(defender, new GridPosition(0, 0))
            .Build();

        engine.CheckCommand(new BattleAiActionCommand(CanUseItems: true), [
            new BattleUnitAttackEvent(attacker.Id, new BattleAttackUnitTarget(healer.Id), [attackerDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(attacker.Id, healer.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, healer.Id, attackerDefinition.Attack.Id, 10, 0),
            new BattleUnitTurnEndingEvent(attacker.Id),
            new BattleUnitTurnEndedEvent(attacker.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(healer.Id, BattleUnitTurnType.Normal))
        ]);
    }

    [Test]
    public void WaitSmallHealTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("attacker", maxHitpoints: 100, initiative: 60, damage: 15);
        UnitDefinition healerDefinition = SupportDefinition("healer", UnitAttackType.Heal, heal: 10, summonUnitId: null) with
        {
            Wards = [new UnitAttackSourceWard(UnitAttackSource.Weapon, UnitWardCategory.Always)]
        };
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 20, initiative: 40, damage: 5);

        BattleUnit attacker = Unit(0, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 100);
        BattleUnit healer = Unit(1, healerDefinition.Id, BattleSide.Defender, hitpoints: 30);
        BattleUnit defender = Unit(2, defenderDefinition.Id, BattleSide.Defender, hitpoints: 20);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(healerDefinition)
            .WithDefinition(defenderDefinition)
            .WithAttacker(attacker, new GridPosition(0, 0))
            .WithDefender(healer, new GridPosition(1, 0))
            .WithDefender(defender, new GridPosition(0, 0))
            .Build();

        engine.CheckCommand(new BattleAiActionCommand(CanUseItems: true), [
            new BattleUnitAttackEvent(attacker.Id, new BattleAttackUnitTarget(defender.Id), [attackerDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(attacker.Id, defender.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, defender.Id, attackerDefinition.Attack.Id, 15, 0),
            new BattleUnitTurnEndingEvent(attacker.Id),
            new BattleUnitTurnEndedEvent(attacker.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(healer.Id, BattleUnitTurnType.Normal))
        ]);
    }

    [Test]
    public void WaitWoundedTargetTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("attacker", maxHitpoints: 100, initiative: 60, damage: 15);
        UnitDefinition healerDefinition = SupportDefinition("healer", UnitAttackType.Heal, heal: 20, summonUnitId: null) with
        {
            Wards = [new UnitAttackSourceWard(UnitAttackSource.Weapon, UnitWardCategory.Always)]
        };
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 40, initiative: 40, damage: 5);

        BattleUnit attacker = Unit(0, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 100);
        BattleUnit healer = Unit(1, healerDefinition.Id, BattleSide.Defender, hitpoints: 30);
        BattleUnit defender = Unit(2, defenderDefinition.Id, BattleSide.Defender, hitpoints: 25);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(healerDefinition)
            .WithDefinition(defenderDefinition)
            .WithAttacker(attacker, new GridPosition(0, 0))
            .WithDefender(healer, new GridPosition(1, 0))
            .WithDefender(defender, new GridPosition(0, 0))
            .Build();

        engine.CheckCommand(new BattleAiActionCommand(CanUseItems: true), [
            new BattleUnitAttackEvent(attacker.Id, new BattleAttackUnitTarget(defender.Id), [attackerDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(attacker.Id, defender.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, defender.Id, attackerDefinition.Attack.Id, 15, 0),
            new BattleUnitTurnEndingEvent(attacker.Id),
            new BattleUnitTurnEndedEvent(attacker.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(healer.Id, BattleUnitTurnType.Normal))
        ]);
    }

    [Test]
    public void WaitAttacksTwiceTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("attacker", maxHitpoints: 100, initiative: 60, damage: 15) with { AttacksTwice = true };
        UnitDefinition healerDefinition = SupportDefinition("healer", UnitAttackType.Heal, heal: 20, summonUnitId: null) with
        {
            Wards = [new UnitAttackSourceWard(UnitAttackSource.Weapon, UnitWardCategory.Always)]
        };
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 20, initiative: 40, damage: 5);

        BattleUnit attacker = Unit(0, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 100);
        BattleUnit healer = Unit(1, healerDefinition.Id, BattleSide.Defender, hitpoints: 30);
        BattleUnit defender = Unit(2, defenderDefinition.Id, BattleSide.Defender, hitpoints: 20);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(healerDefinition)
            .WithDefinition(defenderDefinition)
            .WithAttacker(attacker, new GridPosition(0, 0))
            .WithDefender(healer, new GridPosition(1, 0))
            .WithDefender(defender, new GridPosition(0, 0))
            .Build();

        engine.CheckCommand(new BattleAiActionCommand(CanUseItems: true), [
            new BattleUnitAttackEvent(attacker.Id, new BattleAttackUnitTarget(defender.Id), [attackerDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(attacker.Id, defender.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, defender.Id, attackerDefinition.Attack.Id, 15, 0),
            new BattleUnitTurnEndingEvent(attacker.Id),
            new BattleUnitTurnEndedEvent(attacker.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(attacker.Id, BattleUnitTurnType.SecondAttack))
        ]);

        engine.CheckCommand(new BattleAiActionCommand(CanUseItems: true), [
            new BattleUnitAttackEvent(attacker.Id, new BattleAttackUnitTarget(defender.Id), [attackerDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(attacker.Id, defender.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, defender.Id, attackerDefinition.Attack.Id, 15, 0),
            new BattleUnitDiedEvent(defender.Id),
            new BattleUnitTurnEndingEvent(attacker.Id),
            new BattleUnitTurnEndedEvent(attacker.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(healer.Id, BattleUnitTurnType.Normal))
        ]);
    }

    [Test]
    public void WaitWoundedAttackerTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("attacker", maxHitpoints: 100, initiative: 60, damage: 15);
        UnitDefinition healerDefinition = SupportDefinition("healer", UnitAttackType.Heal, heal: 20, summonUnitId: null) with
        {
            Wards = [new UnitAttackSourceWard(UnitAttackSource.Weapon, UnitWardCategory.Always)]
        };
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 20, initiative: 40, damage: 5);

        BattleUnit attacker = Unit(0, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 5);
        BattleUnit healer = Unit(1, healerDefinition.Id, BattleSide.Defender, hitpoints: 30);
        BattleUnit defender = Unit(2, defenderDefinition.Id, BattleSide.Defender, hitpoints: 20);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(healerDefinition)
            .WithDefinition(defenderDefinition)
            .WithAttacker(attacker, new GridPosition(0, 0))
            .WithDefender(healer, new GridPosition(1, 0))
            .WithDefender(defender, new GridPosition(0, 0))
            .Build();

        engine.CheckCommand(new BattleAiActionCommand(CanUseItems: true), [
            new BattleUnitAttackEvent(attacker.Id, new BattleAttackUnitTarget(defender.Id), [attackerDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(attacker.Id, defender.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, defender.Id, attackerDefinition.Attack.Id, 15, 0),
            new BattleUnitTurnEndingEvent(attacker.Id),
            new BattleUnitTurnEndedEvent(attacker.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(healer.Id, BattleUnitTurnType.Normal))
        ]);
    }

    [Test]
    public void WaitUnreachableAttackerTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("attacker", maxHitpoints: 100, initiative: 60, damage: 15);
        UnitDefinition guardDefinition = TestHelpers.SimpleUnitDefinition("guard", maxHitpoints: 100, initiative: 10, damage: 5);
        UnitDefinition healerDefinition = SupportDefinition("healer", UnitAttackType.Heal, heal: 20, summonUnitId: null) with
        {
            Wards = [new UnitAttackSourceWard(UnitAttackSource.Weapon, UnitWardCategory.Always)]
        };
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 20, initiative: 40, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("defender"), initiative: 40, damage: 5, accuracy: 100, reach: UnitAttackReach.Adjacent)
        };

        BattleUnit attacker = Unit(0, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 5);
        BattleUnit guard = Unit(1, guardDefinition.Id, BattleSide.Attacker, hitpoints: 100);
        BattleUnit healer = Unit(2, healerDefinition.Id, BattleSide.Defender, hitpoints: 30);
        BattleUnit defender = Unit(3, defenderDefinition.Id, BattleSide.Defender, hitpoints: 20);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(guardDefinition)
            .WithDefinition(healerDefinition)
            .WithDefinition(defenderDefinition)
            .WithAttacker(attacker, new GridPosition(1, 0))
            .WithAttacker(guard, new GridPosition(0, 0))
            .WithDefender(healer, new GridPosition(1, 0))
            .WithDefender(defender, new GridPosition(0, 0))
            .Build();

        engine.CheckCommand(new BattleAiActionCommand(CanUseItems: true), [
            new BattleUnitWaitedEvent(attacker.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(healer.Id, BattleUnitTurnType.Normal))
        ]);
    }

    [Test]
    public void WaitHealTest()
    {
        UnitDefinition healerDefinition = SupportDefinition("healer", UnitAttackType.Heal, heal: 10, summonUnitId: null) with
        {
            Wards = [new UnitAttackSourceWard(UnitAttackSource.Weapon, UnitWardCategory.Always)]
        };
        UnitDefinition allyDefinition = TestHelpers.SimpleUnitDefinition("ally", maxHitpoints: 25, initiative: 40, damage: 5);
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 100, initiative: 30, damage: 10);

        BattleUnit healer = Unit(0, healerDefinition.Id, BattleSide.Attacker, hitpoints: 30);
        BattleUnit ally = Unit(1, allyDefinition.Id, BattleSide.Attacker, hitpoints: 25);
        BattleUnit defender = Unit(2, defenderDefinition.Id, BattleSide.Defender, hitpoints: 100);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(healerDefinition)
            .WithDefinition(allyDefinition)
            .WithDefinition(defenderDefinition)
            .WithAttacker(healer, new GridPosition(1, 0))
            .WithAttacker(ally, new GridPosition(0, 0))
            .WithDefender(defender, new GridPosition(0, 0))
            .Build();

        engine.CheckCommand(new BattleAiActionCommand(CanUseItems: true), [
            new BattleUnitWaitedEvent(healer.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(ally.Id, BattleUnitTurnType.Normal))
        ]);

        engine.CheckCommand(new BattleAiActionCommand(CanUseItems: true), [
            new BattleUnitAttackEvent(ally.Id, new BattleAttackUnitTarget(defender.Id), [allyDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(ally.Id, defender.Id, allyDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(ally.Id, defender.Id, allyDefinition.Attack.Id, 5, 0),
            new BattleUnitTurnEndingEvent(ally.Id),
            new BattleUnitTurnEndedEvent(ally.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(defender.Id, BattleUnitTurnType.Normal))
        ]);

        engine.CheckCommand(new BattleAiActionCommand(CanUseItems: true), [
            new BattleUnitAttackEvent(defender.Id, new BattleAttackUnitTarget(ally.Id), [defenderDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(defender.Id, ally.Id, defenderDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(defender.Id, ally.Id, defenderDefinition.Attack.Id, 10, 0),
            new BattleUnitTurnEndingEvent(defender.Id),
            new BattleUnitTurnEndedEvent(defender.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(healer.Id, BattleUnitTurnType.Resumed))
        ]);

        engine.CheckCommand(new BattleAiActionCommand(CanUseItems: true), [
            new BattleUnitAttackEvent(healer.Id, new BattleAttackUnitTarget(ally.Id), [healerDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(healer.Id, ally.Id, healerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(healer.Id, ally.Id, healerDefinition.Attack.Id, 0, 0),
            new BattleUnitHealedEvent(ally.Id, 25),
            new BattleUnitTurnEndingEvent(healer.Id),
            new BattleUnitTurnEndedEvent(healer.Id),
            new BattleRoundEndedEvent(),
            new BattleRoundStartedEvent(BattleRound.Normal(2), [new BattleUnitTurn(healer.Id, BattleUnitTurnType.Normal), new BattleUnitTurn(ally.Id, BattleUnitTurnType.Normal), new BattleUnitTurn(defender.Id, BattleUnitTurnType.Normal)]),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(healer.Id, BattleUnitTurnType.Normal))
        ]);
    }

    [Test]
    public void WaitHealThreatenedTest()
    {
        UnitDefinition healerDefinition = SupportDefinition("healer", UnitAttackType.Heal, heal: 10, summonUnitId: null);
        UnitDefinition allyDefinition = TestHelpers.SimpleUnitDefinition("ally", maxHitpoints: 20, initiative: 40, damage: 5);
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 100, initiative: 30, damage: 30);

        BattleUnit healer = Unit(0, healerDefinition.Id, BattleSide.Attacker, hitpoints: 30);
        BattleUnit ally = Unit(1, allyDefinition.Id, BattleSide.Attacker, hitpoints: 20);
        BattleUnit defender = Unit(2, defenderDefinition.Id, BattleSide.Defender, hitpoints: 100);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(healerDefinition)
            .WithDefinition(allyDefinition)
            .WithDefinition(defenderDefinition)
            .WithAttacker(healer, new GridPosition(1, 0))
            .WithAttacker(ally, new GridPosition(0, 0))
            .WithDefender(defender, new GridPosition(0, 0))
            .Build();

        engine.CheckCommand(new BattleAiActionCommand(CanUseItems: true), [
            new BattleUnitDefendedEvent(healer.Id),
            new BattleUnitTurnEndingEvent(healer.Id),
            new BattleUnitTurnEndedEvent(healer.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(ally.Id, BattleUnitTurnType.Normal))
        ]);
    }

    [Test]
    public void SummonTargetTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("attacker", maxHitpoints: 100, initiative: 50, damage: 5);
        UnitDefinition summonerDefinition = TestHelpers.SimpleUnitDefinition("summoner", maxHitpoints: 50, initiative: 40, damage: 1);
        UnitDefinition summonedDefinition = TestHelpers.SimpleUnitDefinition("summoned", maxHitpoints: 10, initiative: 30, damage: 1);

        BattleUnit attacker = Unit(0, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 100);
        BattleUnit summoner = Unit(1, summonerDefinition.Id, BattleSide.Defender, hitpoints: 50);
        BattleUnit summoned = Unit(2, summonedDefinition.Id, BattleSide.Defender, hitpoints: 10) with { SummonerId = summoner.Id };

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(summonerDefinition)
            .WithDefinition(summonedDefinition)
            .WithAttacker(attacker, new GridPosition(0, 0))
            .WithDefender(summoner, new GridPosition(0, 0))
            .WithDefender(summoned, new GridPosition(0, 1))
            .Build();

        engine.CheckCommand(new BattleAiActionCommand(CanUseItems: true), [
            new BattleUnitAttackEvent(attacker.Id, new BattleAttackUnitTarget(summoner.Id), [attackerDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(attacker.Id, summoner.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, summoner.Id, attackerDefinition.Attack.Id, 5, 0),
            new BattleUnitTurnEndingEvent(attacker.Id),
            new BattleUnitTurnEndedEvent(attacker.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(summoner.Id, BattleUnitTurnType.Normal))
        ]);
    }

    [Test]
    public void StrongAttackBeforePotionTest()
    {
        UnitDefinition leaderDefinition = LeaderDefinition("leader", damage: 120);
        UnitDefinition allyDefinition = TestHelpers.SimpleUnitDefinition("ally", maxHitpoints: 100, initiative: 30, damage: 10);
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 500, initiative: 40, damage: 5);
        ItemDefinition potion = PotionDefinition("potion", ItemCategory.PotionHeal, new HealItemEffect(50));

        BattleUnit leader = Unit(0, leaderDefinition.Id, BattleSide.Attacker, hitpoints: 100);
        BattleUnit wounded = Unit(1, allyDefinition.Id, BattleSide.Attacker, hitpoints: 20);
        BattleUnit defender = Unit(2, defenderDefinition.Id, BattleSide.Defender, hitpoints: 500);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(leaderDefinition)
            .WithDefinition(allyDefinition)
            .WithDefinition(defenderDefinition)
            .WithDefinition(potion)
            .WithAttacker(leader, GridPosition.FrontBottom)
            .WithAttacker(wounded, GridPosition.BackBottom)
            .WithDefender(defender, GridPosition.FrontBottom)
            .WithItem(new BattleItem(BattleSide.Attacker, LeaderEquipmentSlot.Battle1, potion.Id, Charges: null, Used: false))
            .Build();

        engine.CheckCommand(new BattleAiActionCommand(CanUseItems: true), [
            new BattleUnitAttackEvent(leader.Id, new BattleAttackUnitTarget(defender.Id), [leaderDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(leader.Id, defender.Id, leaderDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(leader.Id, defender.Id, leaderDefinition.Attack.Id, 120, 0),
            new BattleUnitTurnEndingEvent(leader.Id),
            new BattleUnitTurnEndedEvent(leader.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(defender.Id, BattleUnitTurnType.Normal))
        ]);
    }

    [Test]
    public void HealerTargetTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("attacker", maxHitpoints: 100, initiative: 50, damage: 5);
        UnitDefinition fighterDefinition = TestHelpers.SimpleUnitDefinition("fighter", maxHitpoints: 20, initiative: 40, damage: 1);
        UnitDefinition healerDefinition = TestHelpers.SimpleUnitDefinition("healer", maxHitpoints: 30, initiative: 30, damage: 0) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("healer"), initiative: 30, damage: 0, accuracy: 100, reach: UnitAttackReach.All) with
            {
                Type = UnitAttackType.Heal,
                Heal = 10
            }
        };

        BattleUnit attacker = Unit(0, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 100);
        BattleUnit fighter = Unit(1, fighterDefinition.Id, BattleSide.Defender, hitpoints: 20);
        BattleUnit healer = Unit(2, healerDefinition.Id, BattleSide.Defender, hitpoints: 30);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(fighterDefinition)
            .WithDefinition(healerDefinition)
            .WithAttacker(attacker, GridPosition.FrontCenter)
            .WithDefender(fighter, GridPosition.FrontCenter)
            .WithDefender(healer, GridPosition.BackCenter)
            .Build();

        engine.CheckCommand(new BattleAiActionCommand(CanUseItems: true), [
            new BattleUnitAttackEvent(attacker.Id, new BattleAttackUnitTarget(healer.Id), [attackerDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(attacker.Id, healer.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, healer.Id, attackerDefinition.Attack.Id, 5, 0),
            new BattleUnitTurnEndingEvent(attacker.Id),
            new BattleUnitTurnEndedEvent(attacker.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(fighter.Id, BattleUnitTurnType.Normal))
        ]);
    }

    [Test]
    public void SummonOrbTest()
    {
        UnitDefinition leaderDefinition = LeaderDefinition("leader", damage: 10) with { LeaderAbilities = LeaderAbility.OrbUse };
        UnitDefinition summonedDefinition = TestHelpers.SimpleUnitDefinition("summoned", maxHitpoints: 20, initiative: 35, damage: 8);
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 300, initiative: 40, damage: 50);
        UnitAttackDefinition summonAttack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("summon"), initiative: 50, damage: 0, accuracy: 100, reach: UnitAttackReach.Any) with
        {
            Type = UnitAttackType.Summon,
            SummonUnitIds = [summonedDefinition.Id]
        };
        ItemDefinition orb = AttackItemDefinition("orb", ItemCategory.Orb, summonAttack);

        BattleUnit leader = Unit(0, leaderDefinition.Id, BattleSide.Attacker, hitpoints: 100);
        BattleUnit defender = Unit(1, defenderDefinition.Id, BattleSide.Defender, hitpoints: 300);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(leaderDefinition)
            .WithDefinition(summonedDefinition)
            .WithDefinition(defenderDefinition)
            .WithDefinition(summonAttack)
            .WithDefinition(orb)
            .WithAttacker(leader, GridPosition.FrontBottom)
            .WithDefender(defender, GridPosition.FrontBottom)
            .WithItem(new BattleItem(BattleSide.Attacker, LeaderEquipmentSlot.Battle1, orb.Id, Charges: null, Used: false))
            .Build();

        BattleUnitId summonedId = new(2);

        engine.CheckCommand(new BattleAiActionCommand(CanUseItems: true), [
            new BattleItemUsedEvent(BattleSide.Attacker, LeaderEquipmentSlot.Battle1, orb.Id, leader.Id, new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontCenter)),
            new BattleUnitSummonedEvent(summonedId, summonedDefinition.Id, BattleSide.Attacker, GridPosition.FrontCenter, 20, 1, leader.Id),
            new BattleUnitTurnEndingEvent(leader.Id),
            new BattleUnitTurnEndedEvent(leader.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(defender.Id, BattleUnitTurnType.Normal))
        ]);
    }

    [Test]
    public void SummonOrbSamePowerTest()
    {
        UnitDefinition leaderDefinition = LeaderDefinition("leader", damage: 10) with { LeaderAbilities = LeaderAbility.OrbUse };
        UnitDefinition summonedDefinition = TestHelpers.SimpleUnitDefinition("summoned", maxHitpoints: 20, initiative: 35, damage: 8);
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 100, initiative: 40, damage: 10);
        UnitAttackDefinition summonAttack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("summon"), initiative: 50, damage: 0, accuracy: 100, reach: UnitAttackReach.Any) with
        {
            Type = UnitAttackType.Summon,
            SummonUnitIds = [summonedDefinition.Id]
        };
        ItemDefinition orb = AttackItemDefinition("orb", ItemCategory.Orb, summonAttack);

        BattleUnit leader = Unit(0, leaderDefinition.Id, BattleSide.Attacker, hitpoints: 100);
        BattleUnit defender = Unit(1, defenderDefinition.Id, BattleSide.Defender, hitpoints: 100);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(leaderDefinition)
            .WithDefinition(summonedDefinition)
            .WithDefinition(defenderDefinition)
            .WithDefinition(summonAttack)
            .WithDefinition(orb)
            .WithAttacker(leader, GridPosition.FrontBottom)
            .WithDefender(defender, GridPosition.FrontBottom)
            .WithItem(new BattleItem(BattleSide.Attacker, LeaderEquipmentSlot.Battle1, orb.Id, Charges: null, Used: false))
            .Build();

        engine.CheckCommand(new BattleAiActionCommand(CanUseItems: true), [
            new BattleUnitAttackEvent(leader.Id, new BattleAttackUnitTarget(defender.Id), [leaderDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(leader.Id, defender.Id, leaderDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(leader.Id, defender.Id, leaderDefinition.Attack.Id, 10, 0),
            new BattleUnitTurnEndingEvent(leader.Id),
            new BattleUnitTurnEndedEvent(leader.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(defender.Id, BattleUnitTurnType.Normal))
        ]);
    }

    [Test]
    public void SummonOrbForbiddenTest()
    {
        UnitDefinition leaderDefinition = LeaderDefinition("leader", damage: 10) with { LeaderAbilities = LeaderAbility.OrbUse };
        UnitDefinition summonedDefinition = TestHelpers.SimpleUnitDefinition("summoned", maxHitpoints: 20, initiative: 35, damage: 8);
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 300, initiative: 40, damage: 50);
        UnitAttackDefinition summonAttack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("summon"), initiative: 50, damage: 0, accuracy: 100, reach: UnitAttackReach.Any) with
        {
            Type = UnitAttackType.Summon,
            SummonUnitIds = [summonedDefinition.Id]
        };
        ItemDefinition orb = AttackItemDefinition("orb", ItemCategory.Orb, summonAttack);

        BattleUnit leader = Unit(0, leaderDefinition.Id, BattleSide.Attacker, hitpoints: 100);
        BattleUnit defender = Unit(1, defenderDefinition.Id, BattleSide.Defender, hitpoints: 300);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(leaderDefinition)
            .WithDefinition(summonedDefinition)
            .WithDefinition(defenderDefinition)
            .WithDefinition(summonAttack)
            .WithDefinition(orb)
            .WithAttacker(leader, GridPosition.FrontBottom)
            .WithDefender(defender, GridPosition.FrontBottom)
            .WithItem(new BattleItem(BattleSide.Attacker, LeaderEquipmentSlot.Battle1, orb.Id, Charges: null, Used: false))
            .Build();

        engine.CheckCommand(new BattleAiActionCommand(CanUseItems: false), [
            new BattleUnitAttackEvent(leader.Id, new BattleAttackUnitTarget(defender.Id), [leaderDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(leader.Id, defender.Id, leaderDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(leader.Id, defender.Id, leaderDefinition.Attack.Id, 10, 0),
            new BattleUnitTurnEndingEvent(leader.Id),
            new BattleUnitTurnEndedEvent(leader.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(defender.Id, BattleUnitTurnType.Normal))
        ]);
    }

    [Test]
    public void DamageTalismanTest()
    {
        UnitDefinition leaderDefinition = LeaderDefinition("leader", damage: 10) with { LeaderAbilities = LeaderAbility.TalismanUse };
        UnitDefinition strongDefinition = TestHelpers.SimpleUnitDefinition("strong", maxHitpoints: 300, initiative: 40, damage: 50);
        UnitDefinition weakDefinition = TestHelpers.SimpleUnitDefinition("weak", maxHitpoints: 20, initiative: 30, damage: 1);
        UnitAttackDefinition fireAttack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("fire"), initiative: 50, damage: 25, accuracy: 100, reach: UnitAttackReach.All) with
        {
            Source = UnitAttackSource.Fire
        };
        ItemDefinition talisman = AttackItemDefinition("talisman", ItemCategory.Talisman, fireAttack);

        BattleUnit leader = Unit(0, leaderDefinition.Id, BattleSide.Attacker, hitpoints: 100);
        BattleUnit strong = Unit(1, strongDefinition.Id, BattleSide.Defender, hitpoints: 300);
        BattleUnit weak = Unit(2, weakDefinition.Id, BattleSide.Defender, hitpoints: 20);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(leaderDefinition)
            .WithDefinition(strongDefinition)
            .WithDefinition(weakDefinition)
            .WithDefinition(fireAttack)
            .WithDefinition(talisman)
            .WithAttacker(leader, GridPosition.FrontBottom)
            .WithDefender(strong, GridPosition.FrontBottom)
            .WithDefender(weak, GridPosition.BackBottom)
            .WithItem(new BattleItem(BattleSide.Attacker, LeaderEquipmentSlot.Battle1, talisman.Id, Charges: 5, Used: false))
            .Build();

        engine.CheckCommand(new BattleAiActionCommand(CanUseItems: true), [
            new BattleItemUsedEvent(BattleSide.Attacker, LeaderEquipmentSlot.Battle1, talisman.Id, leader.Id, new BattleAttackUnitTarget(weak.Id)),
            new BattleUnitAttackedEvent(leader.Id, weak.Id, fireAttack.Id),
            new BattleUnitAttackHitEvent(leader.Id, weak.Id, fireAttack.Id, 25, 0),
            new BattleUnitDiedEvent(weak.Id),
            new BattleUnitAttackedEvent(leader.Id, strong.Id, fireAttack.Id),
            new BattleUnitAttackHitEvent(leader.Id, strong.Id, fireAttack.Id, 25, 0),
            new BattleUnitTurnEndingEvent(leader.Id),
            new BattleUnitTurnEndedEvent(leader.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(strong.Id, BattleUnitTurnType.Normal))
        ]);
    }

    [Test]
    public void ParalyzeTalismanTest()
    {
        UnitDefinition leaderDefinition = LeaderDefinition("leader", damage: 10) with { LeaderAbilities = LeaderAbility.TalismanUse };
        UnitDefinition strongDefinition = TestHelpers.SimpleUnitDefinition("strong", maxHitpoints: 300, initiative: 30, damage: 50);
        UnitDefinition weakDefinition = TestHelpers.SimpleUnitDefinition("weak", maxHitpoints: 50, initiative: 40, damage: 1);
        UnitAttackDefinition paralyzeAttack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("paralyze"), initiative: 50, damage: 0, accuracy: 100, reach: UnitAttackReach.Any) with
        {
            Type = UnitAttackType.Paralyze,
            Source = UnitAttackSource.Mind,
            Level = 1
        };
        ItemDefinition talisman = AttackItemDefinition("talisman", ItemCategory.Talisman, paralyzeAttack);

        BattleUnit leader = Unit(0, leaderDefinition.Id, BattleSide.Attacker, hitpoints: 100);
        BattleUnit strong = Unit(1, strongDefinition.Id, BattleSide.Defender, hitpoints: 300);
        BattleUnit weak = Unit(2, weakDefinition.Id, BattleSide.Defender, hitpoints: 50);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(leaderDefinition)
            .WithDefinition(strongDefinition)
            .WithDefinition(weakDefinition)
            .WithDefinition(paralyzeAttack)
            .WithDefinition(talisman)
            .WithAttacker(leader, GridPosition.FrontBottom)
            .WithDefender(strong, GridPosition.FrontBottom)
            .WithDefender(weak, GridPosition.FrontCenter)
            .WithItem(new BattleItem(BattleSide.Attacker, LeaderEquipmentSlot.Battle1, talisman.Id, Charges: 5, Used: false))
            .Build();

        engine.CheckCommand(new BattleAiActionCommand(CanUseItems: true), [
            new BattleItemUsedEvent(BattleSide.Attacker, LeaderEquipmentSlot.Battle1, talisman.Id, leader.Id, new BattleAttackUnitTarget(strong.Id)),
            new BattleUnitAttackedEvent(leader.Id, strong.Id, paralyzeAttack.Id),
            new BattleUnitAttackHitEvent(leader.Id, strong.Id, paralyzeAttack.Id, 0, 0),
            new BattleUnitEffectAppliedEvent(leader.Id, strong.Id, new BattleParalyzeStatusEffect(1)),
            new BattleUnitTurnEndingEvent(leader.Id),
            new BattleUnitTurnEndedEvent(leader.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(weak.Id, BattleUnitTurnType.Normal))
        ]);
    }

    [Test]
    public void KillBeforeTalismanTest()
    {
        UnitDefinition leaderDefinition = LeaderDefinition("leader", damage: 10) with { LeaderAbilities = LeaderAbility.TalismanUse };
        UnitDefinition strongDefinition = TestHelpers.SimpleUnitDefinition("strong", maxHitpoints: 300, initiative: 40, damage: 50);
        UnitDefinition weakDefinition = TestHelpers.SimpleUnitDefinition("weak", maxHitpoints: 10, initiative: 30, damage: 1);
        UnitAttackDefinition paralyzeAttack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("paralyze"), initiative: 50, damage: 0, accuracy: 100, reach: UnitAttackReach.Any) with
        {
            Type = UnitAttackType.Paralyze,
            Source = UnitAttackSource.Mind,
            Level = 1
        };
        ItemDefinition talisman = AttackItemDefinition("talisman", ItemCategory.Talisman, paralyzeAttack);

        BattleUnit leader = Unit(0, leaderDefinition.Id, BattleSide.Attacker, hitpoints: 100);
        BattleUnit strong = Unit(1, strongDefinition.Id, BattleSide.Defender, hitpoints: 300);
        BattleUnit weak = Unit(2, weakDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(leaderDefinition)
            .WithDefinition(strongDefinition)
            .WithDefinition(weakDefinition)
            .WithDefinition(paralyzeAttack)
            .WithDefinition(talisman)
            .WithAttacker(leader, GridPosition.FrontBottom)
            .WithDefender(strong, GridPosition.FrontBottom)
            .WithDefender(weak, GridPosition.FrontCenter)
            .WithItem(new BattleItem(BattleSide.Attacker, LeaderEquipmentSlot.Battle1, talisman.Id, Charges: 5, Used: false))
            .Build();

        engine.CheckCommand(new BattleAiActionCommand(CanUseItems: true), [
            new BattleUnitAttackEvent(leader.Id, new BattleAttackUnitTarget(weak.Id), [leaderDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(leader.Id, weak.Id, leaderDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(leader.Id, weak.Id, leaderDefinition.Attack.Id, 10, 0),
            new BattleUnitDiedEvent(weak.Id),
            new BattleUnitTurnEndingEvent(leader.Id),
            new BattleUnitTurnEndedEvent(leader.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(strong.Id, BattleUnitTurnType.Normal))
        ]);
    }

    [Test]
    public void TransformedAttacksTest()
    {
        UnitAttackDefinition bite = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("bite"), initiative: 50, damage: 9, accuracy: 100, reach: UnitAttackReach.Any);
        UnitDefinition humanDefinition = TestHelpers.SimpleUnitDefinition("human", maxHitpoints: 30, initiative: 50, damage: 0) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("human"), initiative: 50, damage: 0, accuracy: 100, reach: UnitAttackReach.Any) with
            {
                Type = UnitAttackType.TransformSelf,
                TransformUnitIds = [new UnitDefinitionId("wolf")]
            }
        };
        UnitDefinition wolfDefinition = TestHelpers.SimpleUnitDefinition("wolf", maxHitpoints: 50, initiative: 50, damage: 0) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("wolf"), initiative: 50, damage: 0, accuracy: 100, reach: UnitAttackReach.Any) with
            {
                Type = UnitAttackType.TransformSelf,
                TransformUnitIds = [humanDefinition.Id],
                AlternativeAttackId = bite.Id
            }
        };
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 20, initiative: 40, damage: 5);

        BattleUnit attacker = Unit(0, wolfDefinition.Id, BattleSide.Attacker, hitpoints: 50) with
        {
            StatusEffects = [new BattleTransformStatusEffect(BattleTransformType.TransformSelf, humanDefinition.Id, 1, null)]
        };
        BattleUnit defender = Unit(1, defenderDefinition.Id, BattleSide.Defender, hitpoints: 20);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(humanDefinition)
            .WithDefinition(wolfDefinition)
            .WithDefinition(defenderDefinition)
            .WithDefinition(bite)
            .WithAttacker(attacker, new GridPosition(0, 0))
            .WithDefender(defender, new GridPosition(0, 0))
            .Build();

        engine.CheckCommand(new BattleAiActionCommand(CanUseItems: true), [
            new BattleUnitAttackEvent(attacker.Id, new BattleAttackUnitTarget(defender.Id), [bite.Id]),
            new BattleUnitAttackedEvent(attacker.Id, defender.Id, bite.Id),
            new BattleUnitAttackHitEvent(attacker.Id, defender.Id, bite.Id, 9, 0),
            new BattleUnitTurnEndingEvent(attacker.Id),
            new BattleUnitTurnEndedEvent(attacker.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(defender.Id, BattleUnitTurnType.Normal))
        ]);
    }

    [Test]
    public void TransformIntoTest()
    {
        UnitDefinition doppelgangerDefinition = TestHelpers.SimpleUnitDefinition("doppelganger", maxHitpoints: 60, initiative: 50, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("doppelganger"), initiative: 50, damage: 5, accuracy: 100, reach: UnitAttackReach.Any) with
            {
                Type = UnitAttackType.Doppelganger,
                IsInfinite = true
            }
        };
        UnitDefinition leaderDefinition = LeaderDefinition("leader", damage: 30);
        UnitDefinition championDefinition = TestHelpers.SimpleUnitDefinition("champion", maxHitpoints: 200, initiative: 40, damage: 60);

        BattleUnit doppelganger = Unit(0, doppelgangerDefinition.Id, BattleSide.Attacker, hitpoints: 60);
        BattleUnit leader = Unit(1, leaderDefinition.Id, BattleSide.Defender, hitpoints: 100) with { Level = 6 };
        BattleUnit champion = Unit(2, championDefinition.Id, BattleSide.Defender, hitpoints: 200);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(doppelgangerDefinition)
            .WithDefinition(leaderDefinition)
            .WithDefinition(championDefinition)
            .WithDefinition(new UnitDynamicUpgradeDefinition(
                leaderDefinition.Id,
                UpgradeChangeLevel: 10,
                UnitDynamicUpgrade.Empty with { Damage = 10 },
                UnitDynamicUpgrade.Empty))
            .WithAttacker(doppelganger, new GridPosition(0, 0))
            .WithDefender(leader, new GridPosition(0, 0))
            .WithDefender(champion, new GridPosition(0, 1))
            .Build();

        engine.CheckCommand(new BattleAiActionCommand(CanUseItems: true), [
            new BattleUnitAttackEvent(doppelganger.Id, new BattleAttackUnitTarget(champion.Id), [doppelgangerDefinition.Attack.Id]),
            new BattleUnitTransformAppliedEvent(doppelganger.Id, doppelganger.Id, BattleTransformType.Doppelganger, championDefinition.Id, 1, 200, 200, null),
            new BattleUnitTurnEndingEvent(doppelganger.Id),
            new BattleUnitTurnEndedEvent(doppelganger.Id),
            new BattleRoundEndedEvent(),
            new BattleRoundStartedEvent(
                BattleRound.Normal(1),
                [
                    new BattleUnitTurn(leader.Id, BattleUnitTurnType.Normal),
                    new BattleUnitTurn(doppelganger.Id, BattleUnitTurnType.Normal),
                    new BattleUnitTurn(champion.Id, BattleUnitTurnType.Normal)
                ]),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(leader.Id, BattleUnitTurnType.Normal))
        ]);
    }

    [Test]
    public void RetreatImmuneEnemyAloneTest()
    {
        UnitDefinition leaderDefinition = LeaderDefinition("leader", damage: 10) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("leader"), initiative: 60, damage: 10, accuracy: 100, reach: UnitAttackReach.Any) with
            {
                Source = UnitAttackSource.Fire
            }
        };
        UnitDefinition immuneDefinition = TestHelpers.SimpleUnitDefinition("immune", maxHitpoints: 175, initiative: 40, damage: 65) with
        {
            Wards = [new UnitAttackSourceWard(UnitAttackSource.Fire, UnitWardCategory.Always)]
        };

        BattleUnit leader = Unit(0, leaderDefinition.Id, BattleSide.Attacker, hitpoints: 100);
        BattleUnit immune = Unit(1, immuneDefinition.Id, BattleSide.Defender, hitpoints: 175);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(leaderDefinition)
            .WithDefinition(immuneDefinition)
            .WithAttacker(leader, new GridPosition(0, 0))
            .WithDefender(immune, new GridPosition(0, 0))
            .Build();

        engine.CheckCommand(new BattleAiActionCommand(CanUseItems: true), [
            new BattleUnitRetreatingEvent(leader.Id, 1),
            new BattleUnitTurnEndingEvent(leader.Id),
            new BattleUnitTurnEndedEvent(leader.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(immune.Id, BattleUnitTurnType.Normal))
        ]);
    }

    [Test]
    public void RetreatImmuneEnemyLethalTest()
    {
        UnitDefinition leaderDefinition = LeaderDefinition("leader", damage: 10) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("leader"), initiative: 60, damage: 10, accuracy: 100, reach: UnitAttackReach.Any) with
            {
                Source = UnitAttackSource.Fire
            }
        };
        UnitDefinition immuneDefinition = TestHelpers.SimpleUnitDefinition("immune", maxHitpoints: 175, initiative: 40, damage: 65) with
        {
            Wards = [new UnitAttackSourceWard(UnitAttackSource.Fire, UnitWardCategory.Always)]
        };

        BattleUnit leader = Unit(0, leaderDefinition.Id, BattleSide.Attacker, hitpoints: 65);
        BattleUnit immune = Unit(1, immuneDefinition.Id, BattleSide.Defender, hitpoints: 175);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(leaderDefinition)
            .WithDefinition(immuneDefinition)
            .WithAttacker(leader, new GridPosition(0, 0))
            .WithDefender(immune, new GridPosition(0, 0))
            .Build();

        engine.CheckCommand(new BattleAiActionCommand(CanUseItems: true), [
            new BattleUnitRetreatingEvent(leader.Id, 1),
            new BattleUnitTurnEndingEvent(leader.Id),
            new BattleUnitTurnEndedEvent(leader.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(immune.Id, BattleUnitTurnType.Normal))
        ]);
    }

    [Test]
    public void RetreatFearAttackTest()
    {
        UnitDefinition leaderDefinition = LeaderDefinition("leader", damage: 0) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("leader"), initiative: 60, damage: 0, accuracy: 100, reach: UnitAttackReach.Any) with
            {
                Type = UnitAttackType.Fear,
                Source = UnitAttackSource.Mind,
                Level = 1
            }
        };
        UnitDefinition enemyDefinition = TestHelpers.SimpleUnitDefinition("enemy", maxHitpoints: 175, initiative: 40, damage: 65);

        BattleUnit leader = Unit(0, leaderDefinition.Id, BattleSide.Attacker, hitpoints: 100);
        BattleUnit enemy = Unit(1, enemyDefinition.Id, BattleSide.Defender, hitpoints: 175);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(leaderDefinition)
            .WithDefinition(enemyDefinition)
            .WithAttacker(leader, new GridPosition(0, 0))
            .WithDefender(enemy, new GridPosition(0, 0))
            .Build();

        engine.CheckCommand(new BattleAiActionCommand(CanUseItems: true), [
            new BattleUnitAttackEvent(leader.Id, new BattleAttackUnitTarget(enemy.Id), [leaderDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(leader.Id, enemy.Id, leaderDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(leader.Id, enemy.Id, leaderDefinition.Attack.Id, 0, 0),
            new BattleUnitRetreatingEvent(enemy.Id, 1),
            new BattleUnitTurnEndingEvent(leader.Id),
            new BattleUnitTurnEndedEvent(leader.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(enemy.Id, BattleUnitTurnType.Normal)),
            new BattleUnitRetreatedEvent(enemy.Id),
            new BattleUnitTurnEndingEvent(enemy.Id),
            new BattleRoundEndedEvent(),
            new BattleEndedEvent(BattleSide.Attacker),
            new BattleUnitExperienceGainedEvent(leader.Id, 1),
            new BattleUnitExperienceGainedEvent(enemy.Id, 1)
        ]);
    }

    [Test]
    public void TransformSelfReachTest()
    {
        UnitDefinition doppelgangerDefinition = TestHelpers.SimpleUnitDefinition("doppelganger", maxHitpoints: 60, initiative: 50, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("doppelganger"), initiative: 50, damage: 5, accuracy: 100, reach: UnitAttackReach.Any) with
            {
                Type = UnitAttackType.Doppelganger,
                IsInfinite = true
            }
        };
        UnitDefinition guardDefinition = TestHelpers.SimpleUnitDefinition("guard", maxHitpoints: 100, initiative: 10, damage: 10);
        UnitDefinition championDefinition = TestHelpers.SimpleUnitDefinition("champion", maxHitpoints: 200, initiative: 40, damage: 60) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("champion"), initiative: 40, damage: 60, accuracy: 100, reach: UnitAttackReach.Adjacent)
        };
        UnitDefinition archerDefinition = TestHelpers.SimpleUnitDefinition("archer", maxHitpoints: 50, initiative: 30, damage: 40);

        BattleUnit doppelganger = Unit(0, doppelgangerDefinition.Id, BattleSide.Attacker, hitpoints: 60);
        BattleUnit guard = Unit(1, guardDefinition.Id, BattleSide.Attacker, hitpoints: 100);
        BattleUnit champion = Unit(2, championDefinition.Id, BattleSide.Defender, hitpoints: 200);
        BattleUnit archer = Unit(3, archerDefinition.Id, BattleSide.Defender, hitpoints: 50);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(doppelgangerDefinition)
            .WithDefinition(guardDefinition)
            .WithDefinition(championDefinition)
            .WithDefinition(archerDefinition)
            .WithAttacker(doppelganger, GridPosition.BackBottom)
            .WithAttacker(guard, GridPosition.FrontBottom)
            .WithDefender(champion, GridPosition.FrontBottom)
            .WithDefender(archer, GridPosition.BackBottom)
            .Build();

        engine.CheckCommand(new BattleAiActionCommand(CanUseItems: true), [
            new BattleUnitAttackEvent(doppelganger.Id, new BattleAttackUnitTarget(archer.Id), [doppelgangerDefinition.Attack.Id]),
            new BattleUnitTransformAppliedEvent(doppelganger.Id, doppelganger.Id, BattleTransformType.Doppelganger, archerDefinition.Id, 1, 50, 50, null),
            new BattleUnitTurnEndingEvent(doppelganger.Id),
            new BattleUnitTurnEndedEvent(doppelganger.Id),
            new BattleRoundEndedEvent(),
            new BattleRoundStartedEvent(
                BattleRound.Normal(1),
                [
                    new BattleUnitTurn(champion.Id, BattleUnitTurnType.Normal),
                    new BattleUnitTurn(doppelganger.Id, BattleUnitTurnType.Normal),
                    new BattleUnitTurn(archer.Id, BattleUnitTurnType.Normal),
                    new BattleUnitTurn(guard.Id, BattleUnitTurnType.Normal)
                ]),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(champion.Id, BattleUnitTurnType.Normal))
        ]);
    }

    [Test]
    public void KillPriorityTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("attacker", maxHitpoints: 100, initiative: 50, damage: 10);
        UnitDefinition fighterDefinition = TestHelpers.SimpleUnitDefinition("fighter", maxHitpoints: 20, initiative: 40, damage: 1);
        UnitDefinition healerDefinition = TestHelpers.SimpleUnitDefinition("healer", maxHitpoints: 30, initiative: 30, damage: 0) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("healer"), initiative: 30, damage: 0, accuracy: 100, reach: UnitAttackReach.All) with
            {
                Type = UnitAttackType.Heal,
                Heal = 10
            }
        };

        BattleUnit attacker = Unit(0, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 100);
        BattleUnit fighter = Unit(1, fighterDefinition.Id, BattleSide.Defender, hitpoints: 4) with
        {
            StatusEffects = [new BattleFortificationStatusEffect(20), new BattleDefendStatusEffect()]
        };
        BattleUnit healer = Unit(2, healerDefinition.Id, BattleSide.Defender, hitpoints: 30);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(fighterDefinition)
            .WithDefinition(healerDefinition)
            .WithAttacker(attacker, GridPosition.FrontCenter)
            .WithDefender(fighter, GridPosition.FrontCenter)
            .WithDefender(healer, GridPosition.BackCenter)
            .Build();

        engine.CheckCommand(new BattleAiActionCommand(CanUseItems: true), [
            new BattleUnitAttackEvent(attacker.Id, new BattleAttackUnitTarget(fighter.Id), [attackerDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(attacker.Id, fighter.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, fighter.Id, attackerDefinition.Attack.Id, 4, 0),
            new BattleUnitDiedEvent(fighter.Id),
            new BattleUnitTurnEndingEvent(attacker.Id),
            new BattleUnitTurnEndedEvent(attacker.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(healer.Id, BattleUnitTurnType.Normal))
        ]);
    }

    [Test]
    public void RetreatImmuneEnemyWithoutLeaderTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("attacker", maxHitpoints: 100, initiative: 60, damage: 10);
        UnitDefinition immuneDefinition = TestHelpers.SimpleUnitDefinition("immune", maxHitpoints: 100, initiative: 40, damage: 20) with
        {
            Wards = [new UnitAttackSourceWard(UnitAttackSource.Weapon, UnitWardCategory.Always)]
        };

        BattleUnit attacker = Unit(0, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 100);
        BattleUnit immune = Unit(1, immuneDefinition.Id, BattleSide.Defender, hitpoints: 100);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(immuneDefinition)
            .WithAttacker(attacker, new GridPosition(0, 0))
            .WithDefender(immune, new GridPosition(0, 0))
            .Build();

        engine.CheckCommand(new BattleAiActionCommand(CanUseItems: true), [
            new BattleUnitRetreatingEvent(attacker.Id, 1),
            new BattleUnitTurnEndingEvent(attacker.Id),
            new BattleUnitTurnEndedEvent(attacker.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(immune.Id, BattleUnitTurnType.Normal))
        ]);
    }

    [Test]
    public void HealPotionAttacksTwiceTest()
    {
        UnitDefinition leaderDefinition = LeaderDefinition("leader", damage: 10) with { AttacksTwice = true };
        UnitDefinition allyDefinition = TestHelpers.SimpleUnitDefinition("ally", maxHitpoints: 100, initiative: 30, damage: 10);
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 50, initiative: 40, damage: 5);
        ItemDefinition potion = PotionDefinition("potion", ItemCategory.PotionHeal, new HealItemEffect(15));

        BattleUnit leader = Unit(0, leaderDefinition.Id, BattleSide.Attacker, hitpoints: 100);
        BattleUnit wounded = Unit(1, allyDefinition.Id, BattleSide.Attacker, hitpoints: 20);
        BattleUnit defender = Unit(2, defenderDefinition.Id, BattleSide.Defender, hitpoints: 50);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(leaderDefinition)
            .WithDefinition(allyDefinition)
            .WithDefinition(defenderDefinition)
            .WithDefinition(potion)
            .WithAttacker(leader, GridPosition.FrontBottom)
            .WithAttacker(wounded, GridPosition.BackCenter)
            .WithDefender(defender, GridPosition.FrontBottom)
            .WithItem(new BattleItem(BattleSide.Attacker, LeaderEquipmentSlot.Battle1, potion.Id, Charges: null, Used: false))
            .Build();

        engine.CheckCommand(new BattleAiActionCommand(CanUseItems: true), [
            new BattleItemUsedEvent(BattleSide.Attacker, LeaderEquipmentSlot.Battle1, potion.Id, leader.Id, new BattleAttackUnitTarget(wounded.Id)),
            new BattleUnitHealedEvent(wounded.Id, 35),
            new BattleUnitTurnEndingEvent(leader.Id),
            new BattleUnitTurnEndedEvent(leader.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(leader.Id, BattleUnitTurnType.SecondAttack))
        ]);

        engine.CheckCommand(new BattleAiActionCommand(CanUseItems: true), [
            new BattleUnitAttackEvent(leader.Id, new BattleAttackUnitTarget(defender.Id), [leaderDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(leader.Id, defender.Id, leaderDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(leader.Id, defender.Id, leaderDefinition.Attack.Id, 10, 0),
            new BattleUnitTurnEndingEvent(leader.Id),
            new BattleUnitTurnEndedEvent(leader.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(defender.Id, BattleUnitTurnType.Normal))
        ]);
    }

    [Test]
    public void DamageTalismanAttacksTwiceTest()
    {
        UnitDefinition leaderDefinition = LeaderDefinition("leader", damage: 10) with
        {
            AttacksTwice = true,
            LeaderAbilities = LeaderAbility.TalismanUse
        };
        UnitDefinition strongDefinition = TestHelpers.SimpleUnitDefinition("strong", maxHitpoints: 300, initiative: 40, damage: 50);
        UnitDefinition weakDefinition = TestHelpers.SimpleUnitDefinition("weak", maxHitpoints: 20, initiative: 30, damage: 1);
        UnitAttackDefinition fireAttack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("fire"), initiative: 50, damage: 25, accuracy: 100, reach: UnitAttackReach.All) with
        {
            Source = UnitAttackSource.Fire
        };
        ItemDefinition talisman = AttackItemDefinition("talisman", ItemCategory.Talisman, fireAttack);

        BattleUnit leader = Unit(0, leaderDefinition.Id, BattleSide.Attacker, hitpoints: 100);
        BattleUnit strong = Unit(1, strongDefinition.Id, BattleSide.Defender, hitpoints: 300);
        BattleUnit weak = Unit(2, weakDefinition.Id, BattleSide.Defender, hitpoints: 20);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(leaderDefinition)
            .WithDefinition(strongDefinition)
            .WithDefinition(weakDefinition)
            .WithDefinition(fireAttack)
            .WithDefinition(talisman)
            .WithAttacker(leader, GridPosition.FrontBottom)
            .WithDefender(strong, GridPosition.FrontBottom)
            .WithDefender(weak, GridPosition.BackBottom)
            .WithItem(new BattleItem(BattleSide.Attacker, LeaderEquipmentSlot.Battle1, talisman.Id, Charges: 5, Used: false))
            .Build();

        engine.CheckCommand(new BattleAttackCommand(leader.Id, new BattleAttackUnitTarget(strong.Id)), [
            new BattleUnitAttackEvent(leader.Id, new BattleAttackUnitTarget(strong.Id), [leaderDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(leader.Id, strong.Id, leaderDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(leader.Id, strong.Id, leaderDefinition.Attack.Id, 10, 0),
            new BattleUnitTurnEndingEvent(leader.Id),
            new BattleUnitTurnEndedEvent(leader.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(leader.Id, BattleUnitTurnType.SecondAttack))
        ]);

        engine.CheckCommand(new BattleAiActionCommand(CanUseItems: true), [
            new BattleItemUsedEvent(BattleSide.Attacker, LeaderEquipmentSlot.Battle1, talisman.Id, leader.Id, new BattleAttackUnitTarget(weak.Id)),
            new BattleUnitAttackedEvent(leader.Id, strong.Id, fireAttack.Id),
            new BattleUnitAttackHitEvent(leader.Id, strong.Id, fireAttack.Id, 25, 0),
            new BattleUnitAttackedEvent(leader.Id, weak.Id, fireAttack.Id),
            new BattleUnitAttackHitEvent(leader.Id, weak.Id, fireAttack.Id, 25, 0),
            new BattleUnitDiedEvent(weak.Id),
            new BattleUnitTurnEndingEvent(leader.Id),
            new BattleUnitTurnEndedEvent(leader.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(strong.Id, BattleUnitTurnType.Normal))
        ]);
    }
}
