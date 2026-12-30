using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Immutable;

namespace Gallean.Client;

internal sealed partial class GamepadHint : Control
{
    private const double ChordSpacing = 3.0;
    private const double DisabledOpacity = 0.35;

    private static readonly IImmutableBrush ActiveChordHaloBrush = new ImmutableSolidColorBrush(Color.FromArgb(115, 240, 200, 100));

    static GamepadHint()
    {
        AffectsMeasure<GamepadHint>(
            ButtonProperty,
            ChordProperty,
            IconSizeProperty,
            LeadingSpacingProperty,
            GamepadScope.IsGamepadInputProperty);
        AffectsRender<GamepadHint>(
            ButtonProperty,
            ChordProperty,
            IconSizeProperty,
            LeadingSpacingProperty,
            IsEnabledProperty,
            GamepadScope.IsGamepadInputProperty,
            GamepadScope.GlyphStyleProperty,
            SettingsScope.SettingsProperty,
            GamepadScope.IsLeftTriggerHeldProperty,
            GamepadScope.IsRightTriggerHeldProperty);
    }

    public GamepadHint()
    {
        IsHitTestVisible = false;
        VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center;
    }

    [GeneratedStyledProperty(DefaultValue = GamepadButton.None)]
    public partial GamepadButton Button { get; set; }

    [GeneratedStyledProperty(DefaultValue = GamepadButton.None)]
    public partial GamepadButton Chord { get; set; }

    [GeneratedStyledProperty(DefaultValue = 20.0)]
    public partial double IconSize { get; set; }

    [GeneratedStyledProperty(DefaultValue = 8.0)]
    public partial double LeadingSpacing { get; set; }

    private GamepadGlyphStyle GlyphStyleFor(GamepadButton button, GamepadGlyphStyle style)
    {
        if (!SettingsScope.GetSettings(this).NintendoGamepadLayout)
        {
            return style;
        }

        return button is GamepadButton.LeftShoulder or GamepadButton.RightShoulder
            or GamepadButton.LeftTrigger or GamepadButton.RightTrigger
            ? GamepadGlyphStyle.PlayStation
            : style;
    }

    internal static IconMoniker ResolveMoniker(GamepadButton button, GamepadGlyphStyle style)
    {
        return (button, style) switch
        {
            (GamepadButton.A, GamepadGlyphStyle.PlayStation) => IconMoniker.GamepadCross,
            (GamepadButton.B, GamepadGlyphStyle.PlayStation) => IconMoniker.GamepadCircle,
            (GamepadButton.X, GamepadGlyphStyle.PlayStation) => IconMoniker.GamepadSquare,
            (GamepadButton.Y, GamepadGlyphStyle.PlayStation) => IconMoniker.GamepadTriangle,
            (GamepadButton.A, _) => IconMoniker.GamepadA,
            (GamepadButton.B, _) => IconMoniker.GamepadB,
            (GamepadButton.X, _) => IconMoniker.GamepadX,
            (GamepadButton.Y, _) => IconMoniker.GamepadY,
            (GamepadButton.LeftShoulder, GamepadGlyphStyle.PlayStation) => IconMoniker.GamepadL1,
            (GamepadButton.RightShoulder, GamepadGlyphStyle.PlayStation) => IconMoniker.GamepadR1,
            (GamepadButton.LeftShoulder, _) => IconMoniker.GamepadLB,
            (GamepadButton.RightShoulder, _) => IconMoniker.GamepadRB,
            (GamepadButton.LeftTrigger, GamepadGlyphStyle.PlayStation) => IconMoniker.GamepadL2,
            (GamepadButton.RightTrigger, GamepadGlyphStyle.PlayStation) => IconMoniker.GamepadR2,
            (GamepadButton.LeftTrigger, _) => IconMoniker.GamepadLT,
            (GamepadButton.RightTrigger, _) => IconMoniker.GamepadRT,
            (GamepadButton.Select, _) => IconMoniker.GamepadSelect,
            (GamepadButton.Start, _) => IconMoniker.GamepadStart,
            (GamepadButton.DpadLeft, _) => IconMoniker.GamepadDpadLeft,
            (GamepadButton.DpadRight, _) => IconMoniker.GamepadDpadRight,
            _ => IconMoniker.Unknown
        };
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        if (!GamepadScope.GetIsGamepadInput(this) || Button == GamepadButton.None)
        {
            return default;
        }

        double size = IconSize;
        double width = LeadingSpacing + (Chord != GamepadButton.None ? size * 2.0 + ChordSpacing : size);

        return new Size(width, size);
    }

    public override void Render(DrawingContext context)
    {
        if (!GamepadScope.GetIsGamepadInput(this) || Button == GamepadButton.None)
        {
            return;
        }

        GamepadGlyphStyle style = GamepadScope.GetGlyphStyle(this);
        double size = Math.Min(IconSize, Bounds.Height > 0 ? Bounds.Height : IconSize);
        double offsetY = (Bounds.Height - size) / 2.0;
        bool chordHeld = (Chord == GamepadButton.LeftTrigger && GamepadScope.GetIsLeftTriggerHeld(this)) ||
                         (Chord == GamepadButton.RightTrigger && GamepadScope.GetIsRightTriggerHeld(this));

        using (IsEffectivelyEnabled ? default : context.PushOpacity(DisabledOpacity))
        {
            double x = LeadingSpacing;

            if (Chord != GamepadButton.None)
            {
                if (chordHeld && IsEffectivelyEnabled)
                {
                    DrawHalo(context, x, offsetY, size);
                }

                DrawIcon(context, ResolveMoniker(Chord, GlyphStyleFor(Chord, style)), x, offsetY, size);
                x += size + ChordSpacing;
            }

            if (chordHeld && IsEffectivelyEnabled)
            {
                DrawHalo(context, x, offsetY, size);
            }

            // The snapshot swap already makes the logical button match the printed label.
            // Mapping the glyph again shows the opposite letter.
            DrawIcon(context, ResolveMoniker(Button, GlyphStyleFor(Button, style)), x, offsetY, size);
        }
    }

    private static void DrawHalo(DrawingContext context, double x, double y, double size)
    {
        double radius = size / 2.0 + 1.5;
        Point center = new(x + size / 2.0, y + size / 2.0);
        context.DrawEllipse(ActiveChordHaloBrush, null, center, radius, radius);
    }

    private static void DrawIcon(DrawingContext context, IconMoniker moniker, double x, double y, double size)
    {
        IconGeometry icon = Icons.Get(moniker);
        double scale = size / icon.ViewBox;

        if (scale <= 0)
        {
            return;
        }

        using (context.PushTransform(Matrix.CreateScale(scale, scale) * Matrix.CreateTranslation(x, y)))
        {
            foreach (IconLayer layer in icon.Layers)
            {
                if (layer.Brush is not null)
                {
                    context.DrawGeometry(layer.Brush, null, layer.Geometry);
                }
            }
        }
    }
}
