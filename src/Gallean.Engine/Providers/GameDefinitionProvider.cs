using System.Collections.Frozen;
using System.Collections.Immutable;

namespace Gallean.Engine;

public sealed class GameDefinitionProvider : IGameDefinitionProvider
{
    private const int PercentMax = 100;

    private readonly FrozenDictionary<WorldAiAttitudeType, WorldAiAttitudeDefinition> aiAttitudes;
    private readonly FrozenDictionary<UnitAttackDefinitionId, UnitAttackDefinition> attacks;
    private readonly FrozenDictionary<UnitAttackSource, UnitAttackSourceDefinition> attackSources;
    private readonly FrozenDictionary<WorldRace, WorldCapitalSceneDefinition> capitalScenes;
    private readonly FrozenDictionary<WorldCityDefinitionId, WorldCityDefinition> cities;
    private readonly FrozenDictionary<UnitDefinitionId, UnitDynamicUpgradeDefinition> dynamicUpgrades;
    private readonly FrozenDictionary<ItemDefinitionId, ItemDefinition> items;
    private readonly FrozenDictionary<WorldLandmarkDefinitionId, WorldLandmarkDefinition> landmarks;
    private readonly FrozenDictionary<UnitDefinitionId, LeaderAbility> leaderAbilities;
    private readonly FrozenDictionary<LordDefinitionId, ImmutableArray<LeaderUpgradeDefinition>> leaderUpgrades;
    private readonly FrozenDictionary<LordDefinitionId, LordDefinition> lords;
    private readonly FrozenDictionary<UnitDefinitionId, UnitMoveAbility> moveAbilities;
    private readonly FrozenDictionary<UnitDefinitionId, ImmutableArray<UnitModifierDefinitionId>> nativeModifiers;
    private readonly FrozenDictionary<WorldPlayerBuildingDefinitionId, WorldPlayerBuildingDefinition> playerBuildings;
    private readonly FrozenDictionary<WorldRace, WorldRaceDefinition> races;
    private readonly FrozenDictionary<string, ScenarioScriptModuleDefinition> scenarioScriptModules;
    private readonly WorldSpellResearchCosts spellResearchCosts;
    private readonly FrozenDictionary<WorldSpellDefinitionId, WorldSpellDefinition> spells;
    private readonly FrozenDictionary<WorldThiefActionType, WorldThiefActionDefinition> thiefActions;
    private readonly FrozenDictionary<UnitModifierDefinitionId, UnitModifierDefinition> unitModifiers;
    private readonly FrozenDictionary<UnitDefinitionId, UnitDefinition> units;
    private readonly FrozenDictionary<UnitDefinitionId, ImmutableArray<UnitUpgradeDefinition>> unitUpgrades;
    private readonly FrozenDictionary<UnitDefinitionId, ImmutableArray<UnitWard>> unitWards;

    public GameDefinitionProvider(GlobalDatabase globalDb, ModId? modId)
    {
        ModId = modId;

        ImmutableArray<WorldCityDefinition> cityDefinitions = [.. LoadCities(globalDb)];

        aiAttitudes = LoadAiAttitudes(globalDb).ToFrozenDictionary(a => a.Type);
        attacks = LoadAttacks(globalDb).ToFrozenDictionary(attack => attack.Id);
        attackSources = LoadAttackSources(globalDb).ToFrozenDictionary(source => source.Source);
        capitalScenes = LoadCapitalScenes(globalDb).ToFrozenDictionary(scene => scene.Race);
        cities = cityDefinitions.ToFrozenDictionary(c => c.Id);
        dynamicUpgrades = LoadDynamicUpgrades(globalDb).ToFrozenDictionary(upgrade => upgrade.UnitDefinitionId);
        items = LoadItems(globalDb).ToFrozenDictionary(item => item.Id);
        landmarks = LoadLandmarks(globalDb).ToFrozenDictionary(landmark => landmark.Id);
        leaderAbilities = LoadLeaderAbilities(globalDb);
        leaderUpgrades = LoadLeaderUpgrades(globalDb);
        lords = LoadLords(globalDb).ToFrozenDictionary(lord => lord.Id);
        moveAbilities = LoadMoveAbilities(globalDb);
        nativeModifiers = LoadNativeModifiers(globalDb);
        playerBuildings = LoadPlayerBuildings(globalDb).ToFrozenDictionary(building => building.Id);
        races = LoadRaces(globalDb, cityDefinitions).ToFrozenDictionary(r => r.Race);
        scenarioScriptModules = LoadScenarioScriptModules(globalDb).ToFrozenDictionary(module => module.Name);
        spellResearchCosts = new WorldSpellResearchCosts(LoadSpellResearchCosts(globalDb, lords));
        spells = LoadSpells(globalDb, lords).ToFrozenDictionary(spell => spell.Id);
        thiefActions = LoadThiefActions(globalDb).ToFrozenDictionary(action => action.Type);
        unitModifiers = LoadUnitModifiers(globalDb).ToFrozenDictionary(modifier => modifier.Id);
        unitUpgrades = LoadUnitUpgrades(globalDb);
        unitWards = LoadUnitWards(globalDb);
        units = LoadUnits(globalDb).ToFrozenDictionary(unit => unit.Id);
    }

    public ModId? ModId { get; }

    public UnitDefinition GetUnit(UnitDefinitionId id)
    {
        if (units.TryGetValue(id, out UnitDefinition? definition))
        {
            return definition;
        }

        throw new GameDefinitionNotFoundException(id.ToString(), $"Unit definition '{id}' was not found.");
    }

    public UnitDefinition? TryGetUnit(UnitDefinitionId id)
    {
        return units.GetValueOrDefault(id);
    }

    public UnitAttackDefinition GetAttack(UnitAttackDefinitionId id)
    {
        if (attacks.TryGetValue(id, out UnitAttackDefinition? definition))
        {
            return definition;
        }

        throw new GameDefinitionNotFoundException(id.ToString(), $"Attack definition '{id}' was not found.");
    }

    public UnitAttackSourceDefinition GetAttackSource(UnitAttackSource source)
    {
        if (attackSources.TryGetValue(source, out UnitAttackSourceDefinition? definition))
        {
            return definition;
        }

        throw new GameDefinitionNotFoundException(source.ToString(), $"Attack source definition '{source}' was not found.");
    }

    public ImmutableArray<UnitUpgradeDefinition> GetUnitUpgrades(UnitDefinitionId id)
    {
        return unitUpgrades.TryGetValue(id, out ImmutableArray<UnitUpgradeDefinition> upgrades) ? upgrades : [];
    }

    public UnitDynamicUpgradeDefinition GetUnitDynamicUpgrade(UnitDefinitionId id)
    {
        if (dynamicUpgrades.TryGetValue(id, out UnitDynamicUpgradeDefinition? definition))
        {
            return definition;
        }

        throw new GameDefinitionNotFoundException(id.ToString(), $"Dynamic upgrade definition for unit '{id}' was not found.");
    }

    public LordDefinition GetLord(LordDefinitionId id)
    {
        if (lords.TryGetValue(id, out LordDefinition? definition))
        {
            return definition;
        }

        throw new GameDefinitionNotFoundException(id.ToString(), $"Lord definition '{id}' was not found.");
    }

    public ImmutableArray<LeaderUpgradeDefinition> GetLeaderUpgrades(LordDefinitionId id)
    {
        return leaderUpgrades.TryGetValue(id, out ImmutableArray<LeaderUpgradeDefinition> upgrades) ? upgrades : [];
    }

    public UnitModifierDefinition GetUnitModifier(UnitModifierDefinitionId id)
    {
        if (unitModifiers.TryGetValue(id, out UnitModifierDefinition? definition))
        {
            return definition;
        }

        throw new GameDefinitionNotFoundException(id.ToString(), $"Unit modifier definition '{id}' was not found.");
    }

    public ItemDefinition GetItem(ItemDefinitionId id)
    {
        if (items.TryGetValue(id, out ItemDefinition? definition))
        {
            return definition;
        }

        throw new GameDefinitionNotFoundException(id.ToString(), $"Item definition '{id}' was not found.");
    }

    public ItemDefinition? TryGetItem(ItemDefinitionId id)
    {
        return items.GetValueOrDefault(id);
    }

    public WorldLandmarkDefinition GetLandmark(WorldLandmarkDefinitionId id)
    {
        if (landmarks.TryGetValue(id, out WorldLandmarkDefinition? definition))
        {
            return definition;
        }

        throw new GameDefinitionNotFoundException(id.ToString(), $"Landmark definition '{id}' was not found.");
    }

    public WorldPlayerBuildingDefinition GetPlayerBuilding(WorldPlayerBuildingDefinitionId id)
    {
        if (playerBuildings.TryGetValue(id, out WorldPlayerBuildingDefinition? definition))
        {
            return definition;
        }

        throw new GameDefinitionNotFoundException(id.ToString(), $"Building definition '{id}' was not found.");
    }

    public WorldCityDefinition GetCity(WorldCityDefinitionId id)
    {
        if (cities.TryGetValue(id, out WorldCityDefinition? definition))
        {
            return definition;
        }

        throw new GameDefinitionNotFoundException(id.ToString(), $"City definition '{id}' was not found.");
    }

    public WorldAiAttitudeDefinition GetAiAttitude(WorldAiAttitudeType type)
    {
        if (aiAttitudes.TryGetValue(type, out WorldAiAttitudeDefinition? definition))
        {
            return definition;
        }

        throw new GameDefinitionNotFoundException(type.ToString(), $"AI attitude definition '{type}' was not found.");
    }

    private static IEnumerable<WorldAiAttitudeDefinition> LoadAiAttitudes(GlobalDatabase globalDb)
    {
        foreach (Db.Ai attitude in globalDb.Ais)
        {
            yield return new WorldAiAttitudeDefinition(
                MapAiAttitudeType(attitude.Category),
                attitude.InterestStacksNeutral,
                attitude.InterestStacksRival,
                attitude.InterestStacksPlayer,
                attitude.InterestCitiesNeutral,
                attitude.InterestCitiesRival,
                attitude.InterestCitiesPlayer,
                attitude.InterestBags,
                attitude.InterestRuins,
                attitude.InterestTowers,
                attitude.InterestMerchant,
                attitude.InterestHireUnits,
                attitude.InterestHireMercenaries,
                attitude.InterestHeal,
                attitude.InterestNobleCities,
                attitude.InterestNobleStack,
                attitude.InterestPlantRod,
                attitude.InterestAttackRod,
                attitude.InterestTrainer,
                attitude.DifficultyEasyResourcePercent,
                attitude.DifficultyAverageResourcePercent,
                attitude.DifficultyHardResourcePercent,
                attitude.DifficultyVeryHardResourcePercent,
                attitude.DifficultyEasyExperience,
                attitude.DifficultyAverageExperience,
                attitude.DifficultyHardExperience,
                attitude.DifficultyVeryHardExperience);
        }
    }

    private static WorldAiAttitudeType MapAiAttitudeType(int category)
    {
        return (Db.AiAttitudeType)category switch
        {
            Db.AiAttitudeType.Small => WorldAiAttitudeType.Small,
            Db.AiAttitudeType.Medium => WorldAiAttitudeType.Medium,
            Db.AiAttitudeType.Large => WorldAiAttitudeType.Large,
            Db.AiAttitudeType.Humongous => WorldAiAttitudeType.Humongous,
            Db.AiAttitudeType.SmallNoResource => WorldAiAttitudeType.SmallNoExpansion,
            Db.AiAttitudeType.MediumNoResource => WorldAiAttitudeType.MediumNoExpansion,
            Db.AiAttitudeType.MediumNoResourceRuin => WorldAiAttitudeType.MediumNoExpansionNoRuins
        };
    }

    public WorldRaceDefinition GetRace(WorldRace race)
    {
        if (races.TryGetValue(race, out WorldRaceDefinition? definition))
        {
            return definition;
        }

        throw new GameDefinitionNotFoundException(race.ToString(), $"Race definition '{race}' was not found.");
    }

    public WorldSpellDefinition GetSpell(WorldSpellDefinitionId id)
    {
        if (spells.TryGetValue(id, out WorldSpellDefinition? definition))
        {
            return definition;
        }

        throw new GameDefinitionNotFoundException(id.ToString(), $"Spell definition '{id}' was not found.");
    }

    public WorldThiefActionDefinition GetThiefAction(WorldThiefActionType type)
    {
        if (thiefActions.TryGetValue(type, out WorldThiefActionDefinition? definition))
        {
            return definition;
        }

        throw new GameDefinitionNotFoundException(type.ToString(), $"Thief action definition '{type}' was not found.");
    }

    public WorldThiefActionDefinition? TryGetThiefAction(WorldThiefActionType type)
    {
        return thiefActions.GetValueOrDefault(type);
    }

    public WorldCapitalSceneDefinition? TryGetCapitalScene(WorldRace race)
    {
        return capitalScenes.GetValueOrDefault(race);
    }

    public ScenarioScriptModuleDefinition? TryGetScenarioScriptModule(string name)
    {
        return scenarioScriptModules.GetValueOrDefault(name);
    }

    public IReadOnlyDictionary<WorldSpellDefinitionId, WorldResourceSet> GetSpellResearchCosts(LordDefinitionId id)
    {
        return spellResearchCosts.GetSpellResearchCosts(id);
    }

    private IEnumerable<UnitDefinition> LoadUnits(GlobalDatabase globalDb)
    {
        foreach (Db.Unit unit in globalDb.Units.Values)
        {
            yield return CreateUnit(globalDb, new UnitDefinitionId(unit.UnitId), unit);
        }
    }

    private UnitDefinition CreateUnit(GlobalDatabase globalDb, UnitDefinitionId id, Db.Unit unit)
    {
        UnitAttackDefinition attack = ConvertAttack(globalDb, GetAttack(globalDb, unit.AttackId, id));

        UnitAttackDefinition? secondaryAttack;
        if (unit.Attack2Id is not null)
        {
            secondaryAttack = ConvertAttack(globalDb, GetAttack(globalDb, unit.Attack2Id.Value, id));
        }
        else
        {
            secondaryAttack = null;
        }

        ImmutableArray<UnitWard> wards;
        if (unitWards.TryGetValue(id, out ImmutableArray<UnitWard> values))
        {
            wards = values;
        }
        else
        {
            wards = [];
        }

        if (!globalDb.Races.TryGetValue(unit.RaceId, out Db.Race? race))
        {
            throw new InvalidDataException($"Race '{unit.RaceId}' for unit '{id}' was not found.");
        }

        return new UnitDefinition(
            id,
            new GlobalTextId(unit.NameText),
            new GlobalTextId(unit.DescriptionText),
            new GlobalTextId(unit.AbilityText),
            unit.Hitpoints,
            unit.Armor,
            unit.Regen,
            attack,
            secondaryAttack,
            unit.AttackTwice == true,
            ConvertUnitCategory(unit.UnitCategory),
            ConvertLeaderCategory(unit),
            ConvertRace(race.RaceType),
            ConvertSubrace(unit.SubraceType),
            unit.IsMale == true,
            ConvertDeathAnimation(unit.DeathAnimation),
            unit.SizeSmall != true,
            unit.WaterOnly == true,
            moveAbilities.GetValueOrDefault(id),
            ConvertLeaderStat(unit, unit.Scout),
            ConvertResourceSet(unit.EnrollCost),
            ConvertResourceSet(unit.ReviveCost),
            ConvertResourceSet(unit.HealCost),
            ConvertResourceSet(unit.TrainingCost),
            ConvertOptionalId(unit.EnrollBuildingId, static id => new WorldPlayerBuildingDefinitionId(id)),
            unit.ExperienceKilled,
            unit.ExperienceNext,
            unit.Level,
            ConvertLeaderStat(unit, unit.Leadership),
            ConvertLeaderStat(unit, unit.Negotiate),
            unit.Move,
            unit.Lifetime,
            leaderAbilities.GetValueOrDefault(id),
            ConvertOptionalId(unit.PreviousId, static id => new UnitDefinitionId(id)),
            wards,
            nativeModifiers[id]);
    }

    private static IEnumerable<UnitAttackDefinition> LoadAttacks(GlobalDatabase globalDb)
    {
        foreach (Db.Attack attack in globalDb.Attacks.Values)
        {
            yield return ConvertAttack(globalDb, attack);
        }
    }

    private static IEnumerable<UnitAttackSourceDefinition> LoadAttackSources(GlobalDatabase globalDb)
    {
        foreach (Db.AttackSource source in globalDb.AttackSources.Values)
        {
            yield return new UnitAttackSourceDefinition(
                new UnitAttackSource(source.Id),
                ConvertOptionalId(source.NameText, static id => new GlobalTextId(id)),
                ConvertOptionalColor(source.LightColor),
                ConvertOptionalColor(source.DarkColor));
        }
    }

    private static IEnumerable<UnitDynamicUpgradeDefinition> LoadDynamicUpgrades(GlobalDatabase globalDb)
    {
        foreach (Db.Unit unit in globalDb.Units.Values)
        {
            UnitDynamicUpgrade lowLevelUpgrade = GetDynamicUpgrade(globalDb, unit.DynamicUpgrade1Id);
            UnitDynamicUpgrade highLevelUpgrade = GetDynamicUpgrade(globalDb, unit.DynamicUpgrade2Id);

            yield return new UnitDynamicUpgradeDefinition(
                new UnitDefinitionId(unit.UnitId),
                unit.DynamicUpgradeLevel,
                lowLevelUpgrade,
                highLevelUpgrade);
        }
    }

    private static IEnumerable<UnitModifierDefinition> LoadUnitModifiers(GlobalDatabase globalDb)
    {
        foreach (Db.UnitModifier unitModifier in globalDb.UnitModifiers.Values)
        {
            yield return CreateUnitModifier(globalDb, unitModifier);
        }
    }

    private static UnitModifierDefinition CreateUnitModifier(GlobalDatabase globalDb, Db.UnitModifier unitModifier)
    {
        UnitModifierDefinitionId id = new(unitModifier.ModifierId);
        Db.Id globalModifierId = new(id.Value);

        IReadOnlyList<Db.UnitModifierItem> items = [.. globalDb.UnitModifierItemsByBelongsToId[globalModifierId]];
        IEnumerable<string> descriptions = items.Select(item => item.Description);

        if (unitModifier.DescriptionText is not null)
        {
            descriptions = descriptions.Append(unitModifier.DescriptionText);
        }

        GlobalTextId descriptionTextId = descriptions
            .Select(description => new GlobalTextId(description))
            .Distinct()
            .Single();

        if (items.Any(item => item.Type is Db.UnitModifierItemType.AttackRemoval))
        {
            throw new InvalidDataException("Unit modifier attack removal is invalid.");
        }

        UnitModifierEffects effects = CreateUnitModifierEffects(globalDb, items);
        ImmutableArray<UnitModifierConditionalEffects>.Builder conditionalEffects = ImmutableArray.CreateBuilder<UnitModifierConditionalEffects>();

        foreach (Db.UnitModifierConditionalEffects entry in globalDb.UnitModifierConditionalEffectsByBelongsToId[globalModifierId])
        {
            conditionalEffects.Add(CreateUnitModifierConditionalEffects(globalDb, entry, descriptionTextId));
        }

        ImmutableArray<UnitGroupModifier>.Builder groupModifiers = ImmutableArray.CreateBuilder<UnitGroupModifier>();

        foreach (Db.UnitGroupModifier entry in globalDb.UnitGroupModifiersByBelongsToId[globalModifierId])
        {
            groupModifiers.Add(CreateUnitGroupModifier(globalDb, entry));
        }

        ImmutableArray<UnitWorldModifier>.Builder worldModifiers = ImmutableArray.CreateBuilder<UnitWorldModifier>();

        IEnumerable<Db.UnitWorldModifier> worldEntries = globalDb.UnitWorldModifiersByBelongsToId[globalModifierId];
        int pickCount = 0;

        foreach (Db.UnitWorldModifier entry in worldEntries)
        {
            if (entry.Type is Db.UnitWorldModifierConditionType.Pick)
            {
                pickCount++;
            }
        }

        int pickIndex = 0;

        foreach (Db.UnitWorldModifier entry in worldEntries)
        {
            worldModifiers.Add(CreateUnitWorldModifier(globalDb, entry, pickIndex, pickCount));

            if (entry.Type is Db.UnitWorldModifierConditionType.Pick)
            {
                pickIndex++;
            }
        }

        GlobalTextId? nameTextId;

        if (unitModifier.NameText is not null)
        {
            nameTextId = new GlobalTextId(unitModifier.NameText);
        }
        else
        {
            nameTextId = null;
        }

        return new UnitModifierDefinition(
            id,
            nameTextId,
            descriptionTextId,
            effects,
            conditionalEffects.ToImmutable(),
            groupModifiers.ToImmutable(),
            worldModifiers.ToImmutable());
    }

    private static UnitWorldModifier CreateUnitWorldModifier(
        GlobalDatabase globalDb,
        Db.UnitWorldModifier worldModifier,
        int pickIndex,
        int pickCount)
    {
        if (!globalDb.UnitModifiers.ContainsKey(worldModifier.ModifierId))
        {
            throw new InvalidDataException($"World unit modifier '{worldModifier.ModifierId}' was not found.");
        }

        UnitWorldModifierCondition condition = worldModifier.Type switch
        {
            Db.UnitWorldModifierConditionType.Lord => new UnitWorldModifierCondition.Lord(
                ConvertLordCategory(RequiredField(worldModifier.LordCategory))),
            Db.UnitWorldModifierConditionType.Terrain => new UnitWorldModifierCondition.Terrain(
                ConvertTerrain(RequiredField(worldModifier.Terrain))),
            Db.UnitWorldModifierConditionType.OwnTerrain => new UnitWorldModifierCondition.OwnTerrain(),
            Db.UnitWorldModifierConditionType.Ground =>
                ConvertGroundCondition(RequiredField(worldModifier.Ground)),
            Db.UnitWorldModifierConditionType.Fortification =>
                CreateFortificationCondition(worldModifier),
            Db.UnitWorldModifierConditionType.Ruin => new UnitWorldModifierCondition.Ruin(),
            Db.UnitWorldModifierConditionType.Position => new UnitWorldModifierCondition.Position(
                ConvertPosition(RequiredField(worldModifier.Position))),
            Db.UnitWorldModifierConditionType.Nearby =>
                CreateNearbyCondition(globalDb, worldModifier),
            Db.UnitWorldModifierConditionType.NearbyRuin => new UnitWorldModifierCondition.NearbyRuin(
                RequiredField(worldModifier.Radius)),
            Db.UnitWorldModifierConditionType.NearbyFortification => new UnitWorldModifierCondition.NearbyFortification(
                RequiredField(worldModifier.Radius)),
            Db.UnitWorldModifierConditionType.NearbyResourceNode => new UnitWorldModifierCondition.NearbyResourceNode(
                RequiredField(worldModifier.Radius)),
            Db.UnitWorldModifierConditionType.EquipmentItem =>
                CreateEquipmentItemCondition(globalDb, worldModifier),
            Db.UnitWorldModifierConditionType.EquipmentOccupied => new UnitWorldModifierCondition.EquipmentOccupied(
                ConvertLeaderEquipmentSlots(RequiredField(worldModifier.Slots))),
            Db.UnitWorldModifierConditionType.EquipmentEmpty => new UnitWorldModifierCondition.EquipmentEmpty(
                ConvertLeaderEquipmentSlots(RequiredField(worldModifier.Slots))),
            Db.UnitWorldModifierConditionType.EquipmentValue => new UnitWorldModifierCondition.EquipmentValue(
                ConvertLeaderEquipmentSlots(RequiredField(worldModifier.Slots)),
                RequiredField(worldModifier.Gold)),
            Db.UnitWorldModifierConditionType.Pick => new UnitWorldModifierCondition.Pick(pickIndex, pickCount),
            Db.UnitWorldModifierConditionType.TotalExperience => new UnitWorldModifierCondition.TotalExperience(
                RequiredField(worldModifier.Experience)),
            Db.UnitWorldModifierConditionType.ScenarioVariable => CreateScenarioVariableCondition(globalDb, worldModifier)
        };

        return new UnitWorldModifier(condition, new UnitModifierDefinitionId(worldModifier.ModifierId));
    }

    private static UnitWorldModifierCondition CreateFortificationCondition(Db.UnitWorldModifier worldModifier)
    {
        if (worldModifier.Race is not null)
        {
            return new UnitWorldModifierCondition.Fortification(ConvertRace(worldModifier.Race.Value));
        }
        else
        {
            return new UnitWorldModifierCondition.Fortification(OwnerRace: null);
        }
    }

    private static UnitWorldModifierCondition CreateNearbyCondition(GlobalDatabase globalDb, Db.UnitWorldModifier worldModifier)
    {
        Db.Id modifierId = RequiredField(worldModifier.NearbyModifierId);

        if (!globalDb.UnitModifiers.ContainsKey(modifierId))
        {
            throw new InvalidDataException($"Nearby unit modifier '{modifierId}' was not found.");
        }

        return new UnitWorldModifierCondition.Nearby(
            new UnitModifierDefinitionId(modifierId),
            RequiredField(worldModifier.Radius),
            RequiredField(worldModifier.IsHostile));
    }

    private static UnitWorldModifierCondition CreateEquipmentItemCondition(GlobalDatabase globalDb, Db.UnitWorldModifier worldModifier)
    {
        ImmutableArray<LeaderEquipmentSlot> slots = ConvertLeaderEquipmentSlots(RequiredField(worldModifier.Slots));
        Db.Id itemId = RequiredField(worldModifier.ItemId);

        if (!globalDb.Items.ContainsKey(itemId))
        {
            throw new InvalidDataException($"Equipment item '{itemId}' was not found.");
        }

        return new UnitWorldModifierCondition.EquipmentItem(slots, new ItemDefinitionId(itemId));
    }

    private static UnitWorldModifierCondition CreateScenarioVariableCondition(GlobalDatabase globalDb, Db.UnitWorldModifier worldModifier)
    {
        ImmutableArray<UnitModifierDefinitionId>.Builder ignoredByModifierIds = ImmutableArray.CreateBuilder<UnitModifierDefinitionId>();

        foreach (Db.Id modifierId in worldModifier.IgnoredByModifierIds ?? [])
        {
            if (!globalDb.UnitModifiers.ContainsKey(modifierId))
            {
                throw new InvalidDataException($"Ignoring unit modifier '{modifierId}' was not found.");
            }

            ignoredByModifierIds.Add(new UnitModifierDefinitionId(modifierId));
        }

        return new UnitWorldModifierCondition.ScenarioVariable(RequiredField(worldModifier.VariableName), ignoredByModifierIds.ToImmutable());
    }

    private static ImmutableArray<LeaderEquipmentSlot> ConvertLeaderEquipmentSlots(IReadOnlyList<Db.LeaderEquipmentSlotType> slots)
    {
        ImmutableArray<LeaderEquipmentSlot>.Builder result = ImmutableArray.CreateBuilder<LeaderEquipmentSlot>(slots.Count);

        foreach (Db.LeaderEquipmentSlotType slot in slots)
        {
            result.Add(ConvertLeaderEquipmentSlot(slot));
        }

        return result.MoveToImmutable();
    }

    private static LeaderEquipmentSlot ConvertLeaderEquipmentSlot(Db.LeaderEquipmentSlotType slot)
    {
        return slot switch
        {
            Db.LeaderEquipmentSlotType.Banner => LeaderEquipmentSlot.Banner,
            Db.LeaderEquipmentSlotType.Tome => LeaderEquipmentSlot.Tome,
            Db.LeaderEquipmentSlotType.Battle1 => LeaderEquipmentSlot.Battle1,
            Db.LeaderEquipmentSlotType.Battle2 => LeaderEquipmentSlot.Battle2,
            Db.LeaderEquipmentSlotType.Artifact1 => LeaderEquipmentSlot.Artifact1,
            Db.LeaderEquipmentSlotType.Artifact2 => LeaderEquipmentSlot.Artifact2,
            Db.LeaderEquipmentSlotType.Boots => LeaderEquipmentSlot.Boots
        };
    }

    private static UnitWorldModifierCondition ConvertGroundCondition(Db.GroundType ground)
    {
        return ground switch
        {
            Db.GroundType.Forest => new UnitWorldModifierCondition.Feature(WorldMapFeature.Forest),
            Db.GroundType.Mountain => new UnitWorldModifierCondition.Feature(WorldMapFeature.Mountain),
            Db.GroundType.Water => new UnitWorldModifierCondition.Terrain(WorldMapTerrain.Water),
            Db.GroundType.Plain => throw new InvalidDataException("World unit modifier ground 'Plain' is not supported.")
        };
    }

    private static GridPosition ConvertPosition(int position)
    {
        if (position is < 0 or >= GridPosition.Count)
        {
            throw new InvalidDataException($"World unit modifier position '{position}' is not supported.");
        }

        return GridPositionDecoder.Decode(position);
    }

    private static UnitGroupModifier CreateUnitGroupModifier(GlobalDatabase globalDb, Db.UnitGroupModifier groupModifier)
    {
        if (!globalDb.UnitModifiers.ContainsKey(groupModifier.ModifierId))
        {
            throw new InvalidDataException($"Group unit modifier '{groupModifier.ModifierId}' was not found.");
        }

        foreach (Db.UnitModifierCondition condition in groupModifier.Conditions)
        {
            if (!IsUnitGroupModifierCondition(condition.Type))
            {
                throw new InvalidDataException($"Group unit modifier condition '{condition.Type}' is not supported.");
            }
        }

        UnitGroupModifierType type = groupModifier.Type switch
        {
            Db.UnitGroupModifierType.All => UnitGroupModifierType.All,
            Db.UnitGroupModifierType.Behind => UnitGroupModifierType.Behind,
            Db.UnitGroupModifierType.LineNeighbor => UnitGroupModifierType.LineNeighbor,
            Db.UnitGroupModifierType.Self => UnitGroupModifierType.Self
        };

        return new UnitGroupModifier(
            type,
            new UnitModifierDefinitionId(groupModifier.ModifierId),
            [.. groupModifier.Conditions.Select(condition => ConvertUnitModifierCondition(globalDb, condition))]);
    }

    private static bool IsUnitGroupModifierCondition(Db.UnitModifierConditionType type)
    {
        return type switch
        {
            Db.UnitModifierConditionType.Hitpoints => true,
            Db.UnitModifierConditionType.Level => true,
            Db.UnitModifierConditionType.Small => true,
            Db.UnitModifierConditionType.Large => true,
            Db.UnitModifierConditionType.LeaderCategory => true,
            Db.UnitModifierConditionType.Unit => true,
            Db.UnitModifierConditionType.BehindFrontLine => true,
            Db.UnitModifierConditionType.Transformed => true,
            Db.UnitModifierConditionType.HitpointsPercent => false,
            Db.UnitModifierConditionType.HasModifier => false,
            Db.UnitModifierConditionType.NoModifier => false,
            Db.UnitModifierConditionType.NoLeaderAbility => false,
            Db.UnitModifierConditionType.Armor => false,
            Db.UnitModifierConditionType.Initiative => false,
            Db.UnitModifierConditionType.QuantityDamage => false,
            Db.UnitModifierConditionType.Power => false,
            Db.UnitModifierConditionType.Leadership => false,
            Db.UnitModifierConditionType.AttackClass => false,
            Db.UnitModifierConditionType.AttackReach => false,
            Db.UnitModifierConditionType.AttackSource => false,
            Db.UnitModifierConditionType.SecondaryAttackClass => false,
            Db.UnitModifierConditionType.NoSecondaryAttack => false
        };
    }

    private static bool IsUnitModifierConditionalEffectCondition(Db.UnitModifierConditionType type)
    {
        return type switch
        {
            Db.UnitModifierConditionType.HitpointsPercent => true,
            Db.UnitModifierConditionType.Level => true,
            Db.UnitModifierConditionType.Hitpoints => true,
            Db.UnitModifierConditionType.Small => true,
            Db.UnitModifierConditionType.Large => true,
            Db.UnitModifierConditionType.LeaderCategory => true,
            Db.UnitModifierConditionType.Unit => true,
            Db.UnitModifierConditionType.HasModifier => true,
            Db.UnitModifierConditionType.Armor => true,
            Db.UnitModifierConditionType.Initiative => true,
            Db.UnitModifierConditionType.QuantityDamage => true,
            Db.UnitModifierConditionType.Power => true,
            Db.UnitModifierConditionType.Leadership => true,
            Db.UnitModifierConditionType.NoModifier => true,
            Db.UnitModifierConditionType.NoLeaderAbility => true,
            Db.UnitModifierConditionType.AttackClass => true,
            Db.UnitModifierConditionType.AttackReach => true,
            Db.UnitModifierConditionType.AttackSource => true,
            Db.UnitModifierConditionType.SecondaryAttackClass => true,
            Db.UnitModifierConditionType.NoSecondaryAttack => true,
            Db.UnitModifierConditionType.BehindFrontLine => false,
            Db.UnitModifierConditionType.Transformed => false
        };
    }

    private static UnitModifierConditionalEffects CreateUnitModifierConditionalEffects(
        GlobalDatabase globalDb,
        Db.UnitModifierConditionalEffects conditionalEffects,
        GlobalTextId descriptionTextId)
    {
        foreach (Db.UnitModifierCondition condition in conditionalEffects.Conditions)
        {
            if (!IsUnitModifierConditionalEffectCondition(condition.Type))
            {
                throw new InvalidDataException($"Unit modifier condition '{condition.Type}' is not supported.");
            }
        }

        ImmutableArray<UnitModifierCondition> conditions = [.. conditionalEffects.Conditions.Select(condition => ConvertUnitModifierCondition(globalDb, condition))];
        List<Db.UnitModifierItem> items = [];

        foreach (Db.UnitModifierConditionalEffect effect in conditionalEffects.Effects)
        {
            if (!IsUnitModifierConditionalEffect(effect.Type))
            {
                throw new InvalidDataException($"Unit modifier conditional effect '{effect.Type}' is not supported.");
            }

            if (conditionalEffects.IsSecondaryAttack && !IsUnitModifierSecondaryAttackEffect(effect.Type))
            {
                throw new InvalidDataException($"Unit modifier secondary attack effect '{effect.Type}' is not supported.");
            }

            if (conditionalEffects.IsWoundScaled && !IsUnitModifierWoundScaledEffect(effect.Type))
            {
                throw new InvalidDataException($"Unit modifier wound scaled effect '{effect.Type}' is not supported.");
            }

            if (effect.Type is Db.UnitModifierItemType.AttackRemoval && !conditionalEffects.IsSecondaryAttack)
            {
                throw new InvalidDataException("Unit modifier attack removal is invalid.");
            }

            if (effect.Type is Db.UnitModifierItemType.Leadership && conditions.Any(DependsOnHitpoints))
            {
                throw new InvalidDataException("Unit modifier conditional effect is invalid.");
            }

            items.Add(new Db.UnitModifierItem(
                conditionalEffects.BelongsToId,
                descriptionTextId.Value,
                effect.Type,
                effect.Percent,
                effect.Number,
                Ability: null,
                effect.Immunity,
                effect.ImmunityType,
                Move: null,
                effect.ImmunityClass,
                effect.ImmunityClassType,
                effect.CriticalHitDamage,
                effect.CriticalHitPower,
                effect.AttackSource,
                effect.AttackReach,
                effect.AttackInfinite,
                effect.AttackTwice,
                effect.AttackClass,
                effect.AttackId,
                effect.AttackConversion,
                effect.Compound,
                effect.ModifierId));
        }

        return new UnitModifierConditionalEffects(
            conditions,
            CreateUnitModifierEffects(globalDb, items),
            conditionalEffects.IsSecondaryAttack,
            conditionalEffects.IsWoundScaled);
    }

    private static bool DependsOnHitpoints(UnitModifierCondition condition)
    {
        return condition switch
        {
            UnitModifierCondition.HitpointsPercent => true,
            UnitModifierCondition.Hitpoints => true,
            UnitModifierCondition.Armor => true,
            UnitModifierCondition.Initiative => true,
            UnitModifierCondition.Damage => true,
            UnitModifierCondition.Accuracy => true,
            UnitModifierCondition.Leadership => true,
            UnitModifierCondition.AttackClass => true,
            UnitModifierCondition.AttackReach => true,
            UnitModifierCondition.AttackSource => true,
            UnitModifierCondition.SecondaryAttackClass => true,
            UnitModifierCondition.NoSecondaryAttack => true,
            UnitModifierCondition.Level => false,
            UnitModifierCondition.Size => false,
            UnitModifierCondition.LeaderCategory => false,
            UnitModifierCondition.Unit => false,
            UnitModifierCondition.HasModifier => false,
            UnitModifierCondition.NoModifier => false,
            UnitModifierCondition.NoLeaderAbility => false,
            UnitModifierCondition.BehindFrontLine => false,
            UnitModifierCondition.Transformed => false
        };
    }

    private static bool IsUnitModifierConditionalEffect(Db.UnitModifierItemType type)
    {
        return type switch
        {
            Db.UnitModifierItemType.Hitpoints => true,
            Db.UnitModifierItemType.Armor => true,
            Db.UnitModifierItemType.Initiative => true,
            Db.UnitModifierItemType.QuantityDamage => true,
            Db.UnitModifierItemType.Power => true,
            Db.UnitModifierItemType.Regeneration => true,
            Db.UnitModifierItemType.AttackDrain => true,
            Db.UnitModifierItemType.MoveAbility => false,
            Db.UnitModifierItemType.MoveAbilityRemoval => false,
            Db.UnitModifierItemType.QuantityTarget => false,
            Db.UnitModifierItemType.VisionRadius => false,
            Db.UnitModifierItemType.Leadership => true,
            Db.UnitModifierItemType.MoveAllowance => true,
            Db.UnitModifierItemType.LeaderAbility => false,
            Db.UnitModifierItemType.Immunity => true,
            Db.UnitModifierItemType.ImmunityClass => true,
            Db.UnitModifierItemType.ImmunityDowngrade => true,
            Db.UnitModifierItemType.FastRetreat => false,
            Db.UnitModifierItemType.LowerCost => false,
            Db.UnitModifierItemType.LowerHealCost => false,
            Db.UnitModifierItemType.LowerReviveCost => false,
            Db.UnitModifierItemType.QuantityHeal => true,
            Db.UnitModifierItemType.ExperienceKilled => true,
            Db.UnitModifierItemType.ExperienceNextLevel => true,
            Db.UnitModifierItemType.ExperienceGained => true,
            Db.UnitModifierItemType.CriticalHit => true,
            Db.UnitModifierItemType.CriticalHitDamage => true,
            Db.UnitModifierItemType.CriticalHitPower => true,
            Db.UnitModifierItemType.MaxCriticalHitDamage => true,
            Db.UnitModifierItemType.Negotiate => false,
            Db.UnitModifierItemType.ReduceLevelExperience => true,
            Db.UnitModifierItemType.ReduceLevelCount => true,
            Db.UnitModifierItemType.ReduceLevelResistance => true,
            Db.UnitModifierItemType.AttackSource => true,
            Db.UnitModifierItemType.AttackReach => true,
            Db.UnitModifierItemType.AttackDamageRatio => true,
            Db.UnitModifierItemType.AttackDamageRatioBonus => true,
            Db.UnitModifierItemType.AttackDamageRatioRepeat => true,
            Db.UnitModifierItemType.AttackInfinite => true,
            Db.UnitModifierItemType.AttackInfiniteChance => true,
            Db.UnitModifierItemType.AttackLevel => true,
            Db.UnitModifierItemType.ModifierChance => true,
            Db.UnitModifierItemType.AttackWard => true,
            Db.UnitModifierItemType.ModifierPick => true,
            Db.UnitModifierItemType.AttackClass => true,
            Db.UnitModifierItemType.AttackRemoval => true,
            Db.UnitModifierItemType.AttackTwice => true,
            Db.UnitModifierItemType.AttackProtection => true,
            Db.UnitModifierItemType.IgnoreAttackProtection => true,
            Db.UnitModifierItemType.Intimidation => true,
            Db.UnitModifierItemType.AttackStatusUnits => true,
            Db.UnitModifierItemType.AttackChancePick => true,
            Db.UnitModifierItemType.AttackWoundChancePick => true,
            Db.UnitModifierItemType.SummonLevel => true,
            Db.UnitModifierItemType.WeakenSpellResistance => false,
            Db.UnitModifierItemType.BoostSpellStrength => false,
            Db.UnitModifierItemType.Attack => true,
            Db.UnitModifierItemType.AttackConversion => true,
            Db.UnitModifierItemType.DoppelgangerLevel => true,
            Db.UnitModifierItemType.TransformSelfLevel => true,
            Db.UnitModifierItemType.SummonExperience => true,
            Db.UnitModifierItemType.DoppelgangerExperience => true,
            Db.UnitModifierItemType.TransformSelfExperience => true
        };
    }

    private static bool IsUnitModifierSecondaryAttackEffect(Db.UnitModifierItemType type)
    {
        return type switch
        {
            Db.UnitModifierItemType.Hitpoints => false,
            Db.UnitModifierItemType.Armor => false,
            Db.UnitModifierItemType.Initiative => false,
            Db.UnitModifierItemType.QuantityDamage => true,
            Db.UnitModifierItemType.Power => true,
            Db.UnitModifierItemType.Regeneration => false,
            Db.UnitModifierItemType.AttackDrain => true,
            Db.UnitModifierItemType.MoveAbility => false,
            Db.UnitModifierItemType.MoveAbilityRemoval => false,
            Db.UnitModifierItemType.QuantityTarget => false,
            Db.UnitModifierItemType.VisionRadius => false,
            Db.UnitModifierItemType.Leadership => false,
            Db.UnitModifierItemType.MoveAllowance => false,
            Db.UnitModifierItemType.LeaderAbility => false,
            Db.UnitModifierItemType.Immunity => false,
            Db.UnitModifierItemType.ImmunityClass => false,
            Db.UnitModifierItemType.ImmunityDowngrade => false,
            Db.UnitModifierItemType.FastRetreat => false,
            Db.UnitModifierItemType.LowerCost => false,
            Db.UnitModifierItemType.LowerHealCost => false,
            Db.UnitModifierItemType.LowerReviveCost => false,
            Db.UnitModifierItemType.QuantityHeal => true,
            Db.UnitModifierItemType.ExperienceKilled => false,
            Db.UnitModifierItemType.ExperienceNextLevel => false,
            Db.UnitModifierItemType.ExperienceGained => false,
            Db.UnitModifierItemType.CriticalHit => true,
            Db.UnitModifierItemType.CriticalHitDamage => true,
            Db.UnitModifierItemType.CriticalHitPower => true,
            Db.UnitModifierItemType.MaxCriticalHitDamage => true,
            Db.UnitModifierItemType.Negotiate => false,
            Db.UnitModifierItemType.ReduceLevelExperience => false,
            Db.UnitModifierItemType.ReduceLevelCount => false,
            Db.UnitModifierItemType.ReduceLevelResistance => false,
            Db.UnitModifierItemType.AttackSource => true,
            Db.UnitModifierItemType.AttackReach => false,
            Db.UnitModifierItemType.AttackDamageRatio => true,
            Db.UnitModifierItemType.AttackDamageRatioBonus => true,
            Db.UnitModifierItemType.AttackDamageRatioRepeat => true,
            Db.UnitModifierItemType.AttackInfinite => true,
            Db.UnitModifierItemType.AttackInfiniteChance => true,
            Db.UnitModifierItemType.AttackLevel => true,
            Db.UnitModifierItemType.ModifierChance => false,
            Db.UnitModifierItemType.AttackWard => false,
            Db.UnitModifierItemType.ModifierPick => false,
            Db.UnitModifierItemType.AttackClass => true,
            Db.UnitModifierItemType.AttackRemoval => true,
            Db.UnitModifierItemType.AttackTwice => false,
            Db.UnitModifierItemType.AttackProtection => false,
            Db.UnitModifierItemType.IgnoreAttackProtection => false,
            Db.UnitModifierItemType.Intimidation => false,
            Db.UnitModifierItemType.AttackStatusUnits => false,
            Db.UnitModifierItemType.AttackChancePick => false,
            Db.UnitModifierItemType.AttackWoundChancePick => false,
            Db.UnitModifierItemType.SummonLevel => false,
            Db.UnitModifierItemType.WeakenSpellResistance => false,
            Db.UnitModifierItemType.BoostSpellStrength => false,
            Db.UnitModifierItemType.Attack => true,
            Db.UnitModifierItemType.AttackConversion => false,
            Db.UnitModifierItemType.DoppelgangerLevel => false,
            Db.UnitModifierItemType.TransformSelfLevel => false,
            Db.UnitModifierItemType.SummonExperience => false,
            Db.UnitModifierItemType.DoppelgangerExperience => false,
            Db.UnitModifierItemType.TransformSelfExperience => false
        };
    }

    private static bool IsUnitModifierWoundScaledEffect(Db.UnitModifierItemType type)
    {
        return type switch
        {
            Db.UnitModifierItemType.Hitpoints => false,
            Db.UnitModifierItemType.Armor => true,
            Db.UnitModifierItemType.Initiative => true,
            Db.UnitModifierItemType.QuantityDamage => true,
            Db.UnitModifierItemType.Power => true,
            Db.UnitModifierItemType.Regeneration => true,
            Db.UnitModifierItemType.AttackDrain => true,
            Db.UnitModifierItemType.MoveAbility => false,
            Db.UnitModifierItemType.MoveAbilityRemoval => false,
            Db.UnitModifierItemType.QuantityTarget => false,
            Db.UnitModifierItemType.VisionRadius => false,
            Db.UnitModifierItemType.Leadership => false,
            Db.UnitModifierItemType.MoveAllowance => true,
            Db.UnitModifierItemType.LeaderAbility => false,
            Db.UnitModifierItemType.Immunity => false,
            Db.UnitModifierItemType.ImmunityClass => false,
            Db.UnitModifierItemType.ImmunityDowngrade => false,
            Db.UnitModifierItemType.FastRetreat => false,
            Db.UnitModifierItemType.LowerCost => false,
            Db.UnitModifierItemType.LowerHealCost => false,
            Db.UnitModifierItemType.LowerReviveCost => false,
            Db.UnitModifierItemType.QuantityHeal => true,
            Db.UnitModifierItemType.ExperienceKilled => true,
            Db.UnitModifierItemType.ExperienceNextLevel => true,
            Db.UnitModifierItemType.ExperienceGained => true,
            Db.UnitModifierItemType.CriticalHit => false,
            Db.UnitModifierItemType.CriticalHitDamage => true,
            Db.UnitModifierItemType.CriticalHitPower => true,
            Db.UnitModifierItemType.MaxCriticalHitDamage => false,
            Db.UnitModifierItemType.Negotiate => false,
            Db.UnitModifierItemType.ReduceLevelExperience => true,
            Db.UnitModifierItemType.ReduceLevelCount => true,
            Db.UnitModifierItemType.ReduceLevelResistance => true,
            Db.UnitModifierItemType.AttackSource => false,
            Db.UnitModifierItemType.AttackReach => false,
            Db.UnitModifierItemType.AttackDamageRatio => false,
            Db.UnitModifierItemType.AttackDamageRatioBonus => false,
            Db.UnitModifierItemType.AttackDamageRatioRepeat => false,
            Db.UnitModifierItemType.AttackInfinite => false,
            Db.UnitModifierItemType.AttackInfiniteChance => false,
            Db.UnitModifierItemType.AttackLevel => false,
            Db.UnitModifierItemType.ModifierChance => false,
            Db.UnitModifierItemType.AttackWard => false,
            Db.UnitModifierItemType.ModifierPick => false,
            Db.UnitModifierItemType.AttackClass => false,
            Db.UnitModifierItemType.AttackRemoval => false,
            Db.UnitModifierItemType.AttackTwice => false,
            Db.UnitModifierItemType.AttackProtection => true,
            Db.UnitModifierItemType.IgnoreAttackProtection => false,
            Db.UnitModifierItemType.Intimidation => false,
            Db.UnitModifierItemType.AttackStatusUnits => false,
            Db.UnitModifierItemType.AttackChancePick => false,
            Db.UnitModifierItemType.AttackWoundChancePick => false,
            Db.UnitModifierItemType.SummonLevel => true,
            Db.UnitModifierItemType.WeakenSpellResistance => false,
            Db.UnitModifierItemType.BoostSpellStrength => false,
            Db.UnitModifierItemType.Attack => false,
            Db.UnitModifierItemType.AttackConversion => false,
            Db.UnitModifierItemType.DoppelgangerLevel => true,
            Db.UnitModifierItemType.TransformSelfLevel => true,
            Db.UnitModifierItemType.SummonExperience => true,
            Db.UnitModifierItemType.DoppelgangerExperience => true,
            Db.UnitModifierItemType.TransformSelfExperience => true
        };
    }

    private static UnitModifierCondition ConvertUnitModifierCondition(GlobalDatabase globalDb, Db.UnitModifierCondition condition)
    {
        return condition.Type switch
        {
            Db.UnitModifierConditionType.HitpointsPercent => new UnitModifierCondition.HitpointsPercent(
                ConvertUnitModifierComparisonType(RequiredField(condition.Comparison)),
                RequiredField(condition.Value)),
            Db.UnitModifierConditionType.Hitpoints => new UnitModifierCondition.Hitpoints(
                ConvertUnitModifierComparisonType(RequiredField(condition.Comparison)),
                RequiredField(condition.Value)),
            Db.UnitModifierConditionType.Level => new UnitModifierCondition.Level(
                ConvertUnitModifierComparisonType(RequiredField(condition.Comparison)),
                RequiredField(condition.Value)),
            Db.UnitModifierConditionType.Small => new UnitModifierCondition.Size(IsLarge: false),
            Db.UnitModifierConditionType.Large => new UnitModifierCondition.Size(IsLarge: true),
            Db.UnitModifierConditionType.LeaderCategory => new UnitModifierCondition.LeaderCategory(
                RequiredField(ConvertLeaderType(condition.LeaderCategory))),
            Db.UnitModifierConditionType.Unit => new UnitModifierCondition.Unit(
                new UnitDefinitionId(RequiredField(condition.UnitId))),
            Db.UnitModifierConditionType.HasModifier => new UnitModifierCondition.HasModifier(
                new UnitModifierDefinitionId(RequiredField(condition.ModifierId))),
            Db.UnitModifierConditionType.Armor => new UnitModifierCondition.Armor(
                ConvertUnitModifierComparisonType(RequiredField(condition.Comparison)),
                RequiredField(condition.Value)),
            Db.UnitModifierConditionType.Initiative => new UnitModifierCondition.Initiative(
                ConvertUnitModifierComparisonType(RequiredField(condition.Comparison)),
                RequiredField(condition.Value)),
            Db.UnitModifierConditionType.QuantityDamage => new UnitModifierCondition.Damage(
                ConvertUnitModifierComparisonType(RequiredField(condition.Comparison)),
                RequiredField(condition.Value)),
            Db.UnitModifierConditionType.Power => new UnitModifierCondition.Accuracy(
                ConvertUnitModifierComparisonType(RequiredField(condition.Comparison)),
                RequiredField(condition.Value)),
            Db.UnitModifierConditionType.Leadership => new UnitModifierCondition.Leadership(
                ConvertUnitModifierComparisonType(RequiredField(condition.Comparison)),
                RequiredField(condition.Value)),
            Db.UnitModifierConditionType.NoModifier => new UnitModifierCondition.NoModifier(
                new UnitModifierDefinitionId(RequiredField(condition.ModifierId))),
            Db.UnitModifierConditionType.NoLeaderAbility => new UnitModifierCondition.NoLeaderAbility(
                ConvertLeaderAbility(RequiredField(condition.Ability))),
            Db.UnitModifierConditionType.AttackClass => new UnitModifierCondition.AttackClass(
                ConvertAttackType(RequiredField(condition.AttackClass))),
            Db.UnitModifierConditionType.AttackReach => new UnitModifierCondition.AttackReach(
                ConvertAttackReach(globalDb, RequiredField(condition.AttackReach))),
            Db.UnitModifierConditionType.AttackSource => ConvertUnitModifierAttackSourceCondition(globalDb, RequiredField(condition.AttackSource)),
            Db.UnitModifierConditionType.SecondaryAttackClass => new UnitModifierCondition.SecondaryAttackClass(
                ConvertAttackType(RequiredField(condition.AttackClass))),
            Db.UnitModifierConditionType.NoSecondaryAttack => new UnitModifierCondition.NoSecondaryAttack(),
            Db.UnitModifierConditionType.BehindFrontLine => new UnitModifierCondition.BehindFrontLine(),
            Db.UnitModifierConditionType.Transformed => new UnitModifierCondition.Transformed()
        };
    }

    private static UnitModifierCondition.AttackSource ConvertUnitModifierAttackSourceCondition(GlobalDatabase globalDb, int sourceId)
    {
        Db.AttackSource source = globalDb.AttackSources[sourceId];

        return new UnitModifierCondition.AttackSource(new UnitAttackSource(source.Id));
    }

    private static UnitModifierCondition.ComparisonType ConvertUnitModifierComparisonType(Db.UnitModifierComparisonType type)
    {
        return type switch
        {
            Db.UnitModifierComparisonType.Less => UnitModifierCondition.ComparisonType.Less,
            Db.UnitModifierComparisonType.LessOrEqual => UnitModifierCondition.ComparisonType.LessOrEqual,
            Db.UnitModifierComparisonType.Greater => UnitModifierCondition.ComparisonType.Greater,
            Db.UnitModifierComparisonType.GreaterOrEqual => UnitModifierCondition.ComparisonType.GreaterOrEqual
        };
    }

    private static UnitModifierEffects CreateUnitModifierEffects(GlobalDatabase globalDb, IReadOnlyList<Db.UnitModifierItem> items)
    {
        UnitModifierEffects effects = new(
            MoveAbility: UnitMoveAbility.None,
            RemovedMoveAbility: UnitMoveAbility.None,
            MaxMovement: default,
            Leadership: default,
            VisionRadius: default,
            Negotiate: default,
            Hitpoints: default,
            RegenerationPercent: 0,
            Armor: default,
            Initiative: default,
            ExperienceKilled: default,
            ExperienceNextLevel: default,
            ExperienceGainedPercent: 0,
            Damage: default,
            Accuracy: default,
            Heal: default,
            DrainPercent: 0,
            CriticalHit: null,
            CriticalHitDamagePercent: 0,
            CriticalHitAccuracy: 0,
            MaxCriticalHitDamagePercent: 0,
            ReduceLevelExperience: 0,
            ReduceLevelCount: 0,
            ReduceLevelResistancePercent: 0,
            AttackId: null,
            RemoveSecondaryAttack: false,
            AttackType: null,
            AttackConversion: null,
            AttackSource: null,
            AttackReach: null,
            AttackDamageRatioPercent: null,
            AttackDamageRatioBonus: 0,
            RepeatAttackDamageRatio: false,
            AttackIsInfinite: null,
            AttackInfiniteChancePercent: 0,
            AttackLevelBonus: 0,
            AttacksTwice: null,
            AttackProtectionPercent: 0,
            IgnoreAttackProtection: false,
            CanBeIntimidated: false,
            AttackStatusUnits: [],
            AttackWardModifierIds: [],
            ModifierChances: [],
            PickModifierIds: [],
            AttackChancePickPercent: 0,
            AttackWoundChancePickPercent: 0,
            SummonLevelBonus: 0,
            DoppelgangerLevelBonus: 0,
            TransformSelfLevelBonus: 0,
            SummonExperiencePercent: 0,
            DoppelgangerExperiencePercent: 0,
            TransformSelfExperiencePercent: 0,
            WeakenSpellResistancePercent: 0,
            BoostSpellStrengthPercent: 0,
            FastRetreat: false,
            PurchaseDiscountPercent: 0,
            HealDiscountPercent: 0,
            ReviveDiscountPercent: 0,
            LeaderAbilities: LeaderAbility.None,
            DowngradedWardSources: [],
            Wards: []);

        foreach (Db.UnitModifierItem item in items)
        {
            effects = item.Type switch
            {
                Db.UnitModifierItemType.MoveAbility => ApplyMovement(effects, item.Move),
                Db.UnitModifierItemType.MoveAbilityRemoval => RemoveMovement(effects, item.Move),
                Db.UnitModifierItemType.Hitpoints => effects with { Hitpoints = AddHitpoints(effects.Hitpoints, item) },
                Db.UnitModifierItemType.Armor => effects with { Armor = AddStat(effects.Armor, item) },
                Db.UnitModifierItemType.Initiative => effects with { Initiative = AddStat(effects.Initiative, item) },
                Db.UnitModifierItemType.QuantityDamage => effects with { Damage = AddStat(effects.Damage, item) },
                Db.UnitModifierItemType.Power => effects with { Accuracy = AddStat(effects.Accuracy, item) },
                Db.UnitModifierItemType.QuantityTarget => effects,
                Db.UnitModifierItemType.VisionRadius => effects with { VisionRadius = AddStat(effects.VisionRadius, item) },
                Db.UnitModifierItemType.Negotiate => effects with { Negotiate = AddStat(effects.Negotiate, item) },
                Db.UnitModifierItemType.Leadership => effects with { Leadership = AddStat(effects.Leadership, item) },
                Db.UnitModifierItemType.MoveAllowance => effects with { MaxMovement = AddStat(effects.MaxMovement, item) },
                Db.UnitModifierItemType.LeaderAbility => AddLeaderAbility(effects, item),
                Db.UnitModifierItemType.Immunity => AddSourceWard(globalDb, effects, item),
                Db.UnitModifierItemType.Regeneration => effects with { RegenerationPercent = GetWholePercent(item) },
                Db.UnitModifierItemType.ImmunityClass => AddClassWard(effects, item),
                Db.UnitModifierItemType.ImmunityDowngrade => AddDowngradedWardSource(globalDb, effects, item),
                Db.UnitModifierItemType.AttackDrain => effects with { DrainPercent = effects.DrainPercent + GetWholePercent(item) },
                Db.UnitModifierItemType.FastRetreat => effects with { FastRetreat = true },
                Db.UnitModifierItemType.LowerCost => AddPurchaseDiscount(effects, item),
                Db.UnitModifierItemType.LowerHealCost => effects with { HealDiscountPercent = effects.HealDiscountPercent + GetWholePercent(item) },
                Db.UnitModifierItemType.LowerReviveCost => effects with { ReviveDiscountPercent = effects.ReviveDiscountPercent + GetWholePercent(item) },
                Db.UnitModifierItemType.QuantityHeal => effects with { Heal = AddStat(effects.Heal, item) },
                Db.UnitModifierItemType.ExperienceKilled => effects with { ExperienceKilled = AddStat(effects.ExperienceKilled, item) },
                Db.UnitModifierItemType.ExperienceNextLevel => effects with { ExperienceNextLevel = AddStat(effects.ExperienceNextLevel, item) },
                Db.UnitModifierItemType.ExperienceGained => effects with { ExperienceGainedPercent = effects.ExperienceGainedPercent + GetWholePercent(item) },
                Db.UnitModifierItemType.CriticalHit => effects with { CriticalHit = new UnitCriticalHit(item.CriticalHitDamage, item.CriticalHitPower) },
                Db.UnitModifierItemType.CriticalHitDamage => effects with { CriticalHitDamagePercent = effects.CriticalHitDamagePercent + GetWholePercent(item) },
                Db.UnitModifierItemType.CriticalHitPower => effects with { CriticalHitAccuracy = effects.CriticalHitAccuracy + (item.Number ?? 0) },
                Db.UnitModifierItemType.MaxCriticalHitDamage => effects with { MaxCriticalHitDamagePercent = effects.MaxCriticalHitDamagePercent + GetWholePercent(item) },
                Db.UnitModifierItemType.ReduceLevelExperience => effects with { ReduceLevelExperience = effects.ReduceLevelExperience + (item.Number ?? 0) },
                Db.UnitModifierItemType.ReduceLevelCount => effects with { ReduceLevelCount = effects.ReduceLevelCount + (item.Number ?? 0) },
                Db.UnitModifierItemType.ReduceLevelResistance => effects with { ReduceLevelResistancePercent = effects.ReduceLevelResistancePercent + GetWholePercent(item) },
                Db.UnitModifierItemType.AttackSource => SetAttackSource(globalDb, effects, item),
                Db.UnitModifierItemType.AttackReach => SetAttackReach(globalDb, effects, item),
                Db.UnitModifierItemType.AttackDamageRatio => SetAttackDamageRatio(effects, item),
                Db.UnitModifierItemType.AttackDamageRatioBonus => effects with { AttackDamageRatioBonus = effects.AttackDamageRatioBonus + GetWholePercent(item) },
                Db.UnitModifierItemType.AttackDamageRatioRepeat => effects with { RepeatAttackDamageRatio = true },
                Db.UnitModifierItemType.AttackInfinite => SetAttackInfinite(effects, item),
                Db.UnitModifierItemType.AttackInfiniteChance => effects with { AttackInfiniteChancePercent = effects.AttackInfiniteChancePercent + GetWholePercent(item) },
                Db.UnitModifierItemType.AttackLevel => effects with { AttackLevelBonus = effects.AttackLevelBonus + (item.Number ?? 0) },
                Db.UnitModifierItemType.AttackTwice => SetAttackTwice(effects, item),
                Db.UnitModifierItemType.AttackProtection => effects with { AttackProtectionPercent = effects.AttackProtectionPercent + GetWholePercent(item) },
                Db.UnitModifierItemType.IgnoreAttackProtection => effects with { IgnoreAttackProtection = true },
                Db.UnitModifierItemType.Intimidation => effects with { CanBeIntimidated = true },
                Db.UnitModifierItemType.AttackStatusUnits => AddAttackStatusUnits(effects, item),
                Db.UnitModifierItemType.ModifierChance => AddModifierChance(effects, item),
                Db.UnitModifierItemType.AttackWard => AddAttackWard(effects, item),
                Db.UnitModifierItemType.ModifierPick => AddModifierPick(effects, item),
                Db.UnitModifierItemType.AttackClass => SetAttackType(effects, item),
                Db.UnitModifierItemType.AttackChancePick => effects with { AttackChancePickPercent = effects.AttackChancePickPercent + GetWholePercent(item) },
                Db.UnitModifierItemType.AttackWoundChancePick => effects with { AttackWoundChancePickPercent = effects.AttackWoundChancePickPercent + GetWholePercent(item) },
                Db.UnitModifierItemType.SummonLevel => effects with { SummonLevelBonus = effects.SummonLevelBonus + (item.Number ?? 0) },
                Db.UnitModifierItemType.WeakenSpellResistance => effects with { WeakenSpellResistancePercent = effects.WeakenSpellResistancePercent + GetWholePercent(item) },
                Db.UnitModifierItemType.BoostSpellStrength => effects with { BoostSpellStrengthPercent = effects.BoostSpellStrengthPercent + GetWholePercent(item) },
                Db.UnitModifierItemType.Attack => SetAttack(globalDb, effects, item),
                Db.UnitModifierItemType.AttackRemoval => effects with { AttackId = null, RemoveSecondaryAttack = true },
                Db.UnitModifierItemType.AttackConversion => SetAttackConversion(effects, item),
                Db.UnitModifierItemType.DoppelgangerLevel => effects with { DoppelgangerLevelBonus = effects.DoppelgangerLevelBonus + (item.Number ?? 0) },
                Db.UnitModifierItemType.TransformSelfLevel => effects with { TransformSelfLevelBonus = effects.TransformSelfLevelBonus + (item.Number ?? 0) },
                Db.UnitModifierItemType.SummonExperience => effects with { SummonExperiencePercent = effects.SummonExperiencePercent + GetWholePercent(item) },
                Db.UnitModifierItemType.DoppelgangerExperience => effects with { DoppelgangerExperiencePercent = effects.DoppelgangerExperiencePercent + GetWholePercent(item) },
                Db.UnitModifierItemType.TransformSelfExperience => effects with { TransformSelfExperiencePercent = effects.TransformSelfExperiencePercent + GetWholePercent(item) }
            };
        }

        return effects;

        static UnitModifierEffects ApplyMovement(UnitModifierEffects effects, Db.GroundType? move)
        {
            if (move is not null)
            {
                return effects with
                {
                    MoveAbility = effects.MoveAbility | ConvertMoveAbility(move.Value)
                };
            }
            else
            {
                return effects;
            }
        }

        static UnitModifierEffects RemoveMovement(UnitModifierEffects effects, Db.GroundType? move)
        {
            return effects with
            {
                RemovedMoveAbility = effects.RemovedMoveAbility | ConvertMoveAbility(RequiredField(move))
            };
        }

        static int GetWholePercent(Db.UnitModifierItem item)
        {
            decimal percent = item.Percent ?? 0;
            if (percent != decimal.Truncate(percent))
            {
                throw new InvalidDataException("Unit modifier percent is invalid.");
            }

            return (int)percent;
        }

        static UnitStatModifier AddStat(UnitStatModifier modifier, Db.UnitModifierItem item)
        {
            UnitStatModifier result = modifier with { Flat = modifier.Flat + (item.Number ?? 0) };

            if (item.Compound is true)
            {
                return AddCompound(result, GetWholePercent(item));
            }
            else
            {
                return result with { Percent = result.Percent + (item.Percent ?? 0) };
            }
        }

        static UnitStatModifier AddCompound(UnitStatModifier modifier, int percent)
        {
            if (modifier.CompoundPercent != 0)
            {
                throw new InvalidDataException("Unit modifier compound is invalid.");
            }

            return modifier with { CompoundPercent = percent };
        }

        static UnitStatModifier AddHitpoints(UnitStatModifier modifier, Db.UnitModifierItem item)
        {
            if (item.Percent is null || item.Number is null)
            {
                throw new InvalidDataException("Unit modifier hitpoints is incomplete.");
            }

            bool isPercent = item.Number == 1;
            if (isPercent && item.Compound is true)
            {
                return AddCompound(modifier, GetWholePercent(item));
            }
            else if (isPercent)
            {
                return modifier with { Percent = modifier.Percent + item.Percent.Value };
            }
            else if (item.Compound is true)
            {
                throw new InvalidDataException("Unit modifier compound is invalid.");
            }
            else
            {
                return modifier with { Flat = modifier.Flat + GetWholePercent(item) };
            }
        }

        static UnitModifierEffects AddLeaderAbility(UnitModifierEffects effects, Db.UnitModifierItem item)
        {
            if (item.Ability is null)
            {
                throw new InvalidDataException("Unit modifier leader ability is incomplete.");
            }

            return effects with
            {
                LeaderAbilities = effects.LeaderAbilities | ConvertLeaderAbility(item.Ability.Value)
            };
        }

        static UnitModifierEffects AddSourceWard(GlobalDatabase globalDb, UnitModifierEffects effects, Db.UnitModifierItem item)
        {
            if (item.Immunity is null || item.ImmunityType is null)
            {
                throw new InvalidDataException("Unit modifier source immunity is incomplete.");
            }

            Db.AttackSource source = globalDb.AttackSources[item.Immunity.Value];
            UnitWard ward = new UnitAttackSourceWard(
                new UnitAttackSource(source.Id),
                ConvertWardCategory(item.ImmunityType.Value));

            return effects with { Wards = effects.Wards.Add(ward) };
        }

        static UnitModifierEffects SetAttack(GlobalDatabase globalDb, UnitModifierEffects effects, Db.UnitModifierItem item)
        {
            if (item.AttackId is null)
            {
                throw new InvalidDataException("Unit modifier attack is missing.");
            }

            if (!globalDb.Attacks.ContainsKey(item.AttackId.Value))
            {
                throw new InvalidDataException($"Unit modifier attack '{item.AttackId.Value}' was not found.");
            }

            return effects with { AttackId = new UnitAttackDefinitionId(item.AttackId.Value), RemoveSecondaryAttack = false };
        }

        static UnitModifierEffects SetAttackConversion(UnitModifierEffects effects, Db.UnitModifierItem item)
        {
            if (item.AttackConversion is null)
            {
                throw new InvalidDataException("Unit modifier attack conversion is missing.");
            }

            UnitAttackConversionType conversion = item.AttackConversion.Value switch
            {
                Db.AttackConversionType.Damage => UnitAttackConversionType.Damage,
                Db.AttackConversionType.DrainLife => UnitAttackConversionType.DrainLife,
                Db.AttackConversionType.DrainLifeOverflow => UnitAttackConversionType.DrainLifeOverflow,
                Db.AttackConversionType.Heal => UnitAttackConversionType.Heal,
                Db.AttackConversionType.Curse => UnitAttackConversionType.Curse
            };

            return effects with { AttackConversion = conversion };
        }

        static UnitModifierEffects SetAttackType(UnitModifierEffects effects, Db.UnitModifierItem item)
        {
            if (item.AttackClass is null)
            {
                throw new InvalidDataException("Unit modifier attack class is missing.");
            }

            return effects with { AttackType = ConvertAttackType(item.AttackClass.Value) };
        }

        static UnitModifierEffects SetAttackSource(GlobalDatabase globalDb, UnitModifierEffects effects, Db.UnitModifierItem item)
        {
            if (item.AttackSource is null)
            {
                throw new InvalidDataException("Unit modifier attack source is missing.");
            }

            Db.AttackSource source = globalDb.AttackSources[item.AttackSource.Value];

            return effects with { AttackSource = new UnitAttackSource(source.Id) };
        }

        static UnitModifierEffects SetAttackReach(GlobalDatabase globalDb, UnitModifierEffects effects, Db.UnitModifierItem item)
        {
            if (item.AttackReach is null)
            {
                throw new InvalidDataException("Unit modifier attack reach is missing.");
            }

            return effects with { AttackReach = ConvertAttackReach(globalDb, item.AttackReach.Value) };
        }

        static UnitModifierEffects AddAttackStatusUnits(UnitModifierEffects effects, Db.UnitModifierItem item)
        {
            if (item.AttackClass is null || item.Percent is null)
            {
                throw new InvalidDataException("Unit modifier attack status units are incomplete.");
            }

            UnitAttackStatusUnits statusUnits = new(ConvertAttackType(item.AttackClass.Value), GetWholePercent(item));

            return effects with { AttackStatusUnits = effects.AttackStatusUnits.Add(statusUnits) };
        }

        static UnitModifierEffects AddModifierChance(UnitModifierEffects effects, Db.UnitModifierItem item)
        {
            if (item.ModifierId is null || item.Percent is null)
            {
                throw new InvalidDataException("Unit modifier chance is incomplete.");
            }

            UnitModifierChance modifierChance = new(new UnitModifierDefinitionId(item.ModifierId.Value), GetWholePercent(item));

            return effects with { ModifierChances = effects.ModifierChances.Add(modifierChance) };
        }

        static UnitModifierEffects AddAttackWard(UnitModifierEffects effects, Db.UnitModifierItem item)
        {
            if (item.ModifierId is null)
            {
                throw new InvalidDataException("Unit modifier attack ward is missing.");
            }

            UnitModifierDefinitionId modifierId = new(item.ModifierId.Value);

            return effects with { AttackWardModifierIds = effects.AttackWardModifierIds.Add(modifierId) };
        }

        static UnitModifierEffects AddModifierPick(UnitModifierEffects effects, Db.UnitModifierItem item)
        {
            if (item.ModifierId is null)
            {
                throw new InvalidDataException("Unit modifier pick is missing.");
            }

            UnitModifierDefinitionId modifierId = new(item.ModifierId.Value);

            return effects with { PickModifierIds = effects.PickModifierIds.Add(modifierId) };
        }

        static UnitModifierEffects SetAttackDamageRatio(UnitModifierEffects effects, Db.UnitModifierItem item)
        {
            if (item.Percent is null)
            {
                throw new InvalidDataException("Unit modifier attack damage ratio is missing.");
            }

            return effects with { AttackDamageRatioPercent = GetWholePercent(item) };
        }

        static UnitModifierEffects SetAttackInfinite(UnitModifierEffects effects, Db.UnitModifierItem item)
        {
            if (item.AttackInfinite is null)
            {
                throw new InvalidDataException("Unit modifier attack infinite flag is missing.");
            }

            return effects with { AttackIsInfinite = item.AttackInfinite.Value };
        }

        static UnitModifierEffects SetAttackTwice(UnitModifierEffects effects, Db.UnitModifierItem item)
        {
            if (item.AttackTwice is null)
            {
                throw new InvalidDataException("Unit modifier attack twice flag is missing.");
            }

            return effects with { AttacksTwice = item.AttackTwice.Value };
        }

        static UnitModifierEffects AddClassWard(UnitModifierEffects effects, Db.UnitModifierItem item)
        {
            if (item.ImmunityClass is null || item.ImmunityClassType is null)
            {
                throw new InvalidDataException("Unit modifier attack class immunity is incomplete.");
            }

            UnitWard ward = new UnitAttackClassWard(
                ConvertAttackType(item.ImmunityClass.Value),
                ConvertWardCategory(item.ImmunityClassType.Value));

            return effects with { Wards = effects.Wards.Add(ward) };
        }

        static UnitModifierEffects AddDowngradedWardSource(GlobalDatabase globalDb, UnitModifierEffects effects, Db.UnitModifierItem item)
        {
            if (item.Immunity is null)
            {
                throw new InvalidDataException("Unit modifier immunity downgrade source is missing.");
            }

            Db.AttackSource source = globalDb.AttackSources[item.Immunity.Value];

            return effects with { DowngradedWardSources = effects.DowngradedWardSources.Add(new UnitAttackSource(source.Id)) };
        }

        static UnitModifierEffects AddPurchaseDiscount(UnitModifierEffects effects, Db.UnitModifierItem item)
        {
            if (item.Percent is null)
            {
                throw new InvalidDataException("Unit modifier lower cost is incomplete.");
            }

            return effects with
            {
                PurchaseDiscountPercent = effects.PurchaseDiscountPercent + GetWholePercent(item)
            };
        }
    }

    private static IEnumerable<ItemDefinition> LoadItems(GlobalDatabase globalDb)
    {
        foreach (Db.Item globalItem in globalDb.Items.Values)
        {
            yield return new ItemDefinition(
                new ItemDefinitionId(globalItem.ItemId),
                new GlobalTextId(globalItem.NameText),
                new GlobalTextId(globalItem.DescriptionText),
                ConvertItemCategory(globalItem.ItemCategory),
                ConvertResourceSet(globalItem.Value),
                ConvertOptionalId(globalItem.ModifierEquipment, static id => new UnitModifierDefinitionId(id)),
                ConvertEquipmentAttackId(globalItem),
                ConvertItemEffect(globalItem),
                ConvertOptionalId(globalItem.UnitId, static id => new UnitDefinitionId(id)));
        }
    }

    private static IEnumerable<WorldCapitalSceneDefinition> LoadCapitalScenes(GlobalDatabase globalDb)
    {
        foreach (IGrouping<Db.RaceType, Db.CapitalLayer> scene in globalDb.CapitalLayersByRaceType)
        {
            ImmutableArray<WorldCapitalSceneLayer>.Builder layers = ImmutableArray.CreateBuilder<WorldCapitalSceneLayer>();
            int animationIndex = 0;
            int backgroundIndex = 0;

            foreach (Db.CapitalLayer layer in scene.OrderBy(layer => layer.Layer))
            {
                if (layer.BuildingId is not null)
                {
                    layers.Add(new WorldCapitalSceneLayer.Building(new WorldPlayerBuildingDefinitionId(layer.BuildingId.Value)));
                }
                else if (layer.IsAnimated)
                {
                    layers.Add(new WorldCapitalSceneLayer.Animation(animationIndex));

                    animationIndex++;
                }
                else
                {
                    layers.Add(new WorldCapitalSceneLayer.Background(backgroundIndex));

                    backgroundIndex++;
                }
            }

            yield return new WorldCapitalSceneDefinition(ConvertRace(scene.Key), layers.ToImmutable());
        }
    }

    private static IEnumerable<WorldLandmarkDefinition> LoadLandmarks(GlobalDatabase globalDb)
    {
        foreach (Db.Landmark landmark in globalDb.Landmarks.Values)
        {
            yield return new WorldLandmarkDefinition(
                new WorldLandmarkDefinitionId(landmark.LandmarkId),
                new GlobalTextId(landmark.NameText),
                new GlobalTextId(landmark.DescriptionText),
                ConvertLandmarkType(landmark.LandmarkType),
                landmark.Mountain ?? false,
                landmark.Cx,
                landmark.Cy);
        }
    }

    private static IEnumerable<WorldPlayerBuildingDefinition> LoadPlayerBuildings(GlobalDatabase globalDb)
    {
        ILookup<WorldPlayerBuildingDefinitionId, UnitDefinitionId> units = LoadBuildingUnits(globalDb);

        foreach (Db.Building building in globalDb.Buildings.Values)
        {
            WorldPlayerBuildingDefinitionId id = new(building.BuildingId);
            Db.BuildingCategory category = globalDb.BuildingCategories[building.Category];

            yield return new WorldPlayerBuildingDefinition(
                id,
                new GlobalTextId(building.NameText),
                new GlobalTextId(building.DescriptionText),
                ConvertOptionalId(building.RequiredId, static id => new WorldPlayerBuildingDefinitionId(id)),
                ConvertBuildingCategory(category.Type),
                ConvertBuildingBranch(globalDb, building),
                IsSideshowBuilding(globalDb, building),
                building.Level,
                ConvertResourceSet(building.Cost),
                [.. units[id]]);
        }
    }

    private static IEnumerable<ScenarioScriptModuleDefinition> LoadScenarioScriptModules(GlobalDatabase globalDb)
    {
        foreach (Db.ScriptModule module in globalDb.ScriptModules.Values)
        {
            yield return new ScenarioScriptModuleDefinition(module.Name, module.Code);
        }
    }

    private static IEnumerable<WorldThiefActionDefinition> LoadThiefActions(GlobalDatabase globalDb)
    {
        foreach (Db.Action action in globalDb.Actions.Values)
        {
            yield return new WorldThiefActionDefinition(
                ConvertThiefActionType(action.Category),
                action.Chance,
                new GlobalTextId(action.NameText),
                new GlobalTextId(action.DescriptionText));
        }
    }

    private static IEnumerable<WorldSpellDefinition> LoadSpells(GlobalDatabase globalDb, FrozenDictionary<LordDefinitionId, LordDefinition> lords)
    {
        Dictionary<WorldSpellDefinitionId, WorldRace> spellRaces = [];

        foreach (WorldSpellResearchCost research in LoadSpellResearchCosts(globalDb, lords))
        {
            LordDefinition lord = lords[research.LordId];

            spellRaces.TryAdd(research.SpellId, lord.Race);
        }

        foreach (Db.Spell spell in globalDb.Spells.Values)
        {
            WorldSpellDefinitionId spellId = new(spell.SpellId);

            yield return new WorldSpellDefinition(
                spellId,
                new GlobalTextId(spell.NameText),
                new GlobalTextId(spell.DescriptionText),
                new GlobalTextId(spell.ModifierText),
                spellRaces.GetValueOrDefault(spellId, WorldRace.Human),
                spell.Level,
                ConvertResourceSet(spell.CastingCost),
                ConvertResourceSet(spell.BuyCost),
                ConvertSpellAreaToRadius(spell),
                ConvertSpellEffect(globalDb, spell),
                ConvertAiSpellType(spell.AiCategory));
        }
    }

    private static UnitAttackDefinitionId? ConvertEquipmentAttackId(Db.Item item)
    {
        return item.ItemCategory switch
        {
            Db.MagicItemType.Armor => null,
            Db.MagicItemType.Banner => null,
            Db.MagicItemType.Jewel => null,
            Db.MagicItemType.Orb => null,
            Db.MagicItemType.PotionBoost => null,
            Db.MagicItemType.PotionHeal => null,
            Db.MagicItemType.PotionPermanent => null,
            Db.MagicItemType.PotionRevive => null,
            Db.MagicItemType.Scroll => null,
            Db.MagicItemType.Special => null,
            Db.MagicItemType.Talisman => null,
            Db.MagicItemType.TravelItem => null,
            Db.MagicItemType.Valuable => null,
            Db.MagicItemType.Wand => null,
            Db.MagicItemType.Weapon => ConvertOptionalId(item.AttackId, static id => new UnitAttackDefinitionId(id))
        };
    }

    private static ItemEffect? ConvertItemEffect(Db.Item item)
    {
        return item.ItemCategory switch
        {
            Db.MagicItemType.Armor => null,
            Db.MagicItemType.Banner => null,
            Db.MagicItemType.Jewel => null,
            Db.MagicItemType.Orb => new AttackItemEffect(new UnitAttackDefinitionId(RequiredField(item.AttackId).Value)),
            Db.MagicItemType.PotionBoost => new TemporaryBoostItemEffect(new UnitModifierDefinitionId(RequiredField(item.ModifierPotion).Value)),
            Db.MagicItemType.PotionHeal => new HealItemEffect(RequiredField(item.HitpointsPotion)),
            Db.MagicItemType.PotionPermanent => new PermanentBoostItemEffect(new UnitModifierDefinitionId(RequiredField(item.ModifierPotion).Value)),
            Db.MagicItemType.PotionRevive => new ReviveItemEffect(),
            Db.MagicItemType.Scroll => ConvertSpellItemEffect(item),
            Db.MagicItemType.Special => null,
            Db.MagicItemType.Talisman => new AttackItemEffect(new UnitAttackDefinitionId(RequiredField(item.AttackId).Value)),
            Db.MagicItemType.TravelItem => null,
            Db.MagicItemType.Valuable => null,
            Db.MagicItemType.Wand => ConvertSpellItemEffect(item),
            Db.MagicItemType.Weapon => null
        };
    }

    private static SpellItemEffect ConvertSpellItemEffect(Db.Item item)
    {
        WorldResourceSet castingCost = WorldResourceSet.Empty;

        if (item.Casting is { } casting)
        {
            castingCost = ConvertResourceSet(casting);
        }

        return new SpellItemEffect(new WorldSpellDefinitionId(RequiredField(item.SpellId).Value), castingCost);
    }

    private static WorldAttackSpellEffect ConvertAttackSpellEffect(GlobalDatabase globalDb, Db.Spell spell)
    {
        Db.AttackSource source = globalDb.AttackSources[RequiredField(spell.DamageSource)];

        return new WorldAttackSpellEffect(new UnitAttackSource(source.Id), RequiredField(spell.DamageQuantity));
    }

    private static WorldAbstractSpellEffect ConvertSpellEffect(GlobalDatabase globalDb, Db.Spell spell)
    {
        return spell.Category switch
        {
            Db.SpellType.Attack => ConvertAttackSpellEffect(globalDb, spell),
            Db.SpellType.Lower => new WorldWeakenSpellEffect(new UnitModifierDefinitionId(RequiredField(spell.ModifierId).Value)),
            Db.SpellType.Heal => new WorldHealSpellEffect(RequiredField(spell.HealQuantity)),
            Db.SpellType.Boost => new WorldBoostSpellEffect(new UnitModifierDefinitionId(RequiredField(spell.ModifierId).Value)),
            Db.SpellType.Summon => new WorldSummonStackSpellEffect(new UnitDefinitionId(RequiredField(spell.UnitId).Value)),
            Db.SpellType.Fog => new WorldFogSpellEffect(),
            Db.SpellType.Unfog => new WorldUnfogSpellEffect(),
            Db.SpellType.RestoreMovement => new WorldRestoreMovementSpellEffect(RequiredField(spell.RestoreMovement)),
            Db.SpellType.Invisibility => new WorldInvisibilitySpellEffect(),
            Db.SpellType.RemoveRod => new WorldRemoveRodSpellEffect(),
            Db.SpellType.ChangeTerrain => ConvertChangeTerrainEffect(RequiredField(spell.GroundCategory)),
            Db.SpellType.GiveWards => throw new NotSupportedException($"Spell '{spell.SpellId}' has an unsupported category.")
        };
    }

    private static WorldChangeTerrainSpellEffect ConvertChangeTerrainEffect(Db.GroundType ground)
    {
        return ground switch
        {
            Db.GroundType.Plain => new WorldChangeTerrainSpellEffect(Terrain: null, WorldMapFeature.None),
            Db.GroundType.Forest => new WorldChangeTerrainSpellEffect(Terrain: null, WorldMapFeature.Forest),
            Db.GroundType.Mountain => new WorldChangeTerrainSpellEffect(Terrain: null, WorldMapFeature.Mountain),
            Db.GroundType.Water => new WorldChangeTerrainSpellEffect(WorldMapTerrain.Water, WorldMapFeature.None)
        };
    }

    private static WorldAiSpellType ConvertAiSpellType(Db.AiSpellType type)
    {
        return type switch
        {
            Db.AiSpellType.All => WorldAiSpellType.All,
            Db.AiSpellType.None => WorldAiSpellType.None,
            Db.AiSpellType.Human => WorldAiSpellType.Human,
            Db.AiSpellType.Undead => WorldAiSpellType.Undead,
            Db.AiSpellType.Heretic => WorldAiSpellType.Heretic,
            Db.AiSpellType.Dwarf => WorldAiSpellType.Dwarf
        };
    }

    private static int? ConvertSpellAreaToRadius(Db.Spell spell)
    {
        if (spell.Area < 999)
        {
            if (spell.Area < 1 || spell.Area % 2 == 0)
            {
                throw new InvalidDataException($"Spell '{spell.SpellId}' has an unexpected area value '{spell.Area}'.");
            }

            return (spell.Area - 1) / 2;
        }
        else
        {
            return null;
        }
    }

    private static UnitDynamicUpgrade GetDynamicUpgrade(GlobalDatabase globalDb, Db.Id upgradeId)
    {
        if (!globalDb.UnitDynamicUpgrades.TryGetValue(upgradeId, out Db.UnitDynamicUpgrade? upgrade))
        {
            throw new InvalidDataException($"Dynamic upgrade definition '{upgradeId}' was not found.");
        }

        return new UnitDynamicUpgrade(
            upgrade.HitPoint,
            upgrade.Armor ?? 0,
            upgrade.Regen ?? 0,
            upgrade.Initiative ?? 0,
            upgrade.Damage ?? 0,
            upgrade.Heal ?? 0,
            upgrade.Power ?? 0,
            upgrade.ExperienceKilled,
            upgrade.ExperienceNext,
            upgrade.Move ?? 0,
            upgrade.Negotiate,
            ConvertResourceSet(upgrade.EnrollCost),
            ConvertResourceSet(upgrade.ReviveCost),
            ConvertResourceSet(upgrade.HealCost),
            ConvertResourceSet(upgrade.TrainingCost));
    }

    private static FrozenDictionary<UnitDefinitionId, ImmutableArray<UnitUpgradeDefinition>> LoadUnitUpgrades(GlobalDatabase globalDb)
    {
        Dictionary<UnitDefinitionId, ImmutableArray<UnitUpgradeDefinition>.Builder> upgrades = [];

        foreach (Db.Unit unit in globalDb.Units.Values)
        {
            if (unit.PreviousId is null)
            {
                continue;
            }

            UnitDefinitionId fromUnitId = new(unit.PreviousId.Value);

            if (!upgrades.TryGetValue(fromUnitId, out ImmutableArray<UnitUpgradeDefinition>.Builder? unitUpgradeBuilder))
            {
                unitUpgradeBuilder = ImmutableArray.CreateBuilder<UnitUpgradeDefinition>();
                upgrades[fromUnitId] = unitUpgradeBuilder;
            }

            unitUpgradeBuilder.Add(new UnitUpgradeDefinition(
                fromUnitId,
                new UnitDefinitionId(unit.UnitId),
                ConvertOptionalId(unit.UpgradeBuildingId, static id => new WorldPlayerBuildingDefinitionId(id))));
        }

        return upgrades.ToFrozenDictionary(entry => entry.Key, entry => entry.Value.ToImmutable());
    }

    private static ILookup<WorldPlayerBuildingDefinitionId, UnitDefinitionId> LoadBuildingUnits(GlobalDatabase globalDb)
    {
        HashSet<(UnitDefinitionId UnitId, UnitDefinitionId FormId)> forms = LoadSelfTransformForms(globalDb);

        List<(WorldPlayerBuildingDefinitionId BuildingId, UnitDefinitionId UnitId)> entries = [];

        foreach (Db.Unit unit in globalDb.Units.Values)
        {
            if (unit.UnitCategory == Db.UnitCategoryType.Soldier)
            {
                UnitDefinitionId unitDefinitionId = new(unit.UnitId);

                if (unit.UpgradeBuildingId is not null)
                {
                    entries.Add((new WorldPlayerBuildingDefinitionId(unit.UpgradeBuildingId.Value), unitDefinitionId));
                }

                if (unit.EnrollBuildingId is not null && unit.EnrollBuildingId != unit.UpgradeBuildingId)
                {
                    entries.Add((new WorldPlayerBuildingDefinitionId(unit.EnrollBuildingId.Value), unitDefinitionId));
                }
            }
        }

        List<(WorldPlayerBuildingDefinitionId BuildingId, UnitDefinitionId UnitId)> result = [];

        foreach ((WorldPlayerBuildingDefinitionId BuildingId, UnitDefinitionId UnitId) entry in entries)
        {
            if (!result.Exists(other => other.BuildingId == entry.BuildingId && forms.Contains((other.UnitId, entry.UnitId))))
            {
                result.Add(entry);
            }
        }

        return result.ToLookup(entry => entry.BuildingId, entry => entry.UnitId);
    }

    private static HashSet<(UnitDefinitionId UnitId, UnitDefinitionId FormId)> LoadSelfTransformForms(GlobalDatabase globalDb)
    {
        HashSet<(UnitDefinitionId UnitId, UnitDefinitionId FormId)> forms = [];

        foreach (Db.Unit unit in globalDb.Units.Values)
        {
            Db.Attack attack = globalDb.Attacks[unit.AttackId];

            if (attack.Type == Db.AttackType.TransformSelf)
            {
                UnitDefinitionId unitId = new(unit.UnitId);

                foreach (Db.AttackSummonTransform transform in globalDb.AttackSummonTransformsByAttackId[attack.AttackId])
                {
                    UnitDefinitionId formId = new(transform.TransformId);

                    forms.Add((unitId, formId));
                    forms.Add((formId, unitId));
                }
            }
        }

        return forms;
    }

    private static FrozenDictionary<UnitDefinitionId, LeaderAbility> LoadLeaderAbilities(GlobalDatabase globalDb)
    {
        Dictionary<UnitDefinitionId, LeaderAbility> result = [];

        foreach (IGrouping<Db.Id, Db.LeaderAbility> entry in globalDb.LeaderAbilitiesByUnitId)
        {
            LeaderAbility abilities = LeaderAbility.None;

            foreach (Db.LeaderAbility ability in entry)
            {
                abilities |= ConvertLeaderAbility(ability.Ability);
            }

            result[new UnitDefinitionId(entry.Key)] = abilities;
        }

        return result.ToFrozenDictionary();
    }

    private static int CompareLeaderUpgrade(LeaderUpgradeDefinition left, LeaderUpgradeDefinition right)
    {
        int rv;

        rv = left.MinLevel.CompareTo(right.MinLevel);
        if (rv != 0)
        {
            return rv;
        }

        rv = right.Priority.CompareTo(left.Priority);
        if (rv != 0)
        {
            return rv;
        }

        rv = left.ModifierId.CompareTo(right.ModifierId);
        if (rv != 0)
        {
            return rv;
        }

        return 0;
    }

    private static FrozenDictionary<LordDefinitionId, ImmutableArray<LeaderUpgradeDefinition>> LoadLeaderUpgrades(GlobalDatabase globalDb)
    {
        Dictionary<LordDefinitionId, ImmutableArray<LeaderUpgradeDefinition>> upgrades = [];

        foreach (IGrouping<Db.Id, Db.LeaderUpgrade> entry in globalDb.LeaderUpgradesByBelongsToId)
        {
            LordDefinitionId lordId = new(entry.Key);

            List<LeaderUpgradeDefinition> definitions = [];

            foreach (Db.LeaderUpgrade upgrade in entry)
            {
                definitions.Add(new LeaderUpgradeDefinition(
                    lordId,
                    new UnitModifierDefinitionId(upgrade.ModifierId),
                    upgrade.MinLevel,
                    ConvertLeaderType(upgrade.LeaderCategory),
                    upgrade.Priority,
                    new GlobalTextId(upgrade.NameText),
                    new GlobalTextId(upgrade.DescriptionText)));
            }

            definitions.Sort(CompareLeaderUpgrade);

            upgrades.Add(lordId, [.. definitions]);
        }

        return upgrades.ToFrozenDictionary();
    }

    private static IEnumerable<LordDefinition> LoadLords(GlobalDatabase globalDb)
    {
        foreach (Db.Lord lord in globalDb.Lords.Values)
        {
            if (!globalDb.Races.TryGetValue(lord.RaceId, out Db.Race? raceInfo))
            {
                continue;
            }

            ImmutableArray<WorldPlayerBuildingDefinitionId>.Builder buildingIds = ImmutableArray.CreateBuilder<WorldPlayerBuildingDefinitionId>();

            foreach (Db.BuildingList entry in globalDb.BuildingLists)
            {
                if (entry.LordId == lord.LordId)
                {
                    buildingIds.Add(new WorldPlayerBuildingDefinitionId(entry.BuildingId));
                }
            }

            yield return new LordDefinition(
                new LordDefinitionId(lord.LordId),
                ConvertRace(raceInfo.RaceType),
                ConvertLordCategory(lord.Category),
                new GlobalTextId(lord.NameText),
                new GlobalTextId(lord.DescriptionText),
                buildingIds.ToImmutable());
        }
    }

    private static FrozenDictionary<UnitDefinitionId, UnitMoveAbility> LoadMoveAbilities(GlobalDatabase globalDb)
    {
        Dictionary<UnitDefinitionId, UnitMoveAbility> moveAbilities = [];

        foreach (IGrouping<Db.Id, Db.MoveAbility> entry in globalDb.MoveAbilitiesByUnitId)
        {
            UnitMoveAbility ability = UnitMoveAbility.None;

            foreach (Db.MoveAbility moveAbility in entry)
            {
                ability |= ConvertMoveAbility(moveAbility.Ability);
            }

            moveAbilities[new UnitDefinitionId(entry.Key)] = ability;
        }

        return moveAbilities.ToFrozenDictionary();
    }

    private static FrozenDictionary<UnitDefinitionId, ImmutableArray<UnitModifierDefinitionId>> LoadNativeModifiers(GlobalDatabase globalDb)
    {
        ILookup<Db.Id?, Db.UnitNativeModifier> rows = globalDb.UnitNativeModifiers.ToLookup(row => row.UnitId);
        ImmutableArray<UnitModifierDefinitionId> everyUnitModifierIds = [.. rows[null].SelectMany(row => GetNativeModifierIds(globalDb, row))];
        Dictionary<UnitDefinitionId, ImmutableArray<UnitModifierDefinitionId>> result = [];

        foreach (Db.Unit unit in globalDb.Units.Values)
        {
            result[new UnitDefinitionId(unit.UnitId)] =
            [
                .. everyUnitModifierIds,
                .. rows[unit.UnitId].SelectMany(row => GetNativeModifierIds(globalDb, row))
            ];
        }

        return result.ToFrozenDictionary();
    }

    private static IEnumerable<UnitModifierDefinitionId> GetNativeModifierIds(GlobalDatabase globalDb, Db.UnitNativeModifier row)
    {
        ImmutableArray<Db.Id?> columns = [row.Modifier1Id, row.Modifier2Id, row.Modifier3Id, row.Modifier4Id, row.Modifier5Id, row.Modifier6Id];

        foreach (Db.Id? column in columns)
        {
            if (column is null)
            {
                yield break;
            }

            if (!globalDb.UnitModifiers.ContainsKey(column.Value))
            {
                throw new InvalidDataException($"Native unit modifier '{column.Value}' was not found.");
            }

            yield return new UnitModifierDefinitionId(column.Value);
        }
    }

    private static UnitMoveAbility ConvertMoveAbility(Db.GroundType ground)
    {
        return ground switch
        {
            Db.GroundType.Forest => UnitMoveAbility.Forest,
            Db.GroundType.Water => UnitMoveAbility.Water,
            Db.GroundType.Plain => UnitMoveAbility.Plain,
            Db.GroundType.Mountain => UnitMoveAbility.None
        };
    }

    private static FrozenDictionary<UnitDefinitionId, ImmutableArray<UnitWard>> LoadUnitWards(GlobalDatabase globalDb)
    {
        Dictionary<UnitDefinitionId, ImmutableArray<UnitWard>.Builder> wards = [];

        foreach (Db.UnitAttackImmunity immunity in globalDb.UnitAttackImmunities)
        {
            AddWard(
                new UnitDefinitionId(immunity.UnitId),
                new UnitAttackClassWard(ConvertAttackType(immunity.Immunity), ConvertWardCategory(immunity.ImmunityType)));
        }

        foreach (Db.UnitAttackSourceImmunity immunity in globalDb.UnitAttackSourceImmunities)
        {
            Db.AttackSource source = globalDb.AttackSources[immunity.Immunity];

            AddWard(
                new UnitDefinitionId(immunity.UnitId),
                new UnitAttackSourceWard(new UnitAttackSource(source.Id), ConvertWardCategory(immunity.ImmunityType)));
        }

        return wards.ToFrozenDictionary(entry => entry.Key, entry => entry.Value.ToImmutable());

        void AddWard(UnitDefinitionId unitDefinitionId, UnitWard ward)
        {
            if (!wards.TryGetValue(unitDefinitionId, out ImmutableArray<UnitWard>.Builder? unitWardBuilder))
            {
                unitWardBuilder = ImmutableArray.CreateBuilder<UnitWard>();
                wards[unitDefinitionId] = unitWardBuilder;
            }

            unitWardBuilder.Add(ward);
        }
    }

    private static IEnumerable<WorldCityDefinition> LoadCities(GlobalDatabase globalDb)
    {
        foreach (Db.CityInfo cityInfo in globalDb.CityInfos)
        {
            if (globalDb.Races.TryGetValue(cityInfo.RaceId, out Db.Race? raceInfo))
            {
                WorldRace race = ConvertRace(raceInfo.RaceType);

                yield return new WorldCityDefinition(
                    new WorldCityDefinitionId(race, cityInfo.Size),
                    cityInfo.Size,
                    cityInfo.Scout,
                    cityInfo.Regeneration,
                    ConvertResourceSet(cityInfo.Growth),
                    new UnitModifierDefinitionId(cityInfo.ProtectionId));
            }
        }
    }

    private static IEnumerable<WorldRaceDefinition> LoadRaces(GlobalDatabase globalDb, IEnumerable<WorldCityDefinition> cities)
    {
        ILookup<WorldRace, WorldCityDefinition> citiesByRace = cities.ToLookup(city => city.Id.Race);
        ILookup<Db.Id, Db.TextLeader> leaderNamesByRace = globalDb.TextLeaders.ToLookup(name => name.RaceId);

        foreach (Db.Race raceInfo in globalDb.Races.Values)
        {
            WorldRace race = ConvertRace(raceInfo.RaceType);
            WorldResourceSet income = ConvertResourceSet(raceInfo.Income);
            WorldMapTerrain nativeTerrain = WorldHelpers.GetNativeTerrain(race);
            IEnumerable<UnitDefinitionId> leaderDefinitions = GetRaceLeaders(raceInfo);
            IEnumerable<UnitDefinitionId> unitDefinitions = GetRaceUnits(raceInfo);

            List<WorldCityDefinitionId> cityDefinitions = [];

            foreach (WorldCityDefinition city in citiesByRace[race])
            {
                cityDefinitions.Add(city.Id);
            }

            int maleLeaderNameCount = 0;
            int femaleLeaderNameCount = 0;

            foreach (Db.TextLeader leaderName in leaderNamesByRace[raceInfo.RaceId])
            {
                if (leaderName.IsMale == true)
                {
                    maleLeaderNameCount++;
                }
                else
                {
                    femaleLeaderNameCount++;
                }
            }

            yield return new WorldRaceDefinition(
                race,
                new GlobalTextId(raceInfo.NameText),
                income,
                nativeTerrain,
                raceInfo.Playable,
                raceInfo.Regeneration ?? 0,
                ConvertOptionalId(raceInfo.ProtectionId, static id => new UnitModifierDefinitionId(id)),
                [.. cityDefinitions],
                [.. leaderDefinitions],
                [.. unitDefinitions],
                maleLeaderNameCount,
                femaleLeaderNameCount);
        }
    }

    private static IEnumerable<WorldSpellResearchCost> LoadSpellResearchCosts(
        GlobalDatabase globalDb,
        FrozenDictionary<LordDefinitionId, LordDefinition> lords)
    {
        foreach (Db.SpellResearch research in globalDb.SpellResearches)
        {
            LordDefinitionId lordId = new(research.LordId);

            if (!lords.ContainsKey(lordId))
            {
                throw new InvalidDataException($"Lord identifier '{research.LordId}' for spell '{research.SpellId}' was not found.");
            }

            yield return new WorldSpellResearchCost(
                lordId,
                new WorldSpellDefinitionId(research.SpellId),
                ConvertResourceSet(research.Research));
        }
    }

    private static Db.Attack GetAttack(GlobalDatabase globalDb, Db.Id attackId, UnitDefinitionId unitDefinitionId)
    {
        if (!globalDb.Attacks.TryGetValue(attackId, out Db.Attack? attack))
        {
            throw new InvalidDataException($"Attack definition '{attackId}' for unit definition '{unitDefinitionId}' was not found.");
        }

        return attack;
    }

    private static UnitAttackDefinition ConvertAttack(GlobalDatabase globalDb, Db.Attack attack)
    {
        UnitAttackType type = ConvertAttackType(attack.Type);
        Db.AttackSource source = globalDb.AttackSources[attack.Source];
        UnitAttackReach reach = ConvertAttackReach(globalDb, attack.Reach);

        ImmutableArray<UnitDefinitionId> summonUnitIds = [];
        ImmutableArray<UnitDefinitionId> transformUnitIds = [];
        ImmutableArray<UnitModifierDefinitionId> wardModifierIds = [];

        switch (type)
        {
            case UnitAttackType.Summon:
                summonUnitIds = LoadSummonUnitIds(globalDb, attack);
                break;
            case UnitAttackType.TransformSelf:
                transformUnitIds = LoadTransformUnitIds(globalDb, attack);
                reach = reach with { Area = UnitAttackArea.Target, MaxTargets = 1 };
                break;
            case UnitAttackType.TransformEnemy:
                transformUnitIds = LoadTransformUnitIds(globalDb, attack);
                break;
            case UnitAttackType.GiveProtection:
                wardModifierIds = LoadWardModifierIds(attack);
                break;
        }

        return new UnitAttackDefinition(
            new UnitAttackDefinitionId(attack.AttackId.Value),
            new GlobalTextId(attack.NameText),
            type,
            new UnitAttackSource(source.Id),
            attack.Initiative,
            attack.Power,
            reach,
            attack.QuantityDamage ?? 0,
            attack.QuantityHeal ?? 0,
            attack.Level ?? 0,
            attack.Infinite == true,
            summonUnitIds,
            transformUnitIds,
            attack.CritHit == true,
            ConvertOptionalPercent(attack.CritDamage),
            ConvertOptionalPercent(attack.CritPower),
            ConvertDamageRatio(attack),
            ConvertOptionalId(attack.AltAttackId, static id => new UnitAttackDefinitionId(id)),
            wardModifierIds);
    }

    private static UnitAttackDamageRatio ConvertDamageRatio(Db.Attack attack)
    {
        int percent = ConvertOptionalPercent(attack.DamageRatio) ?? PercentMax;

        if (attack.DamageSplit == true)
        {
            return new UnitAttackDamageRatio.Split();
        }
        else if (attack.DamageRatioRepeat == true)
        {
            return new UnitAttackDamageRatio.Repeat(percent);
        }
        else
        {
            return new UnitAttackDamageRatio.Additional(percent);
        }
    }

    private static int? ConvertOptionalPercent(int? percent)
    {
        return percent is > 0 ? percent : null;
    }

    private static ImmutableArray<UnitDefinitionId> LoadSummonUnitIds(GlobalDatabase globalDb, Db.Attack attack)
    {
        List<UnitDefinitionId> summonUnitIds = [];

        foreach (Db.AttackSummonTransform transform in globalDb.AttackSummonTransformsByAttackId[attack.AttackId])
        {
            summonUnitIds.Add(new UnitDefinitionId(transform.TransformId.Value));
        }

        if (summonUnitIds.Count == 0)
        {
            throw new InvalidDataException($"Attack '{attack.AttackId}' does not define a summoned unit.");
        }

        return [.. summonUnitIds];
    }

    private static ImmutableArray<UnitModifierDefinitionId> LoadWardModifierIds(Db.Attack attack)
    {
        ImmutableArray<UnitModifierDefinitionId>.Builder wardModifierIds = ImmutableArray.CreateBuilder<UnitModifierDefinitionId>();

        ReadOnlySpan<Db.Id?> wardIds =
        [
            attack.Ward1,
            attack.Ward2,
            attack.Ward3,
            attack.Ward4,
            attack.Ward5,
            attack.Ward6,
            attack.Ward7,
            attack.Ward8
        ];

        foreach (Db.Id? wardId in wardIds)
        {
            if (wardId is not null)
            {
                wardModifierIds.Add(new UnitModifierDefinitionId(wardId.Value));
            }
        }

        return wardModifierIds.ToImmutable();
    }

    private static ImmutableArray<UnitDefinitionId> LoadTransformUnitIds(GlobalDatabase globalDb, Db.Attack attack)
    {
        ImmutableArray<UnitDefinitionId>.Builder transformUnitIds = ImmutableArray.CreateBuilder<UnitDefinitionId>();

        foreach (Db.AttackSummonTransform transform in globalDb.AttackSummonTransformsByAttackId[attack.AttackId])
        {
            if (!globalDb.Units.ContainsKey(transform.TransformId))
            {
                throw new InvalidDataException($"Attack '{attack.AttackId}' references missing transformed unit '{transform.TransformId}'.");
            }

            transformUnitIds.Add(new UnitDefinitionId(transform.TransformId.Value));
        }

        if (transformUnitIds.Count <= 0)
        {
            throw new InvalidDataException($"Attack '{attack.AttackId}' does not define a transformed unit.");
        }

        return transformUnitIds.ToImmutable();
    }

    private static UnitAttackType ConvertAttackType(Db.AttackType type)
    {
        return type switch
        {
            Db.AttackType.Damage => UnitAttackType.Damage,
            Db.AttackType.DrainLife => UnitAttackType.DrainLife,
            Db.AttackType.Paralyze => UnitAttackType.Paralyze,
            Db.AttackType.Heal => UnitAttackType.Heal,
            Db.AttackType.Fear => UnitAttackType.Fear,
            Db.AttackType.IncreaseDamage => UnitAttackType.IncreaseDamage,
            Db.AttackType.Petrify => UnitAttackType.Petrify,
            Db.AttackType.ReduceDamage => UnitAttackType.ReduceDamage,
            Db.AttackType.ReduceInitiative => UnitAttackType.ReduceInitiative,
            Db.AttackType.Poison => UnitAttackType.Poison,
            Db.AttackType.Frostbite => UnitAttackType.Frostbite,
            Db.AttackType.Revive => UnitAttackType.Revive,
            Db.AttackType.DrainLifeOverflow => UnitAttackType.DrainLifeOverflow,
            Db.AttackType.Cure => UnitAttackType.Cure,
            Db.AttackType.Summon => UnitAttackType.Summon,
            Db.AttackType.ReduceLevel => UnitAttackType.ReduceLevel,
            Db.AttackType.GiveAdditionalAttack => UnitAttackType.GiveAdditionalAttack,
            Db.AttackType.Doppelganger => UnitAttackType.Doppelganger,
            Db.AttackType.TransformSelf => UnitAttackType.TransformSelf,
            Db.AttackType.TransformEnemy => UnitAttackType.TransformEnemy,
            Db.AttackType.Blister => UnitAttackType.Blister,
            Db.AttackType.GiveProtection => UnitAttackType.GiveProtection,
            Db.AttackType.ReduceArmor => UnitAttackType.ReduceArmor
        };
    }

    private static ItemCategory ConvertItemCategory(Db.MagicItemType category)
    {
        return category switch
        {
            Db.MagicItemType.Armor => ItemCategory.Armor,
            Db.MagicItemType.Jewel => ItemCategory.Jewel,
            Db.MagicItemType.Weapon => ItemCategory.Weapon,
            Db.MagicItemType.Banner => ItemCategory.Banner,
            Db.MagicItemType.PotionBoost => ItemCategory.PotionTemporaryBoost,
            Db.MagicItemType.PotionHeal => ItemCategory.PotionHeal,
            Db.MagicItemType.PotionRevive => ItemCategory.PotionRevive,
            Db.MagicItemType.PotionPermanent => ItemCategory.PotionPermanentBoost,
            Db.MagicItemType.Scroll => ItemCategory.Scroll,
            Db.MagicItemType.Wand => ItemCategory.Wand,
            Db.MagicItemType.Valuable => ItemCategory.Valuable,
            Db.MagicItemType.Orb => ItemCategory.Orb,
            Db.MagicItemType.Talisman => ItemCategory.Talisman,
            Db.MagicItemType.TravelItem => ItemCategory.TravelItem,
            Db.MagicItemType.Special => ItemCategory.Special
        };
    }

    private static UnitWardCategory ConvertWardCategory(Db.ImmunityType type)
    {
        return type switch
        {
            Db.ImmunityType.NotImmune => throw new InvalidDataException("Unexpected unit ward immunity type."),
            Db.ImmunityType.Once => UnitWardCategory.Once,
            Db.ImmunityType.Always => UnitWardCategory.Always
        };
    }

    private static IEnumerable<UnitDefinitionId> GetRaceLeaders(Db.Race raceInfo)
    {
        List<UnitDefinitionId> leaders = [];

        AddIfPresent(raceInfo.Leader1Id);
        AddIfPresent(raceInfo.Leader2Id);
        AddIfPresent(raceInfo.Leader3Id);
        AddIfPresent(raceInfo.Leader4Id);
        AddIfPresent(raceInfo.NobleId);

        return leaders;

        void AddIfPresent(Db.Id? id)
        {
            if (id is not null)
            {
                leaders.Add(new UnitDefinitionId(id.Value));
            }
        }
    }

    private static IEnumerable<UnitDefinitionId> GetRaceUnits(Db.Race raceInfo)
    {
        List<UnitDefinitionId> units = [];

        AddIfPresent(raceInfo.Soldier1Id);
        AddIfPresent(raceInfo.Soldier2Id);
        AddIfPresent(raceInfo.Soldier3Id);
        AddIfPresent(raceInfo.Soldier4Id);
        AddIfPresent(raceInfo.Soldier5Id);
        AddIfPresent(raceInfo.Soldier6Id);
        AddIfPresent(raceInfo.Soldier7Id);

        return units;

        void AddIfPresent(Db.Id? id)
        {
            if (id is not null)
            {
                units.Add(new UnitDefinitionId(id.Value));
            }
        }
    }

    private static T RequiredField<T>(T? field) where T : struct
    {
        if (field is not null)
        {
            return field.Value;
        }

        throw new InvalidDataException("Required game data field is missing.");
    }

    private static string RequiredField(string? field)
    {
        if (field is not null)
        {
            return field;
        }

        throw new InvalidDataException("Required game data field is missing.");
    }

    private static IReadOnlyList<T> RequiredField<T>(IReadOnlyList<T>? field)
    {
        if (field is not null)
        {
            return field;
        }

        throw new InvalidDataException("Required game data field is missing.");
    }

    private static T? ConvertOptionalId<T>(Db.Id? id, Func<Db.Id, T> createFunc) where T : struct
    {
        if (id is null)
        {
            return null;
        }
        else
        {
            return createFunc(id.Value);
        }
    }

    private static GameTextColor? ConvertOptionalColor(Db.Color? color)
    {
        if (color is null)
        {
            return null;
        }
        else
        {
            return new GameTextColor(color.Value.Red, color.Value.Green, color.Value.Blue);
        }
    }

    private static WorldRace ConvertRace(Db.RaceType race)
    {
        return race switch
        {
            Db.RaceType.Human => WorldRace.Human,
            Db.RaceType.Undead => WorldRace.Undead,
            Db.RaceType.Heretic => WorldRace.Heretic,
            Db.RaceType.Dwarf => WorldRace.Dwarf,
            Db.RaceType.Neutral => WorldRace.Neutral,
            Db.RaceType.Elf => WorldRace.Elf
        };
    }

    private static UnitAttackReach ConvertAttackReach(GlobalDatabase globalDb, int reachId)
    {
        Db.AttackReach reach = globalDb.AttackReaches[reachId];
        Db.AttackReachType type = (Db.AttackReachType)reach.Id;

        return type switch
        {
            Db.AttackReachType.All => UnitAttackReach.All,
            Db.AttackReachType.Any => UnitAttackReach.Any,
            Db.AttackReachType.Adjacent => UnitAttackReach.Adjacent,
            _ => ConvertCustomAttackReach(globalDb, reach)
        };
    }

    private static UnitAttackReach ConvertCustomAttackReach(GlobalDatabase globalDb, Db.AttackReach reach)
    {
        bool isMelee = RequiredField(reach.Melee);
        UnitAttackRange range = ConvertAttackRange(RequiredField(reach.Range));
        UnitAttackArea area = ConvertAttackArea(globalDb, reach, RequiredField(reach.Area));
        int maxTargets = RequiredField(reach.MaxTargets);
        GlobalTextId? nameTextId = ConvertOptionalId(reach.ReachText, static id => new GlobalTextId(id));
        GlobalTextId? targetsTextId = ConvertOptionalId(reach.TargetText, static id => new GlobalTextId(id));

        return new UnitAttackReach(isMelee, range, area, maxTargets, nameTextId, targetsTextId);
    }

    private static UnitAttackRange ConvertAttackRange(Db.AttackRangeType range)
    {
        return range switch
        {
            Db.AttackRangeType.Any => UnitAttackRange.Any,
            Db.AttackRangeType.Adjacent => UnitAttackRange.Adjacent,
            Db.AttackRangeType.Uncovered => UnitAttackRange.Uncovered,
            Db.AttackRangeType.AdjacentUncovered => UnitAttackRange.AdjacentUncovered,
            Db.AttackRangeType.AdjacentFromAnyLine => UnitAttackRange.AdjacentFromAnyLine,
            Db.AttackRangeType.NearFlank => UnitAttackRange.NearFlank,
            Db.AttackRangeType.AnyFromFrontLine => UnitAttackRange.AnyFromFrontLine,
            Db.AttackRangeType.NearestLineOrAny => UnitAttackRange.NearestLineOrAny,
            Db.AttackRangeType.AdjacentAndUncovered => UnitAttackRange.AdjacentAndUncovered,
            Db.AttackRangeType.AdjacentPastSlowerLine => UnitAttackRange.AdjacentPastSlowerLine,
            Db.AttackRangeType.AdjacentAndBehind => UnitAttackRange.AdjacentAndBehind,
            Db.AttackRangeType.None => UnitAttackRange.None
        };
    }

    private static UnitAttackArea ConvertAttackArea(GlobalDatabase globalDb, Db.AttackReach reach, Db.AttackAreaType type)
    {
        return type switch
        {
            Db.AttackAreaType.All => new UnitAttackArea.All(),
            Db.AttackAreaType.AllReachable => new UnitAttackArea.AllReachable(),
            Db.AttackAreaType.NearestLineOrAll => new UnitAttackArea.NearestLineOrAll(),
            Db.AttackAreaType.Pattern => new UnitAttackArea.Pattern(ConvertAttackAreaOffsets(globalDb, reach), reach.BothLines is true),
            Db.AttackAreaType.Block => new UnitAttackArea.Block(RequiredField(reach.FollowsAttacker)),
            Db.AttackAreaType.NearNeighbor => new UnitAttackArea.NearNeighbor(),
            Db.AttackAreaType.NearLine => new UnitAttackArea.NearLine(),
            Db.AttackAreaType.NearPierce => new UnitAttackArea.NearPierce(),
            Db.AttackAreaType.Pierce => new UnitAttackArea.Pierce(RequiredField(reach.Pierce), ConvertInnerAttackArea(globalDb, reach)),
            Db.AttackAreaType.RandomPick => new UnitAttackArea.RandomPick(
                ConvertAttackPickType(RequiredField(reach.PickType)),
                RequiredField(reach.PickCount),
                reach.PickLevels,
                RequiredField(reach.PickChain),
                RequiredField(reach.PickWeight)),
            Db.AttackAreaType.SlowerUnits => new UnitAttackArea.SlowerUnits(RequiredField(reach.LevelChance), RequiredField(reach.LevelChanceMax)),
            Db.AttackAreaType.WhenWounded => new UnitAttackArea.WhenWounded(RequiredField(reach.WoundHitpoints), ConvertInnerAttackArea(globalDb, reach))
        };
    }

    private static UnitAttackPickType ConvertAttackPickType(Db.AttackPickType type)
    {
        return type switch
        {
            Db.AttackPickType.LineNeighbor => UnitAttackPickType.LineNeighbor,
            Db.AttackPickType.LineNeighborBothLines => UnitAttackPickType.LineNeighborBothLines,
            Db.AttackPickType.Neighbor => UnitAttackPickType.Neighbor,
            Db.AttackPickType.Any => UnitAttackPickType.Any,
            Db.AttackPickType.AnyExceptAttacker => UnitAttackPickType.AnyExceptAttacker,
            Db.AttackPickType.BackLineFirst => UnitAttackPickType.BackLineFirst
        };
    }

    private static UnitAttackArea ConvertInnerAttackArea(GlobalDatabase globalDb, Db.AttackReach reach)
    {
        Db.AttackAreaType type = RequiredField(reach.InnerArea);

        if (type is Db.AttackAreaType.Pierce or Db.AttackAreaType.WhenWounded)
        {
            throw new InvalidDataException($"Attack reach {reach.Id} is invalid.");
        }

        return ConvertAttackArea(globalDb, reach, type);
    }

    private static ImmutableArray<UnitAttackAreaOffset> ConvertAttackAreaOffsets(GlobalDatabase globalDb, Db.AttackReach reach)
    {
        ImmutableArray<UnitAttackAreaOffset>.Builder offsets = ImmutableArray.CreateBuilder<UnitAttackAreaOffset>();

        foreach (Db.AttackReachOffset offset in globalDb.AttackReachOffsetsByReachId[reach.Id])
        {
            offsets.Add(new UnitAttackAreaOffset(offset.Line, offset.Flank));
        }

        return offsets.ToImmutable();
    }

    private static UnitCategory ConvertUnitCategory(Db.UnitCategoryType category)
    {
        return category switch
        {
            Db.UnitCategoryType.Soldier => UnitCategory.Soldier,
            Db.UnitCategoryType.Noble => UnitCategory.Thief,
            Db.UnitCategoryType.Leader => UnitCategory.Leader,
            Db.UnitCategoryType.Summon => UnitCategory.Summon,
            Db.UnitCategoryType.Illusion => UnitCategory.Illusion,
            Db.UnitCategoryType.NeutralLeader => UnitCategory.NeutralLeader,
            Db.UnitCategoryType.NeutralSoldier => UnitCategory.NeutralSoldier,
            Db.UnitCategoryType.Guardian => UnitCategory.Guardian
        };
    }

    private static WorldMapTerrain ConvertTerrain(Db.TerrainType terrain)
    {
        return terrain switch
        {
            Db.TerrainType.Human => WorldMapTerrain.Human,
            Db.TerrainType.Dwarf => WorldMapTerrain.Dwarf,
            Db.TerrainType.Heretic => WorldMapTerrain.Heretic,
            Db.TerrainType.Undead => WorldMapTerrain.Undead,
            Db.TerrainType.Neutral => WorldMapTerrain.Neutral,
            Db.TerrainType.Elf => WorldMapTerrain.Elf
        };
    }

    private static LordCategory ConvertLordCategory(Db.LordType lordType)
    {
        return lordType switch
        {
            Db.LordType.Mage => LordCategory.Mage,
            Db.LordType.Warrior => LordCategory.Warrior,
            Db.LordType.Diplomat => LordCategory.Guildmaster
        };
    }

    private static UnitLeaderCategory? ConvertLeaderCategory(Db.Unit unit)
    {
        return unit.UnitCategory switch
        {
            Db.UnitCategoryType.Soldier => null,
            Db.UnitCategoryType.Noble => ConvertLeaderType(unit.LeaderCategory),
            Db.UnitCategoryType.Leader => ConvertLeaderType(unit.LeaderCategory),
            Db.UnitCategoryType.Summon => null,
            Db.UnitCategoryType.Illusion => null,
            Db.UnitCategoryType.NeutralLeader => null,
            Db.UnitCategoryType.NeutralSoldier => null,
            Db.UnitCategoryType.Guardian => null
        };
    }

    private static UnitLeaderCategory? ConvertLeaderType(Db.LeaderType? leaderType)
    {
        return leaderType switch
        {
            Db.LeaderType.Fighter => UnitLeaderCategory.Fighter,
            Db.LeaderType.Explorer => UnitLeaderCategory.Explorer,
            Db.LeaderType.Mage => UnitLeaderCategory.Mage,
            Db.LeaderType.Rod => UnitLeaderCategory.Rod,
            Db.LeaderType.Noble => UnitLeaderCategory.Thief,
            null => null
        };
    }

    private static int? ConvertLeaderStat(Db.Unit unit, int? value)
    {
        return unit.UnitCategory switch
        {
            Db.UnitCategoryType.Soldier => null,
            Db.UnitCategoryType.Noble => value,
            Db.UnitCategoryType.Leader => value,
            Db.UnitCategoryType.Summon => value,
            Db.UnitCategoryType.Illusion => value,
            Db.UnitCategoryType.NeutralLeader => value,
            Db.UnitCategoryType.NeutralSoldier => null,
            Db.UnitCategoryType.Guardian => value
        };
    }

    private static WorldSubraceType ConvertSubrace(Db.SubraceType subrace)
    {
        return subrace switch
        {
            Db.SubraceType.Custom => WorldSubraceType.Custom,
            Db.SubraceType.Human => WorldSubraceType.Human,
            Db.SubraceType.Undead => WorldSubraceType.Undead,
            Db.SubraceType.Heretic => WorldSubraceType.Heretic,
            Db.SubraceType.Dwarf => WorldSubraceType.Dwarf,
            Db.SubraceType.Neutral => WorldSubraceType.Neutral,
            Db.SubraceType.NeutralHuman => WorldSubraceType.NeutralHuman,
            Db.SubraceType.NeutralElf => WorldSubraceType.NeutralElf,
            Db.SubraceType.NeutralGreenSkin => WorldSubraceType.NeutralGreenSkin,
            Db.SubraceType.NeutralDragon => WorldSubraceType.NeutralDragon,
            Db.SubraceType.NeutralMarsh => WorldSubraceType.NeutralMarsh,
            Db.SubraceType.NeutralWater => WorldSubraceType.NeutralWater,
            Db.SubraceType.NeutralBarbarian => WorldSubraceType.NeutralBarbarian,
            Db.SubraceType.NeutralWolf => WorldSubraceType.NeutralWolf,
            Db.SubraceType.Elf => WorldSubraceType.Elf
        };
    }

    private static UnitDeathAnimation ConvertDeathAnimation(Db.DeathAnimationType animation)
    {
        return animation switch
        {
            Db.DeathAnimationType.Human => UnitDeathAnimation.Human,
            Db.DeathAnimationType.Heretic => UnitDeathAnimation.Heretic,
            Db.DeathAnimationType.Dwarf => UnitDeathAnimation.Dwarf,
            Db.DeathAnimationType.Undead => UnitDeathAnimation.Undead,
            Db.DeathAnimationType.Neutral => UnitDeathAnimation.Neutral,
            Db.DeathAnimationType.Dragon => UnitDeathAnimation.Dragon,
            Db.DeathAnimationType.Ghost => UnitDeathAnimation.Ghost,
            Db.DeathAnimationType.Elf => UnitDeathAnimation.Elf
        };
    }

    private static WorldThiefActionType ConvertThiefActionType(Db.ActionType type)
    {
        return type switch
        {
            Db.ActionType.PoisonStack => WorldThiefActionType.PoisonStack,
            Db.ActionType.Spy => WorldThiefActionType.Spy,
            Db.ActionType.StealItem => WorldThiefActionType.StealItem,
            Db.ActionType.Assassinate => WorldThiefActionType.Assassinate,
            Db.ActionType.Misfit => WorldThiefActionType.CounterfeitOrders,
            Db.ActionType.Duel => WorldThiefActionType.Duel,
            Db.ActionType.PoisonCity => WorldThiefActionType.PoisonCity,
            Db.ActionType.StealSpell => WorldThiefActionType.StealSpell,
            Db.ActionType.Bribe => WorldThiefActionType.Bribe,
            Db.ActionType.StealGold => WorldThiefActionType.StealGold,
            Db.ActionType.StealMerchant => WorldThiefActionType.StealMerchant,
            Db.ActionType.StealMage => WorldThiefActionType.StealMage,
            Db.ActionType.SpyRuin => WorldThiefActionType.SpyRuin,
            Db.ActionType.RiotCity => WorldThiefActionType.RiotCity,
            Db.ActionType.StealMarket => WorldThiefActionType.StealMarket,
            Db.ActionType.SabotageMarket => WorldThiefActionType.SabotageMarket
        };
    }

    private static WorldLandmarkType ConvertLandmarkType(Db.LandmarkType type)
    {
        return type switch
        {
            Db.LandmarkType.Misc => WorldLandmarkType.Misc,
            Db.LandmarkType.Building => WorldLandmarkType.Building,
            Db.LandmarkType.Structure => WorldLandmarkType.Structure,
            Db.LandmarkType.Terrain => WorldLandmarkType.Terrain
        };
    }

    private static WorldPlayerBuildingCategory ConvertBuildingCategory(Db.BuildingType type)
    {
        return type switch
        {
            Db.BuildingType.Guild => WorldPlayerBuildingCategory.Guild,
            Db.BuildingType.Heal => WorldPlayerBuildingCategory.Heal,
            Db.BuildingType.Magic => WorldPlayerBuildingCategory.Spell,
            Db.BuildingType.Unit => WorldPlayerBuildingCategory.Unit,
            Db.BuildingType.Fighter => WorldPlayerBuildingCategory.Unit,
            Db.BuildingType.Mage => WorldPlayerBuildingCategory.Unit,
            Db.BuildingType.Archer => WorldPlayerBuildingCategory.Unit,
            Db.BuildingType.Special => WorldPlayerBuildingCategory.Unit,
            Db.BuildingType.Custom => WorldPlayerBuildingCategory.Unit
        };
    }

    private static UnitBranch? ConvertBuildingBranch(GlobalDatabase globalDb, Db.Building building)
    {
        Db.BuildingCategory category = globalDb.BuildingCategories[building.Category];

        return category.Type switch
        {
            Db.BuildingType.Guild => null,
            Db.BuildingType.Heal => null,
            Db.BuildingType.Magic => null,
            Db.BuildingType.Unit => ConvertUnitBuildingBranch(globalDb, building),
            Db.BuildingType.Fighter => UnitBranch.Fighter,
            Db.BuildingType.Mage => UnitBranch.Mage,
            Db.BuildingType.Archer => UnitBranch.Ranger,
            Db.BuildingType.Special => UnitBranch.Special,
            Db.BuildingType.Custom => null
        };
    }

    private static UnitBranch? ConvertUnitBuildingBranch(GlobalDatabase globalDb, Db.Building building)
    {
        Db.UnitBranchType branch = RequiredField(building.Branch);

        return branch switch
        {
            Db.UnitBranchType.Fighter => UnitBranch.Fighter,
            Db.UnitBranchType.Mage => UnitBranch.Mage,
            Db.UnitBranchType.Archer => UnitBranch.Ranger,
            Db.UnitBranchType.Special => UnitBranch.Special,
            Db.UnitBranchType.Sideshow => ConvertSideshowBuildingBranch(globalDb, building),
            Db.UnitBranchType.Hero or Db.UnitBranchType.Noble or Db.UnitBranchType.Summon =>
                throw new InvalidDataException($"Building '{building.BuildingId}' has an unexpected branch value '{branch}'.")
        };
    }

    private static UnitBranch? ConvertSideshowBuildingBranch(GlobalDatabase globalDb, Db.Building building)
    {
        if (building.RequiredId is null)
        {
            return null;
        }
        else
        {
            Db.Building required = globalDb.Buildings[building.RequiredId.Value];

            return ConvertBuildingBranch(globalDb, required);
        }
    }

    private static bool IsSideshowBuilding(GlobalDatabase globalDb, Db.Building building)
    {
        Db.BuildingCategory category = globalDb.BuildingCategories[building.Category];

        return category.Type switch
        {
            Db.BuildingType.Guild => false,
            Db.BuildingType.Heal => false,
            Db.BuildingType.Magic => false,
            Db.BuildingType.Unit => building.Branch == Db.UnitBranchType.Sideshow,
            Db.BuildingType.Fighter => true,
            Db.BuildingType.Mage => true,
            Db.BuildingType.Archer => true,
            Db.BuildingType.Special => true,
            Db.BuildingType.Custom => true
        };
    }

    private static WorldResourceSet ConvertResourceSet(Db.ResourceSet resources)
    {
        return new WorldResourceSet(
            resources.Gold,
            resources.DeathMana,
            resources.RuneMana,
            resources.LifeMana,
            resources.InfernalMana,
            resources.GroveMana);
    }

    private static LeaderAbility ConvertLeaderAbility(Db.LeaderAbilityType ability)
    {
        return ability switch
        {
            Db.LeaderAbilityType.Zealot => LeaderAbility.Zealot,
            Db.LeaderAbilityType.Incorruptible => LeaderAbility.Incorruptible,
            Db.LeaderAbilityType.WeaponMaster => LeaderAbility.WeaponMaster,
            Db.LeaderAbilityType.WandScrollUse => LeaderAbility.WandScrollUse,
            Db.LeaderAbilityType.WeaponArmorUse => LeaderAbility.WeaponArmorUse,
            Db.LeaderAbilityType.BannerUse => LeaderAbility.BannerUse,
            Db.LeaderAbilityType.JewelryUse => LeaderAbility.JewelryUse,
            Db.LeaderAbilityType.Rod => LeaderAbility.Rod,
            Db.LeaderAbilityType.OrbUse => LeaderAbility.OrbUse,
            Db.LeaderAbilityType.TalismanUse => LeaderAbility.TalismanUse,
            Db.LeaderAbilityType.TravelItemUse => LeaderAbility.TravelItemUse,
            Db.LeaderAbilityType.CriticalHit => LeaderAbility.CriticalHit
        };
    }
}
