using System.Collections.Immutable;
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
    public async Task SelectTest()
    {
        using Sandbox sb = Sandbox.Create();

        ZipFile.ExtractToDirectory(GameDataCommon.Path, sb.GetPath("Data"));
        sb.CreateDirectory("Data/Mods/alliance");
        sb.CreateDirectory("Data/Mods/renegades");
        ZipFile.CreateFromDirectory(sb.GetPath("Data"), sb.GetPath("Data.galleandata"));

        GameLoader gameLoader = new(new RandomProvider(0), GameDataCommon.Path, modDataPaths: [], mod: null);
        GameLoader allianceGameLoader = new(new RandomProvider(0), sb.GetPath("Data.galleandata"), modDataPaths: [], new ModInfo(new ModId("alliance"), "Alliance", "0.9", "Emanuel Wall", ImmutableSortedDictionary<Language, string>.Empty, [Language.English, Language.Polish]));
        GameLoader renegadesGameLoader = new(new RandomProvider(0), sb.GetPath("Data.galleandata"), modDataPaths: [], new ModInfo(new ModId("renegades"), "Renegades", "1.2", "Ethan Petty", ImmutableSortedDictionary<Language, string>.Empty, [Language.Polish]));
        using TestAssetProvider assets = new TestAssetProviderBuilder()
            .ResolveSprite(_ => null, long.MaxValue)
            .ResolveAnimation(_ => null, long.MaxValue)
            .ResolveSound(_ => null, long.MaxValue)
            .WithMod(new ModId("renegades"))
            .Build();
        using GameViewModel gameViewModel = new TestGameViewModelBuilder()
            .WithAssets(assets)
            .WithGameLoaders([gameLoader, allianceGameLoader, renegadesGameLoader])
            .WithCustomScenarioStore(new CustomScenarioStore(sb.GetPath("scenarios")))
            .Build();

        await gameViewModel.ShowCampaignSelectCommand.ExecuteAsync(null);

        CampaignSelectScreenViewModel screen = Assert.IsOfType<CampaignSelectScreenViewModel>(gameViewModel.TopScreen);

        Assert.That(screen.Mod, Is.Null);

        screen.SelectModCommand.Execute(null);

        ModSelectPromptViewModel prompt = Assert.IsOfType<ModSelectPromptViewModel>(gameViewModel.TopScreen);

        Assert.That(prompt.Items, Is.EqualTo([
            new ModSelectItemViewModel(ModId: null, "Original game", Version: null, Author: null, Description: null, [Language.English, Language.Czech, Language.French, Language.German, Language.Italian, Language.Polish, Language.Russian, Language.Spanish]),
            new ModSelectItemViewModel(new ModId("alliance"), "Alliance", "0.9", "Emanuel Wall", Description: null, [Language.English, Language.Polish]),
            new ModSelectItemViewModel(new ModId("renegades"), "Renegades", "1.2", "Ethan Petty", Description: null, [Language.Polish])
        ]));
        Assert.That(prompt.SelectedItem, Is.EqualTo(new ModSelectItemViewModel(ModId: null, "Original game", Version: null, Author: null, Description: null, [Language.English, Language.Czech, Language.French, Language.German, Language.Italian, Language.Polish, Language.Russian, Language.Spanish])));

        prompt.SelectedItem = prompt.Items[2];
        await prompt.SelectCommand.ExecuteAsync(null);

        CampaignSelectScreenViewModel modScreen = Assert.IsOfType<CampaignSelectScreenViewModel>(gameViewModel.TopScreen);
        CampaignSelectItemViewModel campaign = Assert.NotNull(modScreen.SelectedCampaign);

        Assert.That(modScreen.Mod, Is.EqualTo(new ModInfo(new ModId("renegades"), "Renegades", "1.2", "Ethan Petty", ImmutableSortedDictionary<Language, string>.Empty, [Language.Polish])));
        Assert.That(campaign.Campaign.Scenarios[0].ModId, Is.EqualTo(new ModId("renegades")));
        Assert.That(gameViewModel.Screens, Is.EqualTo([modScreen]));
        Assert.That(screen.IsOpen, Is.False);

        modScreen.SelectModCommand.Execute(null);

        ModSelectPromptViewModel modPrompt = Assert.IsOfType<ModSelectPromptViewModel>(gameViewModel.TopScreen);

        Assert.That(modPrompt.SelectedItem, Is.EqualTo(new ModSelectItemViewModel(new ModId("renegades"), "Renegades", "1.2", "Ethan Petty", Description: null, [Language.Polish])));

        modPrompt.SelectedItem = modPrompt.Items[0];
        await modPrompt.SelectCommand.ExecuteAsync(null);

        CampaignSelectScreenViewModel originalScreen = Assert.IsOfType<CampaignSelectScreenViewModel>(gameViewModel.TopScreen);
        CampaignSelectItemViewModel originalCampaign = Assert.NotNull(originalScreen.SelectedCampaign);

        Assert.That(originalScreen.Mod, Is.Null);
        Assert.That(originalCampaign.Campaign.Scenarios[0].ModId, Is.Null);
    }

    [Test]
    public async Task SelectSameTest()
    {
        using Sandbox sb = Sandbox.Create();

        ZipFile.ExtractToDirectory(GameDataCommon.Path, sb.GetPath("Data"));
        sb.CreateDirectory("Data/Mods/renegades");
        ZipFile.CreateFromDirectory(sb.GetPath("Data"), sb.GetPath("Data.galleandata"));

        GameLoader gameLoader = new(new RandomProvider(0), GameDataCommon.Path, modDataPaths: [], mod: null);
        GameLoader modGameLoader = new(new RandomProvider(0), sb.GetPath("Data.galleandata"), modDataPaths: [], new ModInfo(new ModId("renegades"), "Renegades", "1.2", "Ethan Petty", ImmutableSortedDictionary<Language, string>.Empty, [Language.Polish]));
        using GameViewModel gameViewModel = new TestGameViewModelBuilder()
            .WithGameLoaders([gameLoader, modGameLoader])
            .WithCustomScenarioStore(new CustomScenarioStore(sb.GetPath("scenarios")))
            .Build();

        await gameViewModel.ShowCampaignSelectCommand.ExecuteAsync(null);

        CampaignSelectScreenViewModel screen = Assert.IsOfType<CampaignSelectScreenViewModel>(gameViewModel.TopScreen);

        screen.SelectModCommand.Execute(null);

        ModSelectPromptViewModel prompt = Assert.IsOfType<ModSelectPromptViewModel>(gameViewModel.TopScreen);

        await prompt.SelectCommand.ExecuteAsync(null);

        Assert.That(gameViewModel.Screens, Is.EqualTo([screen]));
    }

    [Test]
    public async Task CloseTest()
    {
        using Sandbox sb = Sandbox.Create();

        ZipFile.ExtractToDirectory(GameDataCommon.Path, sb.GetPath("Data"));
        sb.CreateDirectory("Data/Mods/renegades");
        ZipFile.CreateFromDirectory(sb.GetPath("Data"), sb.GetPath("Data.galleandata"));

        GameLoader gameLoader = new(new RandomProvider(0), GameDataCommon.Path, modDataPaths: [], mod: null);
        GameLoader modGameLoader = new(new RandomProvider(0), sb.GetPath("Data.galleandata"), modDataPaths: [], new ModInfo(new ModId("renegades"), "Renegades", "1.2", "Ethan Petty", ImmutableSortedDictionary<Language, string>.Empty, [Language.Polish]));
        using GameViewModel gameViewModel = new TestGameViewModelBuilder()
            .WithGameLoaders([gameLoader, modGameLoader])
            .WithCustomScenarioStore(new CustomScenarioStore(sb.GetPath("scenarios")))
            .Build();

        await gameViewModel.ShowCampaignSelectCommand.ExecuteAsync(null);

        CampaignSelectScreenViewModel screen = Assert.IsOfType<CampaignSelectScreenViewModel>(gameViewModel.TopScreen);

        screen.SelectModCommand.Execute(null);

        ModSelectPromptViewModel prompt = Assert.IsOfType<ModSelectPromptViewModel>(gameViewModel.TopScreen);

        prompt.CloseCommand.Execute(null);

        Assert.That(gameViewModel.Screens, Is.EqualTo([screen]));
    }

    [Test]
    public void DescriptionTest()
    {
        ModInfo[] mods =
        [
            new(
                new ModId("alliance"),
                "Alliance",
                "0.9",
                "Emanuel Wall",
                new Dictionary<Language, string> { [Language.Polish] = "Nowa saga.", [Language.English] = "A new saga.", [Language.Russian] = "Новая сага." }.ToImmutableSortedDictionary(),
                [Language.English, Language.Polish]),
            new(
                new ModId("clans"),
                "Clans",
                "1.0",
                Author: null,
                new Dictionary<Language, string> { [Language.Polish] = "Nowe klany.", [Language.English] = "New clans." }.ToImmutableSortedDictionary(),
                [Language.English, Language.Polish]),
            new(
                new ModId("renegades"),
                "Renegades",
                "1.2",
                "Ethan Petty",
                new Dictionary<Language, string> { [Language.Polish] = "Nowe jednostki." }.ToImmutableSortedDictionary(),
                [Language.Polish]),
            new(new ModId("undead"), "Undead", "2.0", Author: null, ImmutableSortedDictionary<Language, string>.Empty, [Language.Russian])
        ];

        ModSelectPromptViewModel prompt = new(mods, selectedModId: null, Language.Russian, async _ => { });

        Assert.That(prompt.Items, Is.EqualTo([
            new ModSelectItemViewModel(ModId: null, "Original game", Version: null, Author: null, Description: null, [Language.English, Language.Czech, Language.French, Language.German, Language.Italian, Language.Polish, Language.Russian, Language.Spanish]),
            new ModSelectItemViewModel(new ModId("alliance"), "Alliance", "0.9", "Emanuel Wall", "Новая сага.", [Language.English, Language.Polish]),
            new ModSelectItemViewModel(new ModId("clans"), "Clans", "1.0", Author: null, "New clans.", [Language.English, Language.Polish]),
            new ModSelectItemViewModel(new ModId("renegades"), "Renegades", "1.2", "Ethan Petty", "Nowe jednostki.", [Language.Polish]),
            new ModSelectItemViewModel(new ModId("undead"), "Undead", "2.0", Author: null, Description: null, [Language.Russian])
        ]));
    }

    [Test]
    public void OrderTest()
    {
        ModInfo[] mods =
        [
            new(new ModId("alliance"), "Renegades", "1.2", "Ethan Petty", ImmutableSortedDictionary<Language, string>.Empty, [Language.Polish]),
            new(new ModId("clans-2"), "Clans", "2.0", Author: null, ImmutableSortedDictionary<Language, string>.Empty, [Language.English]),
            new(new ModId("clans-1"), "Clans", "1.0", Author: null, ImmutableSortedDictionary<Language, string>.Empty, [Language.English]),
            new(new ModId("renegades"), "alliance", "0.9", "Emanuel Wall", ImmutableSortedDictionary<Language, string>.Empty, [Language.English, Language.Polish])
        ];

        ModSelectPromptViewModel prompt = new(mods, selectedModId: null, Language.English, async _ => { });

        Assert.That(prompt.Items, Is.EqualTo([
            new ModSelectItemViewModel(ModId: null, "Original game", Version: null, Author: null, Description: null, [Language.English, Language.Czech, Language.French, Language.German, Language.Italian, Language.Polish, Language.Russian, Language.Spanish]),
            new ModSelectItemViewModel(new ModId("renegades"), "alliance", "0.9", "Emanuel Wall", Description: null, [Language.English, Language.Polish]),
            new ModSelectItemViewModel(new ModId("clans-1"), "Clans", "1.0", Author: null, Description: null, [Language.English]),
            new ModSelectItemViewModel(new ModId("clans-2"), "Clans", "2.0", Author: null, Description: null, [Language.English]),
            new ModSelectItemViewModel(new ModId("alliance"), "Renegades", "1.2", "Ethan Petty", Description: null, [Language.Polish])
        ]));
    }

    [Test]
    public async Task MissingAssetPackTest()
    {
        using Sandbox sb = Sandbox.Create();

        ZipFile.ExtractToDirectory(GameDataCommon.Path, sb.GetPath("Data"));
        sb.CreateDirectory("Data/Mods/alliance");
        sb.CreateDirectory("Data/Mods/renegades");
        ZipFile.CreateFromDirectory(sb.GetPath("Data"), sb.GetPath("Data.galleandata"));

        GameLoader gameLoader = new(new RandomProvider(0), GameDataCommon.Path, modDataPaths: [], mod: null);
        GameLoader allianceGameLoader = new(new RandomProvider(0), sb.GetPath("Data.galleandata"), modDataPaths: [], new ModInfo(new ModId("alliance"), "Alliance", "0.9", "Emanuel Wall", ImmutableSortedDictionary<Language, string>.Empty, [Language.English, Language.Polish]));
        GameLoader renegadesGameLoader = new(new RandomProvider(0), sb.GetPath("Data.galleandata"), modDataPaths: [], new ModInfo(new ModId("renegades"), "Renegades", "1.2", "Ethan Petty", ImmutableSortedDictionary<Language, string>.Empty, [Language.Polish]));
        using TestAssetProvider assets = new TestAssetProviderBuilder()
            .ResolveSprite(_ => null, long.MaxValue)
            .ResolveAnimation(_ => null, long.MaxValue)
            .ResolveSound(_ => null, long.MaxValue)
            .WithMod(new ModId("alliance"))
            .Build();
        using GameViewModel gameViewModel = new TestGameViewModelBuilder()
            .WithAssets(assets)
            .WithGameLoaders([gameLoader, allianceGameLoader, renegadesGameLoader])
            .WithCustomScenarioStore(new CustomScenarioStore(sb.GetPath("scenarios")))
            .Build();

        await gameViewModel.ShowModCampaignSelectAsync(new ModId("alliance"));

        CampaignSelectScreenViewModel screen = Assert.IsOfType<CampaignSelectScreenViewModel>(gameViewModel.TopScreen);

        screen.SelectModCommand.Execute(null);

        ModSelectPromptViewModel prompt = Assert.IsOfType<ModSelectPromptViewModel>(gameViewModel.TopScreen);

        prompt.SelectedItem = prompt.Items[2];
        await prompt.SelectCommand.ExecuteAsync(null);

        ModAssetsPromptViewModel assetsPrompt = Assert.IsOfType<ModAssetsPromptViewModel>(gameViewModel.TopScreen);

        Assert.That(assetsPrompt.Message, Is.EqualTo("Your current asset pack does not include the assets of the mod Renegades."));
        Assert.That(gameViewModel.Screens, Is.EqualTo(new AbstractScreenViewModel[] { screen, assetsPrompt }));

        assetsPrompt.CloseCommand.Execute(null);

        Assert.That(gameViewModel.Screens, Is.EqualTo([screen]));
        Assert.That(screen.Mod, Is.EqualTo(new ModInfo(new ModId("alliance"), "Alliance", "0.9", "Emanuel Wall", ImmutableSortedDictionary<Language, string>.Empty, [Language.English, Language.Polish])));
    }
}
