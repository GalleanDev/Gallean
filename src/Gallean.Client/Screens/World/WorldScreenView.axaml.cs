using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Controls.Primitives.PopupPositioning;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Styling;
using Avalonia.VisualTree;
using Gallean.Common;
using Gallean.Engine;
using AvaloniaAnimation = Avalonia.Animation.Animation;

namespace Gallean.Client;

internal sealed partial class WorldScreenView : UserControl
{
    private readonly IGameDefinitionProvider definitions;
    private readonly IGameScenarioProvider scenario;
    private readonly DiagnosticsRecorder diagnostics;
    private CleanupList? cleanupList;

    public WorldScreenView(IGameDefinitionProvider definitions, IGameScenarioProvider scenario, DiagnosticsRecorder diagnostics)
    {
        this.definitions = definitions;
        this.scenario = scenario;
        this.diagnostics = diagnostics;

        InitializeComponent();

        World.AddHandler(PointerPressedEvent, OnWorldPointerPressed, RoutingStrategies.Tunnel);
        AddHandler(PointerMovedEvent, OnPositionInfoPointerMoved, RoutingStrategies.Bubble, true);

        PositionInfoDetailsPopup.CustomPopupPlacementCallback = PlacePositionInfoDetails;
    }

    internal WorldScreenSnapshotWorker? SnapshotWorker { get; private set; }
    internal WorldCamera Camera { get; } = new();

    private WorldScreenViewModel ViewModel => (WorldScreenViewModel)DataContext!;
    private IAssetProvider Assets => AssetScope.GetRequiredAssets(this);

    private void OnWorldPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        PointerPoint point = e.GetCurrentPoint(World);

        if (point.Properties.IsRightButtonPressed)
        {
            Rect cursor = new(point.Position, new Size(1, 1));
            PositionInfoPopup.PlacementRect = cursor.Inflate(new Thickness(24, 0));
        }
    }

    private void OnPositionInfoPointerMoved(object? sender, PointerEventArgs e)
    {
        if (ViewModel.PositionInfo is null)
        {
            return;
        }

        Point position = e.GetPosition(PositionInfoContent);
        IEnumerable<Visual> visuals = PositionInfoContent.GetVisualsAt(position);
        Visual? unit = visuals.FirstOrDefault(visual => visual.DataContext is IDetailsSource);
        ItemsControl? grid = unit?.FindAncestorOfType<ItemsControl>();

        if (unit is { DataContext: IDetailsSource source } && grid is not null)
        {
            Matrix? transform = grid.TransformToVisual(PositionInfoContent);

            if (transform is not null)
            {
                Rect gridRect = new(grid.Bounds.Size);

                PositionInfoDetailsPopup.PlacementRect = gridRect.TransformToAABB(transform.Value);
            }

            ViewModel.UpdatePositionInfoHover(source);
        }
        else
        {
            ViewModel.UpdatePositionInfoHover(null);
        }
    }

    private void PlacePositionInfoDetails(CustomPopupPlacement placement)
    {
        placement.ConstraintAdjustment = PopupPositionerConstraintAdjustment.SlideX | PopupPositionerConstraintAdjustment.SlideY;

        Visual target = placement.Target;
        TopLevel? topLevel = TopLevel.GetTopLevel(target);

        if (topLevel is not null)
        {
            Matrix? transform = target.TransformToVisual(topLevel);

            if (transform is not null)
            {
                Rect infoRect = new(target.Bounds.Size);
                Rect infoBounds = infoRect.TransformToAABB(transform.Value);
                Rect gridBounds = placement.AnchorRectangle;
                double gap = 16 * UiScaleDecorator.GetFactor(this);
                double width = placement.PopupSize.Width + gap;
                double clientWidth = topLevel.ClientSize.Width;

                if (clientWidth - infoBounds.Right >= width)
                {
                    placement.Anchor = PopupAnchor.Right;
                    placement.Gravity = PopupGravity.Right;
                    placement.Offset = new Point(infoBounds.Right - gridBounds.Right + gap, 0);
                }
                else if (infoBounds.Left >= width)
                {
                    placement.Anchor = PopupAnchor.Left;
                    placement.Gravity = PopupGravity.Left;
                    placement.Offset = new Point(infoBounds.Left - gridBounds.Left - gap, 0);
                }
                else if (clientWidth - gridBounds.Right >= gridBounds.Left)
                {
                    placement.Anchor = PopupAnchor.Right;
                    placement.Gravity = PopupGravity.Right;
                    placement.Offset = new Point(gap, 0);
                }
                else
                {
                    placement.Anchor = PopupAnchor.Left;
                    placement.Gravity = PopupGravity.Left;
                    placement.Offset = new Point(-gap, 0);
                }
            }
        }
    }

    private void OnStackCardPointerEntered(object? sender, PointerEventArgs e)
    {
        if (sender is Button { DataContext: WorldStackItemViewModel item })
        {
            ViewModel.UpdateStackItemHover(item.StackId);
        }
    }

    private void OnStackCardPointerExited(object? sender, PointerEventArgs e)
    {
        ViewModel.ClearStackItemHover();
    }

    private void OnStackCardPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (!ViewModel.IsActive)
        {
            return;
        }

        if (sender is Button { DataContext: WorldStackItemViewModel item } card)
        {
            PointerPoint point = e.GetCurrentPoint(card);

            if (point.Properties.IsRightButtonPressed)
            {
                Matrix? transform = card.TransformToVisual(World);

                if (transform is not null)
                {
                    Rect bounds = new(card.Bounds.Size);
                    PositionInfoPopup.PlacementRect = bounds.TransformToAABB(transform.Value);
                }

                ViewModel.ShowStackInfo(item.StackId);
                e.Handled = true;
            }
        }
    }

    private void OnStackCardPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (e.InitialPressMouseButton == MouseButton.Right)
        {
            ViewModel.HidePositionInfo();
            e.Handled = true;
        }
    }

    private void OnStackCardDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (sender is Button { DataContext: WorldStackItemViewModel { IsSelected: true } })
        {
            if (ViewModel.InspectStackCommand.CanExecute(null))
            {
                ViewModel.InspectStackCommand.Execute(null);
                e.Handled = true;
            }
        }
    }

    private void OnStackCardPointerCaptureLost(object? sender, PointerCaptureLostEventArgs e)
    {
        ViewModel.HidePositionInfo();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);

        SnapshotWorker = new WorldScreenSnapshotWorker(Assets, definitions, scenario, diagnostics);

        World.Attach(Camera, SnapshotWorker);
        Minimap.Attach(Camera, SnapshotWorker);

        CleanupList cleanup = new();
        cleanupList = cleanup;

        WorldScreenViewModel viewModel = ViewModel;
        viewModel.ObjectiveChanged += OnObjectiveChanged;
        cleanup.Add(new ActionDisposable(() => viewModel.ObjectiveChanged -= OnObjectiveChanged));
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);

        SnapshotWorker?.Dispose();
        SnapshotWorker = null;

        cleanupList?.Dispose();
        cleanupList = null;
    }

    private void OnObjectiveChanged()
    {
        AvaloniaAnimation animation = new()
        {
            Duration = TimeSpan.FromSeconds(0.7),
            IterationCount = new IterationCount(3),
            Easing = new SineEaseInOut(),
            Children =
            {
                MakeKeyFrame(0.0, 0.0),
                MakeKeyFrame(0.5, 1.0),
                MakeKeyFrame(1.0, 0.0)
            }
        };

        animation.RunAsync(ObjectiveHighlight).FileAndForget();

        static KeyFrame MakeKeyFrame(double cue, double opacity)
        {
            return new KeyFrame
            {
                Cue = new Cue(cue),
                Setters = { new Setter(OpacityProperty, opacity) }
            };
        }
    }
}
