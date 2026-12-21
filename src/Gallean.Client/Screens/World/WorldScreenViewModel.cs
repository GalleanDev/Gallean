using System.Collections.Immutable;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Gallean.Common;
using Gallean.Engine;
using static Gallean.Client.WorldEventQueue;

namespace Gallean.Client;

internal sealed partial class WorldScreenViewModel :
    AbstractGameScreenViewModel,
    IWorldPathEncounterVisitor<WorldScreenViewModel.SelectedMove, Task>,
    IWorldStackActionVisitor<Task>
{
    private sealed record SelectedMove(WorldStack Stack, WorldPathSelection Selection);

    private sealed record ActiveMove(WorldStackId StackId, WorldPathDestination Destination, TaskCompletionSource<bool> Completion);

    private const double BattleMusicShuffleChance = 0.25;

    private const int QuickcastSlotCount = 5;

    private static readonly TimeSpan StackIdleDelay = TimeSpan.FromSeconds(20);
    private static readonly TimeSpan StackIdleInterval = TimeSpan.FromSeconds(40);
    private static readonly TimeSpan StackStepThreshold = TimeSpan.FromMilliseconds(100);

    private readonly EventActionPlayer eventActionPlayer;
    private readonly WorldEventQueue eventQueue;
    private readonly WorldFinishedStacks finishedStacks;
    private readonly MusicQueue worldMusicQueue;
    private readonly IRandomProvider random;
    private MusicQueue battleMusicQueue;
    private WorldCursor cursor = WorldCursor.Empty;
    private bool useAlternatePathing;
    private ImmutableDictionary<WorldStackId, WorldPathDestination> stackDestinations = ImmutableDictionary<WorldStackId, WorldPathDestination>.Empty;
    private WorldPosition? infoTile;
    private WorldPosition? infoObject;
    private WorldStackId? infoStackId;
    private TimeSpan stackIdleTimeout;
    private TimeSpan stackIdleElapsed;
    private WorldRenderRequest? renderRequest;
    private ActiveMove? activeMove;
    private WorldStackId? hoveredStackItemId;
    private WorldGetPlayerInfoCommand.Result playerInfo;

    public WorldScreenViewModel(GameModel gameModel, GameViewModel gameViewModel, IRandomProvider random)
        : base(gameModel, gameViewModel)
    {
        this.random = random;

        eventActionPlayer = new EventActionPlayer(this);

        eventQueue = new WorldEventQueue(gameModel.Scenario, gameModel.World.Events);
        eventQueue.EnqueueEntry(new Entry.GameStart(WorldState));
        finishedStacks = new WorldFinishedStacks(gameModel.World.Events);
        worldMusicQueue = BuildWorldMusicQueue(random, gameModel.ModId);
        battleMusicQueue = BuildBattleMusicQueue(random, gameModel.ModId);

        UpdateWorld();
        FocusCamera(ResolveInitialFocusPosition(), TimeSpan.Zero);
        RestartStackIdleTimer();

        Game.PropertyChanged += OnGamePropertyChanged;
        Game.DevTools.PropertyChanged += OnDevToolsPropertyChanged;
        RefreshRenderRequest();

        RegisterSnapshotGatedCommands(
            SelectStackItemCommand,
            EndTurnCommand,
            ActivateStackActionCommand,
            InspectStackCommand,
            ContinuePathCommand,
            FinishStackCommand,
            SelectPreviousStackCommand,
            SelectNextStackCommand,
            OpenCapitalCommand,
            OpenSpellbookCommand,
            OpenQuestCommand,
            OpenBuildingsCommand,
            OpenDiplomacyCommand,
            OpenStackCommand);
    }

    [ObservableProperty]
    public partial WorldPosition? CameraFocus { get; private set; }

    [ObservableProperty]
    public partial WorldStatusViewModel Status { get; private set; }

    [ObservableProperty]
    public partial WorldPositionInfoViewModel? PositionInfo { get; private set; }

    [ObservableProperty]
    public partial object? PositionInfoDetails { get; private set; }

    [ObservableProperty]
    public partial string? ActionPromptText { get; private set; }

    [ObservableProperty]
    public partial ResourceSetViewModel? ActionPromptCost { get; private set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CancelSelectedActionCommand))]
    public partial bool HasSelectedAction { get; private set; }

    [ObservableProperty]
    public partial bool IsEndTurnHighlighted { get; private set; }

    [ObservableProperty]
    public partial bool IsQuestHighlighted { get; private set; }

    [ObservableProperty]
    public partial bool IsViewPlayerTurn { get; private set; }

    [ObservableProperty]
    public partial AssetSpriteKey.LordFace? CurrentPlayerPortraitKey { get; private set; }

    [ObservableProperty]
    public partial WorldRace ViewPlayerRace { get; private set; }

    public ObservableCollection<WorldStackItemViewModel> StackItems { get; } = [];

    [ObservableProperty]
    public partial IReadOnlyList<WorldQuickcastSlotViewModel> QuickcastSlots { get; private set; } = [];

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(FastForwardCommand))]
    public partial bool IsFastForward { get; private set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ActivateStackActionCommand))]
    public partial WorldStackActionsViewModel? StackActions { get; private set; }

    [ObservableProperty]
    public partial bool IsInBattle { get; private set; }

    public WorldRenderRequest RenderRequest
    {
        get
        {
            Debug.Assert(renderRequest is not null);
            return renderRequest;
        }
        private set => SetRenderRequest(value);
    }

    public bool IsActive => ReferenceEquals(Game.TopScreen, this);
    public int MapWidth => WorldState.Map.Width;
    public int MapHeight => WorldState.Map.Height;

    public override bool PaintsOwnBackground => true;

    public override ScreenMusic Music => ScreenMusic.Tracks(worldMusicQueue);

    protected override bool IsBusy => base.IsBusy || !Snapshot.IsViewPlayerTurn || !eventQueue.IsIdle || activeMove is not null;

    private bool FogEnabled => Game.DevTools.IsFogEnabled;

    public event Action<WorldPosition, TimeSpan>? CameraFocusRequested;

    [RelayCommand(CanExecute = nameof(CanFastForward))]
    private void FastForward()
    {
        IsFastForward = true;
    }

    private bool CanFastForward()
    {
        return IsActive &&
               !IsFastForward &&
               renderRequest is not null &&
               renderRequest.State.TurnInfo.CurrentPlayerId != ViewPlayerId;
    }

    public void HandleRenderException(Exception ex)
    {
        GameModel.Log.Error("Failed to render world.", ex);

        Game.ShowScreen(new ErrorScreenViewModel(
            Tr("Failed to render world.\n{0}", ex.Message),
            Tr("Exit"),
            () => Game.ExitCommand.Execute(null)));
    }

    protected override void OnDispose()
    {
        Game.PropertyChanged -= OnGamePropertyChanged;
        Game.DevTools.PropertyChanged -= OnDevToolsPropertyChanged;
        eventQueue.Dispose();
        finishedStacks.Dispose();
    }

    [RelayCommand]
    private void OpenGameMenu()
    {
        Game.OpenScreen(new GameMenuViewModel(GameModel, Game));
    }

    public void HandleMapRightClick(WorldPosition tile, WorldPosition? objectPosition)
    {
        ShowPositionInfo(tile, objectPosition);

        if (cursor.Action is not null)
        {
            if (PositionInfo is not (WorldStackInfoViewModel or WorldFortificationInfoViewModel))
            {
                SelectActionInternal(null);
            }
        }
    }

    public async Task HandleMapClickAsync(WorldPosition tile, WorldPosition? objectPosition, int clickCount)
    {
        if (activeMove is not null)
        {
            if (clickCount == 1)
            {
                StopMove();
            }

            return;
        }

        if (!WorldState.Map.IsValidPosition(tile))
        {
            return;
        }

        if (IsBusy)
        {
            return;
        }

        if (cursor.Action is not null)
        {
            await DispatchSelectedActionAsync(cursor.Action, tile);
            return;
        }

        if (TryHandleInspectAction(tile, objectPosition, clickCount))
        {
            return;
        }

        WorldPosition position = ResolveClickTarget(ResolvePointerTile(tile, objectPosition));

        if (TryHandleStackAction(position))
        {
            return;
        }

        if (TryHandleFortificationBodyAction(position))
        {
            return;
        }

        if (await TryHandleMoveActionAsync(position))
        {
            return;
        }

        if (TryHandleFortificationAction(position))
        {
            return;
        }

        SelectStackAt(position);
    }

    private bool TryHandleInspectAction(WorldPosition tile, WorldPosition? objectPosition, int clickCount)
    {
        WorldStack? selected = ResolveSelectedStack();

        if (clickCount == 2 && selected is not null)
        {
            WorldPlan plan = WorldPlan.For(WorldState);
            WorldVisibility visibility = WorldVisibility.Create(WorldState, ViewPlayerId, FogEnabled);
            WorldFortification? fortification = visibility.GetFortificationAt(plan, selected.Position);
            WorldSite? site = plan.GetSiteEntranceAt(selected.Position);

            if (site is not null)
            {
                return false;
            }
            else if (fortification is not null && fortification.Owner == ViewPlayerId)
            {
                return false;
            }
            else if (selected.Position == tile)
            {
                InspectStack();

                return true;
            }
            else if (selected.Position == objectPosition)
            {
                WorldPathSelection? path = BuildPathSelection(selected, new WorldPathDestination(ResolveClickTarget(tile), ResolveAvoidBattles()));

                if (path is null)
                {
                    InspectStack();

                    return true;
                }
            }
        }

        return false;
    }

    private bool TryHandleFortificationBodyAction(WorldPosition position)
    {
        WorldFortification? fortification = ResolveFortificationBodyAt(position);

        if (fortification is not null && fortification.Owner == ViewPlayerId)
        {
            OpenFortification(fortification);

            return true;
        }
        else
        {
            return false;
        }
    }

    private bool TryHandleStackAction(WorldPosition position)
    {
        WorldPlan plan = WorldPlan.For(WorldState);
        WorldVisibility visibility = WorldVisibility.Create(WorldState, ViewPlayerId, FogEnabled);
        WorldStack? stack = visibility.GetStackAt(plan, position, ViewPlayerId);

        if (stack is null || stack.OwnerId != ViewPlayerId)
        {
            return false;
        }

        if (cursor.StackId != stack.Id)
        {
            PlayStackResponseSound(stack);
            SelectStack(stack.Id);
        }
        else
        {
            WorldFortification? fortification = visibility.GetFortificationAt(plan, stack.Position);

            if (fortification is not null && fortification.Owner == ViewPlayerId)
            {
                OpenFortification(fortification);
            }
            else
            {
                WorldPathSelection? path = BuildPathSelection(stack, new WorldPathDestination(stack.Position, AvoidBattles: false));

                if (path is not null && path.Encounter is not null)
                {
                    MoveSelectedStackAsync(stack, path).FileAndForget();
                }
            }
        }

        return true;
    }

    private async Task<bool> TryHandleMoveActionAsync(WorldPosition position)
    {
        WorldStack? selected = ResolveSelectedStack();

        if (selected is null || position == selected.Position)
        {
            return false;
        }

        WorldPathDestination destination = new(position, ResolveAvoidBattles());
        WorldPathSelection? path = cursor.Path;

        if (path is not null &&
            path.Destination.Position == position &&
            (path.Destination == destination || !useAlternatePathing))
        {
            MoveSelectedStackAsync(selected, path).FileAndForget();
        }
        else
        {
            SelectPath(selected, destination);
        }

        return true;
    }

    private void SelectPath(WorldStack stack, WorldPathDestination destination)
    {
        ICommandResult<WorldCommandError, WorldEvent, WorldGetPathCommand.Result> commandResult =
            GameModel.World.DryRunCommand(new WorldGetPathCommand(stack.Id, destination.Position, destination.AvoidBattles));

        if (commandResult.Failed)
        {
            WorldPlan plan = WorldPlan.For(WorldState);
            WorldVisibility visibility = WorldVisibility.Create(WorldState, ViewPlayerId, FogEnabled);

            SetSelectedPath(stack, null);

            if (visibility.IsRevealed(destination.Position) && !plan.IsObstacleAt(destination.Position))
            {
                Game.ShowError(WorldCommandErrorFormatter.Format(commandResult.Error.Value));
            }
        }
        else
        {
            WorldGetPathCommand.Result data = commandResult.Data;
            WorldPathSelection path = new(destination, data.Path, data.Remainder, data.Encounter);

            SetSelectedPath(stack, path);
        }
    }

    private bool TryHandleFortificationAction(WorldPosition position)
    {
        WorldPlan plan = WorldPlan.For(WorldState);
        WorldVisibility visibility = WorldVisibility.Create(WorldState, ViewPlayerId, FogEnabled);
        WorldFortification? fortification = visibility.GetFortificationAt(plan, position);

        if (fortification is null || fortification.Owner != ViewPlayerId)
        {
            return false;
        }

        OpenFortification(fortification);

        return true;
    }

    private void SelectStackAt(WorldPosition position)
    {
        WorldPlan plan = WorldPlan.For(WorldState);
        WorldVisibility visibility = WorldVisibility.Create(WorldState, ViewPlayerId, FogEnabled);
        WorldStack? stack = visibility.GetStackAt(plan, position, ViewPlayerId);

        if (stack is not null && stack.OwnerId == ViewPlayerId)
        {
            SelectStack(stack.Id);
        }
        else
        {
            SelectStackInternal(null);
        }
    }

    private void ShowPositionInfo(WorldPosition tile, WorldPosition? objectPosition)
    {
        infoTile = tile;
        infoObject = objectPosition;
        infoStackId = null;
        UpdatePositionInfo();
    }

    public void ShowStackInfo(WorldStackId stackId)
    {
        infoTile = null;
        infoObject = null;
        infoStackId = stackId;
        UpdatePositionInfo();
    }

    public void HidePositionInfo()
    {
        infoTile = null;
        infoObject = null;
        infoStackId = null;
        UpdatePositionInfo();
    }

    public void UpdatePositionInfoHover(IDetailsSource? source)
    {
        if (PositionInfo is not null && source is not null)
        {
            PositionInfoDetails = source.DetailsContent;
        }
        else
        {
            PositionInfoDetails = null;
        }
    }

    private void UpdatePositionInfo()
    {
        WorldPositionInfoViewModel? info;

        if (infoStackId is not null)
        {
            info = CreateStackInfo(infoStackId.Value);
        }
        else if (infoTile is not null)
        {
            WorldPlan plan = WorldPlan.For(WorldState);
            WorldVisibility visibility = WorldVisibility.Create(WorldState, ViewPlayerId, FogEnabled);

            info = CreatePositionInfo(infoTile.Value, plan, visibility);

            if (info is null && infoObject is not null)
            {
                info = CreatePositionInfo(infoObject.Value, plan, visibility);
            }
        }
        else
        {
            info = null;
        }

        if (info is null)
        {
            PositionInfoDetails = null;
        }

        PositionInfo = info;
    }

    private WorldStackInfoViewModel? CreateStackInfo(WorldStackId stackId)
    {
        if (WorldState.Stacks.TryGetValue(stackId, out WorldStack? stack))
        {
            return WorldStackInfoViewModel.Create(
                WorldState,
                ViewPlayerId,
                stack,
                GameModel.Definitions,
                GameModel.Texts,
                GameModel.Stats);
        }
        else
        {
            return null;
        }
    }

    private WorldPositionInfoViewModel? CreatePositionInfo(WorldPosition position, WorldPlan plan, WorldVisibility visibility)
    {
        if (!WorldState.Map.IsValidPosition(position))
        {
            return null;
        }

        WorldFortification? fortification = plan.GetFortificationAt(position);

        if (fortification is WorldCapital capital && visibility.IsAnyRevealed(capital.Footprint))
        {
            return WorldFortificationInfoViewModel.CreateCapital(
                WorldState,
                ViewPlayerId,
                capital,
                visibility.GetStackAt(plan, capital.Entrance, ViewPlayerId),
                GameModel.Definitions,
                GameModel.Texts,
                GameModel.Stats);
        }
        else if (fortification is WorldCity city && visibility.IsAnyRevealed(city.Footprint))
        {
            return WorldFortificationInfoViewModel.CreateCity(
                WorldState,
                ViewPlayerId,
                city,
                visibility.GetStackAt(plan, city.Entrance, ViewPlayerId),
                GameModel.Definitions,
                GameModel.Texts,
                GameModel.Stats);
        }

        WorldStack? stack = visibility.GetStackAt(plan, position, ViewPlayerId);

        if (stack is not null)
        {
            return WorldStackInfoViewModel.Create(
                WorldState,
                ViewPlayerId,
                stack,
                GameModel.Definitions,
                GameModel.Texts,
                GameModel.Stats);
        }

        return WorldTileInfoViewModel.TryCreate(
            WorldState,
            ViewPlayerId,
            position,
            visibility,
            GetResourceNodeInfo(position, plan),
            GameModel.Definitions,
            GameModel.Texts,
            GameModel.Stats);
    }

    private WorldGetResourceNodeInfoCommand.Result? GetResourceNodeInfo(WorldPosition position, WorldPlan plan)
    {
        if (plan.GetResourceNodeAt(position) is null)
        {
            return null;
        }

        ICommandResult<WorldCommandError, WorldEvent, WorldGetResourceNodeInfoCommand.Result> commandResult =
            GameModel.World.DryRunCommand(new WorldGetResourceNodeInfoCommand(ViewPlayerId, position));

        if (commandResult.Failed)
        {
            return null;
        }
        else
        {
            return commandResult.Data;
        }
    }

    public void UpdateHover(WorldPosition hoverTile, WorldPosition? objectPosition)
    {
        WorldPosition tile = ResolvePointerTile(hoverTile, objectPosition);

        if (WorldState.Map.IsValidPosition(tile))
        {
            SetCursor(cursor with
            {
                HoverTile = tile,
                HoverTarget = ResolveHoverTarget(tile),
                HoverObject = objectPosition,
                HoverArea = ResolveHoverArea(cursor.Action, tile)
            });
        }
        else
        {
            SetCursor(cursor with { HoverTile = null, HoverTarget = null, HoverObject = objectPosition, HoverArea = [] });
        }
    }

    public void UpdateAlternatePathing(bool useAlternatePathing)
    {
        if (this.useAlternatePathing != useAlternatePathing)
        {
            this.useAlternatePathing = useAlternatePathing;
            UpdateReachablePositions();
        }
    }

    public void ClearHover()
    {
        SetCursor(cursor with { HoverTile = null, HoverTarget = null, HoverObject = null, HoverArea = [] });
    }

    public void UpdateStackItemHover(WorldStackId stackId)
    {
        hoveredStackItemId = stackId;
        UpdateCursorType();
    }

    public void ClearStackItemHover()
    {
        hoveredStackItemId = null;
        UpdateCursorType();
    }

    [RelayCommand(CanExecute = nameof(CanSelectStackItem))]
    private async Task SelectStackItemAsync(WorldStackId stackId)
    {
        if (WorldState.Stacks.TryGetValue(stackId, out WorldStack? stack))
        {
            if (cursor.Action is not null && !IsBusy && TargetsStacks(cursor.Action))
            {
                FocusCamera(stack.Position, TimeSpan.Zero);
                await DispatchSelectedActionAsync(cursor.Action, stack.Position);
            }
            else
            {
                if (cursor.StackId != stackId)
                {
                    PlayStackResponseSound(stack);
                }

                FocusStack(stack);
            }
        }
    }

    private static bool TargetsStacks(WorldCursorAction action)
    {
        return action switch
        {
            WorldCursorAction.CastSpell => true,
            WorldCursorAction.UseItem => true,
            WorldCursorAction.DropItems => false,
            WorldCursorAction.CreateRod => false,
            WorldCursorAction.DestroyRod => false
        };
    }

    private bool CanSelectStackItem()
    {
        if (IsBusy)
        {
            return IsPlayingOwnSpellCast();
        }
        else
        {
            return true;
        }
    }

    private void FocusStack(WorldStack stack)
    {
        SelectStack(stack.Id);
        FocusCamera(stack.Position, TimeSpan.Zero);
    }

    [RelayCommand(CanExecute = nameof(CanSelectPreviousStack))]
    private void SelectPreviousStack()
    {
        WorldStackItemViewModel? previous = FindNextAvailableStackItem([.. StackItems.Reverse()], cursor.StackId);

        if (previous is not null)
        {
            FocusStack(WorldState.Stacks[previous.StackId]);
        }
    }

    private bool CanSelectPreviousStack()
    {
        if (!CanSelectStackItem())
        {
            return false;
        }

        return FindNextAvailableStackItem([.. StackItems.Reverse()], cursor.StackId) is not null;
    }

    [RelayCommand(CanExecute = nameof(CanSelectNextStack))]
    private void SelectNextStack()
    {
        WorldStackItemViewModel? next = FindNextAvailableStackItem(StackItems, cursor.StackId);

        if (next is not null)
        {
            FocusStack(WorldState.Stacks[next.StackId]);
        }
    }

    private bool CanSelectNextStack()
    {
        if (!CanSelectStackItem())
        {
            return false;
        }

        return FindNextAvailableStackItem(StackItems, cursor.StackId) is not null;
    }

    private static int FindStackItemIndex(IReadOnlyList<WorldStackItemViewModel> items, WorldStackId? stackId)
    {
        for (int index = 0; index < items.Count; index++)
        {
            if (items[index].StackId == stackId)
            {
                return index;
            }
        }

        return -1;
    }

    [RelayCommand(CanExecute = nameof(CanInspectStack))]
    private void InspectStack()
    {
        WorldStack? stack = ResolveSelectedStack();

        if (stack is not null)
        {
            SelectActionInternal(null);
            Game.OpenScreen(ManagementScreenViewModel.CreateForStack(GameModel, Game, stack.Id));
        }
    }

    private bool CanInspectStack()
    {
        if (IsBusy)
        {
            return false;
        }

        return ResolveSelectedStack() is not null;
    }

    [RelayCommand(CanExecute = nameof(CanFinishStack))]
    private void FinishStack()
    {
        WorldStack? stack = ResolveSelectedStack();

        if (stack is null)
        {
            return;
        }

        SelectActionInternal(null);
        finishedStacks.Add(stack.Id);
        UpdateStackActions();
        UpdateEndTurnHighlighted();

        WorldStackItemViewModel? nextStack = FindNextAvailableStackItem(StackItems, stack.Id);

        if (nextStack is not null)
        {
            FocusStack(WorldState.Stacks[nextStack.StackId]);
        }
        else
        {
            SelectStackInternal(null);
        }
    }

    private bool CanFinishStack()
    {
        if (IsBusy)
        {
            return false;
        }

        WorldStack? stack = ResolveSelectedStack();

        return stack is not null && stack.MovementPoints > 0 && !IsFinished(stack);
    }

    [RelayCommand(CanExecute = nameof(CanContinuePath))]
    private void ContinuePath()
    {
        WorldStack? stack = ResolveSelectedStack();
        WorldPathSelection? path = cursor.Path;

        if (stack is not null && path is not null)
        {
            MoveSelectedStackAsync(stack, path).FileAndForget();
        }
    }

    private bool CanContinuePath()
    {
        if (IsBusy)
        {
            return false;
        }

        WorldStack? stack = ResolveSelectedStack();

        return stack is not null && stack.MovementPoints > 0 && cursor.Path is not null;
    }

    private static WorldStackItemViewModel? FindNextAvailableStackItem(IReadOnlyList<WorldStackItemViewModel> items, WorldStackId? stackId)
    {
        int index = FindStackItemIndex(items, stackId);

        for (int offset = 1; offset <= items.Count; offset++)
        {
            WorldStackItemViewModel item = items[(index + offset).Mod(items.Count)];

            if (item.StackId != stackId && item is { MovementPoints: > 0, IsFinished: false })
            {
                return item;
            }
        }

        return null;
    }

    private bool IsFinished(WorldStack stack)
    {
        return finishedStacks.Contains(stack.Id);
    }

    [RelayCommand(CanExecute = nameof(CanOpenCapital))]
    private void OpenCapital()
    {
        WorldPlan plan = WorldPlan.For(WorldState);

        if (plan.GetCapital(ViewPlayerId) is { } capital)
        {
            SetManagementScreen(ManagementScreenType.Capital, _ => ManagementScreenViewModel.CreateForFortification(GameModel, Game, capital.Id));
        }
    }

    private bool CanOpenCapital()
    {
        if (IsBusy)
        {
            return false;
        }

        WorldPlan plan = WorldPlan.For(WorldState);

        return plan.GetCapital(ViewPlayerId) is not null;
    }

    private void OpenFortification(WorldFortification fortification)
    {
        Game.OpenScreen(ManagementScreenViewModel.CreateForFortification(GameModel, Game, fortification.Id));
    }

    private void SetManagementScreen(ManagementScreenType type, Func<WorldFortificationId?, ManagementScreenViewModel> createFunc)
    {
        if (Game.TopScreen is not ManagementScreenViewModel management)
        {
            Game.OpenScreen(createFunc(null));
        }
        else if (management.Type == type)
        {
            Game.CloseScreen(management);
        }
        else
        {
            Game.ReplaceScreen(management, createFunc(management.FortificationId));
        }
    }

    [RelayCommand(CanExecute = nameof(CanOpenSpellbook))]
    private void OpenSpellbook()
    {
        SelectActionInternal(null);
        SetManagementScreen(ManagementScreenType.Spellbook, fortificationId => ManagementScreenViewModel.CreateForSpellbook(GameModel, Game, fortificationId));
    }

    private bool CanOpenSpellbook()
    {
        if (IsBusy)
        {
            return IsPlayingOwnSpellCast();
        }
        else
        {
            return true;
        }
    }

    private bool IsPlayingOwnSpellCast()
    {
        return eventQueue.PlayingEntry switch
        {
            Entry.SpellCast cast => cast.CasterId == ViewPlayerId,
            Entry.GlobalSpellCast cast => cast.CasterId == ViewPlayerId,
            _ => false
        };
    }

    [RelayCommand(CanExecute = nameof(CanDispatchCommand))]
    private void OpenQuest()
    {
        IsQuestHighlighted = false;
        SelectActionInternal(null);
        SetManagementScreen(ManagementScreenType.Quest, fortificationId => ManagementScreenViewModel.CreateForQuest(GameModel, Game, fortificationId));
    }

    [RelayCommand(CanExecute = nameof(CanOpenCapital))]
    private void OpenBuildings()
    {
        WorldPlan plan = WorldPlan.For(WorldState);

        if (plan.GetCapital(ViewPlayerId) is { } capital)
        {
            SetManagementScreen(ManagementScreenType.Buildings, fortificationId => ManagementScreenViewModel.CreateForBuildings(GameModel, Game, capital.Id, fortificationId));
        }
    }

    [RelayCommand(CanExecute = nameof(CanOpenCapital))]
    private void OpenDiplomacy()
    {
        SetManagementScreen(ManagementScreenType.Diplomacy, fortificationId => ManagementScreenViewModel.CreateForDiplomacy(GameModel, Game, fortificationId));
    }

    [RelayCommand(CanExecute = nameof(CanOpenStack))]
    private void OpenStack()
    {
        WorldStack? stack = ResolveStackToOpen();

        if (stack is not null)
        {
            SelectActionInternal(null);
            SetManagementScreen(ManagementScreenType.Stack, _ => ManagementScreenViewModel.CreateForStack(GameModel, Game, stack.Id));
        }
    }

    private bool CanOpenStack()
    {
        if (IsBusy)
        {
            return false;
        }

        return ResolveStackToOpen() is not null;
    }

    private WorldStack? ResolveStackToOpen()
    {
        if (Game.TopScreen is ManagementScreenViewModel { FortificationId: { } fortificationId })
        {
            return ResolveVisitingStack(fortificationId);
        }
        else
        {
            return ResolveSelectedStack();
        }
    }

    private WorldStack? ResolveVisitingStack(WorldFortificationId fortificationId)
    {
        WorldFortification fortification = WorldState.Fortifications[fortificationId];
        WorldPlan plan = WorldPlan.For(WorldState);
        WorldStack? stack = plan.GetStackAt(fortification.Entrance);

        if (stack is not null && stack.OwnerId == ViewPlayerId)
        {
            return stack;
        }
        else
        {
            return null;
        }
    }

    public void SelectAction(WorldCursorAction action)
    {
        SelectActionInternal(action);
    }

    public void SelectStack(WorldStackId stackId)
    {
        SelectStackInternal(stackId);
    }

    public async Task CastQuickcastSpellAsync(WorldSpellDefinitionId spellId)
    {
        if (IsBusy)
        {
            return;
        }

        WorldSpellDefinition spell = GameModel.Definitions.GetSpell(spellId);

        if (IsQuickcastSpellSelected(spellId))
        {
            SelectActionInternal(null);
        }
        else if (spell.AreaRadius is not null)
        {
            SelectAction(new WorldCursorAction.CastSpell(spellId));
        }
        else
        {
            SelectActionInternal(null);

            await TryDispatchWorldActionAsync(new WorldCastSpellCommand(spellId, Target: null));
        }
    }

    [RelayCommand(CanExecute = nameof(HasSelectedAction))]
    private void CancelSelectedAction()
    {
        if (cursor.Action is not null)
        {
            SelectActionInternal(null);
        }
    }

    protected override bool TryClose()
    {
        if (activeMove is not null)
        {
            StopMove();
        }
        else if (cursor.Action is not null)
        {
            SelectActionInternal(null);
        }
        else if (cursor.StackId is not null)
        {
            SelectStackInternal(null);
        }
        else
        {
            Game.OpenScreen(new GameMenuViewModel(GameModel, Game));
        }

        return true;
    }

    private void SelectActionInternal(WorldCursorAction? action)
    {
        if (action is not null)
        {
            SetCursor(cursor.SelectStack(action.SelectedStackId) with
            {
                Action = action,
                HoverArea = ResolveHoverArea(action, cursor.HoverTile)
            });
            UpdateReachablePositions();
        }
        else
        {
            SetCursor(cursor with { Action = null, HoverArea = [] });
        }
    }

    private async Task DispatchSelectedActionAsync(WorldCursorAction action, WorldPosition position)
    {
        if (await TryDispatchWorldActionAsync(action.CreateCommand(position)))
        {
            SelectActionInternal(null);
        }
    }

    [RelayCommand(CanExecute = nameof(CanDispatchCommand))]
    private async Task EndTurnAsync()
    {
        SelectActionInternal(null);
        ClearHover();

        if (!await TryDispatchWorldActionAsync(new WorldEndTurnCommand()))
        {
            return;
        }

        await Game.ExecuteAiTurnsAsync(this);
    }

    private void OnGamePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(GameViewModel.Settings))
        {
            UpdateReachablePositions();
            RefreshRenderRequest();
        }
        else if (e.PropertyName is nameof(GameViewModel.ShowHints))
        {
            RefreshRenderRequest();
        }
        else if (e.PropertyName is nameof(GameViewModel.TopScreen))
        {
            OnPropertyChanged(nameof(IsActive));
            FastForwardCommand.NotifyCanExecuteChanged();
            OpenStackCommand.NotifyCanExecuteChanged();
            RefreshRenderRequest();

            AbstractScreenViewModel? activeScreen = eventActionPlayer.ActiveScreen;

            if (activeScreen is not null && !activeScreen.IsOpen)
            {
                StopEntry();
            }

            ProcessEventQueue();
        }
    }

    private void OnDevToolsPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(DevToolsViewModel.IsFogEnabled))
        {
            RefreshRenderRequest();
        }
    }

    private void SetCursor(WorldCursor newCursor)
    {
        if (cursor != newCursor)
        {
            bool selectionChanged = newCursor.StackId != cursor.StackId;
            bool pathChanged = newCursor.Path != cursor.Path;

            cursor = newCursor;
            stackIdleElapsed = TimeSpan.Zero;
            ActionPromptText = newCursor.Action?.SelectionText;
            ActionPromptCost = newCursor.Action?.SelectionCost;
            HasSelectedAction = newCursor.Action is not null;
            UpdateQuickcastSelection();
            RefreshRenderRequest();
            UpdateCursorType();

            if (selectionChanged)
            {
                NotifySelectionCommandsChanged();
                UpdateStackActions();
            }
            else if (pathChanged)
            {
                ContinuePathCommand.NotifyCanExecuteChanged();
            }
        }
    }

    private void SelectStackInternal(WorldStackId? stackId)
    {
        SetCursor(cursor.SelectStack(stackId));
        UpdateReachablePositions();
        UpdateSelectedPath();
    }

    private void PlayStackResponseSound(WorldStack stack)
    {
        (WorldUnit leader, GridPosition _, UnitDefinition _) = stack.GetLeader(GameModel.Definitions);
        int variant = random.Next(AssetSoundKey.StackUnitResponse.VariantCount);

        Game.PlaySound(new AssetSoundKey.StackUnitResponse(leader.DefinitionId, variant) { ModId = GameModel.ModId });
    }

    private void SetSelectedPath(WorldStack stack, WorldPathSelection? path)
    {
        if (path is not null)
        {
            stackDestinations = stackDestinations.SetItem(stack.Id, path.Destination);
        }
        else
        {
            stackDestinations = stackDestinations.Remove(stack.Id);
        }

        SetCursor(cursor with { Path = path });
    }

    private void FocusCamera(WorldPosition position, TimeSpan duration)
    {
        CameraFocus = position;
        CameraFocusRequested?.Invoke(position, duration);
    }

    private async Task MoveSelectedStackAsync(WorldStack stack, WorldPathSelection path)
    {
        if (path.Encounter is null)
        {
            await MoveStackAsync(stack.Id, path.Destination);
        }
        else
        {
            await path.Encounter.Accept(this, new SelectedMove(stack, path));
        }
    }

    private async Task<bool> MoveStackAsync(WorldStackId stackId, WorldPathDestination destination)
    {
        WorldStepStackCommand command = new(stackId, destination.Position, destination.AvoidBattles);
        WorldCommandResult? commandResult = await DispatchWorldActionAsync(command);

        if (commandResult is not null)
        {
            ActiveMove move = new(stackId, destination, new TaskCompletionSource<bool>());
            activeMove = move;
            FinishMoveStep(move, commandResult);

            return await move.Completion.Task;
        }
        else
        {
            return false;
        }
    }

    private async Task StepMoveAsync(ActiveMove move)
    {
        WorldStepStackCommand command = new(move.StackId, move.Destination.Position, move.Destination.AvoidBattles);
        WorldCommandResult commandResult = await GameModel.World.DispatchCommandAsync(command);

        FinishMoveStep(move, commandResult);
    }

    private void FinishMoveStep(ActiveMove move, WorldCommandResult commandResult)
    {
        WorldStack? stack = WorldState.Stacks.GetValueOrDefault(move.StackId);
        bool complete = stack is not null && stack.Position == move.Destination.Position;

        if (complete)
        {
            EndMove(move, complete);
        }
        else if (!IsStep(move.StackId, commandResult.Events))
        {
            EndMove(move, complete);
        }

        static bool IsStep(WorldStackId stackId, ImmutableList<WorldEvent> events)
        {
            return events is [.., WorldStackMovedEvent moved] && moved.StackId == stackId;
        }
    }

    [MemberNotNullWhen(true, nameof(activeMove))]
    private bool CanStepMove()
    {
        if (activeMove is null)
        {
            return false;
        }

        WorldStack? stack = WorldState.Stacks.GetValueOrDefault(activeMove.StackId);

        return !GameModel.IsBusy &&
               stack is not null &&
               eventQueue.PlayingEntry is Entry.StackMove move &&
               move.StackId == activeMove.StackId &&
               move.Steps[^1].Position == stack.Position;
    }

    private void StopMove()
    {
        if (activeMove is not null)
        {
            EndMove(activeMove, arrived: false);
        }
    }

    private void EndMove(ActiveMove current, bool arrived)
    {
        if (ReferenceEquals(activeMove, current))
        {
            activeMove = null;
            UpdateReachablePositions();
            ProcessEventQueue();
            current.Completion.SetResult(arrived);
        }
    }

    async Task IWorldPathEncounterVisitor<SelectedMove, Task>.Visit(WorldPathEncounter.Battle encounter, SelectedMove move)
    {
        if (encounter.TargetPosition == move.Selection.Destination.Position)
        {
            await MoveStackAsync(move.Stack.Id, move.Selection.Destination);
        }
        else
        {
            Game.OpenScreen(CreateAttackPrompt(
                encounter.TargetPosition,
                async () =>
                {
                    MoveStackAsync(move.Stack.Id, move.Selection.Destination).FileAndForget();
                }));
        }
    }

    private AttackPromptViewModel CreateAttackPrompt(WorldPosition position, Func<Task> attackAction)
    {
        WorldPlan plan = WorldPlan.For(WorldState);
        WorldVisibility visibility = WorldVisibility.Create(WorldState, ViewPlayerId, FogEnabled);
        WorldStack? stack = visibility.GetStackAt(plan, position, ViewPlayerId);
        WorldFortification? fortification = visibility.GetFortificationAt(plan, position);

        if (stack is not null)
        {
            (WorldUnit leader, GridPosition _, UnitDefinition _) = stack.GetLeader(GameModel.Definitions);
            string name = UnitNameResolver.Resolve(leader, GameModel.Definitions, GameModel.Texts);
            AssetSpriteKey.UnitEventPortrait portraitKey = new(ScenarioEventPortraitId.Unit(leader.DefinitionId)) { ModId = GameModel.ModId };

            return new AttackPromptViewModel(portraitKey, name, true, attackAction);
        }
        else if (fortification is not null)
        {
            string name = GameModel.Texts.GetScenarioText(fortification.NameTextId);

            return new AttackPromptViewModel(null, name, true, attackAction);
        }
        else
        {
            return new AttackPromptViewModel(null, Tr("an unknown enemy"), false, attackAction);
        }
    }

    async Task IWorldPathEncounterVisitor<SelectedMove, Task>.Visit(WorldPathEncounter.Thief encounter, SelectedMove move)
    {
        ImmutableArray<WorldPosition> path = move.Selection.Path.Positions;

        if (!path.IsEmpty && path[^1] == encounter.TargetPosition)
        {
            path = path[..^1];
        }

        if (path.IsEmpty || await MoveStackAsync(move.Stack.Id, move.Selection.Destination with { Position = path[^1] }))
        {
            EnqueueEntry(new Entry.ThiefAction(WorldState, move.Stack.Id, encounter.TargetPosition));
        }
    }

    async Task IWorldPathEncounterVisitor<SelectedMove, Task>.Visit(WorldPathEncounter.Bag encounter, SelectedMove move)
    {
        await TryDispatchWorldActionAsync(new WorldPickUpBagCommand(move.Stack.Id, encounter.BagId));
    }

    async Task IWorldPathEncounterVisitor<SelectedMove, Task>.Visit(WorldPathEncounter.Site encounter, SelectedMove move)
    {
        if (move.Stack.Position != move.Selection.Destination.Position)
        {
            await MoveStackAsync(move.Stack.Id, move.Selection.Destination);
        }

        EnqueueEntry(new Entry.SiteEnter(WorldState, move.Stack.Id, encounter.SiteId));
    }

    async Task IWorldPathEncounterVisitor<SelectedMove, Task>.Visit(WorldPathEncounter.Rod encounter, SelectedMove move)
    {
        Game.OpenScreen(new ConfirmPromptViewModel(
            TrSpans("Destroy rod"),
            TrSpans("Do you want to destroy this rod?"),
            Tr("Destroy"),
            ConfirmPromptType.Danger,
            async () =>
            {
                MoveStackAsync(move.Stack.Id, move.Selection.Destination).FileAndForget();
            }));
    }

    public void Update(TimeSpan delta, TimeSpan animationElapsed)
    {
        if (IsActive)
        {
            WorldAnimationState.FocusInfo? focusInfo = RenderRequest.Animation?.GetFocusInfo(animationElapsed);

            if (focusInfo is { } value && value.Position != CameraFocus)
            {
                FocusCamera(value.Position, value.Duration);
            }

            UpdateMove(animationElapsed);
        }

        UpdateStackIdleTimer(delta);
    }

    private void UpdateMove(TimeSpan animationElapsed)
    {
        if (CanStepMove())
        {
            if (RenderRequest.Animation is WorldAnimationState.StackMove move)
            {
                TimeSpan remaining = move.Steps[^1].Start - animationElapsed;

                if (remaining <= StackStepThreshold)
                {
                    StepMoveAsync(activeMove).FileAndForget();
                }
            }
        }
    }

    private void UpdateStackIdleTimer(TimeSpan delta)
    {
        if (IsActive && !IsBusy)
        {
            stackIdleElapsed += delta;
        }
        else
        {
            stackIdleElapsed = TimeSpan.Zero;
        }

        if (stackIdleElapsed >= stackIdleTimeout)
        {
            WorldStack? stack = ResolveSelectedStack();

            if (stack is not null)
            {
                EnqueueEntry(new Entry.StackIdle(WorldState, stack.Id));
            }

            RestartStackIdleTimer();
        }
    }

    private void RestartStackIdleTimer()
    {
        stackIdleTimeout = StackIdleDelay + (StackIdleInterval * random.NextDouble());
        stackIdleElapsed = TimeSpan.Zero;
    }

    public void CompleteAnimation()
    {
        if (eventQueue.PlayingEntry is Entry.Animated ||
            eventActionPlayer.ActiveAnimation is WorldAnimationState.BattleEnd)
        {
            ActiveMove? move = CanStepMove() ? activeMove : null;

            StopEntry();

            if (move is not null)
            {
                StepMoveAsync(move).FileAndForget();
            }

            ProcessEventQueue();
        }
    }

    public void CompleteGameStart()
    {
        if (eventQueue.PlayingEntry is Entry.GameStart)
        {
            AbstractScreenViewModel? activeScreen = eventActionPlayer.ActiveScreen;

            if (activeScreen is not null)
            {
                Game.CloseScreen(activeScreen);
            }
        }
    }

    private void EnqueueEntry(Entry entry)
    {
        eventQueue.EnqueueEntry(entry);
        ProcessEventQueue();
    }

    private void ProcessEventQueue()
    {
        if (IsActive)
        {
            WorldEventActionBuilder builder = new(
                GameModel.Definitions,
                GameModel.Texts,
                GameModel.Scenario.Definition.Id,
                random,
                Snapshot,
                GameModel.ActiveBattle,
                Game.Settings,
                FogEnabled);

            if (eventQueue.TryExtendPlaying(out Entry? newEntry))
            {
                WorldEventAction action = builder.Build(newEntry);

                action.Accept(eventActionPlayer);
            }

            while (eventQueue.PlayNext() is { } entry)
            {
                WorldEventAction action = builder.Build(entry);

                foreach (AssetSoundKey sound in action.Sounds)
                {
                    Game.PlaySound(sound);
                }

                action.Accept(eventActionPlayer);

                if (action is WorldEventAction.Blocking blocking)
                {
                    if (blocking.FocusPosition is not null)
                    {
                        FocusCamera(blocking.FocusPosition.Value, TimeSpan.Zero);
                    }

                    break;
                }

                StopEntry();
            }
        }

        RefreshRenderRequest();
        UpdateHoverTarget();
        UpdateCursorType();
        UpdateEndTurnHighlighted();
        OpenSpellbookCommand.NotifyCanExecuteChanged();
        SelectStackItemCommand.NotifyCanExecuteChanged();
        SelectPreviousStackCommand.NotifyCanExecuteChanged();
        SelectNextStackCommand.NotifyCanExecuteChanged();

        if (eventQueue.IsIdle)
        {
            if (IsActive && Snapshot.IsGameEnded)
            {
                ShowGameEndedScreen();
            }

            NotifySnapshotGatedCommandsChanged();
            NotifySelectionCommandsChanged();
        }
    }

    private void OnActionAutoSave(WorldEventAction.AutoSave action)
    {
        Game.TryAutoSaveAsync(GameModel, action.Name, action.Type, WorldState).FileAndForget();
    }

    private void OnActionTurnStart(WorldEventAction.TurnStart action)
    {
        if (action.Save is not null)
        {
            OnActionAutoSave(action.Save);
        }

        WorldStack? selected = ResolveSelectedStack();
        WorldPosition? focusPosition;

        if (selected is not null)
        {
            focusPosition = selected.Position;
        }
        else if (StackItems.Count > 0)
        {
            focusPosition = StackItems[0].Position;
        }
        else
        {
            WorldPlan plan = WorldPlan.For(WorldState);
            WorldCapital? capital = plan.GetCapital(ViewPlayerId);

            focusPosition = capital?.Entrance;
        }

        if (focusPosition is not null)
        {
            FocusCamera(focusPosition.Value, TimeSpan.Zero);
        }
    }

    private void OnActionObjectiveChange()
    {
        IsQuestHighlighted = true;
    }

    private void OnActionSiteEnter(WorldEventAction.SiteEnter action)
    {
        if (action.FocusPosition is not null)
        {
            FocusCamera(action.FocusPosition.Value, TimeSpan.Zero);
        }

        Game.OpenScreen(ManagementScreenViewModel.CreateForSite(GameModel, Game, action.SiteId, action.StackId));
    }

    private void OnActionFortificationExit(WorldEventAction.FortificationExit action)
    {
        SetCursor(cursor.SelectStack(action.StackId));
        UpdateReachablePositions();
        UpdateSelectedPath();
    }

    private async Task<BattleScreenViewModel?> ShowBattleAsync()
    {
        if (random.NextDouble() < BattleMusicShuffleChance)
        {
            battleMusicQueue = BuildBattleMusicQueue(random, GameModel.ModId);
        }

        return await Game.ShowBattleAsync(this, battleMusicQueue);
    }

    private void ShowGameEndedScreen()
    {
        WorldPlayerId? winnerId = WorldState.ScenarioState.Winner;
        ScenarioInfoTexts infoTexts = GameModel.Scenario.Definition.InfoTexts;
        WorldRace race = WorldState.Players[ViewPlayerId].Race;
        bool isVictory = winnerId is not null && winnerId.Value == ViewPlayerId;

        ScenarioTextId debriefingTextId;
        AssetSoundKey music;

        if (isVictory)
        {
            debriefingTextId = infoTexts.WinDebriefing;
            music = new AssetSoundKey.VictoryMusic(new ScenarioId(GameModel.ScenarioId)) { ModId = GameModel.ModId };
        }
        else
        {
            debriefingTextId = infoTexts.LoseDebriefing;
            music = new AssetSoundKey.BriefingMusic { ModId = GameModel.ModId };
        }

        GameEndedScreenViewModel gameEnded = new(
            isVictory,
            GameModel.Texts.GetScenarioText(infoTexts.Name),
            GameModel.Texts.GetScenarioText(debriefingTextId),
            new ScenarioTextFormatter(GameModel.Texts.Names),
            MenuBackgroundViewModel.TryCreateRaceSelection(race, GameModel.ModId),
            ScreenMusic.Tracks(MusicQueue.Create([music], isLooping: false)),
            Game,
            canContinueCampaign: isVictory && GameModel.Scenario.Definition.NextScenarioId is not null);

        Game.OpenGameEndedScreen(gameEnded, new ScenarioId(GameModel.ScenarioId), GameModel.ModId);
    }

    private bool CanDispatchCommand()
    {
        return !IsBusy;
    }

    private void NotifySelectionCommandsChanged()
    {
        InspectStackCommand.NotifyCanExecuteChanged();
        ContinuePathCommand.NotifyCanExecuteChanged();
        FinishStackCommand.NotifyCanExecuteChanged();
        OpenStackCommand.NotifyCanExecuteChanged();
        SelectPreviousStackCommand.NotifyCanExecuteChanged();
        SelectNextStackCommand.NotifyCanExecuteChanged();
    }

    protected override void OnSnapshotChanged(GameSnapshot current)
    {
        UpdateWorld();

        ProcessEventQueue();
    }

    [MemberNotNull(nameof(playerInfo))]
    private void UpdateWorld()
    {
        playerInfo = ResolvePlayerInfo();

        UpdateSelection();
        UpdateReachablePositions();
        UpdateSelectedPath();
        UpdateStatus();
        UpdatePositionInfo();
        UpdateCursorType();
        UpdateStackActions();
        UpdateQuickcast();
    }

    private void UpdateStackActions()
    {
        WorldStack? selected = ResolveSelectedStack();
        WorldVisibility visibility = WorldVisibility.Create(WorldState, ViewPlayerId, FogEnabled);
        List<WorldStack> stacks = [];

        foreach (WorldStack stack in WorldState.Stacks.Values)
        {
            if (stack.OwnerId == ViewPlayerId && visibility.IsRevealed(stack.Position))
            {
                stacks.Add(stack);
            }
        }

        if (selected is not null)
        {
            ICommandResult<WorldCommandError, WorldEvent, WorldGetRodInfoCommand.Result> rodInfo =
                GameModel.World.DryRunCommand(new WorldGetRodInfoCommand(selected.Id));

            StackActions = WorldStackActionsViewModel.Create(WorldState, selected, GameModel.Definitions, GameModel.Stats, rodInfo.Data, CanUseSpellItems(selected));
        }
        else
        {
            StackActions = null;
        }

        UpdateStackItems(stacks);
    }

    private bool CanUseSpellItems(WorldStack stack)
    {
        foreach (WorldItem item in stack.Equipment.Items.Values.Concat(stack.Inventory.Items))
        {
            ItemDefinition definition = GameModel.Definitions.GetItem(item.DefinitionId);

            if (definition.Effect is SpellItemEffect && CanUseItem(stack, item))
            {
                return true;
            }
        }

        return false;
    }

    private bool CanUseItem(WorldStack stack, WorldItem item)
    {
        WorldUseItemCommand command = new(new WorldUnitGroup.Stack(stack.Id), item.Id, null);
        WorldCommandResult commandResult = GameModel.World.DryRunCommand(command);

        return commandResult.Error is not (WorldCommandError.MissingLeaderAbility or WorldCommandError.LeaderDead);
    }

    private void UpdateEndTurnHighlighted()
    {
        IsEndTurnHighlighted = Snapshot.IsViewPlayerTurn && eventQueue.IsIdle && !HasAvailableStack();
    }

    private bool HasAvailableStack()
    {
        foreach (WorldStack stack in WorldState.Stacks.Values)
        {
            if (stack.OwnerId == ViewPlayerId && stack.MovementPoints > 0 && !IsFinished(stack))
            {
                return true;
            }
        }

        return false;
    }

    private void UpdateStackItems(List<WorldStack> stacks)
    {
        WorldPlan plan = WorldPlan.For(WorldState);
        List<WorldStackItemViewModel> newItems = [];

        foreach (WorldStack stack in stacks)
        {
            WorldStackItemViewModel newItem = new(stack.Id);

            newItem.Update(
                stack,
                plan,
                stack.Id == cursor.StackId,
                IsFinished(stack),
                GameModel.Definitions,
                GameModel.Texts,
                GameModel.Stats);

            newItems.Add(newItem);
        }

        int index = 0;

        foreach (CollectionJoin.Item<WorldStackItemViewModel> item in CollectionJoin.Make(StackItems, newItems, item => (-item.Level, item.StackId)))
        {
            if (item.Right is null)
            {
                StackItems.RemoveAt(index);
            }
            else if (item.Left is null)
            {
                StackItems.Insert(index, item.Right);
                index++;
            }
            else
            {
                WorldStack stack = WorldState.Stacks[item.Left.StackId];

                item.Left.Update(
                    stack,
                    plan,
                    stack.Id == cursor.StackId,
                    IsFinished(stack),
                    GameModel.Definitions,
                    GameModel.Texts,
                    GameModel.Stats);

                index++;
            }
        }

        for (int position = 0; position < StackItems.Count; position++)
        {
            StackItems[position].Hotkey = FormatStackHotkey(position);
        }

        SelectPreviousStackCommand.NotifyCanExecuteChanged();
        SelectNextStackCommand.NotifyCanExecuteChanged();
    }

    private static string FormatStackHotkey(int position)
    {
        return position switch
        {
            0 => "F1",
            1 => "F2",
            2 => "F3",
            3 => "F4",
            _ => string.Empty
        };
    }

    private void UpdateQuickcast()
    {
        WorldPlayer player = WorldState.Players[ViewPlayerId];
        ICommandResult<WorldCommandError, WorldEvent, WorldGetSpellbookInfoCommand.Result> spellbookInfo =
            GameModel.World.DryRunCommand(new WorldGetSpellbookInfoCommand(ViewPlayerId));

        if (spellbookInfo.Failed)
        {
            QuickcastSlots = BuildUnavailableQuickcastSlots(player, spellbookInfo.Error.Value);
        }
        else
        {
            QuickcastSlots = BuildQuickcastSlots(player, spellbookInfo.Data.Acquired);
        }
    }

    private void UpdateQuickcastSelection()
    {
        foreach (WorldQuickcastSlotViewModel slot in QuickcastSlots)
        {
            slot.IsSelected = IsQuickcastSpellSelected(slot.SpellId);
        }
    }

    private bool IsQuickcastSpellSelected(WorldSpellDefinitionId spellId)
    {
        return cursor.Action is WorldCursorAction.CastSpell cast && cast.SpellId == spellId;
    }

    private List<WorldQuickcastSlotViewModel> BuildQuickcastSlots(WorldPlayer player, ImmutableArray<WorldGetSpellbookInfoCommand.Cast> casts)
    {
        List<WorldGetSpellbookInfoCommand.Cast> spells = [.. casts];

        spells.Sort((left, right) => CompareQuickcastSpells(player.Spellbook.CastCounts, left.SpellId, right.SpellId));

        List<WorldQuickcastSlotViewModel> result = [];

        foreach (WorldGetSpellbookInfoCommand.Cast cast in spells.Take(QuickcastSlotCount))
        {
            OfferStatusViewModel status = new(new OfferPriceViewModel(cast.Cost, player.Resources), FormatQuickcastError(cast.Error));

            result.Add(new WorldQuickcastSlotViewModel(
                this,
                cast.SpellId,
                FormatQuickcastHotkey(result.Count),
                SpellDetailsViewModel.Create(cast.SpellId, GameModel.Definitions, GameModel.Texts),
                status,
                IsQuickcastSpellSelected(cast.SpellId)));
        }

        return result;
    }

    private List<WorldQuickcastSlotViewModel> BuildUnavailableQuickcastSlots(WorldPlayer player, WorldCommandError error)
    {
        List<WorldSpellDefinitionId> spells = [.. player.Spellbook.Acquired];

        spells.Sort((left, right) => CompareQuickcastSpells(player.Spellbook.CastCounts, left, right));

        OfferStatusViewModel status = new(WorldCommandErrorFormatter.Format(error));
        List<WorldQuickcastSlotViewModel> result = [];

        foreach (WorldSpellDefinitionId spellId in spells.Take(QuickcastSlotCount))
        {
            result.Add(new WorldQuickcastSlotViewModel(
                this,
                spellId,
                FormatQuickcastHotkey(result.Count),
                SpellDetailsViewModel.Create(spellId, GameModel.Definitions, GameModel.Texts),
                status,
                IsQuickcastSpellSelected(spellId)));
        }

        return result;
    }

    private int CompareQuickcastSpells(
        ImmutableSortedDictionary<WorldSpellDefinitionId, int> castCounts,
        WorldSpellDefinitionId left,
        WorldSpellDefinitionId right)
    {
        int rv;

        rv = CompareSpellCastCounts(castCounts, right, left);
        if (rv != 0)
        {
            return rv;
        }

        rv = CompareSpellLevels(left, right);
        if (rv != 0)
        {
            return rv;
        }

        rv = left.CompareTo(right);
        if (rv != 0)
        {
            return rv;
        }

        return 0;
    }

    private static int CompareSpellCastCounts(
        ImmutableSortedDictionary<WorldSpellDefinitionId, int> castCounts,
        WorldSpellDefinitionId left,
        WorldSpellDefinitionId right)
    {
        castCounts.TryGetValue(left, out int leftCount);
        castCounts.TryGetValue(right, out int rightCount);

        return leftCount.CompareTo(rightCount);
    }

    private int CompareSpellLevels(WorldSpellDefinitionId left, WorldSpellDefinitionId right)
    {
        WorldSpellDefinition leftSpell = GameModel.Definitions.GetSpell(left);
        WorldSpellDefinition rightSpell = GameModel.Definitions.GetSpell(right);

        return leftSpell.Level.CompareTo(rightSpell.Level);
    }

    private static string FormatQuickcastHotkey(int position)
    {
        return position switch
        {
            0 => "1",
            1 => "2",
            2 => "3",
            3 => "4",
            4 => "5",
            _ => string.Empty
        };
    }

    private static string? FormatQuickcastError(WorldCommandError? error)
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

    [RelayCommand(CanExecute = nameof(CanActivateStackAction))]
    private async Task ActivateStackActionAsync(WorldStackAction action)
    {
        SelectActionInternal(null);

        await action.Accept(this);
    }

    private bool CanActivateStackAction(WorldStackAction? action)
    {
        if (action is not null && StackActions is not null)
        {
            if (CanDispatchCommand())
            {
                return StackActions.Items.Any(item => item.Action == action && item.IsAvailable);
            }
        }

        return false;
    }

    async Task IWorldStackActionVisitor<Task>.Visit(WorldStackAction.Exchange action)
    {
        WorldStack stack = WorldState.Stacks[action.StackId];
        IReadOnlyList<WorldStack> exchangeStacks = ExchangeStackResolver.Resolve(WorldState, stack);

        if (exchangeStacks.Count > 1)
        {
            Game.OpenScreen(new ExchangeTargetScreenViewModel(
                GameModel, Game, action.StackId, otherStackId => OpenExchangeAsync(action.StackId, otherStackId)));
        }
        else
        {
            await OpenExchangeAsync(action.StackId, exchangeStacks[0].Id);
        }
    }

    private async Task OpenExchangeAsync(WorldStackId stackId, WorldStackId otherStackId)
    {
        Game.OpenScreen(ManagementScreenViewModel.CreateForExchange(GameModel, Game, stackId, otherStackId));
    }

    async Task IWorldStackActionVisitor<Task>.Visit(WorldStackAction.LearnAbility action)
    {
        Game.OpenScreen(new LeaderUpgradeViewModel(GameModel, Game, action.StackId));
    }

    async Task IWorldStackActionVisitor<Task>.Visit(WorldStackAction.SpellItems action)
    {
        Game.OpenScreen(new SpellItemsViewModel(GameModel, Game, action.StackId, item => UseSpellItemAsync(action.StackId, item)));
    }

    private async Task UseSpellItemAsync(WorldStackId stackId, WorldItem item)
    {
        WorldUseItemCommand command = new(new WorldUnitGroup.Stack(stackId), item.Id, Target: null);
        WorldCommandResult commandResult = GameModel.World.DryRunCommand(command);

        if (commandResult.Error is WorldCommandError.SpellTargetInvalid)
        {
            SelectAction(new WorldCursorAction.UseItem(stackId, item.Id));
        }
        else if (await TryDispatchWorldActionAsync(command))
        {
            ItemDefinition definition = GameModel.Definitions.GetItem(item.DefinitionId);

            Game.PlaySound(ItemSoundResolver.ResolveWorld(definition.Category, GameModel.ModId));
        }
    }

    async Task IWorldStackActionVisitor<Task>.Visit(WorldStackAction.CreateRod action)
    {
        ICommandResult<WorldCommandError, WorldEvent, WorldGetRodInfoCommand.Result> commandResult =
            GameModel.World.DryRunCommand(new WorldGetRodInfoCommand(action.StackId));

        if (commandResult.Failed)
        {
            Game.ShowError(WorldCommandErrorFormatter.Format(commandResult.Error.Value));
        }
        else
        {
            SelectAction(new WorldCursorAction.CreateRod(action.StackId, commandResult.Data.Cost, commandResult.Data.PlantPositions));
        }
    }

    async Task IWorldStackActionVisitor<Task>.Visit(WorldStackAction.DestroyRod action)
    {
        ICommandResult<WorldCommandError, WorldEvent, WorldGetRodInfoCommand.Result> commandResult =
            GameModel.World.DryRunCommand(new WorldGetRodInfoCommand(action.StackId));

        if (commandResult.Failed)
        {
            Game.ShowError(WorldCommandErrorFormatter.Format(commandResult.Error.Value));
        }
        else
        {
            SelectAction(new WorldCursorAction.DestroyRod(action.StackId, commandResult.Data.RemovePositions));
        }
    }

    private void UpdateCursorType()
    {
        if (IsBusy)
        {
            WorldState state = ResolveDisplayedState();

            if (state.TurnInfo.CurrentPlayerId == ViewPlayerId)
            {
                CursorType = AssetAnimationKey.CursorType.Default;
            }
            else
            {
                CursorType = AssetAnimationKey.CursorType.Wait;
            }
        }
        else if (hoveredStackItemId is not null && cursor.Action is not null && TargetsStacks(cursor.Action))
        {
            CursorType = ResolveStackItemCursor(cursor.Action, hoveredStackItemId.Value);
        }
        else if (cursor.HoverTile is null)
        {
            CursorType = AssetAnimationKey.CursorType.Default;
        }
        else if (cursor.Action is not null)
        {
            CursorType = ResolveActionCursor(cursor.Action, cursor.HoverTile.Value);
        }
        else
        {
            CursorType = ResolveHoverCursor(cursor.HoverTile.Value);
        }
    }

    private AssetAnimationKey.CursorType ResolveStackItemCursor(WorldCursorAction action, WorldStackId stackId)
    {
        if (WorldState.Stacks.TryGetValue(stackId, out WorldStack? stack))
        {
            return ResolveActionCursor(action, stack.Position);
        }
        else
        {
            return AssetAnimationKey.CursorType.Default;
        }
    }

    private AssetAnimationKey.CursorType ResolveActionCursor(WorldCursorAction action, WorldPosition position)
    {
        (AssetAnimationKey.CursorType valid, AssetAnimationKey.CursorType invalid) = action switch
        {
            WorldCursorAction.CastSpell => (AssetAnimationKey.CursorType.CastSpell, AssetAnimationKey.CursorType.CastSpellInvalid),
            WorldCursorAction.UseItem => (AssetAnimationKey.CursorType.UseScroll, AssetAnimationKey.CursorType.UseScrollInvalid),
            WorldCursorAction.DropItems => (AssetAnimationKey.CursorType.DropBag, AssetAnimationKey.CursorType.Default),
            WorldCursorAction.CreateRod => (AssetAnimationKey.CursorType.CreateRod, AssetAnimationKey.CursorType.CreateRodInvalid),
            WorldCursorAction.DestroyRod => (AssetAnimationKey.CursorType.DestroyRod, AssetAnimationKey.CursorType.Default)
        };

        WorldCommandResult commandResult = GameModel.World.DryRunCommand(action.CreateCommand(position));

        if (commandResult.Error is null)
        {
            return valid;
        }
        else
        {
            return invalid;
        }
    }

    private AssetAnimationKey.CursorType ResolveHoverCursor(WorldPosition tile)
    {
        WorldPlan plan = WorldPlan.For(WorldState);
        WorldVisibility visibility = WorldVisibility.Create(WorldState, ViewPlayerId, FogEnabled);
        WorldStack? selectedStack = ResolveSelectedStack();
        WorldPosition position = ResolveClickTarget(tile);
        WorldStack? stack = visibility.GetStackAt(plan, position, ViewPlayerId);
        WorldFortification? fortification = visibility.GetFortificationAt(plan, position);
        WorldBag? bag = visibility.GetBagAt(plan, position);
        WorldSite? site = visibility.GetSiteAt(plan, position);
        WorldRod? rod = visibility.GetRodAt(plan, position);

        if (stack is not null && stack.OwnerId == ViewPlayerId)
        {
            if (cursor.StackId != stack.Id)
            {
                return AssetAnimationKey.CursorType.SelectUnit;
            }
            else if (fortification is not null && fortification.Owner == ViewPlayerId)
            {
                return AssetAnimationKey.CursorType.ViewCity;
            }
            else if (site is not null && !IsThief(stack))
            {
                return AssetAnimationKey.CursorType.Visit;
            }
            else
            {
                return AssetAnimationKey.CursorType.Default;
            }
        }
        else if (fortification is not null)
        {
            if (fortification.Owner != ViewPlayerId)
            {
                if (selectedStack is not null)
                {
                    if (plan.IsObstacleAt(position))
                    {
                        return AssetAnimationKey.CursorType.Default;
                    }
                    else if (IsThief(selectedStack))
                    {
                        return AssetAnimationKey.CursorType.Negotiate;
                    }
                    else
                    {
                        return AssetAnimationKey.CursorType.CastSpell;
                    }
                }
                else
                {
                    return AssetAnimationKey.CursorType.Default;
                }
            }
            else if (position == fortification.Entrance && selectedStack is not null)
            {
                return AssetAnimationKey.CursorType.EnterCity;
            }
            else
            {
                return AssetAnimationKey.CursorType.ViewCity;
            }
        }
        else if (selectedStack is null)
        {
            return AssetAnimationKey.CursorType.Default;
        }
        else if (stack is not null)
        {
            if (IsThief(selectedStack))
            {
                return AssetAnimationKey.CursorType.Negotiate;
            }
            else
            {
                return AssetAnimationKey.CursorType.CastSpell;
            }
        }
        else if (bag is not null)
        {
            return AssetAnimationKey.CursorType.TakeBag;
        }
        else if (site is not null && IsThief(selectedStack))
        {
            if (IsThiefTarget(site))
            {
                return AssetAnimationKey.CursorType.Negotiate;
            }
            else
            {
                return AssetAnimationKey.CursorType.Default;
            }
        }
        else if (site is not null)
        {
            return AssetAnimationKey.CursorType.Visit;
        }
        else if (rod is not null && IsRodPlanter(selectedStack))
        {
            return AssetAnimationKey.CursorType.DestroyRod;
        }
        else if (visibility.IsRevealed(position) && plan.IsObstacleAt(position))
        {
            return AssetAnimationKey.CursorType.Default;
        }
        else
        {
            return AssetAnimationKey.CursorType.Move;
        }

        bool IsThief(WorldStack targetStack)
        {
            (WorldUnit _, GridPosition _, UnitDefinition leaderDefinition) = targetStack.GetLeader(GameModel.Definitions);

            return leaderDefinition.LeaderCategory == UnitLeaderCategory.Thief;
        }

        bool IsThiefTarget(WorldSite targetSite)
        {
            return targetSite switch
            {
                WorldMerchantSite or WorldMageSite => true,
                WorldMarketSite => GameModel.Definitions.TryGetThiefAction(WorldThiefActionType.StealMarket) is not null ||
                                   GameModel.Definitions.TryGetThiefAction(WorldThiefActionType.SabotageMarket) is not null,
                WorldMercenarySite or WorldTrainerSite => false
            };
        }

        bool IsRodPlanter(WorldStack targetStack)
        {
            (WorldUnit leader, GridPosition _, UnitDefinition _) = targetStack.GetLeader(GameModel.Definitions);
            LeaderAbility abilities = GameModel.Stats.GetWorldUnitAbilities(leader);

            return abilities.HasFlag(LeaderAbility.Rod);
        }
    }

    private void UpdateHoverTarget()
    {
        if (cursor.HoverTile is not null)
        {
            SetCursor(cursor with { HoverTarget = ResolveHoverTarget(cursor.HoverTile.Value) });
        }
        else
        {
            SetCursor(cursor with { HoverTarget = null });
        }
    }

    private WorldPosition? ResolveHoverTarget(WorldPosition tile)
    {
        WorldPosition position = ResolveClickTarget(tile);

        if (IsBusy)
        {
            return null;
        }

        if (ResolveFortificationBodyAt(position) is null)
        {
            return position;
        }
        else
        {
            return null;
        }
    }

    private IReadOnlyList<WorldPosition> ResolveHoverArea(WorldCursorAction? action, WorldPosition? tile)
    {
        WorldSpellDefinitionId? spellId = ResolveTargetSpell(action);

        if (spellId is not null && tile is not null)
        {
            ICommandResult<WorldCommandError, WorldEvent, WorldGetSpellInfoCommand.Result> commandResult =
                GameModel.World.DryRunCommand(new WorldGetSpellInfoCommand(spellId.Value, tile.Value));

            if (!commandResult.Failed)
            {
                return commandResult.Data.Area;
            }
        }

        return [];
    }

    private WorldSpellDefinitionId? ResolveTargetSpell(WorldCursorAction? action)
    {
        return action switch
        {
            WorldCursorAction.CastSpell data => data.SpellId,
            WorldCursorAction.UseItem data => ResolveItemSpell(data),
            WorldCursorAction.CreateRod or WorldCursorAction.DestroyRod or WorldCursorAction.DropItems or null => null
        };
    }

    private WorldSpellDefinitionId? ResolveItemSpell(WorldCursorAction.UseItem action)
    {
        if (!WorldState.Stacks.TryGetValue(action.StackId, out WorldStack? stack))
        {
            return null;
        }

        if (!stack.Inventory.TryGetItem(action.ItemId, out WorldItem? item))
        {
            return null;
        }

        ItemDefinition definition = GameModel.Definitions.GetItem(item.DefinitionId);

        if (definition.Effect is SpellItemEffect effect)
        {
            return effect.SpellId;
        }
        else
        {
            return null;
        }
    }

    private WorldPosition ResolvePointerTile(WorldPosition tile, WorldPosition? objectPosition)
    {
        if (cursor.Action is null && objectPosition is not null)
        {
            WorldPlan plan = WorldPlan.For(WorldState);
            WorldStack? stack = plan.GetStackAt(objectPosition.Value);

            if (stack is not null && stack.Id != cursor.StackId)
            {
                return stack.Position;
            }
        }

        return tile;
    }

    private WorldPosition ResolveClickTarget(WorldPosition tile)
    {
        WorldPlan plan = WorldPlan.For(WorldState);
        WorldVisibility visibility = WorldVisibility.Create(WorldState, ViewPlayerId, FogEnabled);
        WorldFortification? fortification = visibility.GetFortificationAt(plan, tile);
        WorldSite? site = visibility.GetSiteAt(plan, tile);
        WorldStack? selectedStack = ResolveSelectedStack();

        if (fortification is not null && fortification.Owner != ViewPlayerId)
        {
            return fortification.Entrance;
        }
        else if (fortification is not null &&
                 selectedStack is not null &&
                 selectedStack.Position != fortification.Entrance &&
                 IsNearEntrance(fortification, tile))
        {
            return fortification.Entrance;
        }
        else if (site is not null)
        {
            return site.Entrance;
        }
        else
        {
            return tile;
        }

        static bool IsNearEntrance(WorldFortification fortification, WorldPosition tile)
        {
            WorldPosition entrance = fortification.Entrance;

            return entrance.X - tile.X <= 1 && entrance.Y - tile.Y <= 1;
        }
    }

    private void UpdateStatus()
    {
        WorldGetTerrainInfoCommand.Result terrainInfo = ResolveTerrainInfo();

        Status = WorldStatusViewModel.Create(WorldState, ViewPlayerId, playerInfo, terrainInfo, GameModel.Definitions, GameModel.Texts, Status);
    }

    private WorldGetTerrainInfoCommand.Result ResolveTerrainInfo()
    {
        ICommandResult<WorldCommandError, WorldEvent, WorldGetTerrainInfoCommand.Result> commandResult =
            GameModel.World.DryRunCommand(new WorldGetTerrainInfoCommand());

        if (commandResult.Failed)
        {
            return new WorldGetTerrainInfoCommand.Result([]);
        }
        else
        {
            return commandResult.Data;
        }
    }

    private WorldGetPlayerInfoCommand.Result ResolvePlayerInfo()
    {
        ICommandResult<WorldCommandError, WorldEvent, WorldGetPlayerInfoCommand.Result> commandResult =
            GameModel.World.DryRunCommand(new WorldGetPlayerInfoCommand(ViewPlayerId));

        if (commandResult.Failed)
        {
            throw new InvalidOperationException("Player info is not available.");
        }

        return commandResult.Data;
    }

    private void UpdateSelection()
    {
        cursor = cursor.ReconcileWith(WorldState);

        foreach (WorldStackId stackId in stackDestinations.Keys)
        {
            if (!WorldState.Stacks.ContainsKey(stackId))
            {
                stackDestinations = stackDestinations.Remove(stackId);
            }
        }

        WorldStack? selected = ResolveSelectedStack();

        if (selected is not null && selected.OwnerId != ViewPlayerId)
        {
            cursor = cursor.SelectStack(null);
        }
    }

    private bool ResolveAvoidBattles()
    {
        bool allowBattles = Game.Settings.AllowPathBattles != useAlternatePathing;

        return !allowBattles;
    }

    private void UpdateReachablePositions()
    {
        WorldStack? selected = ResolveSelectedStack();
        ImmutableArray<WorldPosition> reachable = [];

        if (selected is not null && Snapshot.IsViewPlayerTurn && activeMove is null)
        {
            ICommandResult<WorldCommandError, WorldEvent, WorldGetMoveInfoCommand.Result> commandResult =
                GameModel.World.DryRunCommand(new WorldGetMoveInfoCommand(selected.Id, ResolveAvoidBattles()));

            if (!commandResult.Failed)
            {
                WorldGetMoveInfoCommand.Result data = commandResult.Data;

                reachable = data.ReachablePositions;
            }
        }

        SetCursor(cursor with { ReachablePositions = reachable });
    }

    private void UpdateSelectedPath()
    {
        WorldStack? selected = ResolveSelectedStack();

        if (selected is null)
        {
            return;
        }

        if (stackDestinations.TryGetValue(selected.Id, out WorldPathDestination? destination))
        {
            if (selected.Position != destination.Position)
            {
                SetCursor(cursor with { Path = BuildPathSelection(selected, destination) });
            }
            else
            {
                SetSelectedPath(selected, null);
            }
        }
    }

    private static MusicQueue BuildWorldMusicQueue(IRandomProvider random, ModId? modId)
    {
        List<AssetSoundKey> worldTracks = [];
        for (int variant = 0; variant < AssetSoundKey.WorldMusic.VariantCount; variant++)
        {
            worldTracks.Add(new AssetSoundKey.WorldMusic(variant) { ModId = modId });
        }

        List<AssetSoundKey> ambientTracks = [];
        for (int variant = 0; variant < AssetSoundKey.AmbientMusic.VariantCount; variant++)
        {
            ambientTracks.Add(new AssetSoundKey.AmbientMusic(variant) { ModId = modId });
        }

        return new MusicQueue.Builder(random)
            .AddShuffled(worldTracks)
            .AddShuffled(ambientTracks)
            .Build();
    }

    private static MusicQueue BuildBattleMusicQueue(IRandomProvider random, ModId? modId)
    {
        List<AssetSoundKey> battleTracks = [];
        for (int variant = 0; variant < AssetSoundKey.BattleMusic.VariantCount; variant++)
        {
            battleTracks.Add(new AssetSoundKey.BattleMusic(variant) { ModId = modId });
        }

        return new MusicQueue.Builder(random)
            .AddShuffled(battleTracks)
            .Build();
    }

    private WorldPosition ResolveInitialFocusPosition()
    {
        WorldPlan plan = WorldPlan.For(WorldState);

        if (plan.GetCapital(ViewPlayerId) is { } capital)
        {
            return capital.Entrance;
        }
        else
        {
            WorldVisibility visibility = WorldVisibility.Create(WorldState, ViewPlayerId, FogEnabled);

            foreach (WorldStack stack in WorldState.Stacks.Values)
            {
                if (stack.OwnerId == ViewPlayerId && visibility.IsRevealed(stack.Position))
                {
                    return stack.Position;
                }
            }

            return new WorldPosition(WorldState.Map.Width / 2, WorldState.Map.Height / 2);
        }
    }

    private void StopEntry()
    {
        eventQueue.Stop();
        eventActionPlayer.Stop();
    }

    private WorldState ResolveDisplayedState()
    {
        Entry? entry = eventQueue.PlayingEntry;

        if (entry is not null)
        {
            return entry.State;
        }
        else
        {
            return WorldState;
        }
    }

    private void RefreshRenderRequest()
    {
        WorldState state = ResolveDisplayedState();

        SetRenderRequest(new WorldRenderRequest(
            state,
            ViewPlayerId,
            cursor,
            FogEnabled,
            eventActionPlayer.ActiveAnimation,
            eventQueue.PlayingEntry is not null,
            Game.Settings.ReachHighlight,
            Game.Settings.MapGrid,
            IsActive && Game.ShowHints));
    }

    private void SetRenderRequest(WorldRenderRequest request)
    {
        if (SetProperty(ref renderRequest, request, nameof(RenderRequest)))
        {
            IsInBattle = request.Animation is WorldAnimationState.BattleStart;
            IsViewPlayerTurn = request.State.TurnInfo.CurrentPlayerId == ViewPlayerId;
            CurrentPlayerPortraitKey = ResolveCurrentPlayerPortraitKey(request.State);
            ViewPlayerRace = request.State.Players[ViewPlayerId].Race;
            FastForwardCommand.NotifyCanExecuteChanged();

            if (IsViewPlayerTurn)
            {
                IsFastForward = false;
            }
        }
    }

    private AssetSpriteKey.LordFace ResolveCurrentPlayerPortraitKey(WorldState state)
    {
        WorldPlayer currentPlayer = state.Players[state.TurnInfo.CurrentPlayerId];

        return new AssetSpriteKey.LordFace(currentPlayer.Race, currentPlayer.FaceVariant.Value, true) { ModId = GameModel.ModId };
    }

    private WorldPathSelection? BuildPathSelection(WorldStack stack, WorldPathDestination destination)
    {
        ICommandResult<WorldCommandError, WorldEvent, WorldGetPathCommand.Result> commandResult =
            GameModel.World.DryRunCommand(new WorldGetPathCommand(stack.Id, destination.Position, destination.AvoidBattles));

        if (commandResult.Failed || commandResult.Data is null)
        {
            return null;
        }

        WorldGetPathCommand.Result data = commandResult.Data;

        return new WorldPathSelection(destination, data.Path, data.Remainder, data.Encounter);
    }

    private WorldStack? ResolveSelectedStack()
    {
        if (cursor.StackId is not null)
        {
            return WorldState.Stacks.GetValueOrDefault(cursor.StackId.Value);
        }
        else
        {
            return null;
        }
    }

    private WorldFortification? ResolveFortificationBodyAt(WorldPosition position)
    {
        WorldPlan plan = WorldPlan.For(WorldState);
        WorldVisibility visibility = WorldVisibility.Create(WorldState, ViewPlayerId, FogEnabled);
        WorldFortification? fortification = visibility.GetFortificationAt(plan, position);

        if (fortification is not null && position != fortification.Entrance)
        {
            return fortification;
        }
        else
        {
            return null;
        }
    }
}
