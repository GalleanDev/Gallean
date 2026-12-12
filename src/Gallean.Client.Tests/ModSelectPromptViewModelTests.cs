using System.IO.Compression;
using Gallean.Common;
using Gallean.Configuration;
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
        sb.CreateDirectory("Data/Mods/nevendaar");
        ZipFile.CreateFromDirectory(sb.GetPath("Data"), sb.GetPath("Data.galleandata"));

        GameLoader gameLoader = new(new RandomProvider(0), GameDataCommon.Path, modId: null);
        GameLoader modGameLoader = new(new RandomProvider(0), sb.GetPath("Data.galleandata"), new ModId("nevendaar"));
        using GameViewModel gameViewModel = new TestGameViewModelBuilder()
            .WithGameLoaders([gameLoader, modGameLoader])
            .WithSaveStore(new GameSaveStore(sb.GetPath("saves"), 10))
            .Build();
        await gameViewModel.ShowMainMenuCommand.ExecuteAsync(null);

        await gameViewModel.ShowScenarioSelectCommand.ExecuteAsync(null);

        Assert.That(gameViewModel.RootScreen, Is.InstanceOf<MainMenuScreenViewModel>());

        ModSelectPromptViewModel prompt = Assert.IsOfType<ModSelectPromptViewModel>(gameViewModel.TopScreen);

        Assert.That(prompt.Items, Is.EqualTo([
            new ModSelectItemViewModel(ModId: null, "Original game"),
            new ModSelectItemViewModel(new ModId("nevendaar"), "nevendaar")
        ]));
        Assert.That(prompt.SelectedItem, Is.EqualTo(new ModSelectItemViewModel(ModId: null, "Original game")));

        prompt.SelectedItem = prompt.Items[1];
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

        GameLoader gameLoader = new(new RandomProvider(0), GameDataCommon.Path, modId: null);
        GameLoader modGameLoader = new(new RandomProvider(0), sb.GetPath("Data.galleandata"), new ModId("nevendaar"));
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

        GameLoader gameLoader = new(new RandomProvider(0), GameDataCommon.Path, modId: null);
        GameLoader modGameLoader = new(new RandomProvider(0), sb.GetPath("Data.galleandata"), new ModId("nevendaar"));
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
