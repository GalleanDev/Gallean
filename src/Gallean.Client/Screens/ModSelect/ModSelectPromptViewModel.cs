using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Gallean.Configuration;

namespace Gallean.Client;

internal sealed partial class ModSelectPromptViewModel : AbstractScreenViewModel
{
    private readonly Func<ModId?, Task> select;

    public ModSelectPromptViewModel(IReadOnlyList<ModId> modIds, Func<ModId?, Task> select)
    {
        this.select = select;

        Items = BuildItems(modIds);
        SelectedItem = Items[0];
    }

    public IReadOnlyList<ModSelectItemViewModel> Items { get; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SelectCommand))]
    public partial ModSelectItemViewModel? SelectedItem { get; set; }

    private static IReadOnlyList<ModSelectItemViewModel> BuildItems(IReadOnlyList<ModId> modIds)
    {
        List<ModSelectItemViewModel> items = [new ModSelectItemViewModel(ModId: null, Tr("Original game"))];

        foreach (ModId modId in modIds)
        {
            items.Add(new ModSelectItemViewModel(modId, modId.Value));
        }

        return items;
    }

    protected override bool TryClose()
    {
        CloseSelf();

        return true;
    }

    [RelayCommand(CanExecute = nameof(HasSelectedItem))]
    private async Task SelectAsync()
    {
        if (SelectedItem is null)
        {
            return;
        }

        ModSelectItemViewModel item = SelectedItem;

        CloseSelf();

        await select(item.ModId);
    }

    private bool HasSelectedItem()
    {
        return SelectedItem is not null;
    }
}
