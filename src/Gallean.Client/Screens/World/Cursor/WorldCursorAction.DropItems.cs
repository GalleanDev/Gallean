using System.Collections.Immutable;
using Gallean.Common;
using Gallean.Engine;

namespace Gallean.Client;

internal closed partial record WorldCursorAction
{
    public sealed record DropItems(WorldStackId StackId, ImmutableArray<WorldItemId> ItemIds) : WorldCursorAction
    {
        public override WorldStackId? SelectedStackId => StackId;

        public override string SelectionText
        {
            get
            {
                if (ItemIds.Length > 1)
                {
                    return Tr("Select a tile to drop the items on.");
                }
                else
                {
                    return Tr("Select a tile to drop the item on.");
                }
            }
        }

        public override IWorldCommand<Empty> CreateCommand(WorldPosition position)
        {
            return new WorldDropItemsCommand(StackId, position, ItemIds);
        }
    }
}
