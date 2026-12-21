namespace Gallean.Engine.Tests;

public sealed class BattleHitChanceTests
{
    [Test]
    public void GhostAndThreeDifferentTargetsTest()
    {
        UnitWard mind = new UnitAttackSourceWard(UnitAttackSource.Mind, UnitWardCategory.Once);
        UnitWard paralysis = new UnitAttackClassWard(UnitAttackType.Paralyze, UnitWardCategory.Always);
        UnitDefinition ghost = TestHelpers.SimpleUnitDefinition("ghost", 50, 70, 0) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("hold"), 70, 0, 70, UnitAttackReach.All) with
            {
                Type = UnitAttackType.Paralyze,
                Source = UnitAttackSource.Mind
            }
        };
        UnitDefinition immune = TestHelpers.SimpleUnitDefinition("immune", 40, 50, 10) with { Wards = [mind, paralysis] };
        UnitDefinition warded = TestHelpers.SimpleUnitDefinition("warded", 40, 40, 10) with { Wards = [mind] };
        UnitDefinition spent = TestHelpers.SimpleUnitDefinition("spent", 40, 30, 10) with { Wards = [mind], Armor = 75 };
        BattleUnit actor = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, ghost.Id, BattleSide.Attacker, 50);
        BattleUnit first = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, immune.Id, BattleSide.Defender, 40);
        BattleUnit second = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, warded.Id, BattleSide.Defender, 40);
        BattleUnit third = TestHelpers.SimpleBattleUnit(new BattleUnitId(3), null, spent.Id, BattleSide.Defender, 40) with { ConsumedWards = [mind] };

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(ghost).WithDefinition(immune).WithDefinition(warded).WithDefinition(spent)
            .WithAttacker(actor, GridPosition.FrontCenter)
            .WithDefender(first, GridPosition.FrontTop)
            .WithDefender(second, GridPosition.FrontCenter)
            .WithDefender(third, GridPosition.FrontBottom)
            .WithRandom(new TestSequenceRandomProvider())
            .Build();

        BattleState before = engine.State;
        for (int i = 0; i < 2; i++)
        {
            var preview = engine.DispatchCommand(new BattleGetAttackInfoCommand(actor.Id) { IncludeChances = true }, dryRun: true);
            var chances = preview.Data!.AttackInfos.Single(info => info.Target == new BattleAttackUnitTarget(first.Id)).Chances;
            Assert.That(chances, Has.Length.EqualTo(3));
            Assert.That(chances.All(chance => chance.Damage is null), Is.True);
            Assert.That(chances.Single(c => c.TargetId == first.Id).Block, Is.EqualTo(paralysis));
            Assert.That(chances.Single(c => c.TargetId == second.Id).Block, Is.EqualTo(mind));
            Assert.That(chances.Single(c => c.TargetId == third.Id).Percent, Is.EqualTo(83.47m));
            Assert.That(chances.Where(c => c.Block is not null).Select(c => c.Percent), Is.All.EqualTo(0m));
            Assert.That(engine.State, Is.SameAs(before));
        }
    }

    [Test]
    public void SecondaryImmunityDoesNotBlockPrimaryTest()
    {
        UnitWard paralysis = new UnitAttackClassWard(UnitAttackType.Paralyze, UnitWardCategory.Always);
        UnitDefinition attacker = TestHelpers.SimpleUnitDefinition("attacker", 50, 70, 10) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("hit"), 70, 10, 80, UnitAttackReach.Any),
            SecondaryAttack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("hold"), 70, 0, 70, UnitAttackReach.Any) with
            {
                Type = UnitAttackType.Paralyze,
                Source = UnitAttackSource.Mind
            }
        };
        UnitDefinition defender = TestHelpers.SimpleUnitDefinition("immune", 40, 50, 10) with { Wards = [paralysis] };
        BattleUnit actor = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attacker.Id, BattleSide.Attacker, 50);
        BattleUnit target = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, defender.Id, BattleSide.Defender, 40);
        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attacker).WithDefinition(defender)
            .WithAttacker(actor, GridPosition.FrontCenter)
            .WithDefender(target, GridPosition.FrontTop)
            .WithRandom(new TestSequenceRandomProvider())
            .Build();

        var preview = engine.DispatchCommand(new BattleGetAttackInfoCommand(actor.Id) { IncludeChances = true }, dryRun: true);
        var chances = preview.Data!.AttackInfos.Single(info => info.Target == new BattleAttackUnitTarget(target.Id)).Chances;
        Assert.That(chances, Has.Length.EqualTo(2));
        Assert.That(chances[0].Percent, Is.EqualTo(92.97m));
        Assert.That(chances[0].Damage, Is.EqualTo(new BattleHitChance.DamageRange(10, 10)));
        Assert.That(chances[1].Damage, Is.Null);
        Assert.That(chances[1].IsFollowUp, Is.True);
        Assert.That(chances[1].Block, Is.EqualTo(paralysis));
    }

    [TestCase(0, 50, null)]
    [TestCase(50, 50, 100)]
    [TestCase(100, 100, null)]
    public void PiercingAttackMayBypassCoverTest(int pierce, int lower, int? upper)
    {
        UnitModifierDefinition cover = TestHelpers.SimpleModifier("cover") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { AttackProtectionPercent = 50 }
        };
        UnitAttackReach reach = UnitAttackReach.Any with { Area = new UnitAttackArea.Pierce(pierce, UnitAttackArea.Target), MaxTargets = 2 };
        UnitDefinition attacker = TestHelpers.SimpleUnitDefinition("archer", 50, 70, 10) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("arrow"), 70, 10, 100, reach)
        };
        UnitDefinition defender = TestHelpers.SimpleUnitDefinition("defender", 40, 50, 10);
        BattleUnit actor = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attacker.Id, BattleSide.Attacker, 50);
        BattleUnit front = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, defender.Id, BattleSide.Defender, 40) with
        {
            Modifiers = [UnitModifier.Permanent(cover.Id)]
        };
        BattleUnit back = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, defender.Id, BattleSide.Defender, 40);
        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attacker).WithDefinition(defender).WithDefinition(cover)
            .WithAttacker(actor, GridPosition.FrontCenter)
            .WithDefender(front, GridPosition.FrontCenter)
            .WithDefender(back, GridPosition.BackCenter)
            .WithRandom(new TestSequenceRandomProvider())
            .Build();

        var preview = engine.DispatchCommand(new BattleGetAttackInfoCommand(actor.Id) { IncludeChances = true }, dryRun: true);
        var chance = preview.Data!.AttackInfos.Single(info => info.Target == new BattleAttackUnitTarget(back.Id)).Chances.Single();
        Assert.That(chance.TargetId, Is.EqualTo(back.Id));
        Assert.That(chance.Percent, Is.EqualTo(lower));
        Assert.That(chance.UpperPercent, Is.EqualTo(upper));
    }

    [TestCase(false, 0, 10, 13)]
    [TestCase(true, 50, 10, 25)]
    [TestCase(true, 100, 20, 25)]
    public void DamageRangeIncludesArmorAndCriticalHitsTest(bool critical, int accuracy, int minimum, int maximum)
    {
        UnitDefinition attacker = TestHelpers.SimpleUnitDefinition("attacker", 100, 60, 20) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("attacker"), 60, 20, 80, UnitAttackReach.Any) with
            {
                HasCriticalHit = critical,
                CriticalHitDamagePercent = 50,
                CriticalHitAccuracy = accuracy
            }
        };
        UnitDefinition defender = TestHelpers.SimpleUnitDefinition("defender", 100, 30, 5) with { Armor = 50 };
        BattleUnit actor = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attacker.Id, BattleSide.Attacker, 100);
        BattleUnit target = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, defender.Id, BattleSide.Defender, 100);
        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attacker)
            .WithDefinition(defender)
            .WithAttacker(actor, GridPosition.FrontCenter)
            .WithDefender(target, GridPosition.FrontCenter)
            .WithGlobals(new GlobalVariables { BattleInitiativeVariance = 0, BattleDamageVariance = 6 })
            .WithRandom(new TestSequenceRandomProvider())
            .Build();

        var preview = engine.DispatchCommand(new BattleGetAttackInfoCommand(actor.Id) { IncludeChances = true }, dryRun: true);
        var chance = preview.Data!.AttackInfos.Single(info => info.Target == new BattleAttackUnitTarget(target.Id)).Chances.Single();

        Assert.That(chance.Damage, Is.EqualTo(new BattleHitChance.DamageRange(minimum, maximum)));
    }

    [TestCase(true, 11, 11)]
    [TestCase(false, 11, 21)]
    public void ShuffledDamageRangeTest(bool split, int minimum, int maximum)
    {
        UnitDefinition attacker = TestHelpers.SimpleUnitDefinition("attacker", 100, 60, 21) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("attacker"), 60, 21, 100, UnitAttackReach.All) with
            {
                DamageRatio = split ? new UnitAttackDamageRatio.Split() : new UnitAttackDamageRatio.Additional(50)
            }
        };
        UnitDefinition defender = TestHelpers.SimpleUnitDefinition("defender", 100, 30, 5);
        UnitDefinition immune = TestHelpers.SimpleUnitDefinition("immune", 100, 20, 5) with
        {
            Wards = [new UnitAttackSourceWard(UnitAttackSource.Weapon, UnitWardCategory.Always)]
        };
        BattleUnit actor = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attacker.Id, BattleSide.Attacker, 100);
        BattleUnit target = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, defender.Id, BattleSide.Defender, 100);
        BattleUnit blocked = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, immune.Id, BattleSide.Defender, 100);
        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attacker)
            .WithDefinition(defender)
            .WithDefinition(immune)
            .WithAttacker(actor, GridPosition.FrontCenter)
            .WithDefender(target, GridPosition.FrontCenter)
            .WithDefender(blocked, GridPosition.FrontBottom)
            .WithRandom(new TestSequenceRandomProvider())
            .Build();

        var preview = engine.DispatchCommand(new BattleGetAttackInfoCommand(actor.Id) { IncludeChances = true }, dryRun: true);
        var chances = preview.Data!.AttackInfos.Single(info => info.Target == new BattleAttackUnitTarget(target.Id)).Chances;

        Assert.That(chances.Single(chance => chance.TargetId == target.Id).Damage, Is.EqualTo(new BattleHitChance.DamageRange(minimum, maximum)));
        Assert.That(chances.Single(chance => chance.TargetId == blocked.Id).Damage, Is.Null);
    }
}
