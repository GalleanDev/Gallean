namespace Gallean.Engine.Contracts;

public readonly record struct ModId(string Value) : ISerializableString
{
    public override string ToString()
    {
        return Value;
    }
}
