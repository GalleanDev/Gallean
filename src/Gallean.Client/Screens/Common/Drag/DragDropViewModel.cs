using CommunityToolkit.Mvvm.ComponentModel;

namespace Gallean.Client;

internal sealed partial class DragDropViewModel(GameModel gameModel, IDragDropProvider provider) : ObservableObject
{
    [ObservableProperty]
    public partial IDragSourceReference? Dragged { get; private set; }

    [ObservableProperty]
    public partial IDragTargetReference? Target { get; private set; }

    public void BeginDrag(IDragSourceReference source)
    {
        Dragged = source;
        provider.OnDragChanged();
    }

    public void Hover(IDragTargetReference? target)
    {
        if (Equals(Target, target))
        {
            return;
        }

        Target = target;
        provider.OnDragTargetChanged();
    }

    public void EndDrag()
    {
        if (Dragged is null)
        {
            return;
        }

        Dragged = null;
        Target = null;
        provider.OnDragChanged();
    }

    public async Task DropAsync(IDragTargetReference target)
    {
        IDragSourceReference? source = Dragged;

        EndDrag();

        if (source is not null && !gameModel.IsBusy)
        {
            await provider.DropAsync(source, target);
        }
    }
}
