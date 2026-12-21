using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Gallean.Engine;

namespace Gallean.Client;

internal sealed partial class MageTabViewModel
    : ManagementTabViewModel
{
    private readonly WorldSiteId siteId;
    private readonly WorldStackId stackId;
    private WorldSpellDefinitionId? selectedSpellId;

    public MageTabViewModel(GameModel gameModel, GameViewModel gameViewModel, ManagementScreenViewModel screen, WorldSiteId siteId, WorldStackId stackId)
        : base(gameModel, gameViewModel)
    {
        Screen = screen;
        this.siteId = siteId;
        this.stackId = stackId;

        RefreshView();

        RegisterSnapshotGatedCommands(LearnCommand);
    }

    public ManagementScreenViewModel Screen { get; }
    public override string TabHeader => Tr("Mage tower");
    public override AssetSpriteKey.SiteImage SiteImageKey => new(AssetAnimationKey.SiteType.Mage) { ModId = GameModel.ModId };

    public string OfferHint => Tr("Select a spell to learn it.");

    [ObservableProperty]
    public partial string SiteTitle { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string SiteGreeting { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial IReadOnlyList<MageSpellItemViewModel> Spells { get; private set; } = [];

    [ObservableProperty]
    public partial SiteOfferViewModel? Offer { get; private set; }

    public void SelectSpell(MageSpellItemViewModel spell)
    {
        if (IsBusy)
        {
            return;
        }

        if (selectedSpellId == spell.SpellId)
        {
            selectedSpellId = null;
        }
        else
        {
            selectedSpellId = spell.SpellId;
        }

        RefreshView();
    }

    [RelayCommand(CanExecute = nameof(CanLearn))]
    private async Task LearnAsync()
    {
        if (selectedSpellId is { } spellId)
        {
            if (await TryDispatchWorldActionAsync(new WorldPurchaseSpellCommand(stackId, siteId, spellId)))
            {
                WorldSpellDefinition definition = GameModel.Definitions.GetSpell(spellId);

                Game.PlaySound(new AssetSoundKey.SitePurchase { ModId = GameModel.ModId });
                Game.ShowInfo(IconMoniker.Spellbook, Tr("Spell learned"), GameModel.Texts.GetGlobalText(definition.NameTextId).Text);
                selectedSpellId = null;
            }

            RefreshView();
        }
    }

    private bool CanLearn()
    {
        if (IsBusy)
        {
            return false;
        }

        return Offer is { Status.IsAvailable: true };
    }

    protected override void OnSnapshotChanged(GameSnapshot current)
    {
        RefreshView();
    }

    private void RefreshView()
    {
        if (WorldState.Sites.GetValueOrDefault(siteId) is not WorldMageSite site)
        {
            Screen.Close();
            return;
        }

        if (!WorldState.Stacks.TryGetValue(stackId, out WorldStack? stack) ||
            stack.OwnerId != ViewPlayerId ||
            !site.IsEntranceAt(stack.Position))
        {
            Screen.Close();
            return;
        }

        WorldGetMageInfoCommand.Result info = ResolveMageInfo();

        if (selectedSpellId is { } spellId && FindSpell(info, spellId) is null)
        {
            selectedSpellId = null;
        }

        SiteTitle = GameModel.Texts.GetScenarioText(site.TitleTextId);
        SiteGreeting = GameModel.Texts.GetScenarioText(site.GreetingTextId);

        Spells = BuildSpells(info);
        Offer = BuildOffer(info);

        LearnCommand.NotifyCanExecuteChanged();
    }

    private WorldGetMageInfoCommand.Result ResolveMageInfo()
    {
        ICommandResult<WorldCommandError, WorldEvent, WorldGetMageInfoCommand.Result> commandResult =
            GameModel.World.DryRunCommand(new WorldGetMageInfoCommand(stackId, siteId));

        if (commandResult.Failed)
        {
            return new WorldGetMageInfoCommand.Result([]);
        }
        else
        {
            return commandResult.Data;
        }
    }

    private static WorldGetMageInfoCommand.Spell? FindSpell(WorldGetMageInfoCommand.Result info, WorldSpellDefinitionId spellId)
    {
        foreach (WorldGetMageInfoCommand.Spell spell in info.Spells)
        {
            if (spell.SpellId == spellId)
            {
                return spell;
            }
        }

        return null;
    }

    private static string? FormatUnavailability(WorldGetMageInfoCommand.Spell spell)
    {
        if (spell.Error is { } error)
        {
            return WorldCommandErrorFormatter.Format(error);
        }
        else
        {
            return null;
        }
    }

    private IReadOnlyList<MageSpellItemViewModel> BuildSpells(WorldGetMageInfoCommand.Result info)
    {
        WorldResourceSet resources = WorldState.Players[ViewPlayerId].Resources;
        List<MageSpellItemViewModel> result = [];
        IEnumerable<WorldGetMageInfoCommand.Spell> spells = info.Spells.OrderBy(spell => spell.Cost, OfferPriceComparer.Descending);

        foreach (WorldGetMageInfoCommand.Spell spell in spells)
        {
            if (spell.Error == WorldCommandError.SpellAlreadyKnown)
            {
                continue;
            }
            else
            {
                WorldSpellDefinition definition = GameModel.Definitions.GetSpell(spell.SpellId);

                string name = GameModel.Texts.GetGlobalText(definition.NameTextId).Text;
                string description = GameModel.Texts.GetGlobalText(definition.DescriptionTextId).Text;
                string levelText = Tr("Level {0}", definition.Level);
                string? unavailableReason;

                if (spell.Error is { } error && error != WorldCommandError.InsufficientResources)
                {
                    unavailableReason = WorldCommandErrorFormatter.Format(error);
                }
                else
                {
                    unavailableReason = null;
                }

                SpellDetailsViewModel details = SpellDetailsViewModel.Create(spell.SpellId, GameModel.Definitions, GameModel.Texts);

                MageSpellItemViewModel item = new(
                    this,
                    spell.SpellId,
                    name,
                    description,
                    levelText,
                    new OfferStatusViewModel(new OfferPriceViewModel(spell.Cost, resources), unavailableReason),
                    details)
                {
                    IsSelected = selectedSpellId == spell.SpellId
                };

                result.Add(item);
            }
        }

        return result;
    }

    private SiteOfferViewModel? BuildOffer(WorldGetMageInfoCommand.Result info)
    {
        if (selectedSpellId is { } spellId && FindSpell(info, spellId) is { } spell)
        {
            WorldSpellDefinition definition = GameModel.Definitions.GetSpell(spellId);

            return new SiteOfferViewModel(
                SpellIconResolver.Resolve(GameModel.Definitions, spellId),
                SpellDetailsViewModel.Create(spellId, GameModel.Definitions, GameModel.Texts),
                GameModel.Texts.GetGlobalText(definition.NameTextId).Text,
                TrSpans("Level {0:*}", definition.Level),
                GameModel.Texts.GetGlobalText(definition.DescriptionTextId).Text,
                Tr("Learn"),
                new OfferStatusViewModel(new OfferPriceViewModel(spell.Cost, WorldState.Players[ViewPlayerId].Resources), FormatUnavailability(spell)),
                LearnCommand);
        }
        else
        {
            return null;
        }
    }
}
