using System.Collections.Immutable;
using Gallean.Common;

namespace Gallean.Engine;

internal sealed partial class WorldAiEstimator
{
    public sealed record ThreatEstimate(ImmutableBitmap? Cells)
    {
        public static ThreatEstimate None { get; } = new(Cells: null);

        public bool Threatens(WorldPosition position)
        {
            return Cells is not null && Cells.Get(position.X, position.Y);
        }

        public bool Threatens(WorldPath path)
        {
            ImmutableArray<WorldPathSegment> segments = path.Segments;

            for (int index = 0; index < segments.Length; index++)
            {
                if (EndsTurn(index) && Threatens(segments[index].End))
                {
                    return true;
                }
            }

            return false;

            bool EndsTurn(int index)
            {
                if (index + 1 < segments.Length)
                {
                    WorldPathSegment segment = segments[index];
                    WorldPathSegment next = segments[index + 1];

                    return next.Turn != segment.Turn;
                }
                else
                {
                    return true;
                }
            }
        }
    }
}
