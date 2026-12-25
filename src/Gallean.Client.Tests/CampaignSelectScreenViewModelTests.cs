using Gallean.Common;
using Gallean.Configuration;
using Gallean.Engine;
using Gallean.Entities.GameData;
using Gallean.Tests.Common;

namespace Gallean.Client.Tests;

public sealed class CampaignSelectScreenViewModelTests
{
    private sealed class TestAssetPreloader : IAssetPreloader
    {
        public List<AssetPreloadItem> Items { get; } = [];
        public bool IsReleased { get; private set; }

        public async Task<IDisposable> PreloadAsync(IEnumerable<AssetPreloadItem> items)
        {
            Items.AddRange(items);

            return new ActionDisposable(() => IsReleased = true);
        }
    }

    private static IReadOnlyList<string> FormatItems(IReadOnlyList<CampaignSelectItemViewModel> items)
    {
        List<string> rows = [];

        foreach (CampaignSelectItemViewModel item in items)
        {
            rows.Add($"{item.Campaign.Id} {item.RaceName} | {item.Subtitle} | {item.Campaign.CustomScenarioId}");
        }

        return rows;
    }

    [Test]
    public async Task SelectionTest()
    {
        GameScenario firstScenario = new(
            ModId: null,
            CustomScenarioId: null,
            "scenario-1",
            "First scenario",
            "A quiet barony falls to a death cult.",
            "Destroy the cult",
            1,
            48,
            4,
            "Strategy First",
            IsSkirmish: false,
            CanImportLeader: false,
            [],
            []);
        GameScenario secondScenario = new(
            ModId: null,
            CustomScenarioId: null,
            "scenario-2",
            "Second scenario",
            null,
            "Hold the pass",
            2,
            72,
            8,
            null,
            IsSkirmish: false,
            CanImportLeader: false,
            [],
            []);
        GameScenario elvenScenario = new(
            ModId: null,
            CustomScenarioId: null,
            "elven-scenario",
            "Elven scenario",
            null,
            null,
            1,
            96,
            13,
            "Erin Martel",
            IsSkirmish: false,
            CanImportLeader: false,
            [],
            []);
        GameCampaign campaign = new(
            CustomScenarioId: null,
            "campaign",
            "Campaign",
            new ScenarioRace(WorldRace.Human, new GlobalTextId("X000TG0000")),
            IsSkirmish: false,
            [firstScenario, secondScenario]);
        GameCampaign elvenCampaign = new(
            CustomScenarioId: null,
            "elven-campaign",
            "Elven campaign",
            new ScenarioRace(WorldRace.Elf, new GlobalTextId("X000TG0013")),
            IsSkirmish: false,
            [elvenScenario]);
        GameCampaign expansionCampaign = new(
            CustomScenarioId: null,
            "expansion-campaign",
            "Expansion campaign",
            new ScenarioRace(WorldRace.Human, new GlobalTextId("X000TG0000")),
            IsSkirmish: false,
            [secondScenario]);
        GameCampaign skirmish = new(
            CustomScenarioId: null,
            "skirmish",
            "Skirmish",
            new ScenarioRace(WorldRace.Neutral, new GlobalTextId("X000TG0004")),
            IsSkirmish: true,
            [firstScenario]);
        (_, IGameTextProvider texts, IGameDefinitionProvider definitions, IUnitStatsProvider stats) = new GameLoader(new RandomProvider(0), GameDataCommon.Path, modDataPaths: [], mod: null).LoadCampaigns(Language.English);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        CampaignSelectScreenViewModel viewModel = new(gameViewModel, NullAssetPreloader.Instance, texts, definitions, stats, [expansionCampaign, elvenCampaign, skirmish, campaign], customCampaigns: []);

        Assert.That(viewModel.MainCampaigns, Is.EqualTo([
            new CampaignSelectItemViewModel(campaign, new AssetSpriteKey.UnitPortrait(new UnitDefinitionId("G000UU0019")) { ModId = null }, "Empire", "Campaign"),
            new CampaignSelectItemViewModel(elvenCampaign, new AssetSpriteKey.UnitPortrait(new UnitDefinitionId("G000UU8009")) { ModId = null }, "Elven Alliance", "Elven campaign")
        ]));
        Assert.That(viewModel.ExpansionCampaigns, Is.EqualTo([
            new CampaignSelectItemViewModel(expansionCampaign, new AssetSpriteKey.UnitPortrait(new UnitDefinitionId("G000UU0021")) { ModId = null }, "Empire", "Expansion campaign (Level 2+)")
        ]));
        Assert.That(viewModel.CustomCampaigns, Is.Empty);
        Assert.That(viewModel.SelectedCampaign, Is.EqualTo(new CampaignSelectItemViewModel(campaign, new AssetSpriteKey.UnitPortrait(new UnitDefinitionId("G000UU0019")) { ModId = null }, "Empire", "Campaign")));
        Assert.That(viewModel.FirstScenario, Is.EqualTo(firstScenario));
        Assert.That(viewModel.MainMenuBackground, Is.EqualTo(new MainMenuBackgroundViewModel(new AssetSpriteKey.MainMenuBackgroundV2() { ModId = null }, new AssetAnimationKey.MainMenuBackgroundOverlay(1) { ModId = null })));
        Assert.That(viewModel.Background, Is.Null);

        await viewModel.RevealBackgroundCommand.ExecuteAsync(null);

        MenuBackgroundViewModel background = Assert.NotNull(viewModel.Background);
        Assert.That(background.SpriteKey, Is.EqualTo(new AssetSpriteKey.RaceSelectionBackground(WorldRace.Human) { ModId = null }));
        Assert.That(background.OverlayKeys, Is.EqualTo([
            new AssetAnimationKey.RaceSelectionBackgroundOverlay(WorldRace.Human, 0) { ModId = null },
            new AssetAnimationKey.RaceSelectionBackgroundOverlay(WorldRace.Human, 1) { ModId = null }
        ]));

        viewModel.SelectedCampaign = viewModel.MainCampaigns[1];

        Assert.That(viewModel.SelectedCampaign, Is.EqualTo(new CampaignSelectItemViewModel(elvenCampaign, new AssetSpriteKey.UnitPortrait(new UnitDefinitionId("G000UU8009")) { ModId = null }, "Elven Alliance", "Elven campaign")));
        Assert.That(viewModel.FirstScenario, Is.EqualTo(elvenScenario));
        MenuBackgroundViewModel elvenBackground = Assert.NotNull(viewModel.Background);
        Assert.That(elvenBackground.SpriteKey, Is.EqualTo(new AssetSpriteKey.RaceSelectionBackground(WorldRace.Elf) { ModId = null }));
        Assert.That(viewModel.SelectedMainCampaign, Is.EqualTo(new CampaignSelectItemViewModel(elvenCampaign, new AssetSpriteKey.UnitPortrait(new UnitDefinitionId("G000UU8009")) { ModId = null }, "Elven Alliance", "Elven campaign")));
        Assert.That(viewModel.SelectedExpansionCampaign, Is.Null);
        Assert.That(viewModel.SelectedCustomCampaign, Is.Null);

        viewModel.SelectedExpansionCampaign = viewModel.ExpansionCampaigns[0];

        Assert.That(viewModel.SelectedCampaign, Is.EqualTo(new CampaignSelectItemViewModel(expansionCampaign, new AssetSpriteKey.UnitPortrait(new UnitDefinitionId("G000UU0021")) { ModId = null }, "Empire", "Expansion campaign (Level 2+)")));
        Assert.That(viewModel.SelectedMainCampaign, Is.Null);
        Assert.That(viewModel.SelectedExpansionCampaign, Is.EqualTo(new CampaignSelectItemViewModel(expansionCampaign, new AssetSpriteKey.UnitPortrait(new UnitDefinitionId("G000UU0021")) { ModId = null }, "Empire", "Expansion campaign (Level 2+)")));
        Assert.That(viewModel.SelectedCustomCampaign, Is.Null);

        viewModel.SelectedMainCampaign = null;

        Assert.That(viewModel.SelectedCampaign, Is.EqualTo(new CampaignSelectItemViewModel(expansionCampaign, new AssetSpriteKey.UnitPortrait(new UnitDefinitionId("G000UU0021")) { ModId = null }, "Empire", "Expansion campaign (Level 2+)")));
    }

    [Test]
    public async Task CampaignsTest()
    {
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();

        await gameViewModel.ShowCampaignSelectCommand.ExecuteAsync(null);

        CampaignSelectScreenViewModel viewModel = Assert.IsOfType<CampaignSelectScreenViewModel>(gameViewModel.RootScreen);

        Assert.That(FormatItems(viewModel.MainCampaigns), Is.EqualTo([
            "C000CC0005 Undead Hordes | Dark Prophecy | ",
            "C000CC0002 Empire | Dark Prophecy | ",
            "C000CC0004 Legions of the Damned | Dark Prophecy | ",
            "C000CC0003 Mountain Clans | Dark Prophecy | ",
            "C000CC0006 Elven Alliance | Rise of the Elves | "
        ]));
        Assert.That(FormatItems(viewModel.ExpansionCampaigns), Is.EqualTo([
            "C000CC0015 Undead Hordes | Servants of the Dark (Level 12+) | ",
            "C000CC0012 Empire | Guardians of the Light (Level 12+) | ",
            "C000CC0014 Legions of the Damned | Servants of the Dark (Level 12+) | ",
            "C000CC0013 Mountain Clans | Guardians of the Light (Level 12+) | ",
            "C000CC0200 Elven Alliance | The Alliance Crusade (Level 8+) | "
        ]));
        Assert.That(viewModel.CustomCampaigns, Is.Empty);
    }

    [Test]
    public async Task PreloadBackgroundsTest()
    {
        TestAssetPreloader preloader = new();
        GameViewModel gameViewModel = new TestGameViewModelBuilder().WithAssetPreloader(preloader).Build();

        await gameViewModel.ShowCampaignSelectCommand.ExecuteAsync(null);

        Assert.That(preloader.Items, Is.EqualTo<IReadOnlyList<AssetPreloadItem>>([
            new AssetPreloadItem.Sprite(new AssetSpriteKey.RaceSelectionBackground(WorldRace.Undead) { ModId = null }),
            new AssetPreloadItem.Animation(new AssetAnimationKey.RaceSelectionBackgroundOverlay(WorldRace.Undead, 0) { ModId = null }),
            new AssetPreloadItem.Animation(new AssetAnimationKey.RaceSelectionBackgroundOverlay(WorldRace.Undead, 1) { ModId = null }),
            new AssetPreloadItem.Sprite(new AssetSpriteKey.RaceSelectionBackground(WorldRace.Human) { ModId = null }),
            new AssetPreloadItem.Animation(new AssetAnimationKey.RaceSelectionBackgroundOverlay(WorldRace.Human, 0) { ModId = null }),
            new AssetPreloadItem.Animation(new AssetAnimationKey.RaceSelectionBackgroundOverlay(WorldRace.Human, 1) { ModId = null }),
            new AssetPreloadItem.Sprite(new AssetSpriteKey.RaceSelectionBackground(WorldRace.Heretic) { ModId = null }),
            new AssetPreloadItem.Animation(new AssetAnimationKey.RaceSelectionBackgroundOverlay(WorldRace.Heretic, 0) { ModId = null }),
            new AssetPreloadItem.Animation(new AssetAnimationKey.RaceSelectionBackgroundOverlay(WorldRace.Heretic, 1) { ModId = null }),
            new AssetPreloadItem.Sprite(new AssetSpriteKey.RaceSelectionBackground(WorldRace.Dwarf) { ModId = null }),
            new AssetPreloadItem.Animation(new AssetAnimationKey.RaceSelectionBackgroundOverlay(WorldRace.Dwarf, 0) { ModId = null }),
            new AssetPreloadItem.Animation(new AssetAnimationKey.RaceSelectionBackgroundOverlay(WorldRace.Dwarf, 1) { ModId = null }),
            new AssetPreloadItem.Sprite(new AssetSpriteKey.RaceSelectionBackground(WorldRace.Elf) { ModId = null }),
            new AssetPreloadItem.Animation(new AssetAnimationKey.RaceSelectionBackgroundOverlay(WorldRace.Elf, 0) { ModId = null }),
            new AssetPreloadItem.Animation(new AssetAnimationKey.RaceSelectionBackgroundOverlay(WorldRace.Elf, 1) { ModId = null })
        ]));
        Assert.That(preloader.IsReleased, Is.False);

        gameViewModel.Dispose();

        Assert.That(preloader.IsReleased, Is.True);
    }

    [Test]
    public async Task CustomCampaignsTest()
    {
        using Sandbox sb = Sandbox.Create();

        CustomScenarioStore customScenarioStore = new(sb.GetPath("scenarios"));

        await customScenarioStore.SaveAsync(CustomScenarioFile.Create(
            modId: null, CustomScenarioType.Campaign,
            File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "TestScenarios", "GreywaterChronicle.csg"))));
        await customScenarioStore.SaveAsync(CustomScenarioFile.Create(modId: null, CustomScenarioType.Campaign, "NOTACAMPAIGNFILE"u8.ToArray()));
        await customScenarioStore.SaveAsync(CustomScenarioFile.Create(
            modId: null, CustomScenarioType.Scenario,
            File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "TestScenarios", "GreywaterCrossing.sg"))));

        GameViewModel gameViewModel = new TestGameViewModelBuilder().WithCustomScenarioStore(customScenarioStore).Build();

        await gameViewModel.ShowCampaignSelectCommand.ExecuteAsync(null);

        CampaignSelectScreenViewModel viewModel = Assert.IsOfType<CampaignSelectScreenViewModel>(gameViewModel.RootScreen);

        Assert.That(FormatItems(viewModel.CustomCampaigns), Is.EqualTo([
            "C000CC0900 Undead Hordes | The Greywater Chronicle | e5bc0f28c999c93934e5db08a2da2e401763a1cc5f11f365f2a159fe94dd3726"
        ]));
        Assert.That(viewModel.IsCustomCampaignSelected, Is.False);
    }

    [Test]
    public async Task ImportTest()
    {
        using Sandbox sb = Sandbox.Create();

        CustomScenarioStore customScenarioStore = new(sb.GetPath("scenarios"));
        GameViewModel gameViewModel = new TestGameViewModelBuilder().WithCustomScenarioStore(customScenarioStore).Build();

        await gameViewModel.ShowCampaignSelectCommand.ExecuteAsync(null);

        CampaignSelectScreenViewModel viewModel = Assert.IsOfType<CampaignSelectScreenViewModel>(gameViewModel.RootScreen);

        await viewModel.ImportCommand.ExecuteAsync([
            new("Greywater Chronicle.csg", File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "TestScenarios", "GreywaterChronicle.csg")))
        ]);

        CampaignSelectItemViewModel selected = Assert.NotNull(viewModel.SelectedCampaign);
        GameScenario firstScenario = Assert.NotNull(viewModel.FirstScenario);

        Assert.That(FormatItems(viewModel.CustomCampaigns), Is.EqualTo([
            "C000CC0900 Undead Hordes | The Greywater Chronicle | e5bc0f28c999c93934e5db08a2da2e401763a1cc5f11f365f2a159fe94dd3726"
        ]));
        Assert.That(FormatItems([selected]), Is.EqualTo([
            "C000CC0900 Undead Hordes | The Greywater Chronicle | e5bc0f28c999c93934e5db08a2da2e401763a1cc5f11f365f2a159fe94dd3726"
        ]));
        Assert.That(selected.PortraitKey, Is.EqualTo(new AssetSpriteKey.UnitPortrait(new UnitDefinitionId("G000UU0097")) { ModId = null }));
        Assert.That(
            $"{firstScenario.CustomScenarioId} | {firstScenario.Id} | {firstScenario.Name}",
            Is.EqualTo("e5bc0f28c999c93934e5db08a2da2e401763a1cc5f11f365f2a159fe94dd3726 | S900SC0000 | Greywater Crossing"));
        Assert.That(viewModel.IsCustomCampaignSelected, Is.True);
        Assert.That(gameViewModel.Screens, Is.EqualTo([viewModel]));
        Assert.That(sb.GetTree(), Is.EquivalentTo([
            "scenarios/",
            "scenarios/e5bc0f28c999c93934e5db08a2da2e401763a1cc5f11f365f2a159fe94dd3726.csg"
        ]));
    }

    [Test]
    public async Task ImportInvalidTest()
    {
        using Sandbox sb = Sandbox.Create();

        CustomScenarioStore customScenarioStore = new(sb.GetPath("scenarios"));
        GameViewModel gameViewModel = new TestGameViewModelBuilder().WithCustomScenarioStore(customScenarioStore).Build();

        await gameViewModel.ShowCampaignSelectCommand.ExecuteAsync(null);

        CampaignSelectScreenViewModel viewModel = Assert.IsOfType<CampaignSelectScreenViewModel>(gameViewModel.RootScreen);

        await viewModel.ImportCommand.ExecuteAsync([
            new("Greywater Crossing.sg", File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "TestScenarios", "GreywaterCrossing.sg")))
        ]);

        ErrorScreenViewModel error = Assert.IsOfType<ErrorScreenViewModel>(gameViewModel.TopScreen);

        Assert.That(error.Message, Is.EqualTo("Failed to import Greywater Crossing.sg.\nArchive does not start with 'MQDB'."));
        Assert.That(sb.GetTree(), Is.Empty);
    }

    [Test]
    public async Task ImportManyInvalidTest()
    {
        using Sandbox sb = Sandbox.Create();

        CustomScenarioStore customScenarioStore = new(sb.GetPath("scenarios"));
        GameViewModel gameViewModel = new TestGameViewModelBuilder().WithCustomScenarioStore(customScenarioStore).Build();

        await gameViewModel.ShowCampaignSelectCommand.ExecuteAsync(null);

        CampaignSelectScreenViewModel viewModel = Assert.IsOfType<CampaignSelectScreenViewModel>(gameViewModel.RootScreen);

        await viewModel.ImportCommand.ExecuteAsync([
            new("Greywater Crossing.sg", File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "TestScenarios", "GreywaterCrossing.sg"))),
            new("Greywater Chronicle.csg", File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "TestScenarios", "GreywaterChronicle.csg")))
        ]);

        ErrorScreenViewModel error = Assert.IsOfType<ErrorScreenViewModel>(gameViewModel.TopScreen);

        Assert.That(error.Message, Is.EqualTo("Failed to import Greywater Crossing.sg.\nArchive does not start with 'MQDB'."));
        Assert.That(gameViewModel.Screens, Is.EqualTo(new AbstractScreenViewModel[] { viewModel, error }));
        Assert.That(viewModel.IsCustomCampaignSelected, Is.False);
        Assert.That(sb.GetTree(), Is.Empty);
    }

    [Test]
    public async Task DeleteTest()
    {
        using Sandbox sb = Sandbox.Create();

        CustomScenarioStore customScenarioStore = new(sb.GetPath("scenarios"));

        await customScenarioStore.SaveAsync(CustomScenarioFile.Create(
            modId: null, CustomScenarioType.Campaign,
            File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "TestScenarios", "GreywaterChronicle.csg"))));

        GameViewModel gameViewModel = new TestGameViewModelBuilder().WithCustomScenarioStore(customScenarioStore).Build();

        await gameViewModel.ShowCampaignSelectCommand.ExecuteAsync(null);

        CampaignSelectScreenViewModel viewModel = Assert.IsOfType<CampaignSelectScreenViewModel>(gameViewModel.RootScreen);

        Assert.That(viewModel.DeleteCommand.CanExecute(null), Is.False);

        viewModel.SelectedCampaign = viewModel.CustomCampaigns[0];
        viewModel.DeleteCommand.Execute(null);

        ConfirmPromptViewModel prompt = Assert.IsOfType<ConfirmPromptViewModel>(gameViewModel.TopScreen);

        await prompt.ConfirmCommand.ExecuteAsync(null);

        Assert.That(FormatItems(viewModel.CustomCampaigns), Is.Empty);
        Assert.That(viewModel.SelectedCampaign, Is.SameAs(viewModel.MainCampaigns[0]));
        Assert.That(gameViewModel.Screens, Is.EqualTo([viewModel]));
        Assert.That(sb.GetTree(), Is.EqualTo(["scenarios/"]));
    }
}
