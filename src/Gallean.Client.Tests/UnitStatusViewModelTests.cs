using Gallean.Common;
using Gallean.Engine;
using Gallean.Engine.Tests;

namespace Gallean.Client.Tests;

public sealed class UnitStatusViewModelTests
{
    [Test]
    public void CreateAllTest()
    {
        UnitModifierViewModel strength = new("+30% damage", TrSpans("turns left: {0:*}", 3), UnitModifierCategory.Potion, UnitModifierType.Boost);
        UnitModifierViewModel swiftness = new("+15% initiative", TrSpans("turns left: {0:*}", 2), UnitModifierCategory.Magic, UnitModifierType.Boost);
        UnitModifierViewModel protection = new("Ward against Fire", TrSpans("until the caster's next turn"), UnitModifierCategory.Magic, UnitModifierType.Boost);
        UnitModifierViewModel curse = new("-20% hit points", TrSpans("turns left: {0:*}", 1), UnitModifierCategory.Magic, UnitModifierType.Weaken);

        IReadOnlyList<UnitStatusViewModel> statuses = UnitStatusViewModel.CreateAll(
            [
                new BattleUnitState.StatusEffect(BattleUnitState.StatusEffectType.Defend),
                new BattleUnitState.StatusEffect(BattleUnitState.StatusEffectType.Poison)
            ],
            [strength, swiftness, curse, protection]);

        Assert.That(statuses, Is.EqualTo(new UnitStatusViewModel[]
        {
            new BattleStatusEffectViewModel(new BattleUnitState.StatusEffect(BattleUnitState.StatusEffectType.Poison)),
            new UnitModifierStatusViewModel(UnitModifierCategory.Magic, UnitModifierType.Weaken, [new UnitModifierViewModel("-20% hit points", TrSpans("turns left: {0:*}", 1), UnitModifierCategory.Magic, UnitModifierType.Weaken)]),
            new BattleStatusEffectViewModel(new BattleUnitState.StatusEffect(BattleUnitState.StatusEffectType.Defend)),
            new UnitModifierStatusViewModel(UnitModifierCategory.Magic, UnitModifierType.Boost,
            [
                new UnitModifierViewModel("+15% initiative", TrSpans("turns left: {0:*}", 2), UnitModifierCategory.Magic, UnitModifierType.Boost),
                new UnitModifierViewModel("Ward against Fire", TrSpans("until the caster's next turn"), UnitModifierCategory.Magic, UnitModifierType.Boost)
            ]),
            new UnitModifierStatusViewModel(UnitModifierCategory.Potion, UnitModifierType.Boost, [new UnitModifierViewModel("+30% damage", TrSpans("turns left: {0:*}", 3), UnitModifierCategory.Potion, UnitModifierType.Boost)])
        }));
    }

    [Test]
    public void ModifierStatusTest()
    {
        UnitModifierStatusViewModel status = new(UnitModifierCategory.Magic, UnitModifierType.Boost,
        [
            new UnitModifierViewModel("+30% damage", TrSpans("turns left: {0:*}", 3), UnitModifierCategory.Magic, UnitModifierType.Boost),
            new UnitModifierViewModel("+15% initiative", null, UnitModifierCategory.Magic, UnitModifierType.Boost),
            new UnitModifierViewModel("Ward against Fire", TrSpans("until the caster's next turn"), UnitModifierCategory.Magic, UnitModifierType.Boost)
        ]);

        Assert.That(status.Name, Is.EqualTo("Boosted"));
        Assert.That(status.Description, Is.EqualTo(new TextSpans(
        [
            new TextSpan("+30% damage", TextStyle.None),
            new TextSpan(" (", TextStyle.Italic),
            new TextSpan("turns left: ", TextStyle.Italic),
            new TextSpan("3", TextStyle.Highlight | TextStyle.Italic),
            new TextSpan(")", TextStyle.Italic),
            new TextSpan("\n", TextStyle.None),
            new TextSpan("+15% initiative", TextStyle.None),
            new TextSpan("\n", TextStyle.None),
            new TextSpan("Ward against Fire", TextStyle.None),
            new TextSpan(" (", TextStyle.Italic),
            new TextSpan("until the caster's next turn", TextStyle.Italic),
            new TextSpan(")", TextStyle.Italic)
        ])));
        Assert.That(status.Count, Is.EqualTo(3));
        Assert.That(status.Category, Is.EqualTo(UnitStatusCategory.Buff));
        Assert.That(status.Icon, Is.EqualTo(IconMoniker.Magic));
        Assert.That(status.Color, Is.EqualTo(Theme.Battle.StatusEffect.BoostModifierColor));
    }

    [Test]
    public void WeakenStatusTest()
    {
        UnitModifierStatusViewModel status = new(UnitModifierCategory.Magic, UnitModifierType.Weaken, [new UnitModifierViewModel("-20% hit points", TrSpans("turns left: {0:*}", 1), UnitModifierCategory.Magic, UnitModifierType.Weaken)]);

        Assert.That(status.Name, Is.EqualTo("Weakened"));
        Assert.That(status.Count, Is.EqualTo(1));
        Assert.That(status.Category, Is.EqualTo(UnitStatusCategory.Debuff));
        Assert.That(status.Icon, Is.EqualTo(IconMoniker.Magic));
        Assert.That(status.Color, Is.EqualTo(Theme.Battle.StatusEffect.WeakenModifierColor));
    }

    [Test]
    public void PotionStatusTest()
    {
        UnitModifierStatusViewModel status = new(UnitModifierCategory.Potion, UnitModifierType.Boost, [new UnitModifierViewModel("+30% damage", TrSpans("turns left: {0:*}", 3), UnitModifierCategory.Potion, UnitModifierType.Boost)]);

        Assert.That(status.Name, Is.EqualTo("Potion"));
        Assert.That(status.Count, Is.EqualTo(1));
        Assert.That(status.Category, Is.EqualTo(UnitStatusCategory.Buff));
        Assert.That(status.Icon, Is.EqualTo(IconMoniker.Potion));
        Assert.That(status.Color, Is.EqualTo(Theme.Battle.StatusEffect.BoostModifierColor));
    }

    [Test]
    public void WardModifiersTest()
    {
        UnitModifierDefinition fullHealthArmor = TestHelpers.SimpleModifier("full-health-armor") with
        {
            DescriptionTextId = new GlobalTextId(@"\fNormal;+20 armor at full HP"),
            ConditionalEffects =
            [
                new UnitModifierConditionalEffects(
                    [new UnitModifierCondition.HitpointsPercent(UnitModifierCondition.ComparisonType.GreaterOrEqual, 100)],
                    TestHelpers.SimpleModifierEffects() with { Armor = new UnitStatModifier(20, 0, 0) },
                    IsSecondaryAttack: false,
                    IsWoundScaled: false)
            ]
        };
        UnitModifierDefinition lastingAttack = TestHelpers.SimpleModifier("lasting-attack") with
        {
            DescriptionTextId = new GlobalTextId("x000tg6000"),
            ConditionalEffects =
            [
                new UnitModifierConditionalEffects(
                    [new UnitModifierCondition.AttackClass(UnitAttackType.Paralyze)],
                    TestHelpers.SimpleModifierEffects() with { AttackIsInfinite = true },
                    IsSecondaryAttack: false,
                    IsWoundScaled: false)
            ]
        };
        UnitModifierDefinition fireWard = TestHelpers.SimpleModifier("fire-ward") with
        {
            DescriptionTextId = new GlobalTextId("Protects from fire"),
            Effects = TestHelpers.SimpleModifierEffects() with { Wards = [new UnitAttackSourceWard(UnitAttackSource.Fire, UnitWardCategory.Once)] }
        };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnitModifier(fullHealthArmor)
            .AddUnitModifier(lastingAttack)
            .AddUnitModifier(fireWard)
            .Build();

        BattleUnitId casterId = new(2);
        BattleUnit unit = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, new UnitDefinitionId("unit"), BattleSide.Attacker, hitpoints: 100) with
        {
            WardModifiers =
            [
                new BattleUnitWardModifier(casterId, fullHealthArmor.Id, null),
                new BattleUnitWardModifier(casterId, lastingAttack.Id, null),
                new BattleUnitWardModifier(casterId, fireWard.Id, new UnitAttackSourceWard(UnitAttackSource.Fire, UnitWardCategory.Once))
            ]
        };

        UnitModifierStatusViewModel status = new(
            UnitModifierCategory.Magic,
            UnitModifierType.Boost,
            UnitModifierViewModel.CreateAll(unit, definitions, TestGameTextProvider.Instance));

        Assert.That(status.Description, Is.EqualTo(new TextSpans(
        [
            new TextSpan("+20 armor at full HP", TextStyle.None),
            new TextSpan(" (", TextStyle.Italic),
            new TextSpan("until the caster's next turn", TextStyle.Italic),
            new TextSpan(")", TextStyle.Italic),
            new TextSpan("\n", TextStyle.None),
            new TextSpan("Special effect", TextStyle.None),
            new TextSpan(" (", TextStyle.Italic),
            new TextSpan("until the caster's next turn", TextStyle.Italic),
            new TextSpan(")", TextStyle.Italic),
            new TextSpan("\n", TextStyle.None),
            new TextSpan("Ward against Fire", TextStyle.None),
            new TextSpan(" (", TextStyle.Italic),
            new TextSpan("until the caster's next turn", TextStyle.Italic),
            new TextSpan(")", TextStyle.Italic)
        ])));
    }

    [Test]
    public void TemporaryModifiersTest()
    {
        UnitModifierDefinition weakness = TestHelpers.SimpleModifier("weakness") with
        {
            DescriptionTextId = new GlobalTextId("x000tg6000"),
            ConditionalEffects =
            [
                new UnitModifierConditionalEffects([], TestHelpers.SimpleModifierEffects() with { Accuracy = new UnitStatModifier(0, -10, 0) }, IsSecondaryAttack: false, IsWoundScaled: false),
                new UnitModifierConditionalEffects([], TestHelpers.SimpleModifierEffects() with { Accuracy = new UnitStatModifier(0, -10, 0) }, IsSecondaryAttack: true, IsWoundScaled: false)
            ]
        };
        UnitModifierDefinition mercy = TestHelpers.SimpleModifier("mercy") with
        {
            DescriptionTextId = new GlobalTextId("x000tg6000"),
            ConditionalEffects =
            [
                new UnitModifierConditionalEffects([], TestHelpers.SimpleModifierEffects() with { AttackConversion = UnitAttackConversionType.Heal }, IsSecondaryAttack: false, IsWoundScaled: false)
            ]
        };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnitModifier(weakness)
            .AddUnitModifier(mercy)
            .Build();

        WorldUnit unit = new(
            new WorldUnitId("unit"),
            new UnitDefinitionId("unit"),
            100,
            0,
            1,
            [UnitModifier.FromWeakenSpell(weakness.Id, 1, casterId: null), UnitModifier.FromPotion(mercy.Id, 2)],
            null,
            false);

        Assert.That(UnitModifierViewModel.CreateAll(unit, definitions, TestGameTextProvider.Instance), Is.EqualTo(new UnitModifierViewModel[]
        {
            new("-10% accuracy", TrSpans("turns left: {0:*}", 1), UnitModifierCategory.Magic, UnitModifierType.Weaken),
            new("Attack type: Heal", TrSpans("turns left: {0:*}", 2), UnitModifierCategory.Potion, UnitModifierType.Boost)
        }));
    }

    [Test]
    public void DowngradedWardModifierTest()
    {
        UnitModifierDefinition downgrade = TestHelpers.SimpleModifier("downgrade") with
        {
            DescriptionTextId = new GlobalTextId("x000tg6000"),
            Effects = TestHelpers.SimpleModifierEffects() with { DowngradedWardSources = [UnitAttackSource.Fire] }
        };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnitModifier(downgrade)
            .Build();

        WorldUnit unit = new(
            new WorldUnitId("unit"),
            new UnitDefinitionId("unit"),
            100,
            0,
            1,
            [UnitModifier.FromWeakenSpell(downgrade.Id, 1, casterId: null)],
            null,
            false);

        Assert.That(UnitModifierViewModel.CreateAll(unit, definitions, TestGameTextProvider.Instance), Is.EqualTo(new UnitModifierViewModel[]
        {
            new("Reduced ward against Fire", TrSpans("turns left: {0:*}", 1), UnitModifierCategory.Magic, UnitModifierType.Weaken)
        }));
    }

    [Test]
    public void NamedModifierTest()
    {
        UnitModifierDefinition rage = TestHelpers.SimpleModifier("rage") with
        {
            NameTextId = new GlobalTextId("Wild Rage"),
            DescriptionTextId = new GlobalTextId("Below 50% HP, damage +10%"),
            ConditionalEffects =
            [
                new UnitModifierConditionalEffects(
                    [new UnitModifierCondition.HitpointsPercent(UnitModifierCondition.ComparisonType.LessOrEqual, 50)],
                    TestHelpers.SimpleModifierEffects() with { Damage = new UnitStatModifier(0, 10, 0) },
                    IsSecondaryAttack: false,
                    IsWoundScaled: false)
            ]
        };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnitModifier(rage)
            .Build();

        WorldUnit unit = new(
            new WorldUnitId("unit"),
            new UnitDefinitionId("unit"),
            100,
            0,
            1,
            [UnitModifier.FromPotion(rage.Id, 1)],
            null,
            false);

        Assert.That(UnitModifierViewModel.CreateAll(unit, definitions, TestGameTextProvider.Instance), Is.EqualTo(new UnitModifierViewModel[]
        {
            new("Wild Rage: Below 50% HP, damage +10%", TrSpans("turns left: {0:*}", 1), UnitModifierCategory.Potion, UnitModifierType.Boost)
        }));
    }
}
