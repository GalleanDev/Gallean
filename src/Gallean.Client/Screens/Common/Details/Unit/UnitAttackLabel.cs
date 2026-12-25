using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;

namespace Gallean.Client;

internal sealed partial class UnitAttackLabel : Decorator
{
    private readonly TextBlock label = new() { TextWrapping = TextWrapping.Wrap };

    public UnitAttackLabel()
    {
        Child = label;
    }

    [GeneratedStyledProperty]
    public partial UnitAttackViewModel? Attack { get; set; }

    [GeneratedStyledProperty]
    public partial IBrush? SourceBrush { get; set; }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);

        if (e.Property == AttackProperty || e.Property == SourceBrushProperty)
        {
            UpdateInlines();
        }
    }

    private void UpdateInlines()
    {
        if (Attack is not null)
        {
            label.Inlines = CreateInlines(Attack, SourceBrush);
        }
        else
        {
            label.Inlines = null;
        }
    }

    private static InlineCollection CreateInlines(UnitAttackViewModel attack, IBrush? sourceBrush)
    {
        InlineCollection inlines =
        [
            new Run(attack.Text),
            new Run(" "),
            new Run("(") { Classes = { "detail" } },
            new InlineUIContainer(new IconVisual { Moniker = attack.Source.Icon, IconKey = attack.Source.IconKey, Foreground = sourceBrush }),
            new Run(attack.Source.Text) { Classes = { "detail" }, Foreground = sourceBrush }
        ];

        if (attack.Drain is not null)
        {
            inlines.Add(new Run(", ") { Classes = { "detail" } });
            inlines.Add(CreateValue(attack.Drain));
        }

        if (attack.CriticalHit is not null)
        {
            inlines.Add(new Run(", ") { Classes = { "detail" } });
            inlines.Add(CreateValue(attack.CriticalHit));
        }

        inlines.Add(new Run(" )") { Classes = { "detail" } });

        return inlines;
    }

    private static Run CreateValue(StatValueViewModel value)
    {
        Run run = new(value.Text.Text) { Classes = { "detail" } };

        if (value.Change > 0)
        {
            run.Classes.Add("increase");
        }
        else if (value.Change < 0)
        {
            run.Classes.Add("decrease");
        }

        return run;
    }
}
