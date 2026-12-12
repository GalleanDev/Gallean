using System.Collections.Immutable;

namespace Gallean.Engine.Tests;

public sealed class GameTextMarkupDecoderTests
{
    [Test]
    public void PlainTextTest()
    {
        ImmutableArray<GameTextRun> actual = GameTextMarkupDecoder.Decode("Squire");

        Assert.That(actual, Is.EqualTo([
            new GameTextRun("Squire", GameTextFont.Normal, new GameTextColor(0, 0, 0))
        ]));
    }

    [Test]
    public void EmptyTextTest()
    {
        ImmutableArray<GameTextRun> actual = GameTextMarkupDecoder.Decode(string.Empty);

        Assert.That(actual, Is.Empty);
    }

    [Test]
    public void FontTest()
    {
        ImmutableArray<GameTextRun> actual = GameTextMarkupDecoder.Decode(@"Adepts become Sorcerers.\n\fMedBold;(Neutral upgrade)\fnormal; Costs gold.");

        Assert.That(actual, Is.EqualTo([
            new GameTextRun("Adepts become Sorcerers.\n", GameTextFont.Normal, new GameTextColor(0, 0, 0)),
            new GameTextRun("(Neutral upgrade)", GameTextFont.MediumBold, new GameTextColor(0, 0, 0)),
            new GameTextRun(" Costs gold.", GameTextFont.Normal, new GameTextColor(0, 0, 0))
        ]));
    }

    [Test]
    public void FontNamesTest()
    {
        ImmutableArray<GameTextRun> actual = GameTextMarkupDecoder.Decode(@"\fsmall;a\fnormal;b\fmedium;c\flarge;d\fvlarge;e\fmedbold;f\fmenu;g");

        Assert.That(actual, Is.EqualTo([
            new GameTextRun("a", GameTextFont.Small, new GameTextColor(0, 0, 0)),
            new GameTextRun("b", GameTextFont.Normal, new GameTextColor(0, 0, 0)),
            new GameTextRun("c", GameTextFont.Medium, new GameTextColor(0, 0, 0)),
            new GameTextRun("d", GameTextFont.Large, new GameTextColor(0, 0, 0)),
            new GameTextRun("e", GameTextFont.VeryLarge, new GameTextColor(0, 0, 0)),
            new GameTextRun("f", GameTextFont.MediumBold, new GameTextColor(0, 0, 0)),
            new GameTextRun("g", GameTextFont.Menu, new GameTextColor(0, 0, 0))
        ]));
    }

    [Test]
    public void UnknownFontTest()
    {
        ImmutableArray<GameTextRun> actual = GameTextMarkupDecoder.Decode(@"\fMedBold;Wards:\fN; none");

        Assert.That(actual, Is.EqualTo([
            new GameTextRun("Wards:", GameTextFont.MediumBold, new GameTextColor(0, 0, 0)),
            new GameTextRun(" none", GameTextFont.Normal, new GameTextColor(0, 0, 0))
        ]));
    }

    [Test]
    public void ColorTest()
    {
        ImmutableArray<GameTextRun> actual = GameTextMarkupDecoder.Decode(@"Builds archers. \c128;000;000;Blocks the mage branch\c000;000;000;.");

        Assert.That(actual, Is.EqualTo([
            new GameTextRun("Builds archers. ", GameTextFont.Normal, new GameTextColor(0, 0, 0)),
            new GameTextRun("Blocks the mage branch", GameTextFont.Normal, new GameTextColor(128, 0, 0)),
            new GameTextRun(".", GameTextFont.Normal, new GameTextColor(0, 0, 0))
        ]));
    }

    [Test]
    public void ColorWidthTest()
    {
        ImmutableArray<GameTextRun> actual = GameTextMarkupDecoder.Decode(@"Ruby ring\fNormal; \c000; 128; 00 [Fine]\fSmall; \c000;        .");

        Assert.That(actual, Is.EqualTo([
            new GameTextRun("Ruby ring ", GameTextFont.Normal, new GameTextColor(0, 0, 0)),
            new GameTextRun(" [Fine]", GameTextFont.Normal, new GameTextColor(0, 128, 0)),
            new GameTextRun(" ", GameTextFont.Small, new GameTextColor(0, 128, 0)),
            new GameTextRun(".", GameTextFont.Small, new GameTextColor(0, 0, 0))
        ]));
    }

    [Test]
    public void ColorOverFontTest()
    {
        ImmutableArray<GameTextRun> actual = GameTextMarkupDecoder.Decode(@"\c100; 090; 90 Transfusion \c000 \fSmall; Damage +15%");

        Assert.That(actual, Is.EqualTo([
            new GameTextRun(" Transfusion ", GameTextFont.Normal, new GameTextColor(100, 90, 0)),
            new GameTextRun(" Damage +15%", GameTextFont.Normal, new GameTextColor(0, 0, 0))
        ]));
    }

    [Test]
    public void LayoutCodesTest()
    {
        ImmutableArray<GameTextRun> actual = GameTextMarkupDecoder.Decode(@"\hC;\vT;\fLarge;Failure!\n\s60;Source:\tWeapon\p110;\mL0;Wards:\o000;000;000;\b255;255;255; none");

        Assert.That(actual, Is.EqualTo([
            new GameTextRun("Failure!\nSource:\tWeapon\nWards: none", GameTextFont.Large, new GameTextColor(0, 0, 0))
        ]));
    }

    [Test]
    public void MarginAtLineStartTest()
    {
        ImmutableArray<GameTextRun> actual = GameTextMarkupDecoder.Decode(@"\mL0;Armor:\n\mL3;none");

        Assert.That(actual, Is.EqualTo([
            new GameTextRun("Armor:\nnone", GameTextFont.Normal, new GameTextColor(0, 0, 0))
        ]));
    }

    [Test]
    public void LiteralTest()
    {
        ImmutableArray<GameTextRun> actual = GameTextMarkupDecoder.Decode(@"\fMedBold;Path:\-; C:\fonts; and \n");

        Assert.That(actual, Is.EqualTo([
            new GameTextRun(@"Path: C:\fonts; and \n", GameTextFont.MediumBold, new GameTextColor(0, 0, 0))
        ]));
    }

    [Test]
    public void IncompleteCodeTest()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(GameTextMarkupDecoder.Decode(@"Tower\"), Is.EqualTo([
                new GameTextRun(@"Tower\", GameTextFont.Normal, new GameTextColor(0, 0, 0))
            ]));
            Assert.That(GameTextMarkupDecoder.Decode(@"Tower\fNormal"), Is.EqualTo([
                new GameTextRun(@"Tower\fNormal", GameTextFont.Normal, new GameTextColor(0, 0, 0))
            ]));
            Assert.That(GameTextMarkupDecoder.Decode(@"Tower\c000;000;"), Is.EqualTo([
                new GameTextRun(@"Tower\c000;000;", GameTextFont.Normal, new GameTextColor(0, 0, 0))
            ]));
            Assert.That(GameTextMarkupDecoder.Decode(@"Tower\-"), Is.EqualTo([
                new GameTextRun(@"Tower\-", GameTextFont.Normal, new GameTextColor(0, 0, 0))
            ]));
            Assert.That(GameTextMarkupDecoder.Decode(@"Scripts\zlib;"), Is.EqualTo([
                new GameTextRun(@"Scripts\zlib;", GameTextFont.Normal, new GameTextColor(0, 0, 0))
            ]));
        }
    }
}
