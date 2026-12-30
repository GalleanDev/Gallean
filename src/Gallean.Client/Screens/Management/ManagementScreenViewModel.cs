using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Gallean.Engine;

namespace Gallean.Client;

internal sealed partial class ManagementScreenViewModel : AbstractGameScreenViewModel
{
    private const int MaxLeaderNameLength = 20;

    public ManagementScreenViewModel(
        GameModel gameModel,
        GameViewModel gameViewModel,
        ManagementScreenType type,
        WorldFortificationId? fortificationId,
        ScreenMusic music,
        AssetSoundKey? openSound,
        Func<ManagementScreenViewModel, ManagementTabViewModel> createTab)
        : base(gameModel, gameViewModel)
    {
        Type = type;
        FortificationId = fortificationId;
        Music = music;
        OpenSound = openSound;
        Tabs = [createTab(this)];
        SelectedTab = Tabs[0];
        SelectedTab.IsSelected = true;
        PlayerResources = new ResourceSetViewModel(WorldState.Players[ViewPlayerId].Resources, SelectedTab.ResourceProjection);
    }

    public ManagementScreenType Type { get; }
    public WorldFortificationId? FortificationId { get; }
    public IReadOnlyList<ManagementTabViewModel> Tabs { get; }
    public ManagementTabViewModel Tab => SelectedTab;

    public override bool BlurBackdrop => true;
    public override bool HideCursorInGamepadMode => SelectedTab is SpellbookTabViewModel;

    public override ScreenMusic Music { get; }
    public override AssetSoundKey? OpenSound { get; }
    public override AssetSoundKey? CloseSound => SelectedTab.CloseSound;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HideCursorInGamepadMode))]
    public partial ManagementTabViewModel SelectedTab { get; private set; }

    [ObservableProperty]
    public partial ResourceSetViewModel PlayerResources { get; private set; }

    public static ManagementScreenViewModel CreateForFortification(GameModel gameModel, GameViewModel gameViewModel, WorldFortificationId fortificationId)
    {
        WorldFortification? fortification = gameModel.Snapshot.WorldState.Fortifications.GetValueOrDefault(fortificationId);
        ManagementScreenType type;

        if (fortification is WorldCapital)
        {
            type = ManagementScreenType.Capital;
        }
        else
        {
            type = ManagementScreenType.City;
        }

        ScreenMusic music = ResolveFortificationMusic(gameModel, fortificationId);
        AssetSoundKey? openSound = ResolveFortificationOpenSound(gameModel, fortificationId);

        return new ManagementScreenViewModel(
            gameModel,
            gameViewModel,
            type,
            fortificationId,
            music,
            openSound,
            screen => new CityTabViewModel(gameModel, gameViewModel, screen, fortificationId));
    }

    public static ManagementScreenViewModel CreateForStack(GameModel gameModel, GameViewModel gameViewModel, WorldStackId stackId)
    {
        WorldState world = gameModel.Snapshot.WorldState;
        WorldPlan plan = WorldPlan.For(world);
        WorldStack stack = world.Stacks[stackId];
        WorldFortification? fortification = plan.GetFortificationAt(stack.Position);
        WorldFortificationId? fortificationId;

        if (fortification is not null && fortification.Owner == stack.OwnerId)
        {
            fortificationId = fortification.Id;
        }
        else
        {
            fortificationId = null;
        }

        return new ManagementScreenViewModel(
            gameModel,
            gameViewModel,
            ManagementScreenType.Stack,
            fortificationId,
            ScreenMusic.Keep,
            null,
            screen => new StackTabViewModel(gameModel, gameViewModel, screen, stackId));
    }

    public static ManagementScreenViewModel CreateForSite(
        GameModel gameModel,
        GameViewModel gameViewModel,
        WorldSiteId siteId,
        WorldStackId stackId)
    {
        WorldSite site = gameModel.Snapshot.WorldState.Sites[siteId];

        return new ManagementScreenViewModel(gameModel, gameViewModel, ManagementScreenType.Site, null, ScreenMusic.Keep, null, screen => site switch
        {
            WorldMerchantSite => new MerchantTabViewModel(gameModel, gameViewModel, screen, siteId, stackId),
            WorldMageSite => new MageTabViewModel(gameModel, gameViewModel, screen, siteId, stackId),
            WorldMercenarySite => new MercenaryTabViewModel(gameModel, gameViewModel, screen, siteId, stackId),
            WorldTrainerSite => new TrainerTabViewModel(gameModel, gameViewModel, screen, stackId),
            WorldMarketSite => new MarketTabViewModel(gameModel, gameViewModel, screen, siteId, stackId)
        });
    }

    public static ManagementScreenViewModel CreateForExchange(
        GameModel gameModel,
        GameViewModel gameViewModel,
        WorldStackId stackId,
        WorldStackId otherStackId)
    {
        return new ManagementScreenViewModel(
            gameModel,
            gameViewModel,
            ManagementScreenType.Exchange,
            null,
            ScreenMusic.Keep,
            null,
            screen => new ExchangeTabViewModel(gameModel, gameViewModel, screen, stackId, otherStackId));
    }

    public static ManagementScreenViewModel CreateForSpellbook(GameModel gameModel, GameViewModel gameViewModel, WorldFortificationId? fortificationId)
    {
        return new ManagementScreenViewModel(
            gameModel,
            gameViewModel,
            ManagementScreenType.Spellbook,
            fortificationId,
            ScreenMusic.Keep,
            new AssetSoundKey.BookOpen { ModId = gameModel.ModId },
            screen => new SpellbookTabViewModel(gameModel, gameViewModel, screen));
    }

    public static ManagementScreenViewModel CreateForQuest(GameModel gameModel, GameViewModel gameViewModel, WorldFortificationId? fortificationId)
    {
        return new ManagementScreenViewModel(
            gameModel,
            gameViewModel,
            ManagementScreenType.Quest,
            fortificationId,
            ScreenMusic.Keep,
            new AssetSoundKey.BookOpen { ModId = gameModel.ModId },
            screen => new QuestTabViewModel(gameModel, gameViewModel, screen));
    }

    public static ManagementScreenViewModel CreateForBuildings(
        GameModel gameModel,
        GameViewModel gameViewModel,
        WorldFortificationId capitalId,
        WorldFortificationId? fortificationId)
    {
        return new ManagementScreenViewModel(
            gameModel,
            gameViewModel,
            ManagementScreenType.Buildings,
            fortificationId,
            ResolveFortificationMusic(gameModel, capitalId),
            null,
            screen => new BuildingTabViewModel(gameModel, gameViewModel, screen));
    }

    public static ManagementScreenViewModel CreateForDiplomacy(GameModel gameModel, GameViewModel gameViewModel, WorldFortificationId? fortificationId)
    {
        return new ManagementScreenViewModel(
            gameModel,
            gameViewModel,
            ManagementScreenType.Diplomacy,
            fortificationId,
            ScreenMusic.Keep,
            null,
            screen => new DiplomacyTabViewModel(gameModel, gameViewModel, screen));
    }

    private static ScreenMusic ResolveFortificationMusic(GameModel gameModel, WorldFortificationId fortificationId)
    {
        WorldState world = gameModel.Snapshot.WorldState;

        if (world.Fortifications.GetValueOrDefault(fortificationId) is WorldCapital capital)
        {
            WorldRace race = world.Players[capital.OwnerId].Race;
            List<AssetSoundKey> tracks = [];

            for (int variant = 0; variant < AssetSoundKey.CapitalMusic.VariantCount; variant++)
            {
                tracks.Add(new AssetSoundKey.CapitalMusic(race, variant) { ModId = gameModel.ModId });
            }

            return ScreenMusic.Tracks(MusicQueue.Create(tracks, isLooping: true));
        }
        else
        {
            return ScreenMusic.Keep;
        }
    }

    private static AssetSoundKey? ResolveFortificationOpenSound(GameModel gameModel, WorldFortificationId fortificationId)
    {
        WorldFortification? fortification = gameModel.Snapshot.WorldState.Fortifications.GetValueOrDefault(fortificationId);

        if (fortification is WorldCapital)
        {
            return new AssetSoundKey.InterfaceOpen { ModId = gameModel.ModId };
        }
        else
        {
            return null;
        }
    }

    protected override bool TryClose()
    {
        if (!SelectedTab.TryCancel())
        {
            CloseSelf();
        }

        return true;
    }

    protected override void OnSnapshotChanged(GameSnapshot current)
    {
        PlayerResources = PlayerResources.Update(current.WorldState.Players[current.ViewPlayerId].Resources);
    }

    protected override void OnDispose()
    {
        foreach (ManagementTabViewModel tab in Tabs)
        {
            tab.Dispose();
        }
    }

    [RelayCommand(CanExecute = nameof(CanSelectPreviousTab))]
    private void SelectPreviousTab()
    {
        if (Tabs.Count > 1)
        {
            // Multi-tab switching — not yet implemented
            return;
        }

        NavigateCities(previous: true);
    }

    private bool CanSelectPreviousTab()
    {
        return Tabs.Count > 1 || CanNavigateCities();
    }

    [RelayCommand(CanExecute = nameof(CanSelectNextTab))]
    private void SelectNextTab()
    {
        if (Tabs.Count > 1)
        {
            // Multi-tab switching — not yet implemented
            return;
        }

        NavigateCities(previous: false);
    }

    private bool CanSelectNextTab()
    {
        return Tabs.Count > 1 || CanNavigateCities();
    }

    private bool CanNavigateCities()
    {
        return (Type == ManagementScreenType.Capital || Type == ManagementScreenType.City)
            && GetSortedPlayerCities().Count > 1;
    }

    private void NavigateCities(bool previous)
    {
        IReadOnlyList<WorldFortificationId> cities = GetSortedPlayerCities();
        if (cities.Count == 0 || FortificationId is not { } currentId) return;

        int current = -1;
        for (int i = 0; i < cities.Count; i++)
        {
            if (cities[i] == currentId)
            {
                current = i;
                break;
            }
        }

        if (current < 0) current = 0;

        int next = previous
            ? (current - 1 + cities.Count) % cities.Count
            : (current + 1) % cities.Count;

        Game.ReplaceScreen(this, ManagementScreenViewModel.CreateForFortification(GameModel, Game, cities[next]));
    }

    private IReadOnlyList<WorldFortificationId> GetSortedPlayerCities()
    {
        List<WorldFortificationId> result = [];

        foreach (WorldFortification fortification in WorldState.Fortifications.Values)
        {
            bool isOwned = fortification switch
            {
                WorldCapital cap => cap.OwnerId == ViewPlayerId && cap.CapturedById == null,
                WorldCity city   => city.OwnerId == ViewPlayerId,
                _                => false
            };

            if (isOwned) result.Add(fortification.Id);
        }

        result.Sort();
        return result;
    }

    [RelayCommand]
    private void RenameLeader(StackLeaderViewModel? leader)
    {
        if (leader is not null)
        {
            WorldStackId stackId = leader.StackId;

            Game.OpenScreen(new TextPromptViewModel(
                TrSpans("Hero name"),
                Tr("Enter a new name for your hero."),
                leader.Title,
                Tr("Hero name"),
                MaxLeaderNameLength,
                name => RenameLeaderConfirmedAsync(stackId, name)));
        }
    }

    private async Task RenameLeaderConfirmedAsync(WorldStackId stackId, string name)
    {
        await TryDispatchWorldActionAsync(new WorldRenameLeaderCommand(stackId, name));
    }
}
