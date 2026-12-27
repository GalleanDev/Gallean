using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Interactivity;
using Avalonia.Media;

namespace Gallean.Client;

[PseudoClasses(IncreasePseudoClass, DecreasePseudoClass)]
internal sealed partial class AnimatedFill : Control
{
    private const string IncreasePseudoClass = ":increase";
    private const string DecreasePseudoClass = ":decrease";

    public static readonly StyledProperty<AnimationRange> AnimationProperty =
        AvaloniaProperty.Register<AnimatedFill, AnimationRange>(nameof(Animation), AnimationRange.None);

    private readonly AnimationPropertyPlayer currentPlayer = new();
    private readonly AnimationPropertyPlayer maximumPlayer = new();

    static AnimatedFill()
    {
        AffectsRender<AnimatedFill>(
            CurrentProperty,
            MaximumProperty,
            PreviewProperty,
            PreviewOpacityProperty,
            FillProperty,
            PreviewFillProperty);
    }

    public AnimatedFill()
    {
        IsHitTestVisible = false;
    }

    [GeneratedStyledProperty]
    public partial double Current { get; set; }

    [GeneratedStyledProperty]
    public partial double Maximum { get; set; }

    [GeneratedStyledProperty]
    public partial double? Preview { get; set; }

    [GeneratedStyledProperty(DefaultValue = 1.0)]
    public partial double PreviewOpacity { get; set; }

    [GeneratedStyledProperty]
    public partial IBrush? Fill { get; set; }

    [GeneratedStyledProperty]
    public partial IBrush? PreviewFill { get; set; }

    public AnimationRange Animation
    {
        get => GetValue(AnimationProperty);
        set => SetValue(AnimationProperty, value);
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);

        double currentTop = Bounds.Height * GetRatio(Current);
        double previewTop = Bounds.Height * GetRatio(Preview ?? Current);
        double top = Math.Min(currentTop, previewTop);
        double fillTop = Math.Max(currentTop, previewTop);
        IBrush? fill = Fill;
        IBrush? previewFill = PreviewFill;

        if (fill is not null && fillTop < Bounds.Height)
        {
            context.FillRectangle(fill, new Rect(0, fillTop, Bounds.Width, Bounds.Height - fillTop));
        }

        if (previewFill is not null && top < fillTop)
        {
            using (context.PushOpacity(PreviewOpacity))
            {
                context.FillRectangle(previewFill, new Rect(0, top, Bounds.Width, fillTop - top));
            }
        }
    }

    private double GetRatio(double value)
    {
        if (Maximum > 0)
        {
            return Math.Clamp(value / Maximum, 0, 1);
        }
        else
        {
            return 1;
        }
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);

        if (e.Property == CurrentProperty || e.Property == PreviewProperty)
        {
            PseudoClasses.Set(IncreasePseudoClass, Preview > Current);
            PseudoClasses.Set(DecreasePseudoClass, Preview < Current);
        }

        if (e.Property == AnimationProperty && IsLoaded)
        {
            StartAnimation();
        }
    }

    protected override void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);

        StartAnimation();
    }

    protected override void OnUnloaded(RoutedEventArgs e)
    {
        base.OnUnloaded(e);

        currentPlayer.Stop();
        maximumPlayer.Stop();
    }

    private void StartAnimation()
    {
        currentPlayer.Start(this, CurrentProperty, Animation.Current);
        maximumPlayer.Start(this, MaximumProperty, Animation.Maximum);
    }
}
