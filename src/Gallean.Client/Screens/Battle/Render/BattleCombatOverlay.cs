using System.Globalization;
using Avalonia;
using Avalonia.Media;
using static Gallean.Client.BattleUnitState;

namespace Gallean.Client;

// Drawn after the world, in its coordinate system. Never participates in hit
// testing, pointer capture or the battle's clock.
internal sealed class BattleCombatOverlay
{
    private static readonly Typeface Face = new(new FontFamily("avares://Gallean.Client/Theme/Assets#Alegreya Sans"), weight: FontWeight.Bold);
    private static readonly IBrush Ivory = Brush.Parse("#FFF4DC");
    private static readonly IBrush Damage = Brush.Parse("#FF826A");
    private static readonly IBrush Critical = Brush.Parse("#FFDF5C");
    private static readonly IBrush Shadow = Brush.Parse("#E5080504");
    private static readonly Pen NearShadow = new(Shadow, 1.5, lineJoin: PenLineJoin.Round);
    private static readonly Pen SoftShadow = new(Brush.Parse("#69000000"), 3, lineJoin: PenLineJoin.Round);

    private readonly Dictionary<(string Text, double Size), (Geometry Shape, Size Bounds)> labels = [];
    private BattleAnimationState? previousAnimation;
    private IReadOnlyList<BattleHitHint>? previousHints;

    public void Draw(
        DrawingContext context,
        BattleRenderState state,
        BattlePositions positions,
        IReadOnlyList<BattleHitHint> hints,
        BattleAnimationState? animation,
        TimeSpan time,
        double width)
    {
        if (!ReferenceEquals(previousAnimation, animation) || !ReferenceEquals(previousHints, hints))
        {
            previousAnimation = animation;
            previousHints = hints;
            labels.Clear();
        }

        if (hints.Count == 0 && animation is null)
        {
            return;
        }

        foreach (BattleRenderState.Unit unit in state.Units)
        {
            BattleGridFootprint footprint = unit.Footprint;
            BattleSide side = positions.GetSide(footprint.BattlePosition);
            BattleRenderState.HitTarget? target = state.HitTargets.FirstOrDefault(hit => hit.Tile.Side == side && hit.Tile.Position == footprint.Position);
            if (target is null)
            {
                continue;
            }

            BattleHitHint? hint = hints.FirstOrDefault(entry => entry.UnitId == unit.Id);
            BattleAnimationState.Unit? timeline = animation?.Units.FirstOrDefault(entry => entry.Id == unit.Id);
            if (hint is not null)
            {
                double opacity = 1;
                if (animation is not null)
                {
                    // Keep the committed preview through the strike, then let
                    // the actual result take over. Don't reveal hits early.
                    TimeSpan? at = timeline?.Feedback.FirstOrDefault()?.At;
                    if (at is { } strike)
                    {
                        opacity = Math.Clamp(1.1 - (time - strike) / animation.Rate.GetDuration(3), 0, 1);
                    }
                }

                if (opacity > 0)
                {
                    using (context.PushOpacity(opacity))
                    {
                        DrawHint(context, hint, target.MarkerBounds, width);
                    }
                }
            }

            if (timeline is not null)
            {
                DrawFeedback(context, target, timeline.Feedback, time);
            }
        }
    }

    private void DrawHint(DrawingContext context, BattleHitHint hint, Rect marker, double viewport)
    {
        var title = Label(hint.Title, hint.Focused ? 21 : 17);
        var detail = hint.Detail.Length == 0 ? default : Label(hint.Detail, 12.5);
        double width = Math.Max(title.Bounds.Width, detail.Bounds.Width);
        double height = title.Bounds.Height + detail.Bounds.Height;
        double scale = Math.Min(1, (hint.Focused ? 157 : 108) / width);
        double half = Math.Max(0, (viewport - width * scale) / 2 - 4);
        double x = Math.Clamp(marker.Center.X, BattleRenderLayout.BattlefieldCenter.X - half, BattleRenderLayout.BattlefieldCenter.X + half);
        double y = Math.Min(marker.Center.Y + 10, 596 - height * scale);
        using var placement = context.PushTransform(Matrix.CreateScale(scale, scale) * Matrix.CreateTranslation(x, y));
        using (context.PushTransform(Matrix.CreateTranslation(0, title.Bounds.Height / 2)))
        {
            DrawText(context, hint.Accent, title.Shape);
        }

        if (detail.Shape is not null)
        {
            using var offset = context.PushTransform(Matrix.CreateTranslation(0, title.Bounds.Height + detail.Bounds.Height / 2 - 2));
            DrawText(context, Ivory, detail.Shape);
        }
    }

    private static void DrawText(DrawingContext context, IBrush color, Geometry shape)
    {
        using (context.PushTransform(Matrix.CreateTranslation(0, 1.1)))
        {
            context.DrawGeometry(Shadow, SoftShadow, shape);
        }
        using (context.PushTransform(Matrix.CreateTranslation(0, 0.45)))
        {
            context.DrawGeometry(Shadow, NearShadow, shape);
        }

        context.DrawGeometry(color, null, shape);
    }

    private void DrawFeedback(DrawingContext context, BattleRenderState.HitTarget target,
        IReadOnlyList<BattleAnimationState.FeedbackEntry> entries, TimeSpan time)
    {
        int lane = 0;
        foreach (BattleAnimationState.FeedbackEntry entry in entries)
        {
            double progress = (time - entry.At) / entry.Duration;
            if (progress is < 0 or >= 1)
            {
                continue;
            }

            Feedback feedback = entry.Feedback;
            bool critical = feedback.IsCritical;
            bool numeric = feedback.FloatingAmount is not null;
            if (!numeric && feedback.Type is not (FeedbackType.Miss or FeedbackType.Ward))
            {
                continue;
            }

            IBrush color = critical ? Critical : feedback.FloatingAmount switch
            {
                > 0 => BattleHitHint.Green,
                < 0 => Damage,
                _ => Ivory
            };
            string text = feedback.FloatingAmount?.ToString("+0;−0;0", CultureInfo.InvariantCulture) ?? feedback.Text;
            var label = Label(text, critical ? 36 : numeric ? 26 : 17);
            double rise = 37 * (1 - Math.Pow(1 - progress, 2));
            double pop = 1 + 0.24 * Math.Sin(Math.Min(1, progress * 4) * Math.PI);
            double x = target.MarkerBounds.Center.X;
            double y = Math.Max(111, target.BodyBounds.Top - 3 - rise - lane * 29);
            using var fade = context.PushOpacity(Math.Min(1, (1 - progress) / 0.32));
            using var placement = context.PushTransform(Matrix.CreateScale(pop, pop) * Matrix.CreateTranslation(x, y));
            DrawText(context, color, label.Shape);
            if (critical)
            {
                var caption = Label(Tr("Critical hit"), 12);
                using var offset = context.PushTransform(Matrix.CreateTranslation(0, -21));
                DrawText(context, Critical, caption.Shape);
            }

            lane++;
        }
    }

    private (Geometry Shape, Size Bounds) Label(string text, double size)
    {
        if (!labels.TryGetValue((text, size), out var label))
        {
            FormattedText layout = new(text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, Face, size, Ivory)
            {
                TextAlignment = TextAlignment.Center
            };
            double width = Math.Ceiling(layout.Width) + 1;
            layout.MaxTextWidth = width;
            Geometry shape = layout.BuildGeometry(new Point(-width / 2, -layout.Height / 2))!;
            label = (shape, new Size(layout.Width, layout.Height));
            labels.Add((text, size), label);
        }

        return label;
    }
}
