using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Gallean.Configuration;
using Gallean.Engine;

namespace Gallean.Client;

internal sealed partial class ModSelectPromptViewModel : AbstractScreenViewModel
{
    private readonly Func<ModId?, Task> selectFunc;

    public ModSelectPromptViewModel(IReadOnlyList<ModInfo> mods, ModId? selectedModId, Func<ModId?, Task> selectFunc)
    {
        this.selectFunc = selectFunc;

        Items = BuildItems(mods);
        SelectedItem = Items.FirstOrDefault(item => item.ModId == selectedModId);
    }

    public IReadOnlyList<ModSelectItemViewModel> Items { get; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SelectCommand))]
    public partial ModSelectItemViewModel? SelectedItem { get; set; }

    private static IReadOnlyList<ModSelectItemViewModel> BuildItems(IReadOnlyList<ModInfo> mods)
    {
        List<ModSelectItemViewModel> items = [new(ModId: null, Tr("Original game"), Version: null, Author: null, Enum.GetValues<Language>())];

        foreach (ModInfo mod in mods)
        {
            items.Add(new ModSelectItemViewModel(mod.Id, mod.Name, mod.Version, mod.Author, mod.Languages));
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

        await selectFunc(item.ModId);
    }

    private bool HasSelectedItem()
    {
        return SelectedItem is not null;
    }
}
