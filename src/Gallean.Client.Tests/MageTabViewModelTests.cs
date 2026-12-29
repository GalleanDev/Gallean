using Gallean.Common;
using Gallean.Engine;
using Gallean.Engine.Tests;
using Gallean.Tests.Common;

namespace Gallean.Client.Tests;

public sealed class MageTabViewModelTests
{
    private static WorldStack Stack(WorldUnitId leaderId, WorldPlayerId ownerId, WorldPosition position, UnitDefinition leader)
    {
        return TestHelpers.SimpleStack(
            new WorldStackId("Virgile"),
            ownerId,
            position,
            new UnitGrid<WorldUnit>.Builder()
                .Place(new WorldUnit(leaderId, leader.Id, leader.MaxHitpoints, 0, leader.Level, [], null, false), GridPosition.FrontBottom, false)
                .Build(),
            movementPoints: 20);
    }

    private static WorldSpellDefinition Spell(string id, int level, WorldResourceSet purchaseCost)
    {
        return new WorldSpellDefinition(
            new WorldSpellDefinitionId(id),
            new GlobalTextId("name"),
            new GlobalTextId("desc"),
            new GlobalTextId("effect"),
            WorldRace.Human,
            level,
            new WorldResourceSet(0, 0, 0, 10, 0, 0),
            purchaseCost,
            AreaRadius: 0,
            Effect: new WorldFogSpellEffect(),
            AiType: WorldAiSpellType.All);
    }

    private static WorldMageSite Site(IReadOnlyList<WorldSpellDefinitionId> spells)
    {
        return new WorldMageSite(
            new WorldSiteId("tower"),
            new WorldFootprint(new WorldPosition(2, 2), 3, 3),
            Variant: new WorldObjectVariant(0),
            TitleTextId: new ScenarioTextId("Vogren's Tower"),
            GreetingTextId: new ScenarioTextId("I think my magical library can be of some help to you."),
            [.. spells],
            VisitorIds: [],
            AiPriority: 3);
    }

    private static IReadOnlyList<string> FormatSpells(IReadOnlyList<MageSpellItemViewModel> spells)
    {
        List<string> rows = [];

        foreach (MageSpellItemViewModel spell in spells)
        {
            rows.Add($"{spell.SpellId.Value} | {spell.Name} | {spell.Description} | {spell.LevelText} | Casting cost: {FormatPrice(spell.Details.CastingCost)} | Cost: {FormatPrice(Assert.NotNull(spell.Status.Price))} | {FormatAvailability(spell.Status)} | {FormatSelection(spell.IsSelected)}");
        }

        return rows;
    }

    private static string FormatOffer(SiteOfferViewModel offer)
    {
        return $"{offer.Title} | {offer.Subtitle.Text} | {offer.Description} | {FormatPrice(Assert.NotNull(offer.Status.Price))} | {offer.ActionText} | {FormatAvailability(offer.Status)} | {FormatEnabled(offer.ActCommand.CanExecute(null))}";
    }

    private static string FormatEnabled(bool isEnabled)
    {
        if (isEnabled)
        {
            return "enabled";
        }
        else
        {
            return "disabled";
        }
    }

    private static string FormatPrice(OfferPriceViewModel price)
    {
        List<string> items = [];

        foreach (OfferPriceItemViewModel item in price.Items)
        {
            if (item.IsUnaffordable)
            {
                items.Add($"{item.Resource.Value} {item.Resource.Name.ToLowerInvariant()} (unaffordable)");
            }
            else
            {
                items.Add($"{item.Resource.Value} {item.Resource.Name.ToLowerInvariant()}");
            }
        }

        return string.Join(", ", items);
    }

    private static string FormatAvailability(OfferStatusViewModel status)
    {
        if (status.IsAvailable)
        {
            return "available";
        }
        else if (status.UnavailableReason is null)
        {
            return "unavailable";
        }
        else
        {
            return $"unavailable: {status.UnavailableReason}";
        }
    }

    private static string FormatSelection(bool isSelected)
    {
        if (isSelected)
        {
            return "selected";
        }
        else
        {
            return "not selected";
        }
    }

    private static MageTabViewModel BuildScreen(GameSession session, IEngineContext engine, WorldSiteId siteId, WorldStackId stackId)
    {
        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Site, null, ScreenMusic.Keep, null, owner => new MageTabViewModel(gameModel, gameViewModel, owner, siteId, stackId));

        return Assert.IsOfType<MageTabViewModel>(management.Tab);
    }

    [Test]
    public async Task LearnTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map) with
        {
            Resources = new WorldResourceSet(300, 0, 0, 0, 0, 0)
        };

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 4);
        WorldSpellDefinition spellDefinition = Spell("spell", level: 2, new WorldResourceSet(200, 0, 0, 0, 0, 0));

        WorldStack stack = Stack(new WorldUnitId("leader"), player.Id, new WorldPosition(4, 4), leaderDefinition);
        WorldMageSite site = Site([spellDefinition.Id]);

        (GameSession session, IEngineContext engine) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithRace(TestHelpers.SimpleRace(WorldRace.Human, new GlobalTextId("Empire"), WorldMapTerrain.Human))
            .WithDefinition(leaderDefinition)
            .WithDefinition(spellDefinition)
            .WithStack(stack)
            .WithSite(site)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        MageTabViewModel screen = BuildScreen(session, engine, site.Id, stack.Id);

        Assert.That(FormatSpells(screen.Spells), Is.EqualTo([
            "spell | name | desc | Level 2 | Casting cost: 10 life mana | Cost: 200 gold | available | not selected"
        ]));

        Assert.That(screen.Offer, Is.Null);

        screen.Spells[0].SelectCommand.Execute(null);

        Assert.That(FormatOffer(Assert.NotNull(screen.Offer)), Is.EqualTo("name | Level 2 | desc | 200 gold | Learn | available | enabled"));
        Assert.That(FormatSpells(screen.Spells), Is.EqualTo([
            "spell | name | desc | Level 2 | Casting cost: 10 life mana | Cost: 200 gold | available | selected"
        ]));

        await Assert.NotNull(screen.Offer).ActCommand.ExecuteAsync(null);

        Assert.That(session.World.State.Players[player.Id].Spellbook.Acquired, Is.EqualTo([spellDefinition.Id]));
        Assert.That(session.World.State.Players[player.Id].Resources, Is.EqualTo(new WorldResourceSet(100, 0, 0, 0, 0, 0)));
        Assert.That(screen.Offer, Is.Null);
        Assert.That(FormatSpells(screen.Spells), Is.Empty);
        Assert.That(screen.Game.Alert.Current, Is.EqualTo(new Alert(AlertType.Info, IconMoniker.Spellbook, "Spell learned", "name")));
    }

    [Test]
    public void InsufficientFundsTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map) with
        {
            Resources = new WorldResourceSet(50, 0, 0, 0, 0, 0)
        };

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 4);
        WorldSpellDefinition spellDefinition = Spell("spell", level: 2, new WorldResourceSet(200, 0, 0, 0, 0, 0));

        WorldStack stack = Stack(new WorldUnitId("leader"), player.Id, new WorldPosition(4, 4), leaderDefinition);
        WorldMageSite site = Site([spellDefinition.Id]);

        (GameSession session, IEngineContext engine) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithRace(TestHelpers.SimpleRace(WorldRace.Human, new GlobalTextId("Empire"), WorldMapTerrain.Human))
            .WithDefinition(leaderDefinition)
            .WithDefinition(spellDefinition)
            .WithStack(stack)
            .WithSite(site)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        MageTabViewModel screen = BuildScreen(session, engine, site.Id, stack.Id);

        Assert.That(FormatSpells(screen.Spells), Is.EqualTo([
            "spell | name | desc | Level 2 | Casting cost: 10 life mana | Cost: 200 gold (unaffordable) | unavailable | not selected"
        ]));

        screen.Spells[0].SelectCommand.Execute(null);

        Assert.That(FormatOffer(Assert.NotNull(screen.Offer)), Is.EqualTo("name | Level 2 | desc | 200 gold (unaffordable) | Learn | unavailable: Not enough resources | disabled"));
    }

    [Test]
    public void DiscountedCostTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map) with
        {
            Resources = new WorldResourceSet(300, 0, 0, 0, 0, 0)
        };

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 4);
        UnitModifierDefinition discount = new(
            new UnitModifierDefinitionId("discount"),
            NameTextId: null,
            DescriptionTextId: new GlobalTextId("description"),
            new UnitModifierEffects(
                MoveAbility: UnitMoveAbility.None,
                RemovedMoveAbility: UnitMoveAbility.None,
                MaxMovement: default,
                Leadership: default,
                VisionRadius: default,
                Negotiate: default,
                Hitpoints: default,
                RegenerationPercent: 0,
                Armor: default,
                Initiative: default,
                ExperienceKilled: default,
                ExperienceNextLevel: default,
                ExperienceGainedPercent: 0,
                Damage: default,
                Accuracy: default,
                Heal: default,
                DrainPercent: 0,
                CriticalHit: null,
                CriticalHitDamagePercent: 0,
                CriticalHitAccuracy: 0,
                MaxCriticalHitDamagePercent: 0,
                ReduceLevelExperience: 0,
                ReduceLevelCount: 0,
                ReduceLevelResistancePercent: 0,
                AttackId: null,
                RemoveSecondaryAttack: false,
                AttackType: null,
                AttackConversion: null,
                AttackSource: null,
                AttackReach: null,
                AttackDamageRatioPercent: null,
                AttackDamageRatioBonus: 0,
                RepeatAttackDamageRatio: false,
                AttackIsInfinite: null,
                AttackInfiniteChancePercent: 0,
                AttackLevelBonus: 0,
                AttacksTwice: null,
                AttackProtectionPercent: 0,
                IgnoreAttackProtection: false,
                CanBeIntimidated: false,
                AttackStatusUnits: [],
                AttackWardModifierIds: [],
                ModifierChances: [],
                PickModifierIds: [],
                AttackChancePickPercent: 0,
                AttackWoundChancePickPercent: 0,
                SummonLevelBonus: 0,
                DoppelgangerLevelBonus: 0,
                TransformSelfLevelBonus: 0,
                SummonExperiencePercent: 0,
                DoppelgangerExperiencePercent: 0,
                TransformSelfExperiencePercent: 0,
                WeakenSpellResistancePercent: 0,
                BoostSpellStrengthPercent: 0,
                FastRetreat: false,
                PurchaseDiscountPercent: 10,
                HealDiscountPercent: 0,
                ReviveDiscountPercent: 0,
                LeaderAbilities: LeaderAbility.None,
                DowngradedWardSources: [],
                Wards: []),
            ConditionalEffects: [],
            GroupModifiers: [],
            WorldModifiers: []);

        WorldSpellDefinition spellDefinition = Spell("spell", level: 2, new WorldResourceSet(200, 0, 0, 0, 0, 0));

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Virgile"),
            player.Id,
            new WorldPosition(4, 4),
            new UnitGrid<WorldUnit>.Builder()
                .Place(
                    new WorldUnit(new WorldUnitId("leader"), leaderDefinition.Id, leaderDefinition.MaxHitpoints, 0, leaderDefinition.Level, [UnitModifier.Permanent(discount.Id)], null, false),
                    GridPosition.FrontBottom,
                    false)
                .Build(),
            movementPoints: 20);

        WorldMageSite site = Site([spellDefinition.Id]);

        (GameSession session, IEngineContext engine) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithRace(TestHelpers.SimpleRace(WorldRace.Human, new GlobalTextId("Empire"), WorldMapTerrain.Human))
            .WithDefinition(leaderDefinition)
            .WithDefinition(discount)
            .WithDefinition(spellDefinition)
            .WithStack(stack)
            .WithSite(site)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        MageTabViewModel screen = BuildScreen(session, engine, site.Id, stack.Id);

        Assert.That(FormatSpells(screen.Spells), Is.EqualTo([
            "spell | name | desc | Level 2 | Casting cost: 10 life mana | Cost: 180 gold | available | not selected"
        ]));

        screen.Spells[0].SelectCommand.Execute(null);

        Assert.That(FormatOffer(Assert.NotNull(screen.Offer)), Is.EqualTo("name | Level 2 | desc | 180 gold | Learn | available | enabled"));
    }

    [Test]
    public void DetailsTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 4);
        WorldSpellDefinition spellDefinition = Spell("spell", level: 2, new WorldResourceSet(200, 0, 0, 0, 0, 0));

        WorldStack stack = Stack(new WorldUnitId("leader"), player.Id, new WorldPosition(4, 4), leaderDefinition);
        WorldMageSite site = Site([spellDefinition.Id]);

        (GameSession session, IEngineContext engine) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithRace(TestHelpers.SimpleRace(WorldRace.Human, new GlobalTextId("Empire"), WorldMapTerrain.Human))
            .WithDefinition(leaderDefinition)
            .WithDefinition(spellDefinition)
            .WithStack(stack)
            .WithSite(site)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        MageTabViewModel screen = BuildScreen(session, engine, site.Id, stack.Id);

        Assert.That(screen.Spells[0].Details, Is.EqualTo(new SpellDetailsViewModel(
            new IconViewModel.Spell(new AssetSpriteKey.SpellIcon(spellDefinition.Id) { ModId = null }, IconViewModel.Spell.BackgroundType.Light),
            TextSpans.FromText("name"),
            "Level 2",
            TextSpans.FromText("desc"),
            Summon: null,
            TextSpans.FromText("effect"),
            new OfferPriceViewModel(new WorldResourceSet(0, 0, 0, 10, 0, 0)))));
    }

    [Test]
    public void SummonDetailsTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 4);

        UnitDefinition houndDefinition = TestHelpers.SimpleUnitDefinition("hound", maxHitpoints: 100, initiative: 50, damage: 25) with
        {
            NameTextId = new GlobalTextId("Hound")
        };

        WorldSpellDefinition spellDefinition = Spell("spell", level: 2, new WorldResourceSet(200, 0, 0, 0, 0, 0)) with
        {
            Effect = new WorldSummonStackSpellEffect(houndDefinition.Id)
        };

        WorldStack stack = Stack(new WorldUnitId("leader"), player.Id, new WorldPosition(4, 4), leaderDefinition);
        WorldMageSite site = Site([spellDefinition.Id]);

        (GameSession session, IEngineContext engine) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithRace(TestHelpers.SimpleRace(WorldRace.Human, new GlobalTextId("Empire"), WorldMapTerrain.Human))
            .WithDefinition(leaderDefinition)
            .WithDefinition(houndDefinition)
            .WithDefinition(spellDefinition)
            .WithStack(stack)
            .WithSite(site)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        MageTabViewModel screen = BuildScreen(session, engine, site.Id, stack.Id);

        Assert.That(screen.Spells[0].Details, Is.EqualTo(new SpellDetailsViewModel(
            new IconViewModel.Spell(new AssetSpriteKey.SpellIcon(spellDefinition.Id) { ModId = null }, IconViewModel.Spell.BackgroundType.Light),
            TextSpans.FromText("name"),
            "Level 2",
            TextSpans.FromText("desc"),
            new SummonViewModel(
                new AssetSpriteKey.UnitPortrait(houndDefinition.Id) { ModId = null },
                "Hound",
                1,
                new UnitAttackViewModel("Damage", new UnitAttackSourceViewModel(IconMoniker.AttackSourceWeapon, new AssetIconKey.AttackSource(UnitAttackSource.Weapon) { ModId = null }, "Weapon", Theme.AttackSource.WeaponColor), new UnitAttackAmountViewModel(new StatValueViewModel(TextSpans.FromText("25"), 0), false, null), false, null, null),
                [
                    new StatRowViewModel(IconMoniker.Hitpoint, null, "Hit points", new StatValueViewModel(TextSpans.FromText("100"), 0), null, null, null),
                    new StatRowViewModel(IconMoniker.Armor, null, "Armor", new StatValueViewModel(TextSpans.FromText("0"), 0), null, null, null),
                    new StatRowViewModel(IconMoniker.Target, null, "Targets", new StatValueViewModel(new TextSpans([new TextSpan("1", TextStyle.Bold), new TextSpan(" ", TextStyle.None), new TextSpan("(Ranged)", TextStyle.Italic)]), 0), null, null, null),
                    new StatRowViewModel(IconMoniker.Accuracy, null, "Accuracy", new StatValueViewModel(TextSpans.FromText("100%"), 0), null, null, null),
                    new StatRowViewModel(IconMoniker.Initiative, null, "Initiative", new StatValueViewModel(TextSpans.FromText("50"), 0), null, null, null)
                ]),
            TextSpans.FromText("effect"),
            new OfferPriceViewModel(new WorldResourceSet(0, 0, 0, 10, 0, 0)))));
    }

    [Test]
    public void PriceOrderTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map) with
        {
            Resources = new WorldResourceSet(1000, 0, 0, 0, 0, 0)
        };

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 4);
        WorldSpellDefinition cheapSpellDefinition = Spell("cheap", level: 1, new WorldResourceSet(100, 0, 0, 0, 0, 0));
        WorldSpellDefinition expensiveSpellDefinition = Spell("expensive", level: 2, new WorldResourceSet(300, 0, 0, 0, 0, 0));
        WorldSpellDefinition middleSpellDefinition = Spell("middle", level: 1, new WorldResourceSet(200, 0, 0, 0, 0, 0));

        WorldStack stack = Stack(new WorldUnitId("leader"), player.Id, new WorldPosition(4, 4), leaderDefinition);
        WorldMageSite site = Site([cheapSpellDefinition.Id, expensiveSpellDefinition.Id, middleSpellDefinition.Id]);

        (GameSession session, IEngineContext engine) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithRace(TestHelpers.SimpleRace(WorldRace.Human, new GlobalTextId("Empire"), WorldMapTerrain.Human))
            .WithDefinition(leaderDefinition)
            .WithDefinition(cheapSpellDefinition)
            .WithDefinition(expensiveSpellDefinition)
            .WithDefinition(middleSpellDefinition)
            .WithStack(stack)
            .WithSite(site)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        MageTabViewModel screen = BuildScreen(session, engine, site.Id, stack.Id);

        Assert.That(FormatSpells(screen.Spells), Is.EqualTo([
            "expensive | name | desc | Level 2 | Casting cost: 10 life mana | Cost: 300 gold | available | not selected",
            "middle | name | desc | Level 1 | Casting cost: 10 life mana | Cost: 200 gold | available | not selected",
            "cheap | name | desc | Level 1 | Casting cost: 10 life mana | Cost: 100 gold | available | not selected"
        ]));
    }
}
