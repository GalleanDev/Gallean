using System.Text.Json;

namespace Gallean.Entities.Tests;

public sealed class DbColorTests
{
    [Test]
    public void ParseTest()
    {
        Assert.That(Db.Color.Parse("#c08cf0"), Is.EqualTo(new Db.Color(192, 140, 240)));
        Assert.That(Db.Color.Parse("#C08CF0"), Is.EqualTo(new Db.Color(192, 140, 240)));
    }

    [Test]
    public void ParseInvalidTest()
    {
        Assert.That(() => Db.Color.Parse(""), Throws.TypeOf<FormatException>().With.Message.EqualTo("Color '' is not in the #RRGGBB format."));
        Assert.That(() => Db.Color.Parse("purple"), Throws.TypeOf<FormatException>().With.Message.EqualTo("Color 'purple' is not in the #RRGGBB format."));
        Assert.That(() => Db.Color.Parse("#c08cf"), Throws.TypeOf<FormatException>().With.Message.EqualTo("Color '#c08cf' is not in the #RRGGBB format."));
        Assert.That(() => Db.Color.Parse("#c08cg0"), Throws.TypeOf<FormatException>());
    }

    [Test]
    public void ValueTest()
    {
        Db.Color color = new(192, 140, 240);

        Assert.That(color.Value, Is.EqualTo("#c08cf0"));
        Assert.That(color.ToString(), Is.EqualTo("#c08cf0"));
    }

    [Test]
    public void JsonSerializationTest()
    {
        Assert.That(JsonSerializer.Serialize(new Db.Color(192, 140, 240)), Is.EqualTo("\"#c08cf0\""));
    }

    [Test]
    public void JsonDeserializationTest()
    {
        Assert.That(JsonSerializer.Deserialize<Db.Color>("\"#c08cf0\""), Is.EqualTo(new Db.Color(192, 140, 240)));
        Assert.That(JsonSerializer.Deserialize<Db.Color?>("\"#c08cf0\""), Is.EqualTo(new Db.Color(192, 140, 240)));
        Assert.That(JsonSerializer.Deserialize<Db.Color?>("null"), Is.Null);
    }
}
