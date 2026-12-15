using Avalonia;

namespace Gallean.Client;

internal interface IDropTargetSurface
{
    IDragTargetReference? GetDropTargetAt(Point position);
}
