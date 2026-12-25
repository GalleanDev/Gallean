using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Gallean.Common;
using Gallean.Engine;

namespace Gallean.Client;

internal sealed partial class BuildingTabViewModel : ManagementTabViewModel
{
    private static readonly TimeSpan RestoreUiDelay = TimeSpan.FromSeconds(4.0);

    private WorldPlayerBuildingDefinitionId? selectedBuildingId;
    private WorldPlayerBuildingDefinitionId? constructedBuildingId;
    private bool isGamepadConnected;

    private readonly CleanupList assetLeases = new();

    public BuildingTabViewModel(GameModel gameModel, GameViewModel gameViewModel, ManagementScreenViewModel screen)
        : base(gameModel, gameViewModel)
    {
        Screen = screen;

        Game.PropertyChanged += OnGamePropertyChanged;
        Game.Alert.PropertyChanged += OnAlertPropertyChanged;

        RefreshView();
        PreloadAssetsAsync().FileAndForget();
    }

    public override string TabHeader => Tr("Buildings");
    public override bool FillsWindow => true;
    public override bool HasNavGutter => true;
    public override ResourceSetProjection ResourceProjection => ResourceSetProjection.All;
    public ManagementScreenViewModel Screen { get; }
    public bool IsInForeground => ReferenceEquals(Game.TopScreen, Screen) && Game.Alert.Current is null;

    [ObservableProperty]
    public partial BuildingGraphViewModel Graph { get; private set; } = BuildingGraphViewModel.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ConstructCommand))]
    public partial BuildingNodeViewModel? SelectedBuilding { get; private set; }

    [ObservableProperty]
    public partial CapitalSceneViewModel? CapitalScene { get; private set; }

    [ObservableProperty]
    public partial bool IsUiVisible { get; private set; } = true;

    [ObservableProperty]
    public partial bool IsDetailsVisible { get; private set; } = true;

    public string ConstructText => Tr("Build {0}", SelectedBuilding?.Name);

    protected override void OnSnapshotChanged(GameSnapshot current)
    {
        RefreshView();
    }

    protected override void OnSelectionChanged(bool isSelected)
    {
        if (!isSelected && constructedBuildingId is not null)
        {
            constructedBuildingId = null;
            IsUiVisible = true;
            RefreshView();
        }
        else if (isSelected)
        {
            EnsureGamepadSelection();
        }
    }

    partial void OnIsUiVisibleChanged(bool value)
    {
        if (value)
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

    public void MoveGamepadSelection(Avalonia.Input.Key direction)
    {
        if (!IsUiVisible)
        {
            return;
        }

        List<BuildingNodeViewModel> candidates = GetSelectableNodes();

        if (candidates.Count == 0)
        {
            return;
        }

        BuildingNodeViewModel? current = SelectedBuilding is { BuildingId: not null } active && candidates.Contains(active)
            ? active
            : null;

        if (current is null)
        {
            selectedBuildingId = candidates[0].BuildingId;
            ApplySelection();
            return;
        }

        (double dx, double dy) = direction switch
        {
            Avalonia.Input.Key.Left => (-1.0, 0.0),
            Avalonia.Input.Key.Right => (1.0, 0.0),
            Avalonia.Input.Key.Up => (0.0, -1.0),
            Avalonia.Input.Key.Down => (0.0, 1.0),
            _ => (0.0, 0.0)
        };

        if (dx == 0.0 && dy == 0.0)
        {
            return;
        }

        BuildingNodeViewModel? bestInCone = null;
        double bestInConeScore = double.MaxValue;
        BuildingNodeViewModel? bestFallback = null;
        double bestFallbackScore = double.MaxValue;

        foreach (BuildingNodeViewModel candidate in candidates)
        {
            if (ReferenceEquals(candidate, current))
            {
                continue;
            }

            double deltaX = candidate.X - current.X;
            double deltaY = candidate.Y - current.Y;
            double primary = deltaX * dx + deltaY * dy;

            if (primary <= 0.1)
            {
                continue;
            }

            double perpendicular = Math.Abs(deltaX * dy - deltaY * dx);
            double score = primary + perpendicular * 2.0;

            if (perpendicular <= primary * 2.5)
            {
                if (score < bestInConeScore)
                {
                    bestInConeScore = score;
                    bestInCone = candidate;
                }
            }
            else if (score < bestFallbackScore)
            {
                bestFallbackScore = score;
                bestFallback = candidate;
            }
        }

        BuildingNodeViewModel? next = bestInCone ?? bestFallback;

        if (next is not null && next.BuildingId != selectedBuildingId)
        {
            selectedBuildingId = next.BuildingId;
            ApplySelection();
        }
    }

    protected override void OnDispose()
    {
        Game.PropertyChanged -= OnGamePropertyChanged;
        Game.Alert.PropertyChanged -= OnAlertPropertyChanged;
        assetLeases.Dispose();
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
    private void SelectBuilding(BuildingNodeViewModel building)
    {
        selectedBuildingId = building.BuildingId;
        IsDetailsVisible = true;

        ApplySelection();
    }

    [RelayCommand]
    private void ClearSelection()
    {
        selectedBuildingId = null;

        ApplySelection();
    }

    [RelayCommand(CanExecute = nameof(CanConstruct))]
    private async Task ConstructAsync()
    {
        if (SelectedBuilding is null || SelectedBuilding.BuildingId is null)
        {
            return;
        }

        BuildingNodeViewModel building = SelectedBuilding;
        WorldPlayerBuildingDefinitionId buildingId = SelectedBuilding.BuildingId.Value;

        constructedBuildingId = buildingId;

        if (await TryDispatchWorldActionAsync(new WorldConstructBuildingCommand(ViewPlayerId, buildingId)))
        {
            Game.PlaySound(new AssetSoundKey.BuildingConstruct { ModId = GameModel.ModId });
            Game.ShowInfo(IconMoniker.Buildings, Tr("Building constructed"), building.Name);
            selectedBuildingId = null;
            IsUiVisible = false;
            RestoreUiAsync(buildingId).FileAndForget();
        }

        RefreshView();
    }

    [RelayCommand]
    private void ShowUi()
    {
        IsUiVisible = true;
    }

    [RelayCommand]
    private void ToggleUi()
    {
        IsUiVisible = !IsUiVisible;
    }

    private async Task PreloadAssetsAsync()
    {
        assetLeases.Add(await Game.AssetPreloader.PreloadAsync(Graph.GetPreloadItems()));
    }

    private async Task RestoreUiAsync(WorldPlayerBuildingDefinitionId buildingId)
    {
        await Task.Delay(RestoreUiDelay);

        if (constructedBuildingId == buildingId)
        {
            IsUiVisible = true;
        }
    }

    private bool CanConstruct()
    {
        return SelectedBuilding is not null && SelectedBuilding.IsConstructible;
    }

    private void RefreshView()
    {
        WorldPlayer player = WorldState.Players[ViewPlayerId];
        WorldGetBuildingsInfoCommand.Result info = ResolveBuildingsInfo();
        LordDefinition lord = GameModel.Definitions.GetLord(player.LordId);

        BuildingGraphBuilder graphBuilder = new(
            GameModel.Definitions,
            GameModel.Texts,
            GameModel.Stats,
            lord,
            player.Buildings,
            player.Resources,
            info);

        Graph = graphBuilder.Build();
        CapitalScene = CapitalSceneViewModel.Create(
            Game.AssetMetadata,
            player.Race,
            player.Buildings.Acquired,
            constructedBuildingId,
            GameModel.Definitions,
            GameModel.Texts);

        ApplySelection();
    }

    private void ApplySelection()
    {
        BuildingNodeViewModel? selected = FindNode(selectedBuildingId);

        if (selected is null && isGamepadConnected && IsSelected && IsUiVisible)
        {
            selected = FindNode(constructedBuildingId) ?? FindFirstSelectableNode();
        }

        foreach (BuildingNodeViewModel node in Graph.Nodes)
        {
            node.IsSelected = ReferenceEquals(node, selected);
            node.IsSelectionLocked = selected is not null && node.BuildingId is not null && selected.LockedIds.Contains(node.BuildingId.Value);
        }

        SelectedBuilding = selected;
        selectedBuildingId = selected?.BuildingId;
    }

    private void EnsureGamepadSelection()
    {
        if (!isGamepadConnected || !IsSelected || !IsUiVisible || SelectedBuilding is not null)
        {
            return;
        }

        ApplySelection();
    }

    private List<BuildingNodeViewModel> GetSelectableNodes()
    {
        List<BuildingNodeViewModel> result = [];

        foreach (BuildingNodeViewModel node in Graph.Nodes)
        {
            if (node.BuildingId is not null)
            {
                result.Add(node);
            }
        }

        return result;
    }

    private BuildingNodeViewModel? FindFirstSelectableNode()
    {
        foreach (BuildingNodeViewModel node in Graph.Nodes)
        {
            if (node.BuildingId is not null)
            {
                return node;
            }
        }

        return null;
    }

    private BuildingNodeViewModel? FindNode(WorldPlayerBuildingDefinitionId? buildingId)
    {
        foreach (BuildingNodeViewModel node in Graph.Nodes)
        {
            if (node.BuildingId is not null && node.BuildingId == buildingId)
            {
                return node;
            }
        }

        return null;
    }

    private WorldGetBuildingsInfoCommand.Result ResolveBuildingsInfo()
    {
        ICommandResult<WorldCommandError, WorldEvent, WorldGetBuildingsInfoCommand.Result> commandResult =
            GameModel.World.DryRunCommand(new WorldGetBuildingsInfoCommand(ViewPlayerId));

        if (commandResult.Failed)
        {
            return new WorldGetBuildingsInfoCommand.Result([]);
        }
        else
        {
            return commandResult.Data;
        }
    }
}
