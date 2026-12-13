using System.IO.Compression;
using Gallean.Common;
using Gallean.Configuration;
using Gallean.Engine;
using Gallean.Entities.GameData;
using Gallean.Tests.Common;

namespace Gallean.Client.Tests;

public sealed class ModSelectPromptViewModelTests
{
    [Test]
    public async Task ScenarioSelectTest()
    {
        using Sandbox sb = Sandbox.Create();

        ZipFile.ExtractToDirectory(GameDataCommon.Path, sb.GetPath("Data"));
        sb.CreateDirectory("Data/Mods/alliance");
        sb.CreateDirectory("Data/Mods/nevendaar");
        ZipFile.CreateFromDirectory(sb.GetPath("Data"), sb.GetPath("Data.galleandata"));

        GameLoader gameLoader = new(new RandomProvider(0), GameDataCommon.Path, mod: null);
        GameLoader allianceGameLoader = new(new RandomProvider(0), sb.GetPath("Data.galleandata"), new ModInfo(new ModId("alliance"), "Alliance", "0.9"));
        GameLoader nevendaarGameLoader = new(new RandomProvider(0), sb.GetPath("Data.galleandata"), new ModInfo(new ModId("nevendaar"), "Nevendaar", "1.2"));
        using GameViewModel gameViewModel = new TestGameViewModelBuilder()
            .WithGameLoaders([gameLoader, allianceGameLoader, nevendaarGameLoader])
            .WithSaveStore(new GameSaveStore(sb.GetPath("saves"), 10))
            .Build();
        await gameViewModel.ShowMainMenuCommand.ExecuteAsync(null);

        await gameViewModel.ShowScenarioSelectCommand.ExecuteAsync(null);

        Assert.That(gameViewModel.RootScreen, Is.InstanceOf<MainMenuScreenViewModel>());

        ModSelectPromptViewModel prompt = Assert.IsOfType<ModSelectPromptViewModel>(gameViewModel.TopScreen);

        Assert.That(prompt.Items, Is.EqualTo([
            new ModSelectItemViewModel(ModId: null, "Original game", Version: null),
            new ModSelectItemViewModel(new ModId("alliance"), "Alliance", "0.9"),
            new ModSelectItemViewModel(new ModId("nevendaar"), "Nevendaar", "1.2")
        ]));
        Assert.That(prompt.SelectedItem, Is.EqualTo(new ModSelectItemViewModel(ModId: null, "Original game", Version: null)));

        prompt.SelectedItem = prompt.Items[2];
        await prompt.SelectCommand.ExecuteAsync(null);

        ScenarioSelectScreenViewModel screen = Assert.IsOfType<ScenarioSelectScreenViewModel>(gameViewModel.TopScreen);
        GameScenario scenario = Assert.NotNull(screen.SelectedScenario);

        Assert.That(scenario.ModId, Is.EqualTo(new ModId("nevendaar")));
    }

    [Test]
    public async Task CampaignSelectTest()
    {
        using Sandbox sb = Sandbox.Create();

        ZipFile.ExtractToDirectory(GameDataCommon.Path, sb.GetPath("Data"));
        sb.CreateDirectory("Data/Mods/nevendaar");
        ZipFile.CreateFromDirectory(sb.GetPath("Data"), sb.GetPath("Data.galleandata"));

        GameLoader gameLoader = new(new RandomProvider(0), GameDataCommon.Path, mod: null);
        GameLoader modGameLoader = new(new RandomProvider(0), sb.GetPath("Data.galleandata"), new ModInfo(new ModId("nevendaar"), "Nevendaar", "1.2"));
        using GameViewModel gameViewModel = new TestGameViewModelBuilder()
            .WithGameLoaders([gameLoader, modGameLoader])
            .WithSaveStore(new GameSaveStore(sb.GetPath("saves"), 10))
            .Build();
        await gameViewModel.ShowMainMenuCommand.ExecuteAsync(null);

        await gameViewModel.ShowCampaignSelectCommand.ExecuteAsync(null);

        ModSelectPromptViewModel prompt = Assert.IsOfType<ModSelectPromptViewModel>(gameViewModel.TopScreen);

        prompt.SelectedItem = prompt.Items[0];
        await prompt.SelectCommand.ExecuteAsync(null);

        CampaignSelectScreenViewModel screen = Assert.IsOfType<CampaignSelectScreenViewModel>(gameViewModel.TopScreen);
        CampaignSelectItemViewModel campaign = Assert.NotNull(screen.SelectedCampaign);

        Assert.That(campaign.Campaign.Scenarios[0].ModId, Is.Null);
    }

    [Test]
    public async Task CloseTest()
    {
        using Sandbox sb = Sandbox.Create();

        ZipFile.ExtractToDirectory(GameDataCommon.Path, sb.GetPath("Data"));
        sb.CreateDirectory("Data/Mods/nevendaar");
        ZipFile.CreateFromDirectory(sb.GetPath("Data"), sb.GetPath("Data.galleandata"));

        GameLoader gameLoader = new(new RandomProvider(0), GameDataCommon.Path, mod: null);
        GameLoader modGameLoader = new(new RandomProvider(0), sb.GetPath("Data.galleandata"), new ModInfo(new ModId("nevendaar"), "Nevendaar", "1.2"));
        using GameViewModel gameViewModel = new TestGameViewModelBuilder()
            .WithGameLoaders([gameLoader, modGameLoader])
            .WithSaveStore(new GameSaveStore(sb.GetPath("saves"), 10))
            .Build();
        await gameViewModel.ShowMainMenuCommand.ExecuteAsync(null);

        await gameViewModel.ShowScenarioSelectCommand.ExecuteAsync(null);

        ModSelectPromptViewModel prompt = Assert.IsOfType<ModSelectPromptViewModel>(gameViewModel.TopScreen);

        prompt.CloseCommand.Execute(null);

        Assert.That(gameViewModel.TopScreen, Is.InstanceOf<MainMenuScreenViewModel>());
    }
}
