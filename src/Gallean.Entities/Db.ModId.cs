namespace Gallean.Entities;

public static partial class Db
{
    public readonly record struct ModId(string Value)
    {
        public override string ToString()
        {
            return Value;
        }
    }
}
