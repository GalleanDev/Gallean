namespace Gallean.Client.Texts.Tests;

public sealed class TextSpansTests
{
    [Test]
    public void SplitTest()
    {
        TextSpans text = new([new TextSpan("Armor\n+10", TextStyle.Bold), new TextSpan(" always\n\nDamage", TextStyle.None)]);

        Assert.That(text.Split("\n"), Is.EqualTo([
            new TextSpans([new TextSpan("Armor", TextStyle.Bold)]),
            new TextSpans([new TextSpan("+10", TextStyle.Bold), new TextSpan(" always", TextStyle.None)]),
            TextSpans.Empty,
            new TextSpans([new TextSpan("Damage", TextStyle.None)])
        ]));
    }

    [Test]
    public void SplitWithoutSeparatorTest()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(TextSpans.FromText("Armor").Split("\n"), Is.EqualTo([TextSpans.FromText("Armor")]));
            Assert.That(TextSpans.Empty.Split("\n"), Is.EqualTo([TextSpans.Empty]));
        }
    }
}
