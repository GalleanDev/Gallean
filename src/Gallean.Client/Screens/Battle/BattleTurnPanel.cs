using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.VisualTree;

namespace Gallean.Client;

// Keep the engine's list authoritative. Only the rendered positions interpolate.
internal sealed class BattleTurnPanel : StackPanel
{
    private sealed record Slot(BattleTurnViewModel Turn, double X);
    private sealed record Move(Control Moving, Control Container, TranslateTransform Offset, double Distance, bool Waiting, IconVisual? Marker, bool Entering);

    private readonly List<Slot> slots = [];
    private readonly List<Move> moves = [];
    internal const double ShiftMilliseconds = 180;
    internal const double WaitMilliseconds = 440;

    private bool requested;
    private TimeSpan? start;
    private double duration;

    protected override Size ArrangeOverride(Size finalSize)
    {
        Size size = base.ArrangeOverride(finalSize);
        if (Children.Count == 0)
        {
            Finish();
            slots.Clear();
            return size;
        }

        if (slots.Count != 0 && ReferenceEquals(Children[0].DataContext, slots[0].Turn))
        {
            return size;
        }

        Finish();
        List<Slot> old = [.. slots];
        slots.Clear();
        BattleTurnViewModel? current = old.FirstOrDefault()?.Turn;
        duration = ShiftMilliseconds;

        foreach (Control child in Children)
        {
            if (child.DataContext is not BattleTurnViewModel turn)
            {
                continue;
            }

            Panel? card = child.GetVisualDescendants().OfType<Panel>().FirstOrDefault(p => p.Classes.Contains("turn"));
            if (card is null || card.TranslatePoint(default, this) is not { } origin)
            {
                continue;
            }

            slots.Add(new Slot(turn, origin.X));
            if (current is null || slots[0].Turn.Round != current.Round)
            {
                continue;
            }

            // Match actions, not just units. An extra attack and a normal turn can coexist.
            Slot? source = old.Find(s => s.Turn.Unit.UnitId == turn.Unit.UnitId && s.Turn.Type == turn.Type &&
                s.Turn.Round == turn.Round && s.Turn.IsForecast == turn.IsForecast);
            bool waiting = source is null && turn.IsResumed && turn.Unit.UnitId == current.Unit.UnitId;
            if (waiting)
            {
                source = old.Find(s => ReferenceEquals(s.Turn, current));
            }

            if (source is null && !turn.IsForecast)
            {
                continue;
            }

            if (source is not null)
            {
                old.Remove(source);
            }

            double distance = source is null ? 28 : source.X - origin.X;
            if (Math.Abs(distance) < 1)
            {
                continue;
            }

            if (waiting)
            {
                duration = WaitMilliseconds;
                child.ZIndex = 1;
            }

            TranslateTransform offset = new();
            // The round boundary travels with its first forecast, never with the portrait to the left.
            Control moving = turn.StartsRound ? child : card;
            moving.RenderTransform = offset;
            moving.IsHitTestVisible = false;
            IconVisual? marker = (card.GetVisualParent() as StackPanel)?.Children.OfType<IconVisual>().FirstOrDefault(icon => icon.IsVisible);
            moves.Add(new Move(moving, child, offset, distance, waiting, marker, source is null));
        }

        if (moves.Count > 0)
        {
            Apply(0);
            RequestFrame();
        }

        return size;
    }

    private void Apply(double progress)
    {
        double elapsed = progress * duration;
        double delay = duration == WaitMilliseconds ? 60 : 0;
        double slide = Math.Clamp((elapsed - delay) / ShiftMilliseconds, 0, 1);
        foreach (Move move in moves)
        {
            (double x, double y) = GetOffset(move.Distance, move.Waiting ? progress : slide, move.Waiting);
            move.Offset.X = x;
            move.Offset.Y = y;
            if (move.Marker is not null)
            {
                move.Marker.Opacity = Math.Clamp((slide - 0.75) * 4, 0, 1);
            }

            if (move.Entering)
            {
                move.Moving.Opacity = slide;
            }

            move.Moving.IsHitTestVisible = !move.Waiting && slide >= 1;
        }
    }

    internal static (double X, double Y) GetOffset(double distance, double progress, bool waiting)
    {
        if (!waiting)
        {
            return (distance * (1 - progress) * (1 - progress), 0);
        }

        // Clear the other portraits before crossing the row.
        double t = Math.Clamp((progress - 0.09) / 0.82, 0, 1);
        double rise = Math.Sin(Math.PI * progress);
        double height = Math.Min(134, Math.Abs(distance));
        return (distance * (1 - t * t * (3 - 2 * t)), height * rise * (2 - rise));
    }

    private void RequestFrame()
    {
        if (!requested && TopLevel.GetTopLevel(this) is { } top)
        {
            requested = true;
            top.RequestAnimationFrame(OnFrame);
        }
    }

    private void OnFrame(TimeSpan time)
    {
        requested = false;
        if (moves.Count == 0)
        {
            return;
        }

        start ??= time;
        double progress = (time - start.Value).TotalMilliseconds / duration;
        if (progress >= 1)
        {
            Finish();
            return;
        }

        Apply(Math.Max(0, progress));
        RequestFrame();
    }

    private void Finish()
    {
        foreach (Move move in moves)
        {
            move.Moving.RenderTransform = null;
            move.Moving.Opacity = 1;
            move.Moving.IsHitTestVisible = true;
            move.Container.ZIndex = 0;
            if (move.Marker is not null)
            {
                move.Marker.Opacity = 1;
            }
        }

        moves.Clear();
        start = null;
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        Finish();
        slots.Clear();
        requested = false;
        base.OnDetachedFromVisualTree(e);
    }
}
