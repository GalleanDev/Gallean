using System.Collections.Immutable;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.LogicalTree;

namespace Gallean.Client;

internal sealed partial class ScenarioText : AvaloniaObject
{
    static ScenarioText()
    {
        SpansProperty.Changed.AddClassHandler<TextBlock>(OnSpansChanged);
    }

    [GeneratedAttachedProperty]
    public static partial ImmutableArray<ScenarioTextSpan> GetSpans(TextBlock element);

    private static void OnSpansChanged(TextBlock textBlock, AvaloniaPropertyChangedEventArgs e)
    {
        textBlock.AttachedToLogicalTree -= OnAttachedToLogicalTree;

        if (!GetSpans(textBlock).IsDefault)
        {
            textBlock.AttachedToLogicalTree += OnAttachedToLogicalTree;
        }

        UpdateInlines(textBlock);
    }

    private static void OnAttachedToLogicalTree(object? sender, LogicalTreeAttachmentEventArgs e)
    {
        if (sender is TextBlock textBlock)
        {
            UpdateInlines(textBlock);
        }
    }

    private static void UpdateInlines(TextBlock textBlock)
    {
        ImmutableArray<ScenarioTextSpan> spans = GetSpans(textBlock);

        if (!spans.IsDefault)
        {
            textBlock.Inlines = CreateInlines(spans);
        }
        else
        {
            textBlock.Inlines = null;
        }
    }

    private static InlineCollection CreateInlines(ImmutableArray<ScenarioTextSpan> spans)
    {
        InlineCollection inlines = [];

        foreach (ScenarioTextSpan span in spans)
        {
            Run run = new(span.Text);
            run.Classes.Add(GetClassName(span.Type));

            inlines.Add(run);
        }

        return inlines;
    }

    private static string GetClassName(ScenarioTextSpanType type)
    {
        return type switch
        {
            ScenarioTextSpanType.Text => "text",
            ScenarioTextSpanType.Character => "character",
            ScenarioTextSpanType.Place => "place",
            ScenarioTextSpanType.Faction => "faction",
            ScenarioTextSpanType.Item => "item"
        };
    }
}
