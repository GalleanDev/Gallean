using System.Collections.Immutable;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Gallean.Common;
using Gallean.Configuration;
using Gallean.Engine;

namespace Gallean.Client;

internal sealed partial class ScenarioConfigurationScreenViewModel : AbstractScreenViewModel
{
    private const int MaxLeaderNameLength = 20;

    private readonly GameScenario scenario;
    private readonly ImmutableArray<ScenarioRace> humanRaces;
    private readonly ScenarioConfiguration configuration;
    private readonly int playerIndex;
    private readonly WorldRace race;

    public ScenarioConfigurationScreenViewModel(
        GameViewModel gameViewModel,
        ScenarioModViewModel mod,
        IReadOnlyList<ScenarioModViewModel> mods,
        GameScenario scenario,
        ImmutableArray<ScenarioRace> humanRaces)
        : this(gameViewModel, mod, mods, scenario, humanRaces, CreateConfiguration(humanRaces, mod), 0)
    {
    }

    private ScenarioConfigurationScreenViewModel(
        GameViewModel gameViewModel,
        ScenarioModViewModel mod,
        IReadOnlyList<ScenarioModViewModel> mods,
        GameScenario scenario,
        ImmutableArray<ScenarioRace> humanRaces,
        ScenarioConfiguration configuration,
        int playerIndex)
    {
        this.scenario = scenario;
        this.humanRaces = humanRaces;
        this.configuration = configuration;
        this.playerIndex = playerIndex;

        ScenarioPlayerConfiguration player = configuration.HumanPlayers[playerIndex];

        race = player.Race;
        Game = gameViewModel;
        Mods = mods;
        LordCategories = Enum.GetValues<LordCategory>();
        Difficulties = Enum.GetValues<WorldDifficulty>();
        IsLastPlayer = playerIndex == humanRaces.Length - 1;
        CanImportLeader = scenario.CanImportLeader && humanRaces.Length == 1;
        CanSelectMod = mods.Count > 1 && playerIndex == 0;

        SelectedMod = mod;
        SelectedLordCategory = player.LordCategory;
        SelectedDifficulty = configuration.Difficulty;
        LordFaceVariant = player.LordFaceVariant.Value;
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PlayerCaption))]
    [NotifyPropertyChangedFor(nameof(PortraitKey))]
    [NotifyPropertyChangedFor(nameof(SelectedModNote))]
    [NotifyPropertyChangedFor(nameof(GameConfiguration))]
    public partial ScenarioModViewModel SelectedMod { get; set; }

    [ObservableProperty]
    public partial MenuBackgroundViewModel? Background { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SelectedLordDescription))]
    [NotifyPropertyChangedFor(nameof(GameConfiguration))]
    public partial LordCategory SelectedLordCategory { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(GameConfiguration))]
    public partial StartingLeaderViewModel? SelectedLeader { get; set; }

    [ObservableProperty]
    public partial IReadOnlyList<StartingLeaderViewModel> Leaders { get; private set; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(GameConfiguration))]
    public partial string LeaderName { get; set; } = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(GameConfiguration))]
    public partial WorldDifficulty SelectedDifficulty { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PortraitKey))]
    [NotifyPropertyChangedFor(nameof(GameConfiguration))]
    public partial int LordFaceVariant { get; private set; }

    public GameViewModel Game { get; }
    public IReadOnlyList<ScenarioModViewModel> Mods { get; }
    public IReadOnlyList<LordCategory> LordCategories { get; }
    public IReadOnlyList<WorldDifficulty> Difficulties { get; }
    public bool IsLastPlayer { get; }
    public bool CanImportLeader { get; }
    public bool CanSelectMod { get; }

    public string PlayerCaption
    {
        get
        {
            GlobalText raceName = SelectedMod.Texts.GetGlobalText(humanRaces[playerIndex].NameTextId);

            return FormatPlayerCaption(raceName.Text, playerIndex, humanRaces.Length);
        }
    }

    public string? SelectedModNote
    {
        get
        {
            if (scenario.ModId is null && SelectedMod.Mod is not null)
            {
                return Tr("This quest was made for the original game and is not adapted to this mod.");
            }
            else
            {
                return null;
            }
        }
    }

    public string SelectedLordDescription => LordCategoryFormatter.FormatDescription(SelectedLordCategory);
    public AssetSpriteKey.LordFace PortraitKey => new(race, LordFaceVariant, IsLarge: true) { ModId = SelectedMod.Definitions.ModId };

    public GameConfiguration GameConfiguration => new(scenario.Id, BuildConfiguration(), scenario.CustomScenarioId, scenario.ModId);

    public void ImportLeader(LeaderEntry entry)
    {
        List<StartingLeaderViewModel> leaders = [];
        StartingLeaderViewModel? imported = null;

        foreach (StartingLeaderViewModel leader in Leaders)
        {
            if (leader.Entry?.Id == entry.Id)
            {
                imported = leader;
            }

            leaders.Add(leader);
        }

        if (imported is null)
        {
            imported = CreateImportedLeader(entry, SelectedMod.Texts, SelectedMod.Definitions);
            leaders.Add(imported);
        }

        Leaders = leaders;
        SelectedLeader = imported;
    }

    private static ScenarioConfiguration CreateConfiguration(ImmutableArray<ScenarioRace> humanRaces, ScenarioModViewModel mod)
    {
        ImmutableArray<ScenarioPlayerConfiguration>.Builder humanPlayers = ImmutableArray.CreateBuilder<ScenarioPlayerConfiguration>();

        foreach (ScenarioRace race in humanRaces)
        {
            ScenarioPlayerConfiguration playerConfiguration = new(race.Race, LordCategory.Warrior, new WorldObjectVariant(0), null, LeaderName: "");

            humanPlayers.Add(playerConfiguration);
        }

        return new ScenarioConfiguration(humanPlayers.ToImmutable(), WorldDifficulty.Average, Leader: null, mod.Definitions.ModId);
    }

    private static IReadOnlyList<StartingLeaderViewModel> BuildLeaders(IGameTextProvider texts, IGameDefinitionProvider definitions, WorldRace race, int level)
    {
        WorldRaceDefinition raceDefinition = definitions.GetRace(race);
        List<StartingLeaderViewModel> result = [];

        foreach (UnitDefinitionId leaderId in raceDefinition.Leaders)
        {
            UnitDefinition definition = definitions.GetUnit(leaderId);

            if (definition.LeaderCategory is UnitLeaderCategory.Fighter or UnitLeaderCategory.Explorer or UnitLeaderCategory.Mage)
            {
                GlobalText name = texts.GetGlobalText(definition.NameTextId);
                GlobalText description = texts.GetGlobalText(definition.DescriptionTextId);

                result.Add(new StartingLeaderViewModel(leaderId, definition.LeaderCategory.Value, FormatLeaderName(name.Text, level), description.Text, Entry: null));
            }
        }

        return result;
    }

    private static StartingLeaderViewModel CreateImportedLeader(LeaderEntry entry, IGameTextProvider texts, IGameDefinitionProvider definitions)
    {
        ScenarioLeader leader = entry.Leader;
        UnitDefinition definition = definitions.GetUnit(leader.Unit.DefinitionId);
        GlobalText description = texts.GetGlobalText(definition.DescriptionTextId);
        string name = UnitNameResolver.Resolve(leader.Unit, definitions, texts);

        return new StartingLeaderViewModel(
            leader.Unit.DefinitionId,
            definition.LeaderCategory.GetValueOrDefault(),
            Tr("{0} · Level {1}", name, leader.Unit.Level),
            description.Text,
            entry);
    }

    private static StartingLeaderViewModel? FindLeader(IReadOnlyList<StartingLeaderViewModel> leaders, UnitDefinitionId? leaderId)
    {
        foreach (StartingLeaderViewModel leader in leaders)
        {
            if (leader.LeaderId == leaderId)
            {
                return leader;
            }
        }

        return leaders.Count > 0 ? leaders[0] : null;
    }

    private static string FormatLeaderName(string name, int level)
    {
        if (level > 1)
        {
            return Tr("{0} · Level {1}", name, level);
        }
        else
        {
            return name;
        }
    }

    private static string FormatPlayerCaption(string raceName, int playerIndex, int playerCount)
    {
        if (playerCount > 1)
        {
            return Tr("Player {0} of {1} · {2}", playerIndex + 1, playerCount, raceName);
        }
        else
        {
            return raceName;
        }
    }

    partial void OnSelectedModChanged(ScenarioModViewModel value)
    {
        MenuBackgroundViewModel? background = MenuBackgroundViewModel.TryCreateRaceSelection(race, value.Definitions.ModId);
        UnitDefinitionId? leaderId = SelectedLeader?.LeaderId;

        if (Background?.SpriteKey != background?.SpriteKey)
        {
            Background = background;
        }

        if (scenario.EmptyCapitalRaces.Contains(race))
        {
            Leaders = [];
        }
        else
        {
            Leaders = BuildLeaders(value.Texts, value.Definitions, race, scenario.SuggestedLevel);
        }

        SelectedLeader = FindLeader(Leaders, leaderId);
    }

    private ScenarioConfiguration BuildConfiguration()
    {
        UnitDefinitionId? startingLeaderId;
        ScenarioLeader? importedLeader;

        if (SelectedLeader?.Entry is not null)
        {
            startingLeaderId = null;
            importedLeader = SelectedLeader.Entry.Leader;
        }
        else
        {
            startingLeaderId = SelectedLeader?.LeaderId;
            importedLeader = configuration.Leader;
        }

        ScenarioPlayerConfiguration player = new(race, SelectedLordCategory, new WorldObjectVariant(LordFaceVariant), startingLeaderId, LeaderName);

        return configuration with
        {
            HumanPlayers = configuration.HumanPlayers.SetItem(playerIndex, player),
            Difficulty = SelectedDifficulty,
            Leader = importedLeader,
            ModId = SelectedMod.Definitions.ModId
        };
    }

    [RelayCommand]
    private void EditLeaderName()
    {
        Game.OpenScreen(new TextPromptViewModel(
            TrSpans("Hero name"),
            Tr("Enter a name for your starting hero."),
            LeaderName,
            Tr("Default name"),
            MaxLeaderNameLength,
            EditLeaderNameConfirmedAsync));
    }

    private async Task EditLeaderNameConfirmedAsync(string name)
    {
        if (IsValidName(name.Trim()))
        {
            LeaderName = name;
        }
        else
        {
            Game.ShowError(WorldCommandErrorFormatter.Format(WorldCommandError.LeaderNameInvalid));
        }

        static bool IsValidName(string name)
        {
            foreach (char ch in name)
            {
                if (char.IsLetterOrDigit(ch) || char.IsPunctuation(ch) || ch == ' ')
                {
                    continue;
                }
                else
                {
                    return false;
                }
            }

            return true;
        }
    }

    [RelayCommand]
    private void PreviousLordFace()
    {
        LordFaceVariant = (LordFaceVariant - 1).Mod(AssetSpriteKey.LordFace.GetVariantCount(race));
        Game.PlaySound(new AssetSoundKey.BookOpen { ModId = SelectedMod.Definitions.ModId });
    }

    [RelayCommand]
    private void NextLordFace()
    {
        LordFaceVariant = (LordFaceVariant + 1).Mod(AssetSpriteKey.LordFace.GetVariantCount(race));
        Game.PlaySound(new AssetSoundKey.BookOpen { ModId = SelectedMod.Definitions.ModId });
    }

    [RelayCommand]
    private void Next()
    {
        Game.OpenScreen(new ScenarioConfigurationScreenViewModel(Game, SelectedMod, Mods, scenario, humanRaces, BuildConfiguration(), playerIndex + 1));
    }

    [RelayCommand(CanExecute = nameof(CanImportLeader))]
    private async Task ImportLeaderAsync()
    {
        ScenarioModViewModel mod = SelectedMod;
        IReadOnlyList<LeaderEntry> entries = await Game.EnumerateLeadersAsync(mod.Definitions.ModId);

        Game.OpenScreen(new LeaderImportScreenViewModel(Game, this, mod.Texts, mod.Definitions, mod.Stats, race, entries));
    }

    protected override bool TryClose()
    {
        CloseSelf();

        return true;
    }
}
