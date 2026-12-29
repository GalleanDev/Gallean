using System.Collections;
using System.IO.Compression;
using System.Reflection;
using System.Text.Json;
using Gallean.Entities.GameData;
using Gallean.Tests.Common;

namespace Gallean.Entities.Tests;

public sealed class DatabaseTests
{
    private static IReadOnlyList<string> FindEmptyTables(GlobalDatabase db)
    {
        List<string> result = [];

        foreach (PropertyInfo property in typeof(GlobalDatabase).GetProperties())
        {
            object? value = property.GetValue(db);

            Assert.That(value, Is.Not.Null);

            if (value is IEnumerable enumerable and not string && IsEmpty(enumerable))
            {
                result.Add(property.Name);
            }
        }

        return result;
    }

    private static IReadOnlyList<string> FindEmptyTables(ScenarioDatabase db)
    {
        List<string> result = [];

        foreach (PropertyInfo property in typeof(ScenarioDatabase).GetProperties())
        {
            object? value = property.GetValue(db);

            Assert.That(value, Is.Not.Null);

            if (value is IEnumerable enumerable and not string && IsEmpty(enumerable))
            {
                result.Add(property.Name);
            }
        }

        return result;
    }

    private static bool IsEmpty(IEnumerable enumerable)
    {
        foreach (object item in enumerable)
        {
            return false;
        }

        return true;
    }

    private static IReadOnlyList<string> FindEmptyTableFiles(string directory)
    {
        List<string> result = [];

        foreach (string path in Directory.EnumerateFiles(directory, "*.json", SearchOption.AllDirectories))
        {
            using FileStream stream = File.OpenRead(path);

            List<JsonElement> rows = DbFileReader.Read(stream);

            if (rows.Count <= 0)
            {
                result.Add(Path.GetRelativePath(directory, path));
            }
        }

        return result;
    }

    [Test]
    public void NoEmptyTableFilesTest()
    {
        using Sandbox sb = Sandbox.Create();

        ZipFile.ExtractToDirectory(GameDataCommon.Path, sb.RootPath);

        Assert.That(FindEmptyTableFiles(sb.RootPath), Is.Empty);
    }

    [Test]
    public void GlobalDatabaseLoadTest()
    {
        GlobalDatabase db = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        Assert.That(FindEmptyTables(db), Is.EqualTo([
            "AttackReachOffsets",
            "AttackReachOffsetsByReachId",
            "ScriptModules",
            "UnitGroupModifiers",
            "UnitGroupModifiersByBelongsToId",
            "UnitModifierConditionalEffects",
            "UnitModifierConditionalEffectsByBelongsToId",
            "UnitNativeModifiers",
            "UnitWorldModifiers",
            "UnitWorldModifiersByBelongsToId"
        ]));
    }

    [Test]
    public void GlobalDatabaseIndexTest()
    {
        GlobalDatabase db = GlobalDatabaseLoader.Load(GameDataCommon.Path);
        GlobalDatabaseIndex index = GlobalDatabaseLoader.LoadIndex(GameDataCommon.Path);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(index.Races, Is.EquivalentTo(db.Races));
            Assert.That(index.TextGlobals, Is.EquivalentTo(db.TextGlobals));
            Assert.That(index.TextInterfaces, Is.EquivalentTo(db.TextInterfaces));
        }
    }

    [Test]
    public void EmptyIdTest()
    {
        GlobalDatabase db = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        Db.Unit baseUnit = db.Units[new Db.Id("g000uu0001")];
        Db.Unit upgradedUnit = db.Units[new Db.Id("g000uu0002")];

        using (Assert.EnterMultipleScope())
        {
            Assert.That(baseUnit.PreviousId, Is.Null);
            Assert.That(upgradedUnit.PreviousId, Is.EqualTo(new Db.Id("g000uu0001")));
        }
    }

    [Test]
    public void ScenarioDatabaseLoadTest()
    {
        ScenarioDatabase db = ScenarioDatabaseLoader.Load(GameDataCommon.Path);

        Assert.That(FindEmptyTables(db), Is.EqualTo([
            "ScenarioBuildings",
            "ScenarioBuildingsByScenario",
            "ScenarioBuildingsByScenarioAndBuildsId",
            "ScenarioRods",
            "ScenarioRodsByScenario",
            "ScenarioRodsByScenarioAndRodId"
        ]));
    }

    [Test]
    public void ByScenarioLookupTest()
    {
        ScenarioDatabase db = ScenarioDatabaseLoader.Load(GameDataCommon.Path);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(db.ScenarioUnitsByScenario, Is.Not.Empty);

            foreach (IGrouping<Db.ScenarioId, Db.ScenarioUnit> grouping in db.ScenarioUnitsByScenario)
            {
                Db.ScenarioId key = grouping.Key;
                foreach (Db.ScenarioUnit unit in grouping)
                {
                    Assert.That(unit.ScenarioId, Is.EqualTo(key));
                }
            }

            Assert.That(db.ScenarioMapBlocksByScenario, Is.Not.Empty);

            foreach (IGrouping<Db.ScenarioId, Db.ScenarioMapBlock> grouping in db.ScenarioMapBlocksByScenario)
            {
                Db.ScenarioId key = grouping.Key;
                foreach (Db.ScenarioMapBlock block in grouping)
                {
                    Assert.That(block.ScenarioId, Is.EqualTo(key));
                }
            }
        }
    }

    [Test]
    public void UnitsByScenarioAndUnitIdTest()
    {
        ScenarioDatabase db = ScenarioDatabaseLoader.Load(GameDataCommon.Path);
        Db.ScenarioId scenarioId = new("S095SC0000");
        Db.Id unitId = new("S095UN0012");

        IReadOnlyDictionary<Db.Id, Db.ScenarioUnit> units = db.ScenarioUnitsByScenarioAndUnitId[scenarioId];

        Assert.That(units[unitId].ScenarioId, Is.EqualTo(scenarioId));
        Assert.That(units[unitId].UnitId, Is.EqualTo(unitId));
    }

    [Test]
    public void UnitModifiersByScenarioAndUnitIdTest()
    {
        ScenarioDatabase db = ScenarioDatabaseLoader.Load(GameDataCommon.Path);
        Db.ScenarioId scenarioId = new("S113SC0000");
        Db.Id unitId = new("S113UN00D7");

        ILookup<Db.Id, Db.ScenarioUnitModifier> modifiers = db.ScenarioUnitModifiersByScenarioAndUnitId[scenarioId];
        Db.ScenarioUnitModifier[] unitModifiers = [.. modifiers[unitId]];

        Assert.That(unitModifiers, Has.Length.EqualTo(32));

        foreach (Db.ScenarioUnitModifier modifier in unitModifiers)
        {
            Assert.That(modifier.ScenarioId, Is.EqualTo(scenarioId));
            Assert.That(modifier.UnitId, Is.EqualTo(unitId));
        }
    }

    [Test]
    public void ScenarioDatabaseIndexTest()
    {
        ScenarioDatabase db = ScenarioDatabaseLoader.Load(GameDataCommon.Path);
        ScenarioDatabaseIndex index = ScenarioDatabaseLoader.LoadIndex(GameDataCommon.Path);

        Assert.That(index.ScenarioInfos, Is.EquivalentTo(db.ScenarioInfos));
        Assert.That(index.ScenarioPlayers, Is.EquivalentTo(db.ScenarioPlayers));
    }

    [Test]
    public void SingleScenarioLoadTest()
    {
        Db.ScenarioId scenarioId = new("S095SC0000");

        ScenarioDatabase db = ScenarioDatabaseLoader.Load(GameDataCommon.Path);
        ScenarioDatabase single = ScenarioDatabaseLoader.Load(GameDataCommon.Path, scenarioId);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(single.ScenarioUnits, Is.Not.Empty);
            Assert.That(single.ScenarioStacks, Is.Not.Empty);

            Assert.That(single.ScenarioPlayers, Is.EqualTo(db.ScenarioPlayersByScenario[scenarioId]));
            Assert.That(single.ScenarioUnits, Is.EqualTo(db.ScenarioUnitsByScenario[scenarioId]));
            Assert.That(single.ScenarioStacks, Is.EqualTo(db.ScenarioStacksByScenario[scenarioId]));
            Assert.That(single.ScenarioMapBlocks, Is.EqualTo(db.ScenarioMapBlocksByScenario[scenarioId]));
        }
    }

    [Test]
    public void NoScenarioTest()
    {
        string path = Path.Combine(GameDataCommon.Path, "Scens", "S999SC0000");

        Assert.That(
            () => ScenarioDatabaseLoader.Load(GameDataCommon.Path, new Db.ScenarioId("S999SC0000")),
            Throws.TypeOf<DirectoryNotFoundException>()
                .With.Message.EqualTo($"Scenario directory '{path}' was not found."));
    }


    [Test]
    public void ModTest()
    {
        using Sandbox sb = Sandbox.Create();

        sb.CreateDirectory("Data/Campaign");
        sb.CreateDirectory("Data/Mods/renegades/Campaign");
        sb.WriteTextFile("Data/Campaign/CCamp.json", """
            {
              "formatVersion": 1,
              "rows": [
                {
                  "CAMP_ID": "C000CC0001",
                  "PLAY_RACE": 4,
                  "CONCLUSION": null,
                  "NAME_ID": "X000TAE000",
                  "SKIRMISH": true,
                  "CANIMPORT": true
                },
                {
                  "CAMP_ID": "C000CC0002",
                  "PLAY_RACE": 0,
                  "CONCLUSION": "ConcHu",
                  "NAME_ID": "X000TAE001",
                  "SKIRMISH": false,
                  "CANIMPORT": false
                }
              ]
            }
            """);
        sb.WriteTextFile("Data/Campaign/CScen.json", """
            {
              "formatVersion": 1,
              "rows": [
                {
                  "CAMP_ID": "C000CC0002",
                  "SCEN_NO": 1,
                  "SCEN_ID": "S107SC0000",
                  "SMK_BRIEF": "BRIEFH01",
                  "SMK_WIN": "DEFWIN",
                  "SMK_LOSE": "DEFLOSE",
                  "WAV_WIN": "WINH01"
                }
              ]
            }
            """);
        sb.WriteTextFile("Data/Mods/renegades/Campaign/CCamp.json", """
            {
              "formatVersion": 1,
              "rows": [
                {
                  "CAMP_ID": "C000CC0009",
                  "PLAY_RACE": 5,
                  "CONCLUSION": null,
                  "NAME_ID": "X000TAE009",
                  "SKIRMISH": false,
                  "CANIMPORT": true
                }
              ]
            }
            """);
        ZipFile.CreateFromDirectory(sb.GetPath("Data"), sb.GetPath("Data.galleandata"));

        CampaignDatabase db = CampaignDatabaseLoader.Load(sb.GetPath("Data.galleandata"));
        CampaignDatabase modDb = CampaignDatabaseLoader.Load(sb.GetPath("Data.galleandata"), modArchivePaths: [], new Db.ModId("renegades"));

        Assert.That(db.Campaigns.Values, Is.EqualTo([
            new Db.Campaign(new Db.Id("C000CC0001"), Db.RaceType.Neutral, null, "X000TAE000", true, true),
            new Db.Campaign(new Db.Id("C000CC0002"), Db.RaceType.Human, "ConcHu", "X000TAE001", false, false)
        ]));
        Assert.That(db.CampaignScenarios, Is.EqualTo([new Db.CampaignScenario(new Db.Id("C000CC0002"), 1, "S107SC0000", "BRIEFH01", "DEFWIN", "DEFLOSE", "WINH01")]));
        Assert.That(modDb.Campaigns.Values, Is.EqualTo([new Db.Campaign(new Db.Id("C000CC0009"), Db.RaceType.Elf, null, "X000TAE009", false, true)]));
        Assert.That(modDb.CampaignScenarios, Is.EqualTo([new Db.CampaignScenario(new Db.Id("C000CC0002"), 1, "S107SC0000", "BRIEFH01", "DEFWIN", "DEFLOSE", "WINH01")]));
    }

    [Test]
    public void ModScenarioTest()
    {
        using Sandbox sb = Sandbox.Create();

        sb.CreateDirectory("Data/Scens/S001SC0000");
        sb.CreateDirectory("Data/Scens/S002SC0000");
        sb.CreateDirectory("Data/Mods/renegades/Scens/S002SC0000");
        sb.CreateDirectory("Data/Mods/renegades/Scens/S003SC0000");
        sb.WriteTextFile("Data/Scens/Sinfo.json", """{"formatVersion":1,"rows":[]}""");
        sb.WriteTextFile("Data/Scens/S001SC0000/SVars.json", """
            {
              "formatVersion": 1,
              "rows": [
                { "NO_SCEN": "S001SC0000", "ID": 0, "NAME": "GATES", "VALUE": 1 }
              ]
            }
            """);
        sb.WriteTextFile("Data/Scens/S002SC0000/SVars.json", """
            {
              "formatVersion": 1,
              "rows": [
                { "NO_SCEN": "S002SC0000", "ID": 0, "NAME": "KEYS", "VALUE": 2 }
              ]
            }
            """);
        sb.WriteTextFile("Data/Scens/S002SC0000/SRod.json", """
            {
              "formatVersion": 1,
              "rows": [
                { "NO_SCEN": "S002SC0000", "ROD_ID": "S002RD0000", "POS_X": 4, "POS_Y": 5, "OWNER": "S002PL0001" }
              ]
            }
            """);
        sb.WriteTextFile("Data/Mods/renegades/Scens/S002SC0000/SVars.json", """
            {
              "formatVersion": 1,
              "rows": [
                { "NO_SCEN": "S002SC0000", "ID": 5, "NAME": "TOWERS", "VALUE": 4 }
              ]
            }
            """);
        sb.WriteTextFile("Data/Mods/renegades/Scens/S003SC0000/SVars.json", """
            {
              "formatVersion": 1,
              "rows": [
                { "NO_SCEN": "S003SC0000", "ID": 0, "NAME": "BRIDGES", "VALUE": 5 }
              ]
            }
            """);
        ZipFile.CreateFromDirectory(sb.GetPath("Data"), sb.GetPath("Data.galleandata"));

        ScenarioDatabase db = ScenarioDatabaseLoader.Load(sb.GetPath("Data.galleandata"));
        ScenarioDatabase modDb = ScenarioDatabaseLoader.Load(sb.GetPath("Data.galleandata"), modArchivePaths: [], new Db.ModId("renegades"));
        ScenarioDatabase modScenarioDb = ScenarioDatabaseLoader.Load(sb.GetPath("Data.galleandata"), modArchivePaths: [], new Db.ModId("renegades"), new Db.ScenarioId("S002SC0000"));

        Assert.That(db.ScenarioVariables, Is.EqualTo([
            new Db.ScenarioVariable("S001SC0000", 0, "GATES", 1),
            new Db.ScenarioVariable("S002SC0000", 0, "KEYS", 2)
        ]));
        Assert.That(db.ScenarioRods, Is.EqualTo([new Db.ScenarioRod("S002SC0000", new Db.Id("S002RD0000"), new Db.Id("S002PL0001"), 4, 5)]));
        Assert.That(modDb.ScenarioVariables, Is.EqualTo([
            new Db.ScenarioVariable("S001SC0000", 0, "GATES", 1),
            new Db.ScenarioVariable("S002SC0000", 5, "TOWERS", 4),
            new Db.ScenarioVariable("S003SC0000", 0, "BRIDGES", 5)
        ]));
        Assert.That(modDb.ScenarioRods, Is.Empty);
        Assert.That(modScenarioDb.ScenarioVariables, Is.EqualTo([new Db.ScenarioVariable("S002SC0000", 5, "TOWERS", 4)]));
        Assert.That(modScenarioDb.ScenarioRods, Is.Empty);
    }

    [Test]
    public void ModInterfaceTextTest()
    {
        using Sandbox sb = Sandbox.Create();

        sb.CreateDirectory("Data/Globals");
        sb.CreateDirectory("Data/Interf");
        sb.CreateDirectory("Data/Mods/renegades/Interf");
        sb.WriteTextFile("Data/Globals/Gunits.json", """{"formatVersion":1,"rows":[]}""");
        sb.WriteTextFile("Data/Globals/GItem.json", """{"formatVersion":1,"rows":[]}""");
        sb.WriteTextFile("Data/Globals/Grace.json", """{"formatVersion":1,"rows":[]}""");
        sb.WriteTextFile("Data/Globals/Tglobal.json", """{"formatVersion":1,"rows":[]}""");
        sb.WriteTextFile("Data/Globals/Tleader.json", """{"formatVersion":1,"rows":[]}""");
        sb.WriteTextFile("Data/Interf/TApp.json", """
            {
              "formatVersion": 1,
              "rows": [
                { "TXT_ID": "X005TA0145", "TEXT": "Weapon", "VERIFIED": true, "CONTEXT": null },
                { "TXT_ID": "X005TA0201", "TEXT": "Adjacent units", "VERIFIED": false, "CONTEXT": null }
              ]
            }
            """);
        sb.WriteTextFile("Data/Mods/renegades/Interf/TApp.json", """
            {
              "formatVersion": 1,
              "rows": [
                { "TXT_ID": "X005TA0145", "TEXT": "Blade", "VERIFIED": null, "CONTEXT": null },
                { "TXT_ID": "X150TA0622", "TEXT": "Magic", "VERIFIED": null, "CONTEXT": "source" }
              ]
            }
            """);
        ZipFile.CreateFromDirectory(sb.GetPath("Data"), sb.GetPath("Data.galleandata"));

        GlobalDatabaseIndex index = GlobalDatabaseLoader.LoadIndex(sb.GetPath("Data.galleandata"));
        GlobalDatabaseIndex modIndex = GlobalDatabaseLoader.LoadIndex(sb.GetPath("Data.galleandata"), modArchivePaths: [], new Db.ModId("renegades"));

        Assert.That(index.TextInterfaces.Values, Is.EqualTo([
            new Db.TextInterface(new Db.Id("X005TA0145"), "Weapon", true, null),
            new Db.TextInterface(new Db.Id("X005TA0201"), "Adjacent units", false, null)
        ]));
        Assert.That(modIndex.TextInterfaces.Values, Is.EqualTo([
            new Db.TextInterface(new Db.Id("X005TA0145"), "Blade", null, null),
            new Db.TextInterface(new Db.Id("X150TA0622"), "Magic", null, "source")
        ]));
    }

    [Test]
    public void NoModTest()
    {
        string path = Path.Combine(GameDataCommon.Path, "Mods", "renegades");

        Assert.That(
            () => GlobalDatabaseLoader.Load(GameDataCommon.Path, modArchivePaths: [], new Db.ModId("renegades")),
            Throws.TypeOf<DirectoryNotFoundException>()
                .With.Message.EqualTo($"The data directory '{path}' was not found."));
    }

    [Test]
    public void UnitModifierConditionalEffectsTest()
    {
        using Sandbox sb = Sandbox.Create();

        ZipFile.ExtractToDirectory(GameDataCommon.Path, sb.GetPath("Data"));
        sb.CreateDirectory("Data/Mods/renegades/Globals");
        sb.WriteTextFile("Data/Mods/renegades/Globals/GmodifA.json", """
            {
              "formatVersion": 1,
              "rows": [
                {
                  "BELONGS_TO": "G000UM9036",
                  "CONDITIONS": [
                    { "TYPE": "HitpointsPercent", "COMPARE": "Less", "VALUE": 35 },
                    { "TYPE": "Level", "COMPARE": "GreaterOrEqual", "VALUE": 3 }
                  ],
                  "EFFECTS": [
                    { "TYPE": "Armor", "NUMBER": 10 },
                    { "TYPE": "Hitpoints", "PERCENT": 5, "NUMBER": 1 },
                    { "TYPE": "CriticalHit", "CRIT_DAM": 0, "CRIT_POWER": 80 },
                    { "TYPE": "CriticalHit" },
                    { "TYPE": "CriticalHitDamage", "PERCENT": 10 },
                    { "TYPE": "CriticalHitPower", "NUMBER": 5 },
                    { "TYPE": "ReduceLevelExperience", "NUMBER": 1000 },
                    { "TYPE": "ReduceLevelCount", "NUMBER": 1 },
                    { "TYPE": "ReduceLevelResistance", "PERCENT": 50 },
                    { "TYPE": "AttackSource", "SOURCE": 4 },
                    { "TYPE": "AttackReach", "REACH": 3 },
                    { "TYPE": "AttackDamageRatio", "PERCENT": 50 },
                    { "TYPE": "AttackDamageRatioBonus", "PERCENT": 15 },
                    { "TYPE": "AttackDamageRatioRepeat" },
                    { "TYPE": "AttackInfinite", "INFINITE": true },
                    { "TYPE": "AttackTwice", "ATCK_TWICE": false },
                    { "TYPE": "AttackProtection", "PERCENT": 25 },
                    { "TYPE": "IgnoreAttackProtection" },
                    { "TYPE": "Intimidation" },
                    { "TYPE": "AttackStatusUnits", "PERCENT": 50, "CLASS": 12 },
                    { "TYPE": "AttackChancePick", "PERCENT": 100 },
                    { "TYPE": "AttackWoundChancePick", "PERCENT": 3 },
                    { "TYPE": "MaxCriticalHitDamage", "PERCENT": 25 },
                    { "TYPE": "SummonLevel", "NUMBER": 2 },
                    { "TYPE": "AttackLevel", "NUMBER": 1 },
                    { "TYPE": "ModifierChance", "PERCENT": 10, "MODIF_ID": "g000um9037" },
                    { "TYPE": "AttackWard", "MODIF_ID": "g000um9037" },
                    { "TYPE": "AttackClass", "CLASS": 15 },
                    { "TYPE": "ModifierPick", "MODIF_ID": "g000um9037" }
                  ]
                },
                {
                  "BELONGS_TO": "G000UM9037",
                  "CONDITIONS": [
                    { "TYPE": "Hitpoints", "COMPARE": "Less", "VALUE": 150 },
                    { "TYPE": "Small" },
                    { "TYPE": "Large" },
                    { "TYPE": "LeaderCategory", "LEADER_CAT": "Explorer" },
                    { "TYPE": "Unit", "UNIT_ID": "g000uu0001" },
                    { "TYPE": "HasModifier", "MODIF_ID": "g000um9036" },
                    { "TYPE": "NoLeaderAbility", "ABILITY": 15 },
                    { "TYPE": "NoLeaderAbility", "ABILITY": "OrbUse" }
                  ],
                  "EFFECTS": [
                    { "TYPE": "Immunity", "IMMUNITY": 4, "IMMUNECAT": "Once" },
                    { "TYPE": "ImmunityClass", "IMMUNITYC": 3, "IMMUNECATC": "Always" }
                  ]
                }
              ]
            }
            """);
        ZipFile.CreateFromDirectory(sb.GetPath("Data"), sb.GetPath("Data.galleandata"));

        GlobalDatabase db = GlobalDatabaseLoader.Load(sb.GetPath("Data.galleandata"));
        GlobalDatabase modDb = GlobalDatabaseLoader.Load(sb.GetPath("Data.galleandata"), modArchivePaths: [], new Db.ModId("renegades"));

        Assert.That(db.UnitModifierConditionalEffects, Is.Empty);
        Assert.That(modDb.UnitModifierConditionalEffects.Select(entry => entry.BelongsToId), Is.EqualTo([new Db.Id("G000UM9036"), new Db.Id("G000UM9037")]));
        Assert.That(modDb.UnitModifierConditionalEffects.Select(entry => entry.Conditions), Is.EqualTo(new Db.UnitModifierCondition[][]
        {
            [
                new Db.UnitModifierCondition(Db.UnitModifierConditionType.HitpointsPercent, Db.UnitModifierComparisonType.Less, 35),
                new Db.UnitModifierCondition(Db.UnitModifierConditionType.Level, Db.UnitModifierComparisonType.GreaterOrEqual, 3)
            ],
            [
                new Db.UnitModifierCondition(Db.UnitModifierConditionType.Hitpoints, Db.UnitModifierComparisonType.Less, 150),
                new Db.UnitModifierCondition(Db.UnitModifierConditionType.Small),
                new Db.UnitModifierCondition(Db.UnitModifierConditionType.Large),
                new Db.UnitModifierCondition(Db.UnitModifierConditionType.LeaderCategory, LeaderCategory: Db.LeaderType.Explorer),
                new Db.UnitModifierCondition(Db.UnitModifierConditionType.Unit, UnitId: new Db.Id("g000uu0001")),
                new Db.UnitModifierCondition(Db.UnitModifierConditionType.HasModifier, ModifierId: new Db.Id("g000um9036")),
                new Db.UnitModifierCondition(Db.UnitModifierConditionType.NoLeaderAbility, Ability: Db.LeaderAbilityType.TalismanUse),
                new Db.UnitModifierCondition(Db.UnitModifierConditionType.NoLeaderAbility, Ability: Db.LeaderAbilityType.OrbUse)
            ]
        }));
        Assert.That(modDb.UnitModifierConditionalEffects.Select(entry => entry.Effects), Is.EqualTo(new Db.UnitModifierConditionalEffect[][]
        {
            [
                new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.Armor, Number: 10),
                new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.Hitpoints, Percent: 5, Number: 1),
                new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.CriticalHit, CriticalHitDamage: 0, CriticalHitPower: 80),
                new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.CriticalHit),
                new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.CriticalHitDamage, Percent: 10),
                new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.CriticalHitPower, Number: 5),
                new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.ReduceLevelExperience, Number: 1000),
                new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.ReduceLevelCount, Number: 1),
                new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.ReduceLevelResistance, Percent: 50),
                new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.AttackSource, AttackSource: 4),
                new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.AttackReach, AttackReach: 3),
                new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.AttackDamageRatio, Percent: 50),
                new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.AttackDamageRatioBonus, Percent: 15),
                new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.AttackDamageRatioRepeat),
                new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.AttackInfinite, AttackInfinite: true),
                new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.AttackTwice, AttackTwice: false),
                new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.AttackProtection, Percent: 25),
                new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.IgnoreAttackProtection),
                new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.Intimidation),
                new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.AttackStatusUnits, Percent: 50, AttackClass: Db.AttackType.Poison),
                new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.AttackChancePick, Percent: 100),
                new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.AttackWoundChancePick, Percent: 3),
                new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.MaxCriticalHitDamage, Percent: 25),
                new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.SummonLevel, Number: 2),
                new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.AttackLevel, Number: 1),
                new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.ModifierChance, Percent: 10, ModifierId: new Db.Id("g000um9037")),
                new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.AttackWard, ModifierId: new Db.Id("g000um9037")),
                new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.AttackClass, AttackClass: Db.AttackType.DrainLifeOverflow),
                new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.ModifierPick, ModifierId: new Db.Id("g000um9037"))
            ],
            [
                new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.Immunity, Immunity: 4, ImmunityType: Db.ImmunityType.Once),
                new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.ImmunityClass, ImmunityClass: Db.AttackType.Paralyze, ImmunityClassType: Db.ImmunityType.Always)
            ]
        }));
    }

    [Test]
    public void NativeModifiersTest()
    {
        using Sandbox sb = Sandbox.Create();

        ZipFile.ExtractToDirectory(GameDataCommon.Path, sb.GetPath("Data"));
        sb.CreateDirectory("Data/Mods/renegades/Globals");
        sb.WriteTextFile("Data/Mods/renegades/Globals/GUmodif.json", """
            {
              "formatVersion": 1,
              "rows": [
                { "UNIT_ID": "g000000000", "MODIF_1": "g000um0001", "MODIF_2": null },
                {
                  "UNIT_ID": "g000uu0001",
                  "MODIF_1": "g000um0002",
                  "MODIF_2": "g000um0003",
                  "MODIF_3": null,
                  "MODIF_4": null,
                  "MODIF_5": null,
                  "MODIF_6": null
                }
              ]
            }
            """);
        ZipFile.CreateFromDirectory(sb.GetPath("Data"), sb.GetPath("Data.galleandata"));

        GlobalDatabase db = GlobalDatabaseLoader.Load(sb.GetPath("Data.galleandata"));
        GlobalDatabase modDb = GlobalDatabaseLoader.Load(sb.GetPath("Data.galleandata"), modArchivePaths: [], new Db.ModId("renegades"));

        Assert.That(db.UnitNativeModifiers, Is.Empty);
        Assert.That(modDb.UnitNativeModifiers, Is.EqualTo([
            new Db.UnitNativeModifier(null, new Db.Id("g000um0001")),
            new Db.UnitNativeModifier(new Db.Id("g000uu0001"), new Db.Id("g000um0002"), new Db.Id("g000um0003"))
        ]));
    }

    [Test]
    public void GroupModifiersTest()
    {
        using Sandbox sb = Sandbox.Create();

        ZipFile.ExtractToDirectory(GameDataCommon.Path, sb.GetPath("Data"));
        sb.CreateDirectory("Data/Mods/renegades/Globals");
        sb.WriteTextFile("Data/Mods/renegades/Globals/GmodifG.json", """
            {
              "formatVersion": 1,
              "rows": [
                { "BELONGS_TO": "g000um0001", "MODIF_ID": "g000um0002", "CONDITIONS": [] },
                { "BELONGS_TO": "g000um0001", "MODIF_ID": "g000um0003", "TYPE": "Behind", "CONDITIONS": [{ "TYPE": "Hitpoints", "COMPARE": "Greater", "VALUE": 0 }, { "TYPE": "Level", "COMPARE": "Less", "VALUE": 2 }] }
              ]
            }
            """);
        ZipFile.CreateFromDirectory(sb.GetPath("Data"), sb.GetPath("Data.galleandata"));

        GlobalDatabase db = GlobalDatabaseLoader.Load(sb.GetPath("Data.galleandata"));
        GlobalDatabase modDb = GlobalDatabaseLoader.Load(sb.GetPath("Data.galleandata"), modArchivePaths: [], new Db.ModId("renegades"));

        Assert.That(db.UnitGroupModifiers, Is.Empty);
        Assert.That(modDb.UnitGroupModifiers, Is.EqualTo([
            new Db.UnitGroupModifier(new Db.Id("g000um0001"), new Db.Id("g000um0002"), []),
            new Db.UnitGroupModifier(new Db.Id("g000um0001"), new Db.Id("g000um0003"), [new Db.UnitModifierCondition(Db.UnitModifierConditionType.Hitpoints, Db.UnitModifierComparisonType.Greater, 0), new Db.UnitModifierCondition(Db.UnitModifierConditionType.Level, Db.UnitModifierComparisonType.Less, 2)], Db.UnitGroupModifierType.Behind)
        ]).UsingPropertiesComparer());
    }

    [Test]
    public void NativeModifiersUnknownColumnTest()
    {
        using Sandbox sb = Sandbox.Create();

        ZipFile.ExtractToDirectory(GameDataCommon.Path, sb.GetPath("Data"));
        sb.CreateDirectory("Data/Mods/renegades/Globals");
        sb.WriteTextFile("Data/Mods/renegades/Globals/GUmodif.json", """
            {
              "formatVersion": 1,
              "rows": [
                { "UNIT_ID": "g000uu0001", "MODIF_1": "g000um0001", "MODIF_7": "g000um0002" }
              ]
            }
            """);
        ZipFile.CreateFromDirectory(sb.GetPath("Data"), sb.GetPath("Data.galleandata"));

        Assert.That(
            () => GlobalDatabaseLoader.Load(sb.GetPath("Data.galleandata"), modArchivePaths: [], new Db.ModId("renegades")),
            Throws.TypeOf<JsonException>().With.Message.EqualTo("The JSON property 'MODIF_7' could not be mapped to any .NET member contained in type 'Gallean.Entities.Db+UnitNativeModifier'."));
    }

    [Test]
    public void ScenarioEventConditionsTest()
    {
        using Sandbox sb = Sandbox.Create();

        sb.CreateDirectory("Data/Scens/S001SC0000");
        sb.WriteTextFile("Data/Scens/Sinfo.json", """{"formatVersion":1,"rows":[]}""");
        sb.WriteTextFile("Data/Scens/S001SC0000/SEvCond.json", """
            {
              "formatVersion": 1,
              "rows": [
                {
                  "NO_SCEN": "S001SC0000",
                  "ID": "S001EV0000",
                  "NUM": null,
                  "CATEGORY": 0,
                  "ID_LOC": null,
                  "ID_STACK": null,
                  "ID_RUIN": null,
                  "ID_CITY": null,
                  "ID_SITE": null,
                  "ID_PLAYER1": null,
                  "ID_PLAYER2": null,
                  "TYPE_ITEM": null,
                  "FREQUENCY": 3,
                  "PCT_LAND": null,
                  "DIPLOMACY": null,
                  "ALLIANCE": null,
                  "MISC_INT": null,
                  "MISC_INT2": null,
                  "MISC_INT3": null,
                  "MISC_INT4": null,
                  "MISC_INT5": null,
                  "MISC_INT6": null,
                  "MISC_INT7": null
                },
                {
                  "NO_SCEN": "S001SC0000",
                  "ID": "S001EV0000",
                  "NUM": null,
                  "CATEGORY": 0,
                  "ID_LOC": null,
                  "ID_STACK": null,
                  "ID_RUIN": null,
                  "ID_CITY": null,
                  "ID_SITE": null,
                  "ID_PLAYER1": null,
                  "ID_PLAYER2": null,
                  "TYPE_ITEM": null,
                  "FREQUENCY": 4,
                  "PCT_LAND": null,
                  "DIPLOMACY": null,
                  "ALLIANCE": null,
                  "MISC_INT": null,
                  "MISC_INT2": null,
                  "MISC_INT3": null,
                  "MISC_INT4": null,
                  "MISC_INT5": null,
                  "MISC_INT6": null,
                  "MISC_INT7": null,
                  "BANK": null,
                  "GRE": null,
                  "MODE": null,
                  "AI": null,
                  "VAR1": null,
                  "VAR2": null,
                  "CMP": null
                },
                {
                  "NO_SCEN": "S001SC0000",
                  "ID": "S001EV0000",
                  "NUM": null,
                  "CATEGORY": 19,
                  "ID_LOC": null,
                  "ID_STACK": null,
                  "ID_RUIN": null,
                  "ID_CITY": null,
                  "ID_SITE": null,
                  "ID_PLAYER1": null,
                  "ID_PLAYER2": null,
                  "TYPE_ITEM": null,
                  "FREQUENCY": null,
                  "PCT_LAND": null,
                  "DIPLOMACY": null,
                  "ALLIANCE": null,
                  "MISC_INT": null,
                  "MISC_INT2": null,
                  "MISC_INT3": null,
                  "MISC_INT4": null,
                  "MISC_INT5": null,
                  "MISC_INT6": null,
                  "MISC_INT7": null,
                  "BANK": "g0300:r0000:y0050:e0000:w0000:b0000",
                  "GRE": true,
                  "MODE": null,
                  "AI": null,
                  "VAR1": null,
                  "VAR2": null,
                  "CMP": null
                },
                {
                  "NO_SCEN": "S001SC0000",
                  "ID": "S001EV0000",
                  "NUM": null,
                  "CATEGORY": 20,
                  "ID_LOC": null,
                  "ID_STACK": null,
                  "ID_RUIN": null,
                  "ID_CITY": null,
                  "ID_SITE": null,
                  "ID_PLAYER1": null,
                  "ID_PLAYER2": null,
                  "TYPE_ITEM": null,
                  "FREQUENCY": null,
                  "PCT_LAND": null,
                  "DIPLOMACY": null,
                  "ALLIANCE": null,
                  "MISC_INT": null,
                  "MISC_INT2": null,
                  "MISC_INT3": null,
                  "MISC_INT4": null,
                  "MISC_INT5": null,
                  "MISC_INT6": null,
                  "MISC_INT7": null,
                  "BANK": null,
                  "GRE": null,
                  "MODE": 1,
                  "AI": null,
                  "VAR1": null,
                  "VAR2": null,
                  "CMP": null
                },
                {
                  "NO_SCEN": "S001SC0000",
                  "ID": "S001EV0000",
                  "NUM": null,
                  "CATEGORY": 21,
                  "ID_LOC": null,
                  "ID_STACK": null,
                  "ID_RUIN": null,
                  "ID_CITY": null,
                  "ID_SITE": null,
                  "ID_PLAYER1": null,
                  "ID_PLAYER2": null,
                  "TYPE_ITEM": null,
                  "FREQUENCY": null,
                  "PCT_LAND": null,
                  "DIPLOMACY": null,
                  "ALLIANCE": null,
                  "MISC_INT": null,
                  "MISC_INT2": null,
                  "MISC_INT3": null,
                  "MISC_INT4": null,
                  "MISC_INT5": null,
                  "MISC_INT6": null,
                  "MISC_INT7": null,
                  "BANK": null,
                  "GRE": null,
                  "MODE": null,
                  "AI": true,
                  "VAR1": null,
                  "VAR2": null,
                  "CMP": null
                },
                {
                  "NO_SCEN": "S001SC0000",
                  "ID": "S001EV0000",
                  "NUM": null,
                  "CATEGORY": 22,
                  "ID_LOC": null,
                  "ID_STACK": null,
                  "ID_RUIN": null,
                  "ID_CITY": null,
                  "ID_SITE": null,
                  "ID_PLAYER1": null,
                  "ID_PLAYER2": null,
                  "TYPE_ITEM": null,
                  "FREQUENCY": null,
                  "PCT_LAND": null,
                  "DIPLOMACY": null,
                  "ALLIANCE": null,
                  "MISC_INT": null,
                  "MISC_INT2": null,
                  "MISC_INT3": null,
                  "MISC_INT4": null,
                  "MISC_INT5": null,
                  "MISC_INT6": null,
                  "MISC_INT7": null,
                  "BANK": null,
                  "GRE": null,
                  "MODE": null,
                  "AI": null,
                  "VAR1": 2,
                  "VAR2": 0,
                  "CMP": 4
                },
                {
                  "NO_SCEN": "S001SC0000",
                  "ID": "S001EV0000",
                  "NUM": null,
                  "CATEGORY": 23,
                  "ID_LOC": null,
                  "ID_STACK": null,
                  "ID_RUIN": null,
                  "ID_CITY": null,
                  "ID_SITE": null,
                  "ID_PLAYER1": null,
                  "ID_PLAYER2": null,
                  "TYPE_ITEM": null,
                  "FREQUENCY": null,
                  "PCT_LAND": null,
                  "DIPLOMACY": null,
                  "ALLIANCE": null,
                  "MISC_INT": null,
                  "MISC_INT2": null,
                  "MISC_INT3": null,
                  "MISC_INT4": null,
                  "MISC_INT5": null,
                  "MISC_INT6": null,
                  "MISC_INT7": null,
                  "BANK": null,
                  "GRE": null,
                  "MODE": null,
                  "AI": null,
                  "VAR1": null,
                  "VAR2": null,
                  "CMP": null,
                  "CODE": "return scenario.difficulty == Difficulty.Easy",
                  "DESCR": "Easy game"
                }
              ]
            }
            """);
        ZipFile.CreateFromDirectory(sb.GetPath("Data"), sb.GetPath("Data.galleandata"));

        ScenarioDatabase db = ScenarioDatabaseLoader.Load(sb.GetPath("Data.galleandata"));

        Assert.That(db.ScenarioEventConditions, Is.EqualTo([
            new Db.ScenarioEventCondition(
                new Db.ScenarioId("S001SC0000"),
                new Db.Id("S001EV0000"),
                Number: null,
                Db.ScenarioEventConditionType.Frequency,
                IdLocation: null,
                IdStack: null,
                IdRuin: null,
                IdCity: null,
                IdSite: null,
                IdPlayer1: null,
                IdPlayer2: null,
                TypeItem: null,
                Frequency: 3,
                PercentLand: null,
                Diplomacy: null,
                Alliance: null,
                MiscInt: null,
                MiscInt2: null,
                MiscInt3: null,
                MiscInt4: null,
                MiscInt5: null,
                MiscInt6: null,
                MiscInt7: null),
            new Db.ScenarioEventCondition(
                new Db.ScenarioId("S001SC0000"),
                new Db.Id("S001EV0000"),
                Number: null,
                Db.ScenarioEventConditionType.Frequency,
                IdLocation: null,
                IdStack: null,
                IdRuin: null,
                IdCity: null,
                IdSite: null,
                IdPlayer1: null,
                IdPlayer2: null,
                TypeItem: null,
                Frequency: 4,
                PercentLand: null,
                Diplomacy: null,
                Alliance: null,
                MiscInt: null,
                MiscInt2: null,
                MiscInt3: null,
                MiscInt4: null,
                MiscInt5: null,
                MiscInt6: null,
                MiscInt7: null),
            new Db.ScenarioEventCondition(
                new Db.ScenarioId("S001SC0000"),
                new Db.Id("S001EV0000"),
                Number: null,
                Db.ScenarioEventConditionType.OwningResource,
                IdLocation: null,
                IdStack: null,
                IdRuin: null,
                IdCity: null,
                IdSite: null,
                IdPlayer1: null,
                IdPlayer2: null,
                TypeItem: null,
                Frequency: null,
                PercentLand: null,
                Diplomacy: null,
                Alliance: null,
                MiscInt: null,
                MiscInt2: null,
                MiscInt3: null,
                MiscInt4: null,
                MiscInt5: null,
                MiscInt6: null,
                MiscInt7: null,
                Bank: new Db.ResourceSet(Gold: 300, DeathMana: 0, RuneMana: 0, LifeMana: 50, InfernalMana: 0, GroveMana: 0),
                GreaterOrEqual: true),
            new Db.ScenarioEventCondition(
                new Db.ScenarioId("S001SC0000"),
                new Db.Id("S001EV0000"),
                Number: null,
                Db.ScenarioEventConditionType.GameMode,
                IdLocation: null,
                IdStack: null,
                IdRuin: null,
                IdCity: null,
                IdSite: null,
                IdPlayer1: null,
                IdPlayer2: null,
                TypeItem: null,
                Frequency: null,
                PercentLand: null,
                Diplomacy: null,
                Alliance: null,
                MiscInt: null,
                MiscInt2: null,
                MiscInt3: null,
                MiscInt4: null,
                MiscInt5: null,
                MiscInt6: null,
                MiscInt7: null,
                Mode: 1),
            new Db.ScenarioEventCondition(
                new Db.ScenarioId("S001SC0000"),
                new Db.Id("S001EV0000"),
                Number: null,
                Db.ScenarioEventConditionType.PlayerType,
                IdLocation: null,
                IdStack: null,
                IdRuin: null,
                IdCity: null,
                IdSite: null,
                IdPlayer1: null,
                IdPlayer2: null,
                TypeItem: null,
                Frequency: null,
                PercentLand: null,
                Diplomacy: null,
                Alliance: null,
                MiscInt: null,
                MiscInt2: null,
                MiscInt3: null,
                MiscInt4: null,
                MiscInt5: null,
                MiscInt6: null,
                MiscInt7: null,
                Ai: true),
            new Db.ScenarioEventCondition(
                new Db.ScenarioId("S001SC0000"),
                new Db.Id("S001EV0000"),
                Number: null,
                Db.ScenarioEventConditionType.VariableComparison,
                IdLocation: null,
                IdStack: null,
                IdRuin: null,
                IdCity: null,
                IdSite: null,
                IdPlayer1: null,
                IdPlayer2: null,
                TypeItem: null,
                Frequency: null,
                PercentLand: null,
                Diplomacy: null,
                Alliance: null,
                MiscInt: null,
                MiscInt2: null,
                MiscInt3: null,
                MiscInt4: null,
                MiscInt5: null,
                MiscInt6: null,
                MiscInt7: null,
                Variable1: 2,
                Variable2: 0,
                Comparison: 4),
            new Db.ScenarioEventCondition(
                new Db.ScenarioId("S001SC0000"),
                new Db.Id("S001EV0000"),
                Number: null,
                Db.ScenarioEventConditionType.Script,
                IdLocation: null,
                IdStack: null,
                IdRuin: null,
                IdCity: null,
                IdSite: null,
                IdPlayer1: null,
                IdPlayer2: null,
                TypeItem: null,
                Frequency: null,
                PercentLand: null,
                Diplomacy: null,
                Alliance: null,
                MiscInt: null,
                MiscInt2: null,
                MiscInt3: null,
                MiscInt4: null,
                MiscInt5: null,
                MiscInt6: null,
                MiscInt7: null,
                Code: "return scenario.difficulty == Difficulty.Easy",
                Description: "Easy game")
        ]));
    }

    [Test]
    public void LeaderUpgradeLeaderCategoryTest()
    {
        using Sandbox sb = Sandbox.Create();

        ZipFile.ExtractToDirectory(GameDataCommon.Path, sb.GetPath("Data"));
        sb.CreateDirectory("Data/Mods/renegades/Globals");
        sb.WriteTextFile("Data/Mods/renegades/Globals/GleaUpg.json", """
            {
              "formatVersion": 1,
              "rows": [
                {
                  "BELONGS_TO": "g000LR0001",
                  "MODIF_ID": "g000um4008",
                  "MIN_LEVEL": 4,
                  "NAME_TXT": "x000tga008",
                  "DESC_TXT": "x000tga108",
                  "PRIORITY": 80
                },
                {
                  "BELONGS_TO": "g000LR0001",
                  "MODIF_ID": "g000um4009",
                  "MIN_LEVEL": 6,
                  "NAME_TXT": "x000tga009",
                  "DESC_TXT": "x000tga109",
                  "PRIORITY": 85,
                  "LEADER_CAT": "Rod"
                }
              ]
            }
            """);
        ZipFile.CreateFromDirectory(sb.GetPath("Data"), sb.GetPath("Data.galleandata"));

        GlobalDatabase modDb = GlobalDatabaseLoader.Load(sb.GetPath("Data.galleandata"), modArchivePaths: [], new Db.ModId("renegades"));

        Assert.That(modDb.LeaderUpgrades, Is.EqualTo([
            new Db.LeaderUpgrade(new Db.Id("g000LR0001"), new Db.Id("g000um4008"), 4, "x000tga008", "x000tga108", 80),
            new Db.LeaderUpgrade(new Db.Id("g000LR0001"), new Db.Id("g000um4009"), 6, "x000tga009", "x000tga109", 85, LeaderCategory: Db.LeaderType.Rod)
        ]));
    }

    [Test]
    public void WorldModifiersTest()
    {
        using Sandbox sb = Sandbox.Create();

        ZipFile.ExtractToDirectory(GameDataCommon.Path, sb.GetPath("Data"));
        sb.CreateDirectory("Data/Mods/renegades/Globals");
        sb.WriteTextFile("Data/Mods/renegades/Globals/GmodifW.json", """
            {
              "formatVersion": 1,
              "rows": [
                { "BELONGS_TO": "g000um0001", "TYPE": "Lord", "LORD_CAT": "Warrior", "MODIF_ID": "g000um0002" },
                { "BELONGS_TO": "g000um0001", "TYPE": "Terrain", "TERRAIN": "Undead", "MODIF_ID": "g000um0003" },
                { "BELONGS_TO": "g000um0001", "TYPE": "Ground", "GROUND": "Forest", "MODIF_ID": "g000um0005" },
                { "BELONGS_TO": "g000um0002", "TYPE": "Fortification", "MODIF_ID": "g000um0003" },
                { "BELONGS_TO": "g000um0002", "TYPE": "Fortification", "RACE": "Elf", "MODIF_ID": "g000um0005" },
                { "BELONGS_TO": "g000um0002", "TYPE": "Position", "POSITION": 3, "MODIF_ID": "g000um0005" },
                {
                  "BELONGS_TO": "g000um0002",
                  "TYPE": "Nearby",
                  "NEAR_MODIF": "g000um0001",
                  "RADIUS": 4,
                  "HOSTILE": true,
                  "MODIF_ID": "g000um0005"
                },
                { "BELONGS_TO": "g000um0002", "TYPE": "Pick", "MODIF_ID": "g000um0005" },
                { "BELONGS_TO": "g000um0002", "TYPE": "OwnTerrain", "MODIF_ID": "g000um0001" },
                { "BELONGS_TO": "g000um0002", "TYPE": "Ruin", "MODIF_ID": "g000um0003" },
                { "BELONGS_TO": "g000um0002", "TYPE": "NearbyRuin", "RADIUS": 1, "MODIF_ID": "g000um0005" },
                { "BELONGS_TO": "g000um0002", "TYPE": "NearbyFortification", "RADIUS": 2, "MODIF_ID": "g000um0001" },
                { "BELONGS_TO": "g000um0002", "TYPE": "NearbyResourceNode", "RADIUS": 3, "MODIF_ID": "g000um0003" },
                { "BELONGS_TO": "g000um0002", "TYPE": "EquipmentItem", "SLOTS": ["Artifact2", "Artifact1"], "ITEM_ID": "g000ig2001", "MODIF_ID": "g000um0001" },
                { "BELONGS_TO": "g000um0002", "TYPE": "EquipmentValue", "SLOTS": ["Banner", "Boots"], "GOLD": 3000, "MODIF_ID": "g000um0001" },
                { "BELONGS_TO": "g000um0002", "TYPE": "TotalExperience", "EXPERIENCE": 2000, "MODIF_ID": "g000um0003" },
                {
                  "BELONGS_TO": "g000um0002",
                  "TYPE": "ScenarioVariable",
                  "VARIABLE": "ARMOR_FLAT",
                  "IGNORED_BY": ["g000um0001", "g000um0005"],
                  "MODIF_ID": "g000um0003"
                }
              ]
            }
            """);
        ZipFile.CreateFromDirectory(sb.GetPath("Data"), sb.GetPath("Data.galleandata"));

        GlobalDatabase db = GlobalDatabaseLoader.Load(sb.GetPath("Data.galleandata"));
        GlobalDatabase modDb = GlobalDatabaseLoader.Load(sb.GetPath("Data.galleandata"), modArchivePaths: [], new Db.ModId("renegades"));

        Assert.That(db.UnitWorldModifiers, Is.Empty);
        Assert.That(modDb.UnitWorldModifiers, Is.EqualTo([
            new Db.UnitWorldModifier(new Db.Id("g000um0001"), Db.UnitWorldModifierConditionType.Lord, new Db.Id("g000um0002"), LordCategory: Db.LordType.Warrior),
            new Db.UnitWorldModifier(new Db.Id("g000um0001"), Db.UnitWorldModifierConditionType.Terrain, new Db.Id("g000um0003"), Terrain: Db.TerrainType.Undead),
            new Db.UnitWorldModifier(new Db.Id("g000um0001"), Db.UnitWorldModifierConditionType.Ground, new Db.Id("g000um0005"), Ground: Db.GroundType.Forest),
            new Db.UnitWorldModifier(new Db.Id("g000um0002"), Db.UnitWorldModifierConditionType.Fortification, new Db.Id("g000um0003")),
            new Db.UnitWorldModifier(new Db.Id("g000um0002"), Db.UnitWorldModifierConditionType.Fortification, new Db.Id("g000um0005"), Race: Db.RaceType.Elf),
            new Db.UnitWorldModifier(new Db.Id("g000um0002"), Db.UnitWorldModifierConditionType.Position, new Db.Id("g000um0005"), Position: 3),
            new Db.UnitWorldModifier(new Db.Id("g000um0002"), Db.UnitWorldModifierConditionType.Nearby, new Db.Id("g000um0005"), NearbyModifierId: new Db.Id("g000um0001"), Radius: 4, IsHostile: true),
            new Db.UnitWorldModifier(new Db.Id("g000um0002"), Db.UnitWorldModifierConditionType.Pick, new Db.Id("g000um0005")),
            new Db.UnitWorldModifier(new Db.Id("g000um0002"), Db.UnitWorldModifierConditionType.OwnTerrain, new Db.Id("g000um0001")),
            new Db.UnitWorldModifier(new Db.Id("g000um0002"), Db.UnitWorldModifierConditionType.Ruin, new Db.Id("g000um0003")),
            new Db.UnitWorldModifier(new Db.Id("g000um0002"), Db.UnitWorldModifierConditionType.NearbyRuin, new Db.Id("g000um0005"), Radius: 1),
            new Db.UnitWorldModifier(new Db.Id("g000um0002"), Db.UnitWorldModifierConditionType.NearbyFortification, new Db.Id("g000um0001"), Radius: 2),
            new Db.UnitWorldModifier(new Db.Id("g000um0002"), Db.UnitWorldModifierConditionType.NearbyResourceNode, new Db.Id("g000um0003"), Radius: 3),
            new Db.UnitWorldModifier(
                new Db.Id("g000um0002"),
                Db.UnitWorldModifierConditionType.EquipmentItem,
                new Db.Id("g000um0001"),
                Slots: [Db.LeaderEquipmentSlotType.Artifact2, Db.LeaderEquipmentSlotType.Artifact1],
                ItemId: new Db.Id("g000ig2001")),
            new Db.UnitWorldModifier(
                new Db.Id("g000um0002"),
                Db.UnitWorldModifierConditionType.EquipmentValue,
                new Db.Id("g000um0001"),
                Slots: [Db.LeaderEquipmentSlotType.Banner, Db.LeaderEquipmentSlotType.Boots],
                Gold: 3000),
            new Db.UnitWorldModifier(new Db.Id("g000um0002"), Db.UnitWorldModifierConditionType.TotalExperience, new Db.Id("g000um0003"), Experience: 2000),
            new Db.UnitWorldModifier(
                new Db.Id("g000um0002"),
                Db.UnitWorldModifierConditionType.ScenarioVariable,
                new Db.Id("g000um0003"),
                VariableName: "ARMOR_FLAT",
                IgnoredByModifierIds: [new Db.Id("g000um0001"), new Db.Id("g000um0005")])
        ]).UsingPropertiesComparer());
    }

    [Test]
    public void ScriptModulesTest()
    {
        using Sandbox sb = Sandbox.Create();

        ZipFile.ExtractToDirectory(GameDataCommon.Path, sb.GetPath("Data"));
        sb.CreateDirectory("Data/Mods/renegades/Globals");
        sb.WriteTextFile("Data/Mods/renegades/Globals/GScript.json", """
            {
              "formatVersion": 1,
              "rows": [
                { "NAME": "Camp_Scripts", "CODE": "function isCamp()\n    return true\nend" },
                { "NAME": "Empty", "CODE": "" }
              ]
            }
            """);
        ZipFile.CreateFromDirectory(sb.GetPath("Data"), sb.GetPath("Data.galleandata"));

        GlobalDatabase db = GlobalDatabaseLoader.Load(sb.GetPath("Data.galleandata"));
        GlobalDatabase modDb = GlobalDatabaseLoader.Load(sb.GetPath("Data.galleandata"), modArchivePaths: [], new Db.ModId("renegades"));

        Assert.That(db.ScriptModules, Is.Empty);
        Assert.That(modDb.ScriptModules, Is.EquivalentTo(new Dictionary<string, Db.ScriptModule>
        {
            ["Camp_Scripts"] = new Db.ScriptModule("Camp_Scripts", "function isCamp()\n    return true\nend"),
            ["Empty"] = new Db.ScriptModule("Empty", "")
        }));
    }

    [Test]
    public void ModFileTest()
    {
        using Sandbox sb = Sandbox.Create();

        sb.CreateDirectory("Data/Campaign");
        sb.CreateDirectory("Renegades/Mods/renegades/Campaign");
        sb.WriteTextFile("Data/Campaign/CCamp.json", """
            {
              "formatVersion": 1,
              "rows": [
                {
                  "CAMP_ID": "C000CC0002",
                  "PLAY_RACE": 0,
                  "CONCLUSION": "ConcHu",
                  "NAME_ID": "X000TAE001",
                  "SKIRMISH": false,
                  "CANIMPORT": false
                }
              ]
            }
            """);
        sb.WriteTextFile("Data/Campaign/CScen.json", """
            {
              "formatVersion": 1,
              "rows": [
                {
                  "CAMP_ID": "C000CC0002",
                  "SCEN_NO": 1,
                  "SCEN_ID": "S107SC0000",
                  "SMK_BRIEF": "BRIEFH01",
                  "SMK_WIN": "DEFWIN",
                  "SMK_LOSE": "DEFLOSE",
                  "WAV_WIN": "WINH01"
                }
              ]
            }
            """);
        sb.WriteTextFile("Renegades/Mods/renegades/Campaign/CCamp.json", """
            {
              "formatVersion": 1,
              "rows": [
                {
                  "CAMP_ID": "C000CC0009",
                  "PLAY_RACE": 5,
                  "CONCLUSION": null,
                  "NAME_ID": "X000TAE009",
                  "SKIRMISH": false,
                  "CANIMPORT": true
                }
              ]
            }
            """);
        ZipFile.CreateFromDirectory(sb.GetPath("Data"), sb.GetPath("Data.galleandata"));
        ZipFile.CreateFromDirectory(sb.GetPath("Renegades"), sb.GetPath("Renegades.galleandata"));

        CampaignDatabase db = CampaignDatabaseLoader.Load(sb.GetPath("Data.galleandata"));
        CampaignDatabase modDb = CampaignDatabaseLoader.Load(sb.GetPath("Data.galleandata"), [sb.GetPath("Renegades.galleandata")], new Db.ModId("renegades"));

        Assert.That(db.Campaigns.Values, Is.EqualTo([new Db.Campaign(new Db.Id("C000CC0002"), Db.RaceType.Human, "ConcHu", "X000TAE001", false, false)]));
        Assert.That(db.CampaignScenarios, Is.EqualTo([new Db.CampaignScenario(new Db.Id("C000CC0002"), 1, "S107SC0000", "BRIEFH01", "DEFWIN", "DEFLOSE", "WINH01")]));
        Assert.That(modDb.Campaigns.Values, Is.EqualTo([new Db.Campaign(new Db.Id("C000CC0009"), Db.RaceType.Elf, null, "X000TAE009", false, true)]));
        Assert.That(modDb.CampaignScenarios, Is.EqualTo([new Db.CampaignScenario(new Db.Id("C000CC0002"), 1, "S107SC0000", "BRIEFH01", "DEFWIN", "DEFLOSE", "WINH01")]));
    }

    [Test]
    public void ModFilesTest()
    {
        using Sandbox sb = Sandbox.Create();

        sb.CreateDirectory("Data/Campaign");
        sb.CreateDirectory("Data/Mods/renegades/Campaign");
        sb.CreateDirectory("First/Campaign");
        sb.CreateDirectory("First/Mods/renegades/Campaign");
        sb.CreateDirectory("Second/Mods/renegades/Campaign");
        sb.WriteTextFile("Data/Campaign/CCamp.json", """{"formatVersion":1,"rows":[{"CAMP_ID":"C000CC0002","PLAY_RACE":0,"CONCLUSION":"ConcHu","NAME_ID":"X000TAE001","SKIRMISH":false,"CANIMPORT":false}]}""");
        sb.WriteTextFile("Data/Campaign/CScen.json", """{"formatVersion":1,"rows":[{"CAMP_ID":"C000CC0002","SCEN_NO":1,"SCEN_ID":"S107SC0000","SMK_BRIEF":"BRIEFH01","SMK_WIN":"DEFWIN","SMK_LOSE":"DEFLOSE","WAV_WIN":"WINH01"}]}""");
        sb.WriteTextFile("Data/Mods/renegades/Campaign/CCamp.json", """{"formatVersion":1,"rows":[{"CAMP_ID":"C000CC0007","PLAY_RACE":5,"CONCLUSION":null,"NAME_ID":"X000TAE007","SKIRMISH":false,"CANIMPORT":true}]}""");
        sb.WriteTextFile("First/Campaign/CCamp.json", """{"formatVersion":1,"rows":[{"CAMP_ID":"C000CC0001","PLAY_RACE":4,"CONCLUSION":null,"NAME_ID":"X000TAE000","SKIRMISH":true,"CANIMPORT":true}]}""");
        sb.WriteTextFile("First/Mods/renegades/Campaign/CCamp.json", """{"formatVersion":1,"rows":[{"CAMP_ID":"C000CC0008","PLAY_RACE":5,"CONCLUSION":null,"NAME_ID":"X000TAE008","SKIRMISH":false,"CANIMPORT":true}]}""");
        sb.WriteTextFile("First/Mods/renegades/Campaign/CScen.json", """{"formatVersion":1,"rows":[{"CAMP_ID":"C000CC0009","SCEN_NO":1,"SCEN_ID":"S201SC0000","SMK_BRIEF":"BRIEFE01","SMK_WIN":"DEFWIN","SMK_LOSE":"DEFLOSE","WAV_WIN":"WINE01"}]}""");
        sb.WriteTextFile("Second/Mods/renegades/Campaign/CCamp.json", """{"formatVersion":1,"rows":[{"CAMP_ID":"C000CC0009","PLAY_RACE":5,"CONCLUSION":null,"NAME_ID":"X000TAE009","SKIRMISH":false,"CANIMPORT":true}]}""");
        ZipFile.CreateFromDirectory(sb.GetPath("Data"), sb.GetPath("Data.galleandata"));
        ZipFile.CreateFromDirectory(sb.GetPath("First"), sb.GetPath("First.galleandata"));
        ZipFile.CreateFromDirectory(sb.GetPath("Second"), sb.GetPath("Second.galleandata"));

        CampaignDatabase db = CampaignDatabaseLoader.Load(sb.GetPath("Data.galleandata"), [sb.GetPath("First.galleandata"), sb.GetPath("Second.galleandata")], modId: null);
        CampaignDatabase modDb = CampaignDatabaseLoader.Load(sb.GetPath("Data.galleandata"), [sb.GetPath("First.galleandata"), sb.GetPath("Second.galleandata")], new Db.ModId("renegades"));

        Assert.That(db.Campaigns.Values, Is.EqualTo([new Db.Campaign(new Db.Id("C000CC0002"), Db.RaceType.Human, "ConcHu", "X000TAE001", false, false)]));
        Assert.That(db.CampaignScenarios, Is.EqualTo([new Db.CampaignScenario(new Db.Id("C000CC0002"), 1, "S107SC0000", "BRIEFH01", "DEFWIN", "DEFLOSE", "WINH01")]));
        Assert.That(modDb.Campaigns.Values, Is.EqualTo([new Db.Campaign(new Db.Id("C000CC0009"), Db.RaceType.Elf, null, "X000TAE009", false, true)]));
        Assert.That(modDb.CampaignScenarios, Is.EqualTo([new Db.CampaignScenario(new Db.Id("C000CC0009"), 1, "S201SC0000", "BRIEFE01", "DEFWIN", "DEFLOSE", "WINE01")]));
    }

    [Test]
    public void NoModFileTest()
    {
        using Sandbox sb = Sandbox.Create();

        Assert.That(
            () => GlobalDatabaseLoader.Load(GameDataCommon.Path, [sb.GetPath("Renegades.galleandata")], new Db.ModId("renegades")),
            Throws.TypeOf<FileNotFoundException>());
    }
}
