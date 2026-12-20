using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives.PopupPositioning;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.VisualTree;
using Gallean.Client.Texts;
using Gallean.Common;
using Gallean.Engine;

namespace Gallean.Client;

internal sealed partial class WorldScreenView : UserControl
{
    private const double StackBarWheelStep = 90;
    private const double StackBarOverflow = 480;
    private const double StackBarEndTurnReserve = 630;

    private readonly IGameDefinitionProvider definitions;
    private readonly IGameScenarioProvider scenario;
    private readonly DiagnosticsRecorder diagnostics;
    private WorldStackItemViewModel? radialHero;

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

    internal bool IsRadialMenuOpen => RadialMenu.IsVisible;

    internal RadialMenu ActionWheel => RadialMenu;

    internal void OpenRadialMenu(bool forHero, GameViewModel game)
    {
        if (forHero)
        {
            WorldStackItemViewModel? hero = ViewModel.StackItems.FirstOrDefault(item => item.IsSelected);
            if (hero is null)
            {
                return;
            }

            radialHero = hero;
            List<RadialOption> options =
            [
                new(IconMoniker.Stack, TextKey.For("Inspect").Translation, ViewModel.InspectStackCommand),
                new(IconMoniker.ChevronsRight, TextKey.For("Continue").Translation, ViewModel.ContinuePathCommand),
                new(IconMoniker.Check, TextKey.For("Done").Translation, ViewModel.FinishStackCommand)
            ];
            if (ViewModel.StackActions is { } actions)
            {
                foreach (WorldStackActionItemViewModel item in actions.Items)
                {
                    options.Add(new RadialOption(item.Icon, item.Label, ViewModel.ActivateStackActionCommand, item.Action));
                }
            }

            RadialMenu.Open(options, (AssetSpriteKey?)hero.PortraitKey ?? hero.AvatarKey, hero.LeaderName);
            return;
        }

        radialHero = null;
        RadialMenu.Open(
        [
            new(IconMoniker.Home, TextKey.For("Capital").Translation, ViewModel.OpenCapitalCommand),
            new(IconMoniker.Buildings, TextKey.For("Buildings").Translation, ViewModel.OpenBuildingsCommand),
            new(IconMoniker.Banner, TextKey.For("Diplomacy").Translation, ViewModel.OpenDiplomacyCommand),
            new(IconMoniker.Quest, TextKey.For("Quest").Translation, ViewModel.OpenQuestCommand),
            new(IconMoniker.Spellbook, TextKey.For("Spellbook").Translation, ViewModel.OpenSpellbookCommand),
            new(IconMoniker.SaveGame, TextKey.For("Quick save").Translation, game.QuickSaveCommand),
            new(IconMoniker.LoadGame, Tr("Quick load"), game.QuickLoadCommand)
        ]);
    }

    internal void OpenQuickcastMenu()
    {
        radialHero = null;
        RadialOption[] options = new RadialOption[ViewModel.QuickcastSlotCount];
        for (int index = 0; index < options.Length; index++)
        {
            WorldQuickcastSlotViewModel? slot = ViewModel.QuickcastSlots.FirstOrDefault(slot => slot.Slot == index);
            options[index] = new RadialOption(
                IconMoniker.Spellbook,
                slot?.Details.Name.Text ?? Tr("Quick cast"),
                slot?.CastCommand,
                Sprite: slot?.Details.Icon.Key,
                Description: SpellWheelText(slot?.Details),
                Price: slot?.Status.IsPriceVisible == true ? slot.Status.Price : null,
                Note: slot?.Status.UnavailableReason,
                Badge: (index + 1).ToString());
        }

        RadialMenu.Open(options);
    }

    private static string? SpellWheelText(SpellDetailsViewModel? details)
    {
        if (details is null)
        {
            return null;
        }

        string description = details.Description.Text.Trim();
        string effect = details.EffectText.Text.Trim();
        if (description.Length == 0)
        {
            return effect.Length == 0 ? null : effect;
        }

        return effect.Length == 0 ? description : description + "\n" + effect;
    }

    internal void UpdateRadialMenu(GamepadSnapshot snapshot)
    {
        if (radialHero is { } hero && (!hero.IsSelected || !ViewModel.StackItems.Contains(hero)))
        {
            CancelRadialMenu();
            return;
        }

        RadialMenu.UpdateSelection(snapshot);
    }

    internal void CancelRadialMenu()
    {
        RadialMenu.IsVisible = false;
        radialHero = null;
    }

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

    private void OnStackCardSizeChanged(object? sender, SizeChangedEventArgs e)
    {
        if (sender is Button { DataContext: WorldStackItemViewModel { IsSelected: true } } card)
        {
            card.BringIntoView();
        }
    }

    private void OnStackBarSizeChanged(object? sender, SizeChangedEventArgs e)
    {
        Rect viewport = new(e.NewSize);

        StackBarScroll.Clip = new RectangleGeometry(viewport.Inflate(new Thickness(0, StackBarOverflow)));
    }

    private void OnStackBarPointerWheelChanged(object? sender, PointerWheelEventArgs e)
    {
        Vector offset = StackBarScroll.Offset;

        StackBarScroll.Offset = offset.WithX(offset.X - (e.Delta.Y * StackBarWheelStep));
        e.Handled = true;
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == GamepadScope.IsGamepadInputProperty)
        {
            UpdateStackBarLayout(GamepadScope.GetIsGamepadInput(this));
        }
    }

    private void UpdateStackBarLayout(bool isGamepad)
    {
        // In gamepad mode the EndTurn panel is hidden, so Column 2's MinWidth reservation
        // is no longer needed.  Clearing it lets both flanking columns share space equally,
        // which centres the unit cards on the screen.
        StackBar.ColumnDefinitions[2].MinWidth = isGamepad ? 0 : StackBarEndTurnReserve;
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);

        UpdateStackBarLayout(GamepadScope.GetIsGamepadInput(this));
        SnapshotWorker = new WorldScreenSnapshotWorker(Assets, definitions, scenario, diagnostics);

        World.Attach(Camera, SnapshotWorker);
        Minimap.Attach(Camera, SnapshotWorker);
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);

        CancelRadialMenu();
        SnapshotWorker?.Dispose();
        SnapshotWorker = null;
    }
}
