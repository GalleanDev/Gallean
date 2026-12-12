namespace Gallean.Engine.Tests;

public sealed class WorldStackOrderTests
{
    [Test]
    public void CanonicalOrdersTest()
    {
        IEnumerable<string> orders = typeof(WorldState).Assembly
            .GetTypes()
            .Where(candidate => !candidate.IsAbstract && candidate.IsAssignableTo(typeof(WorldCanonicalStackOrder)))
            .Select(order => order.Name);

        Assert.That(orders, Is.EquivalentTo(Enum.GetNames<Db.OrderType>()));
    }
}
