using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using System.Windows.Input;

namespace Gallean.Client;

internal sealed record RadialOption(
    IconMoniker Icon,
    string Label,
    ICommand? Command,
    object? Parameter = null,
    AssetSpriteKey? Sprite = null,
    string? Description = null,
    OfferPriceViewModel? Price = null,
    string? Note = null,
    string? Badge = null);

internal sealed class RadialMenu : Panel
{
    private const double OuterRadius = 150;
    private const double InnerRadius = 82;
    private const double GlyphSize = 48;
    private const double WheelSize = OuterRadius * 2;
    private const double CaptionGap = 10;
    private const double CaptionMaxWidth = 420;
    private const double FirstAngle = -Math.PI / 2;

    private static readonly IBrush RestingFill = new ImmutableSolidColorBrush(Color.Parse("#F21F1A17"));
    private static readonly IBrush SelectedFill = new ImmutableSolidColorBrush(Color.Parse("#895D2E"));
    private static readonly ImmutableSolidColorBrush Rim = new ImmutableSolidColorBrush(Color.Parse("#BA9B69"));
    private static readonly IBrush IconColor = new ImmutableSolidColorBrush(Color.Parse("#FFF0D0"));

    private readonly TextBlock title = new()
    {
        Foreground = IconColor,
        FontSize = 18,
        TextAlignment = TextAlignment.Center,
        TextWrapping = TextWrapping.Wrap,
        MaxWidth = CaptionMaxWidth
    };
    private readonly TextBlock description = new()
    {
        Foreground = IconColor,
        FontSize = 15,
        TextAlignment = TextAlignment.Center,
        TextWrapping = TextWrapping.Wrap,
        MaxWidth = CaptionMaxWidth
    };
    private readonly OfferPriceView price = new()
    {
        HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center,
        FontSize = 16
    };
    private readonly TextBlock note = new()
    {
        Foreground = new ImmutableSolidColorBrush(Color.FromRgb(232, 112, 92)),
        FontSize = 15,
        TextAlignment = TextAlignment.Center,
        TextWrapping = TextWrapping.Wrap,
        MaxWidth = CaptionMaxWidth
    };
    private readonly Border titlePlate;
    private readonly Border detail;
    private static readonly ImmutablePen BorderPen = new(Rim, 1.5);
    private IReadOnlyList<RadialOption> options = [];
    private StreamGeometry[] sectors = [];
    private AssetSpriteKey? portraitKey;
    private readonly Canvas wheel = new()
    {
        Width = WheelSize,
        Height = WheelSize,
        Background = Brushes.Transparent,
        HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center
    };
    private readonly WheelSurface surface;
    private int selectedIndex;

    public RadialMenu()
    {
        ClipToBounds = false;
        wheel.AddHandler(PointerPressedEvent, OnWheelPressed, RoutingStrategies.Bubble);
        titlePlate = new Border
        {
            Background = RestingFill,
            BorderBrush = Rim,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(4),
            Padding = new Thickness(12, 5),
            HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center,
            Child = title
        };
        Children.Add(titlePlate);

        surface = new WheelSurface(this) { Width = wheel.Width, Height = wheel.Height };
        wheel.Children.Add(surface);

        Children.Add(wheel);
        detail = new Border
        {
            Background = RestingFill,
            BorderBrush = Rim,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(4),
            Padding = new Thickness(12, 8),
            HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center,
            IsVisible = false,
            Child = new StackPanel
            {
                Spacing = 6,
                HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center,
                Children = { description, price, note }
            }
        };
        Children.Add(detail);
    }

    private void DrawWheel(DrawingContext context)
    {
        for (int i = 0; i < sectors.Length; i++)
        {
            context.DrawGeometry(i == selectedIndex ? SelectedFill : RestingFill, BorderPen, sectors[i]);
        }

        if (portraitKey is not null)
        {
            context.DrawEllipse(RestingFill, BorderPen, new Point(OuterRadius, OuterRadius), InnerRadius, InnerRadius);
        }
    }

    internal int OptionCount => options.Count;

    public void Open(IReadOnlyList<RadialOption> menuOptions, AssetSpriteKey? portrait = null, string? name = null)
    {
        options = menuOptions;
        portraitKey = portrait;

        if (options.Count == 0)
        {
            sectors = [];
            wheel.Children.Clear();
            wheel.Children.Add(surface);
            detail.IsVisible = false;
            IsVisible = false;
            return;
        }

        double sectorAngle = Math.Tau / options.Count;
        sectors = new StreamGeometry[options.Count];
        wheel.Children.Clear();
        wheel.Children.Add(surface);

        for (int i = 0; i < options.Count; i++)
        {
            RadialOption option = options[i];
            double angle = FirstAngle + i * sectorAngle;
            sectors[i] = CreateSector(angle, sectorAngle, InnerRadius);
            bool enabled = option.Command?.CanExecute(option.Parameter) == true;
            Control glyph = option.Sprite is { } sprite
                ? new EllipseClipDecorator
                {
                    Width = GlyphSize,
                    Height = GlyphSize,
                    Opacity = enabled ? 1 : 0.45,
                    Child = new SpriteVisual
                    {
                        SpriteKey = sprite,
                        Stretch = Stretch.UniformToFill,
                        Width = GlyphSize,
                        Height = GlyphSize
                    }
                }
                : new IconVisual
                {
                    Moniker = option.Icon,
                    Width = GlyphSize,
                    Height = GlyphSize,
                    Foreground = IconColor,
                    Opacity = enabled ? 1 : 0.45
                };
            Point point = OnCircle((InnerRadius + OuterRadius) / 2, angle);
            Canvas.SetLeft(glyph, point.X - glyph.Width / 2);
            Canvas.SetTop(glyph, point.Y - glyph.Height / 2);
            wheel.Children.Add(glyph);
            if (option.Badge is { } badge)
            {
                Border badgePlate = new()
                {
                    Background = RestingFill,
                    CornerRadius = new CornerRadius(4),
                    Padding = new Thickness(4, 1),
                    IsHitTestVisible = false,
                    Child = new TextBlock { Text = badge, Foreground = IconColor, FontSize = 14 }
                };
                Canvas.SetLeft(badgePlate, point.X + GlyphSize / 2 - 12);
                Canvas.SetTop(badgePlate, point.Y + GlyphSize / 2 - 12);
                wheel.Children.Add(badgePlate);
            }
        }

        if (portraitKey is not null)
        {
            double diameter = InnerRadius * 2;
            EllipseClipDecorator plate = new()
            {
                Width = diameter,
                Height = diameter,
                Child = new Panel
                {
                    Children =
                    {
                        new SpriteVisual
                        {
                            SpriteKey = portraitKey,
                            Stretch = Stretch.UniformToFill,
                            Width = diameter,
                            Height = diameter
                        },
                        new Border
                        {
                            Background = RestingFill,
                            CornerRadius = new CornerRadius(4),
                            Padding = new Thickness(5, 2),
                            Margin = new Thickness(0, 0, 0, 12),
                            HorizontalAlignment = HorizontalAlignment.Center,
                            VerticalAlignment = VerticalAlignment.Bottom,
                            MaxWidth = diameter - 24,
                            Child = new TextBlock
                            {
                                Text = name,
                                Foreground = IconColor,
                                TextAlignment = TextAlignment.Center,
                                TextTrimming = TextTrimming.CharacterEllipsis,
                                FontSize = 14
                            }
                        }
                    }
                }
            };
            Canvas.SetLeft(plate, OuterRadius - diameter / 2);
            Canvas.SetTop(plate, OuterRadius - diameter / 2);
            wheel.Children.Add(plate);
        }

        Select(0);
        IsVisible = true;
    }

    private void OnWheelPressed(object? sender, PointerPressedEventArgs e)
    {
        if (!IsVisible || options.Count == 0 || !e.GetCurrentPoint(wheel).Properties.IsLeftButtonPressed)
        {
            return;
        }

        Point point = e.GetPosition(wheel);
        int index = ResolveSector(new Vector(point.X - OuterRadius, point.Y - OuterRadius), options.Count);
        if (index < 0)
        {
            return;
        }

        Select(index);
        Confirm();
        e.Handled = true;
    }

    public void Confirm()
    {
        if (!IsVisible || options.Count == 0)
        {
            return;
        }

        RadialOption option = options[selectedIndex];
        if (option.Command is { } command && command.CanExecute(option.Parameter))
        {
            IsVisible = false;
            command.Execute(option.Parameter);
        }
    }

    public void UpdateSelection(GamepadSnapshot snapshot)
    {
        if (!IsVisible)
        {
            return;
        }

        Vector dpad = snapshot.ResolveDpadVector();
        int index = ResolveSector(dpad != default ? dpad : snapshot.ResolveCursorVector(), options.Count);
        if (index >= 0 && index != selectedIndex)
        {
            Select(index);
        }
    }

    internal static int ResolveSector(Vector direction, int count)
    {
        if (direction is { X: 0, Y: 0 })
        {
            return -1;
        }

        double sectorAngle = Math.Tau / count;
        double angle = Math.Atan2(direction.Y, direction.X) - FirstAngle + sectorAngle / 2;
        angle = (angle + Math.Tau) % Math.Tau;
        return (int)(angle / sectorAngle);
    }

    private void Select(int index)
    {
        selectedIndex = index;
        RadialOption option = options[index];
        title.Text = option.Label;
        description.Text = option.Description;
        description.IsVisible = !string.IsNullOrWhiteSpace(option.Description);
        price.DataContext = option.Price;
        price.IsVisible = option.Price is not null;
        note.Text = option.Note;
        note.IsVisible = !string.IsNullOrWhiteSpace(option.Note);
        detail.IsVisible = description.IsVisible || price.IsVisible || note.IsVisible;
        surface.InvalidateVisual();
        InvalidateMeasure();
        InvalidateArrange();
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        Size caption = new(CaptionMaxWidth, double.PositiveInfinity);
        titlePlate.Measure(caption);
        detail.Measure(caption);
        wheel.Measure(new Size(WheelSize, WheelSize));
        return new Size(WheelSize, WheelSize);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        wheel.Arrange(new Rect(0, 0, WheelSize, WheelSize));
        ArrangeCaption(titlePlate, -CaptionGap - titlePlate.DesiredSize.Height);
        ArrangeCaption(detail, WheelSize + CaptionGap);
        return new Size(WheelSize, WheelSize);
    }

    private static void ArrangeCaption(Control caption, double top)
    {
        caption.Arrange(new Rect((WheelSize - caption.DesiredSize.Width) / 2, top, caption.DesiredSize.Width, caption.DesiredSize.Height));
    }

    private static StreamGeometry CreateSector(double angle, double sectorAngle, double innerRadius)
    {
        double start = angle - sectorAngle / 2;
        double end = angle + sectorAngle / 2;
        StreamGeometry geometry = new();
        using StreamGeometryContext context = geometry.Open();
        context.BeginFigure(OnCircle(OuterRadius, start), true);
        context.ArcTo(OnCircle(OuterRadius, end), new Size(OuterRadius, OuterRadius), 0, false, SweepDirection.Clockwise);
        context.LineTo(OnCircle(innerRadius, end));
        context.ArcTo(OnCircle(innerRadius, start), new Size(innerRadius, innerRadius), 0, false, SweepDirection.CounterClockwise);
        context.EndFigure(true);
        return geometry;
    }

    private static Point OnCircle(double radius, double angle) =>
        new(OuterRadius + Math.Cos(angle) * radius, OuterRadius + Math.Sin(angle) * radius);

    private sealed class WheelSurface(RadialMenu menu) : Control
    {
        public override void Render(DrawingContext context) => menu.DrawWheel(context);
    }

}
