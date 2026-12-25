using System.Collections.Immutable;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Gallean.Engine;

namespace Gallean.Client;

internal sealed partial class ModSelectPromptViewModel : AbstractScreenViewModel
{
    private readonly Func<ModId?, Task> selectFunc;

    public ModSelectPromptViewModel(
        IReadOnlyList<ModInfo> mods,
        ModId? selectedModId,
        Language language,
        Func<ModId?, Task> selectFunc)
    {
        this.selectFunc = selectFunc;

        Items = BuildItems(mods, language);
        SelectedItem = Items.FirstOrDefault(item => item.ModId == selectedModId);
    }

    public IReadOnlyList<ModSelectItemViewModel> Items { get; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SelectCommand))]
    public partial ModSelectItemViewModel? SelectedItem { get; set; }

    private static IReadOnlyList<ModSelectItemViewModel> BuildItems(IReadOnlyList<ModInfo> mods, Language language)
    {
        List<ModSelectItemViewModel> items = [new(ModId: null, Tr("Original game"), Version: null, Author: null, Description: null, Enum.GetValues<Language>())];

        List<ModInfo> orderedMods = [.. mods];

        orderedMods.Sort(CompareMods);

        foreach (ModInfo mod in orderedMods)
        {
            string? description =
                mod.Description.GetValueOrDefault(language) ??
                mod.Description.GetValueOrDefault(Language.English) ??
                mod.Description.Values.FirstOrDefault();

            items.Add(new ModSelectItemViewModel(mod.Id, mod.Name, mod.Version, mod.Author, description, mod.Languages));
        }

        return items;
    }

    private static int CompareMods(ModInfo left, ModInfo right)
    {
        int rv;

        rv = string.Compare(left.Name, right.Name, StringComparison.OrdinalIgnoreCase);
        if (rv != 0)
        {
            return rv;
        }

        rv = string.CompareOrdinal(left.Id.Value, right.Id.Value);
        if (rv != 0)
        {
            return rv;
        }

        return 0;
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
