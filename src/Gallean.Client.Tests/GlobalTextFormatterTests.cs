using Gallean.Engine;

namespace Gallean.Client.Tests;

public sealed class GlobalTextFormatterTests
{
    [Test]
    public void PlainTextTest()
    {
        GlobalText text = new(
            new GlobalTextId("text"),
            [new GameTextRun("Squire", GameTextFont.Normal, new GameTextColor(0, 0, 0))],
            IsVerified: true,
            Context: null);

        Assert.That(GlobalTextFormatter.Format(text), Is.EqualTo(new TextSpans([new TextSpan("Squire", TextStyle.None)])));
    }

    [Test]
    public void EmptyTextTest()
    {
        GlobalText text = new(new GlobalTextId("text"), [], IsVerified: true, Context: null);

        Assert.That(GlobalTextFormatter.Format(text), Is.EqualTo(new TextSpans([])));
    }

    [Test]
    public void FontTest()
    {
        GlobalText text = new(
            new GlobalTextId("text"),
            [
                new GameTextRun("small", GameTextFont.Small, new GameTextColor(0, 0, 0)),
                new GameTextRun("normal", GameTextFont.Normal, new GameTextColor(0, 0, 0)),
                new GameTextRun("medium", GameTextFont.Medium, new GameTextColor(0, 0, 0)),
                new GameTextRun("large", GameTextFont.Large, new GameTextColor(0, 0, 0)),
                new GameTextRun("very large", GameTextFont.VeryLarge, new GameTextColor(0, 0, 0)),
                new GameTextRun("medium bold", GameTextFont.MediumBold, new GameTextColor(0, 0, 0)),
                new GameTextRun("menu", GameTextFont.Menu, new GameTextColor(0, 0, 0))
            ],
            IsVerified: true,
            Context: null);

        Assert.That(GlobalTextFormatter.Format(text), Is.EqualTo(new TextSpans(
        [
            new TextSpan("small", TextStyle.None),
            new TextSpan("normal", TextStyle.None),
            new TextSpan("medium", TextStyle.None),
            new TextSpan("large", TextStyle.None),
            new TextSpan("very large", TextStyle.None),
            new TextSpan("medium bold", TextStyle.Bold),
            new TextSpan("menu", TextStyle.None)
        ])));
    }

    [Test]
    public void ColorTest()
    {
        GlobalText text = new(
            new GlobalTextId("text"),
            [
                new GameTextRun("legendary", GameTextFont.Normal, new GameTextColor(250, 0, 0)),
                new GameTextRun("epic", GameTextFont.Normal, new GameTextColor(150, 22, 0)),
                new GameTextRun("unique", GameTextFont.Normal, new GameTextColor(255, 255, 0)),
                new GameTextRun("fine", GameTextFont.Normal, new GameTextColor(0, 128, 0)),
                new GameTextRun("water", GameTextFont.Normal, new GameTextColor(0, 128, 128)),
                new GameTextRun("air", GameTextFont.Normal, new GameTextColor(0, 0, 255)),
                new GameTextRun("mind", GameTextFont.Normal, new GameTextColor(128, 0, 128)),
                new GameTextRun("blood", GameTextFont.Normal, new GameTextColor(200, 0, 60))
            ],
            IsVerified: true,
            Context: null);

        Assert.That(GlobalTextFormatter.Format(text), Is.EqualTo(new TextSpans(
        [
            new TextSpan("legendary", TextStyle.Red),
            new TextSpan("epic", TextStyle.Orange),
            new TextSpan("unique", TextStyle.Yellow),
            new TextSpan("fine", TextStyle.Green),
            new TextSpan("water", TextStyle.Teal),
            new TextSpan("air", TextStyle.Blue),
            new TextSpan("mind", TextStyle.Purple),
            new TextSpan("blood", TextStyle.Red)
        ])));
    }

    [Test]
    public void NeutralColorTest()
    {
        GlobalText text = new(
            new GlobalTextId("text"),
            [
                new GameTextRun("black", GameTextFont.Normal, new GameTextColor(0, 0, 0)),
                new GameTextRun("grey", GameTextFont.Normal, new GameTextColor(200, 200, 200)),
                new GameTextRun("white", GameTextFont.Normal, new GameTextColor(255, 255, 255)),
                new GameTextRun("ink", GameTextFont.Normal, new GameTextColor(40, 30, 30))
            ],
            IsVerified: true,
            Context: null);

        Assert.That(GlobalTextFormatter.Format(text), Is.EqualTo(new TextSpans(
        [
            new TextSpan("black", TextStyle.None),
            new TextSpan("grey", TextStyle.None),
            new TextSpan("white", TextStyle.None),
            new TextSpan("ink", TextStyle.None)
        ])));
    }

    [Test]
    public void ColorOverFontTest()
    {
        GlobalText text = new(
            new GlobalTextId("text"),
            [new GameTextRun("Might", GameTextFont.MediumBold, new GameTextColor(0, 128, 0))],
            IsVerified: true,
            Context: null);

        Assert.That(GlobalTextFormatter.Format(text), Is.EqualTo(new TextSpans([new TextSpan("Might", TextStyle.Bold | TextStyle.Green)])));
    }
}
