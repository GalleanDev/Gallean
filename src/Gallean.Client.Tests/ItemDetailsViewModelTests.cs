using Gallean.Common;
using Gallean.Engine;
using Gallean.Engine.Tests;
using Gallean.Entities.GameData;

namespace Gallean.Client.Tests;

public sealed class ItemDetailsViewModelTests
{
    [Test]
    public void MarkupTest()
    {
        ItemDefinition ruby = new(
            new ItemDefinitionId("ruby"),
            new GlobalTextId(@"Ruby \c000;128;000;[Fine]\c000;000;000;"),
            new GlobalTextId(@"\fMedBold;Cut in the north.\fNormal;\nMerchants pay well for it."),
            ItemCategory.Valuable,
            WorldResourceSet.Empty with { Gold = 300 },
            EquipmentModifierId: null,
            EquipmentAttackId: null,
            Effect: null,
            AnimationUnitId: null);

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddItem(ruby)
            .Build();

        ItemDetailsViewModel details = ItemDetailsViewModel.Create(ruby.Id, charges: null, WorldResourceSet.Empty, definitions, TestGameTextProvider.Instance);

        Assert.That(details, Is.EqualTo(new ItemDetailsViewModel(
            new AssetSpriteKey.ItemIcon(new AssetSpriteKey.ItemIconSource.Item(ruby.Id)) { ModId = null },
            new TextSpans([new TextSpan("Ruby ", TextStyle.None), new TextSpan("[Fine]", TextStyle.Green)]),
            "Valuable",
            new TextSpans([new TextSpan("Cut in the north.", TextStyle.Bold), new TextSpan("\nMerchants pay well for it.", TextStyle.None)]),
            Effects: [],
            Attack: null,
            Summons: [],
            [],
            SpellEffect: null,
            CastingCost: null,
            new ResourceSetViewModel(WorldResourceSet.Empty with { Gold = 300 }, ResourceSetProjection.All))));
    }

    [Test]
    public void EffectsTest()
    {
        ItemDefinition ruby = new(
            new ItemDefinitionId("ruby"),
            new GlobalTextId("Ruby"),
            new GlobalTextId(@"Cut in the north.\n\n\fMedBold;+10\fNormal; armor\nWith any banner, +5 armor"),
            ItemCategory.Valuable,
            WorldResourceSet.Empty with { Gold = 300 },
            EquipmentModifierId: null,
            EquipmentAttackId: null,
            Effect: null,
            AnimationUnitId: null);

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddItem(ruby)
            .Build();

        ItemDetailsViewModel details = ItemDetailsViewModel.Create(ruby.Id, charges: null, WorldResourceSet.Empty, definitions, TestGameTextProvider.Instance);

        Assert.That(details, Is.EqualTo(new ItemDetailsViewModel(
            new AssetSpriteKey.ItemIcon(new AssetSpriteKey.ItemIconSource.Item(ruby.Id)) { ModId = null },
            TextSpans.FromText("Ruby"),
            "Valuable",
            TextSpans.FromText("Cut in the north."),
            [
                new TextSpans([new TextSpan("+10", TextStyle.Bold), new TextSpan(" armor", TextStyle.None)]),
                TextSpans.FromText("With any banner, +5 armor")
            ],
            Attack: null,
            Summons: [],
            [],
            SpellEffect: null,
            CastingCost: null,
            new ResourceSetViewModel(WorldResourceSet.Empty with { Gold = 300 }, ResourceSetProjection.All))));
    }

    [Test]
    public void OriginalItemTest()
    {
        (_, IGameTextProvider texts, IGameDefinitionProvider definitions, _) = new GameLoader(new RandomProvider(0), GameDataCommon.Path, modDataPaths: [], mod: null).LoadCampaigns(Language.English);

        ItemDetailsViewModel details = ItemDetailsViewModel.Create(new ItemDefinitionId("G000IG3017"), charges: null, WorldResourceSet.Empty, definitions, texts);

        Assert.That(details, Is.EqualTo(new ItemDetailsViewModel(
            new AssetSpriteKey.ItemIcon(new AssetSpriteKey.ItemIconSource.Item(new ItemDefinitionId("G000IG3017"))) { ModId = null },
            TextSpans.FromText("Unholy Dagger (Artifact)"),
            "Weapon",
            TextSpans.FromText("The leader equipped with this item will drain the life of his enemies in battle"),
            Effects: [],
            Attack: null,
            Summons: [],
            [
                new StatRowViewModel(IconMoniker.DrainLife, null, "Drain life 25%", new StatValueViewModel(TextSpans.Empty, 0), null, null, null)
            ],
            SpellEffect: null,
            CastingCost: null,
            new ResourceSetViewModel(WorldResourceSet.Empty with { Gold = 1500 }, ResourceSetProjection.All))));
    }

    [Test]
    public void UnconditionalEffectsTest()
    {
        UnitModifierDefinition modifier = TestHelpers.SimpleModifier("modifier") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { Armor = new UnitStatModifier(5, 0, 0) },
            ConditionalEffects =
            [
                new UnitModifierConditionalEffects(
                    [],
                    TestHelpers.SimpleModifierEffects() with { Damage = new UnitStatModifier(0, 10, 0) },
                    IsSecondaryAttack: false,
                    IsWoundScaled: false),
                new UnitModifierConditionalEffects(
                    [],
                    TestHelpers.SimpleModifierEffects() with { Damage = new UnitStatModifier(0, 10, 0) },
                    IsSecondaryAttack: true,
                    IsWoundScaled: false),
                new UnitModifierConditionalEffects(
                    [],
                    TestHelpers.SimpleModifierEffects() with { AttackConversion = UnitAttackConversionType.Heal },
                    IsSecondaryAttack: false,
                    IsWoundScaled: false),
                new UnitModifierConditionalEffects(
                    [],
                    TestHelpers.SimpleModifierEffects() with { Initiative = new UnitStatModifier(0, 30, 0) },
                    IsSecondaryAttack: false,
                    IsWoundScaled: true),
                new UnitModifierConditionalEffects(
                    [new UnitModifierCondition.Size(true)],
                    TestHelpers.SimpleModifierEffects() with { Hitpoints = new UnitStatModifier(0, -15, 0) },
                    IsSecondaryAttack: false,
                    IsWoundScaled: false)
            ]
        };

        ItemDefinition banner = new(
            new ItemDefinitionId("banner"),
            new GlobalTextId("Banner of Might"),
            new GlobalTextId("Large units lose health."),
            ItemCategory.Banner,
            WorldResourceSet.Empty with { Gold = 300 },
            EquipmentModifierId: modifier.Id,
            EquipmentAttackId: null,
            Effect: null,
            AnimationUnitId: null);

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnitModifier(modifier)
            .AddItem(banner)
            .Build();

        ItemDetailsViewModel details = ItemDetailsViewModel.Create(banner.Id, charges: null, WorldResourceSet.Empty, definitions, TestGameTextProvider.Instance);

        Assert.That(details, Is.EqualTo(new ItemDetailsViewModel(
            new AssetSpriteKey.ItemIcon(new AssetSpriteKey.ItemIconSource.Item(banner.Id)) { ModId = null },
            TextSpans.FromText("Banner of Might"),
            "Banner",
            TextSpans.FromText("Large units lose health."),
            Effects: [],
            Attack: null,
            Summons: [],
            [
                new StatRowViewModel(IconMoniker.Armor, null, "Armor", new StatValueViewModel(TextSpans.FromText("+5"), 0), null, null, null),
                new StatRowViewModel(IconMoniker.Damage, null, "Damage", new StatValueViewModel(TextSpans.FromText("+10%"), 0), null, null, null),
                new StatRowViewModel(IconMoniker.Damage, null, "Attack type: Heal", new StatValueViewModel(TextSpans.Empty, 0), null, null, null)
            ],
            SpellEffect: null,
            CastingCost: null,
            new ResourceSetViewModel(WorldResourceSet.Empty with { Gold = 300 }, ResourceSetProjection.All))));
    }

    [Test]
    public void DrainEffectsTest()
    {
        UnitModifierDefinition modifier = TestHelpers.SimpleModifier("modifier") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                Hitpoints = new UnitStatModifier(20, 0, 0),
                Wards =
                [
                    new UnitAttackClassWard(UnitAttackType.DrainLife, UnitWardCategory.Once),
                    new UnitAttackClassWard(UnitAttackType.DrainLifeOverflow, UnitWardCategory.Always)
                ],
                DrainPercent = 25
            },
            ConditionalEffects =
            [
                new UnitModifierConditionalEffects(
                    [],
                    TestHelpers.SimpleModifierEffects() with { AttackConversion = UnitAttackConversionType.DrainLife },
                    IsSecondaryAttack: false,
                    IsWoundScaled: false)
            ]
        };
        UnitModifierDefinition overflowModifier = TestHelpers.SimpleModifier("overflow-modifier") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { AttackConversion = UnitAttackConversionType.DrainLifeOverflow }
        };

        ItemDefinition shield = new(
            new ItemDefinitionId("shield"),
            new GlobalTextId("Blood Shield"),
            new GlobalTextId("Drinks blood."),
            ItemCategory.Armor,
            WorldResourceSet.Empty with { Gold = 300 },
            EquipmentModifierId: modifier.Id,
            EquipmentAttackId: null,
            Effect: null,
            AnimationUnitId: null);
        ItemDefinition chalice = shield with { Id = new ItemDefinitionId("chalice"), EquipmentModifierId = overflowModifier.Id };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnitModifier(modifier)
            .AddUnitModifier(overflowModifier)
            .AddItem(shield)
            .AddItem(chalice)
            .Build();

        ItemDetailsViewModel shieldDetails = ItemDetailsViewModel.Create(shield.Id, charges: null, WorldResourceSet.Empty, definitions, TestGameTextProvider.Instance);
        ItemDetailsViewModel chaliceDetails = ItemDetailsViewModel.Create(chalice.Id, charges: null, WorldResourceSet.Empty, definitions, TestGameTextProvider.Instance);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(shieldDetails.Stats, Is.EqualTo(
            [
                new StatRowViewModel(IconMoniker.Hitpoint, null, "Hit points", new StatValueViewModel(TextSpans.FromText("+20"), 0), null, null, null),
                new StatRowViewModel(IconMoniker.DrainLife, null, "Ward against Drain life", new StatValueViewModel(TextSpans.Empty, 0), null, null, null),
                new StatRowViewModel(IconMoniker.DrainLifeOverflow, null, "Immune to Drain overflow", new StatValueViewModel(TextSpans.Empty, 0), null, null, null),
                new StatRowViewModel(IconMoniker.DrainLife, null, "Drain life 25%", new StatValueViewModel(TextSpans.Empty, 0), null, null, null),
                new StatRowViewModel(IconMoniker.DrainLife, null, "Attack type: Drain life", new StatValueViewModel(TextSpans.Empty, 0), null, null, null)
            ]));
            Assert.That(chaliceDetails.Stats, Is.EqualTo(
            [
                new StatRowViewModel(IconMoniker.DrainLifeOverflow, null, "Attack type: Drain overflow", new StatValueViewModel(TextSpans.Empty, 0), null, null, null)
            ]));
        }
    }

    [Test]
    public void AttackSourceTest()
    {
        UnitAttackSource magic = new(8);
        UnitModifierDefinition modifier = TestHelpers.SimpleModifier("modifier") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                Wards =
                [
                    new UnitAttackSourceWard(magic, UnitWardCategory.Once),
                    new UnitAttackSourceWard(UnitAttackSource.Fire, UnitWardCategory.Always),
                    new UnitAttackClassWard(UnitAttackType.Poison, UnitWardCategory.Once)
                ],
                DowngradedWardSources = [magic],
                AttackSource = magic
            }
        };

        ItemDefinition orb = new(
            new ItemDefinitionId("orb"),
            new GlobalTextId("Orb"),
            new GlobalTextId("It hums."),
            ItemCategory.Valuable,
            WorldResourceSet.Empty with { Gold = 300 },
            EquipmentModifierId: modifier.Id,
            EquipmentAttackId: null,
            Effect: null,
            AnimationUnitId: null);

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddAttackSource(new UnitAttackSourceDefinition(magic, new GlobalTextId("Magic"), null, null))
            .AddUnitModifier(modifier)
            .AddItem(orb)
            .Build();

        ItemDetailsViewModel details = ItemDetailsViewModel.Create(orb.Id, charges: null, WorldResourceSet.Empty, definitions, TestGameTextProvider.Instance);

        Assert.That(details, Is.EqualTo(new ItemDetailsViewModel(
            new AssetSpriteKey.ItemIcon(new AssetSpriteKey.ItemIconSource.Item(orb.Id)) { ModId = null },
            TextSpans.FromText("Orb"),
            "Valuable",
            TextSpans.FromText("It hums."),
            Effects: [],
            Attack: null,
            Summons: [],
            [
                new StatRowViewModel(IconMoniker.Damage, new AssetIconKey.AttackSource(magic) { ModId = null }, "Ward against Magic", new StatValueViewModel(TextSpans.Empty, 0), null, null, null),
                new StatRowViewModel(IconMoniker.AttackSourceFire, new AssetIconKey.AttackSource(UnitAttackSource.Fire) { ModId = null }, "Immune to Fire", new StatValueViewModel(TextSpans.Empty, 0), null, null, null),
                new StatRowViewModel(IconMoniker.Poison, null, "Ward against Poison", new StatValueViewModel(TextSpans.Empty, 0), null, null, null),
                new StatRowViewModel(IconMoniker.Ward, null, "Reduced ward against Magic", new StatValueViewModel(TextSpans.Empty, 0), null, null, null),
                new StatRowViewModel(IconMoniker.Damage, new AssetIconKey.AttackSource(magic) { ModId = null }, "Attack source: Magic", new StatValueViewModel(TextSpans.Empty, 0), null, null, null)
            ],
            SpellEffect: null,
            CastingCost: null,
            new ResourceSetViewModel(WorldResourceSet.Empty with { Gold = 300 }, ResourceSetProjection.All))));
    }
}
