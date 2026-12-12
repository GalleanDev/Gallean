using System.Collections.Immutable;
using Gallean.Common;

namespace Gallean.Engine;

public sealed record GlobalText(
    GlobalTextId Id,
    ImmutableArray<GameTextRun> Runs,
    bool? IsVerified,
    string? Context)
{
    public string Text { get; } = string.Concat(Runs.Select(run => run.Text));

    public bool Equals(GlobalText? other)
    {
        if (other is null)
        {
            return false;
        }

        return Id == other.Id &&
               Runs.SequenceEqual(other.Runs) &&
               IsVerified == other.IsVerified &&
               Context == other.Context;
    }

    public override int GetHashCode()
    {
        HashCode hash = new();

        hash.Add(Id);
        hash.AddSequence(Runs);
        hash.Add(IsVerified);
        hash.Add(Context);

        return hash.ToHashCode();
    }
}
