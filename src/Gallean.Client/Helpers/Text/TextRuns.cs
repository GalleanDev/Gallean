using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.LogicalTree;

namespace Gallean.Client;

internal sealed partial class TextRuns : AvaloniaObject
{
    static TextRuns()
    {
        SpansProperty.Changed.AddClassHandler<TextBlock>(OnSpansChanged);
    }

    [GeneratedAttachedProperty]
    public static partial TextSpans? GetSpans(TextBlock element);

    private static void OnSpansChanged(TextBlock textBlock, AvaloniaPropertyChangedEventArgs e)
    {
        textBlock.AttachedToLogicalTree -= OnAttachedToLogicalTree;

        if (GetSpans(textBlock) is not null)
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
        TextSpans? text = GetSpans(textBlock);

        if (text is not null)
        {
            textBlock.Inlines = CreateInlines(text);
        }
        else
        {
            textBlock.Inlines = null;
        }
    }

    private static InlineCollection CreateInlines(TextSpans text)
    {
        InlineCollection inlines = [];

        foreach (TextSpan span in text.Spans)
        {
            Run run = new(span.Text);

            if (span.Style.HasFlag(TextStyle.Highlight))
            {
                run.Classes.Add("highlight");
            }

            if (span.Style.HasFlag(TextStyle.Bold))
            {
                run.Classes.Add("bold");
            }

            if (span.Style.HasFlag(TextStyle.Italic))
            {
                run.Classes.Add("italic");
            }

            if (span.Style.HasFlag(TextStyle.Red))
            {
                run.Classes.Add("red");
            }

            if (span.Style.HasFlag(TextStyle.Orange))
            {
                run.Classes.Add("orange");
            }

            if (span.Style.HasFlag(TextStyle.Yellow))
            {
                run.Classes.Add("yellow");
            }

            if (span.Style.HasFlag(TextStyle.Green))
            {
                run.Classes.Add("green");
            }

            if (span.Style.HasFlag(TextStyle.Teal))
            {
                run.Classes.Add("teal");
            }

            if (span.Style.HasFlag(TextStyle.Blue))
            {
                run.Classes.Add("blue");
            }

            if (span.Style.HasFlag(TextStyle.Purple))
            {
                run.Classes.Add("purple");
            }

            inlines.Add(run);
        }

        return inlines;
    }
}
