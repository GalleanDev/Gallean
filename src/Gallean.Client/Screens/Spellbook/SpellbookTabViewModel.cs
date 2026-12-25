using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Gallean.Engine;

namespace Gallean.Client;

internal sealed partial class SpellbookTabViewModel : ManagementTabViewModel, IDragDropProvider, IDragDropHost
{
    private WorldSpellDefinitionId? selectedSpellId;
    private bool isGamepadConnected;

    public SpellbookTabViewModel(GameModel gameModel, GameViewModel gameViewModel, ManagementScreenViewModel screen)
        : base(gameModel, gameViewModel)
    {
        Screen = screen;
        DragDrop = new DragDropViewModel(gameModel, this);

        Game.PropertyChanged += OnGamePropertyChanged;
        Game.Alert.PropertyChanged += OnAlertPropertyChanged;

        RefreshView();
    }

    private static string ScenarioLockedText => Tr("Not available in this quest");

    public ManagementScreenViewModel Screen { get; }
    public DragDropViewModel DragDrop { get; }
    public DropZoneViewModel UnpinZone { get; } = new();

    public override string TabHeader => Tr("Spellbook");
    public override bool HasOwnFrame => true;
    public override AssetSoundKey CloseSound => new AssetSoundKey.BookClose { ModId = GameModel.ModId };
    public bool IsInForeground => ReferenceEquals(Game.TopScreen, Screen) && Game.Alert.Current is null;

    [ObservableProperty]
    public partial IReadOnlyList<SpellbookLevelViewModel> Levels { get; private set; } = [];

    [ObservableProperty]
    public partial IReadOnlyList<SpellbookQuickcastSlotViewModel> QuickcastSlots { get; private set; } = [];

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ActivateCommand))]
    [NotifyCanExecuteChangedFor(nameof(CastSelectedCommand))]
    public partial SpellbookItemViewModel? SelectedSpell { get; private set; }

    [ObservableProperty]
    public partial SpellbookBuildingViewModel? RequiredBuilding { get; private set; }

    [ObservableProperty]
    public partial string ResearchedCountText { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial bool IsDetailsVisible { get; private set; } = true;

    public async Task ConstructAsync(SpellbookBuildingViewModel building)
    {
        if (await TryDispatchWorldActionAsync(new WorldConstructBuildingCommand(ViewPlayerId, building.BuildingId)))
        {
            Game.PlaySound(new AssetSoundKey.BuildingConstruct { ModId = GameModel.ModId });
            Game.ShowInfo(IconMoniker.Buildings, Tr("Building constructed"), building.Name);
        }

        RefreshView();
    }

    async Task IDragDropProvider.DropAsync(IDragSourceReference source, IDragTargetReference target)
    {
        switch (source, target)
        {
            case (SpellbookSpellReference spell, SpellbookQuickcastSlotReference slot):
                await PinQuickcastSpellAsync(slot.Slot, spell.SpellId);
                return;

            case (SpellbookSpellReference spell, DropZoneReference zone) when zone.Zone == UnpinZone:
                await TryDispatchWorldActionAsync(new WorldUnpinQuickcastSpellCommand(ViewPlayerId, spell.SpellId));
                break;
        }

        RefreshView();
    }

    void IDragDropProvider.OnDragChanged()
    {
        if (DragDrop.Dragged is not null)
        {
            selectedSpellId = null;
        }

        RefreshView();
    }

    protected override void OnSnapshotChanged(GameSnapshot current)
    {
        RefreshView();
    }

    protected override void OnSelectionChanged(bool isSelected)
    {
        if (isSelected)
        {
            EnsureGamepadSelection();
        }
    }

    public void SetGamepadConnected(bool connected)
    {
        if (isGamepadConnected == connected)
        {
            return;
        }

        isGamepadConnected = connected;

        if (connected)
        {
            EnsureGamepadSelection();
        }
    }

    public void ToggleDetails()
    {
        IsDetailsVisible = !IsDetailsVisible;
    }

    public void SelectGamepadSpell(SpellbookItemViewModel spell)
    {
        selectedSpellId = spell.SpellId;

        ApplySelection();
    }

    public void MoveGamepadSelection(Avalonia.Input.Key direction)
    {
        if (Levels.Count == 0)
        {
            return;
        }

        int currentLevelIndex = -1;
        int currentSpellIndex = -1;

        if (SelectedSpell is not null)
        {
            for (int levelIndex = 0; levelIndex < Levels.Count; levelIndex++)
            {
                IReadOnlyList<SpellbookItemViewModel> spells = Levels[levelIndex].Spells;

                for (int spellIndex = 0; spellIndex < spells.Count; spellIndex++)
                {
                    if (ReferenceEquals(spells[spellIndex], SelectedSpell))
                    {
                        currentLevelIndex = levelIndex;
                        currentSpellIndex = spellIndex;
                        break;
                    }
                }

                if (currentLevelIndex >= 0)
                {
                    break;
                }
            }
        }

        if (currentLevelIndex < 0)
        {
            if (FindFirstSpell() is { } first)
            {
                SelectGamepadSpell(first);
            }

            return;
        }

        SpellbookItemViewModel? next = null;

        switch (direction)
        {
            case Avalonia.Input.Key.Left:
                if (currentSpellIndex > 0)
                {
                    next = Levels[currentLevelIndex].Spells[currentSpellIndex - 1];
                }

                break;

            case Avalonia.Input.Key.Right:
                if (currentSpellIndex + 1 < Levels[currentLevelIndex].Spells.Count)
                {
                    next = Levels[currentLevelIndex].Spells[currentSpellIndex + 1];
                }

                break;

            case Avalonia.Input.Key.Up:
                for (int levelIndex = currentLevelIndex - 1; levelIndex >= 0; levelIndex--)
                {
                    IReadOnlyList<SpellbookItemViewModel> spells = Levels[levelIndex].Spells;

                    if (spells.Count > 0)
                    {
                        next = spells[Math.Min(currentSpellIndex, spells.Count - 1)];
                        break;
                    }
                }

                break;

            case Avalonia.Input.Key.Down:
                for (int levelIndex = currentLevelIndex + 1; levelIndex < Levels.Count; levelIndex++)
                {
                    IReadOnlyList<SpellbookItemViewModel> spells = Levels[levelIndex].Spells;

                    if (spells.Count > 0)
                    {
                        next = spells[Math.Min(currentSpellIndex, spells.Count - 1)];
                        break;
                    }
                }

                break;
        }

        if (next is not null)
        {
            SelectGamepadSpell(next);
        }
    }

    protected override void OnDispose()
    {
        Game.PropertyChanged -= OnGamePropertyChanged;
        Game.Alert.PropertyChanged -= OnAlertPropertyChanged;
    }

    private void OnGamePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(GameViewModel.TopScreen))
        {
            OnPropertyChanged(nameof(IsInForeground));
        }
    }

    private void OnAlertPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(AlertViewModel.Current))
        {
            OnPropertyChanged(nameof(IsInForeground));
        }
    }

    [RelayCommand]
    private void SelectSpell(SpellbookItemViewModel spell)
    {
        selectedSpellId = spell.SpellId;
        IsDetailsVisible = true;

        ApplySelection();
    }

    [RelayCommand]
    private void ClearSelection()
    {
        selectedSpellId = null;

        ApplySelection();
    }

    [RelayCommand(CanExecute = nameof(CanActivate))]
    private async Task ActivateAsync()
    {
        if (SelectedSpell is not null)
        {
            SpellbookItemViewModel item = SelectedSpell;

            Task action = item.Type switch
            {
                SpellbookItemType.Known => CastAsync(item),
                SpellbookItemType.Researchable => ResearchAsync(item),
                SpellbookItemType.Locked => Task.CompletedTask
            };

            await action;
        }
    }

    private bool CanActivate()
    {
        return SelectedSpell is not null && SelectedSpell.Status.IsAvailable;
    }

    [RelayCommand(CanExecute = nameof(CanCastSelected))]
    private async Task CastSelectedAsync()
    {
        if (SelectedSpell is not null)
        {
            await CastAsync(SelectedSpell);
        }
    }

    private bool CanCastSelected()
    {
        return SelectedSpell is { Type: SpellbookItemType.Known, Status.IsAvailable: true };
    }

    private async Task CastAsync(SpellbookItemViewModel item)
    {
        if (item.IsTargeted)
        {
            BeginCast(item);
        }
        else
        {
            await CastGlobalSpellAsync(item);
        }
    }

    private void BeginCast(SpellbookItemViewModel item)
    {
        if (Game.RootScreen is WorldScreenViewModel world)
        {
            Screen.Close();
            world.SelectAction(new WorldCursorAction.CastSpell(item.SpellId));
        }
    }

    private async Task CastGlobalSpellAsync(SpellbookItemViewModel item)
    {
        if (await TryDispatchWorldActionAsync(new WorldCastSpellCommand(item.SpellId, Target: null)))
        {
            Screen.Close();
        }
        else
        {
            RefreshView();
        }
    }

    private async Task ResearchAsync(SpellbookItemViewModel item)
    {
        if (await TryDispatchWorldActionAsync(new WorldResearchSpellCommand(ViewPlayerId, item.SpellId)))
        {
            selectedSpellId = isGamepadConnected ? item.SpellId : null;

            Game.PlaySound(new AssetSoundKey.SpellResearch { ModId = GameModel.ModId });
        }

        RefreshView();
    }

    private void RefreshView()
    {
        WorldGetSpellbookInfoCommand.Result info = ResolveSpellbookInfo();
        List<SpellbookItemViewModel> items = [.. BuildKnown(info), .. BuildResearchable(info), .. BuildLocked(info)];

        Levels = BuildLevels(items);
        QuickcastSlots = BuildQuickcastSlots(DragDrop.Dragged);
        RequiredBuilding = BuildRequiredBuilding(info);
        ResearchedCountText = Tr("{0} of {1} spells researched", info.Acquired.Length, items.Count);

        UpdateUnpinZone(DragDrop.Dragged);
        ApplySelection();
    }

    private void ApplySelection()
    {
        SpellbookItemViewModel? selected = FindItem(selectedSpellId);

        if (selected is null && isGamepadConnected && IsSelected)
        {
            selected = FindFirstSpell();
        }

        foreach (SpellbookLevelViewModel level in Levels)
        {
            foreach (SpellbookItemViewModel item in level.Spells)
            {
                item.IsSelected = ReferenceEquals(item, selected);
            }
        }

        SelectedSpell = selected;
        selectedSpellId = selected?.SpellId;
    }

    private void EnsureGamepadSelection()
    {
        if (!isGamepadConnected || !IsSelected || SelectedSpell is not null)
        {
            return;
        }

        ApplySelection();
    }

    private SpellbookItemViewModel? FindFirstSpell()
    {
        foreach (SpellbookLevelViewModel level in Levels)
        {
            if (level.Spells.Count > 0)
            {
                return level.Spells[0];
            }
        }

        return null;
    }

    private SpellbookItemViewModel? FindItem(WorldSpellDefinitionId? spellId)
    {
        foreach (SpellbookLevelViewModel level in Levels)
        {
            foreach (SpellbookItemViewModel item in level.Spells)
            {
                if (item.SpellId == spellId)
                {
                    return item;
                }
            }
        }

        return null;
    }

    private static IReadOnlyList<SpellbookLevelViewModel> BuildLevels(IReadOnlyList<SpellbookItemViewModel> items)
    {
        SortedDictionary<int, List<SpellbookItemViewModel>> spellsByLevel = [];

        foreach (SpellbookItemViewModel item in items)
        {
            if (!spellsByLevel.TryGetValue(item.Level, out List<SpellbookItemViewModel>? spells))
            {
                spells = [];
                spellsByLevel.Add(item.Level, spells);
            }

            spells.Add(item);
        }

        List<SpellbookLevelViewModel> levels = [];

        foreach (KeyValuePair<int, List<SpellbookItemViewModel>> entry in spellsByLevel)
        {
            entry.Value.Sort(CompareItems);

            levels.Add(new SpellbookLevelViewModel(Tr("Level {0}", entry.Key), entry.Value));
        }

        return levels;
    }

    private static int CompareItems(SpellbookItemViewModel first, SpellbookItemViewModel second)
    {
        return first.SpellId.CompareTo(second.SpellId);
    }

    private SpellbookBuildingViewModel? BuildRequiredBuilding(WorldGetSpellbookInfoCommand.Result info)
    {
        if (info.RequiredBuildingId is { } buildingId)
        {
            WorldPlayerBuildingDefinition building = GameModel.Definitions.GetPlayerBuilding(buildingId);

            return new SpellbookBuildingViewModel(
                this,
                buildingId,
                GameModel.Texts.GetGlobalText(building.NameTextId).Text,
                new OfferStatusViewModel(
                    new OfferPriceViewModel(building.Cost, WorldState.Players[ViewPlayerId].Resources),
                    FormatError(info.RequiredBuildingError)));
        }
        else
        {
            return null;
        }
    }

    private IEnumerable<SpellbookItemViewModel> BuildKnown(WorldGetSpellbookInfoCommand.Result info)
    {
        WorldResourceSet resources = WorldState.Players[ViewPlayerId].Resources;

        foreach (WorldGetSpellbookInfoCommand.Cast cast in info.Acquired)
        {
            OfferStatusViewModel status = new(new OfferPriceViewModel(cast.Cost, resources), FormatError(cast.Error));

            yield return BuildItem(cast.SpellId, SpellbookItemType.Known, status);
        }
    }

    private IEnumerable<SpellbookItemViewModel> BuildResearchable(WorldGetSpellbookInfoCommand.Result info)
    {
        WorldResourceSet resources = WorldState.Players[ViewPlayerId].Resources;

        foreach (WorldGetSpellbookInfoCommand.Research research in info.Available)
        {
            OfferStatusViewModel status = new(new OfferPriceViewModel(research.Cost, resources), FormatError(research.Error));

            yield return BuildItem(research.SpellId, SpellbookItemType.Researchable, status);
        }
    }

    private IEnumerable<SpellbookItemViewModel> BuildLocked(WorldGetSpellbookInfoCommand.Result info)
    {
        foreach (WorldSpellDefinitionId spellId in info.Locked)
        {
            yield return BuildItem(spellId, SpellbookItemType.Locked, new OfferStatusViewModel(new OfferPriceViewModel(WorldResourceSet.Empty), ScenarioLockedText));
        }
    }

    private List<SpellbookQuickcastSlotViewModel> BuildQuickcastSlots(IDragSourceReference? dragged)
    {
        WorldGetQuickcastInfoCommand.Result info = ResolveQuickcastInfo();
        List<SpellbookQuickcastSlotViewModel> slots = [];

        for (int slot = 0; slot < info.Slots.Length; slot++)
        {
            WorldGetQuickcastInfoCommand.Spell? spell = info.Slots[slot];

            slots.Add(new SpellbookQuickcastSlotViewModel(
                slot,
                FindItem(spell?.SpellId),
                spell is not null && spell.IsPinned,
                dragged is SpellbookSpellReference reference && CanPin(slot, reference.SpellId)));
        }

        return slots;
    }

    internal IReadOnlyList<RadialOption> GetQuickcastAssignmentOptions()
    {
        if (!IsInForeground || SelectedSpell is not { Type: SpellbookItemType.Known } spell)
        {
            return [];
        }

        return QuickcastSlots.Select(slot => new RadialOption(
            IconMoniker.Plus,
            slot.Spell?.Details.Name.Text ?? Tr("Quick cast"),
            new AsyncRelayCommand(
                () => PinQuickcastSpellAsync(slot.Slot, spell.SpellId),
                () => IsInForeground && CanPin(slot.Slot, spell.SpellId)),
            Sprite: slot.Spell?.Details.Icon.Key,
            Badge: (slot.Slot + 1).ToString())).ToArray();
    }

    private async Task PinQuickcastSpellAsync(int slot, WorldSpellDefinitionId spellId)
    {
        await TryDispatchWorldActionAsync(new WorldPinQuickcastSpellCommand(ViewPlayerId, slot, spellId));
        RefreshView();
    }

    private bool CanPin(int slot, WorldSpellDefinitionId spellId)
    {
        WorldCommandResult commandResult = GameModel.World.DryRunCommand(new WorldPinQuickcastSpellCommand(ViewPlayerId, slot, spellId));

        return !commandResult.Failed;
    }

    private void UpdateUnpinZone(IDragSourceReference? dragged)
    {
        if (dragged is SpellbookSpellReference reference && CanUnpin(reference.SpellId))
        {
            UnpinZone.Show(Tr("Unpin"));
        }
        else
        {
            UnpinZone.Hide();
        }
    }

    private bool CanUnpin(WorldSpellDefinitionId spellId)
    {
        WorldCommandResult commandResult = GameModel.World.DryRunCommand(new WorldUnpinQuickcastSpellCommand(ViewPlayerId, spellId));

        return !commandResult.Failed;
    }

    private SpellbookItemViewModel BuildItem(
        WorldSpellDefinitionId spellId,
        SpellbookItemType type,
        OfferStatusViewModel status)
    {
        WorldSpellDefinition spell = GameModel.Definitions.GetSpell(spellId);

        return new SpellbookItemViewModel(
            spellId,
            type,
            spell.Level,
            spell.AreaRadius is not null,
            status,
            SpellDetailsViewModel.Create(spellId, GameModel.Definitions, GameModel.Texts));
    }

    private WorldGetQuickcastInfoCommand.Result ResolveQuickcastInfo()
    {
        ICommandResult<WorldCommandError, WorldEvent, WorldGetQuickcastInfoCommand.Result> commandResult =
            GameModel.World.DryRunCommand(new WorldGetQuickcastInfoCommand(ViewPlayerId));

        if (commandResult.Failed)
        {
            return new WorldGetQuickcastInfoCommand.Result([]);
        }
        else
        {
            return commandResult.Data;
        }
    }

    private WorldGetSpellbookInfoCommand.Result ResolveSpellbookInfo()
    {
        ICommandResult<WorldCommandError, WorldEvent, WorldGetSpellbookInfoCommand.Result> commandResult =
            GameModel.World.DryRunCommand(new WorldGetSpellbookInfoCommand(ViewPlayerId));

        if (commandResult.Failed)
        {
            return new WorldGetSpellbookInfoCommand.Result([], [], [], RequiredBuildingId: null, RequiredBuildingError: null);
        }
        else
        {
            return commandResult.Data;
        }
    }

    private static string? FormatError(WorldCommandError? error)
    {
        if (error is { } value)
        {
            return WorldCommandErrorFormatter.Format(value);
        }
        else
        {
            return null;
        }
    }
}
