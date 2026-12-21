namespace Gallean.Client.Tests;

public sealed class WorldCursorTests
{
    [Test]
    public void HoverAndReachabilityEqualityTest()
    {
        WorldPosition a = new(0, 0);
        WorldPosition b = new(1, 0);
        WorldCursor cursor = WorldCursor.Empty with { HoverTile = a, HoverArea = [a], ReachablePositions = [a, b] };
        WorldCursor copy = cursor with { HoverArea = [a], ReachablePositions = [a, b] };

        Assert.That(cursor with { }, Is.EqualTo(cursor));
        Assert.That(copy, Is.EqualTo(cursor));
        Assert.That(copy.GetHashCode(), Is.EqualTo(cursor.GetHashCode()));
        Assert.That(cursor with { HoverTile = b }, Is.Not.EqualTo(cursor));
        Assert.That(cursor with { HoverObject = b }, Is.Not.EqualTo(cursor));
        Assert.That(cursor with { HoverTarget = b }, Is.Not.EqualTo(cursor));
        Assert.That(cursor with { HoverArea = [b] }, Is.Not.EqualTo(cursor));
        Assert.That(cursor with { ReachablePositions = [b, a] }, Is.Not.EqualTo(cursor));
    }
}
