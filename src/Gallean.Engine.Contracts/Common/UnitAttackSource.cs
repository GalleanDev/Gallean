namespace Gallean.Engine.Contracts;

public readonly record struct UnitAttackSource(int Value) : IComparable<UnitAttackSource>, ISerializableInt
{
    public static UnitAttackSource Weapon { get; } = new(0);
    public static UnitAttackSource Mind { get; } = new(1);
    public static UnitAttackSource Life { get; } = new(2);
    public static UnitAttackSource Death { get; } = new(3);
    public static UnitAttackSource Fire { get; } = new(4);
    public static UnitAttackSource Water { get; } = new(5);
    public static UnitAttackSource Earth { get; } = new(6);
    public static UnitAttackSource Air { get; } = new(7);

    public int CompareTo(UnitAttackSource other)
    {
        return Value.CompareTo(other.Value);
    }

    public override string ToString()
    {
        return Value.ToString();
    }
}
