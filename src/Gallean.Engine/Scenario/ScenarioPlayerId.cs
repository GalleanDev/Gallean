namespace Gallean.Engine;

public readonly record struct ScenarioPlayerId(string Value) : IComparable<ScenarioPlayerId>, ISerializableString
{
    public int CompareTo(ScenarioPlayerId other)
    {
        return string.Compare(Value, other.Value, StringComparison.OrdinalIgnoreCase);
    }

    public bool Equals(ScenarioPlayerId other)
    {
        return string.Equals(Value, other.Value, StringComparison.OrdinalIgnoreCase);
    }

    public override int GetHashCode()
    {
        return StringComparer.OrdinalIgnoreCase.GetHashCode(Value);
    }

    public override string ToString()
    {
        return Value;
    }
}
