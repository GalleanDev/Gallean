using System.Collections.Frozen;
using System.Diagnostics.CodeAnalysis;
using Gallean.Common;
using Gallean.Engine.Contracts;

namespace Gallean.Assets;

public closed record AssetSoundKey : AssetKey, IParsable<AssetSoundKey>
{
    public sealed record MenuMusic : AssetSoundKey
    {
        internal const string Category = "menu-music";

        protected override string NeutralId => Category;
    }

    public sealed record WorldMusic(int Variant) : AssetSoundKey
    {
        internal const string Category = "world-music";

        public const int VariantCount = 11;

        public int Variant { get; } = Variant.Mod(VariantCount);

        protected override string NeutralId => $"{Category}/{Variant}";

        internal static WorldMusic? Parse(IReadOnlyList<string> tokens)
        {
            return tokens switch
            {
                [string variant] => new WorldMusic(ParseInt(variant)) { ModId = null },
                _ => null
            };
        }
    }

    public sealed record AmbientMusic(int Variant) : AssetSoundKey
    {
        internal const string Category = "ambient-music";

        public const int VariantCount = 11;

        public int Variant { get; } = Variant.Mod(VariantCount);

        protected override string NeutralId => $"{Category}/{Variant}";

        internal static AmbientMusic? Parse(IReadOnlyList<string> tokens)
        {
            return tokens switch
            {
                [string variant] => new AmbientMusic(ParseInt(variant)) { ModId = null },
                _ => null
            };
        }
    }

    public sealed record CapitalMusic(WorldRace Race, int Variant) : AssetSoundKey
    {
        internal const string Category = "capital-music";

        public const int VariantCount = 6;

        public int Variant { get; } = Variant.Mod(VariantCount);

        protected override string NeutralId => $"{Category}/{Token(Race)}/{Variant}";

        internal static CapitalMusic? Parse(IReadOnlyList<string> tokens)
        {
            return tokens switch
            {
                [string race, string variant] => new CapitalMusic(ParseEnum<WorldRace>(race), ParseInt(variant)) { ModId = null },
                _ => null
            };
        }
    }

    public sealed record BattleMusic(int Variant) : AssetSoundKey
    {
        internal const string Category = "battle-music";

        public const int VariantCount = 6;

        public int Variant { get; } = Variant.Mod(VariantCount);

        protected override string NeutralId => $"{Category}/{Variant}";

        internal static BattleMusic? Parse(IReadOnlyList<string> tokens)
        {
            return tokens switch
            {
                [string variant] => new BattleMusic(ParseInt(variant)) { ModId = null },
                _ => null
            };
        }
    }

    public sealed record BriefingMusic : AssetSoundKey
    {
        internal const string Category = "briefing-music";

        protected override string NeutralId => Category;
    }

    public sealed record StartupMusic : AssetSoundKey
    {
        internal const string Category = "startup-music";

        protected override string NeutralId => Category;
    }

    public sealed record VictoryMusic(ScenarioId ScenarioId) : AssetSoundKey
    {
        internal const string Category = "victory-music";

        protected override string NeutralId => $"{Category}/{Token(ScenarioId)}";

        internal static VictoryMusic? Parse(IReadOnlyList<string> tokens)
        {
            return tokens switch
            {
                [string scenarioId] => new VictoryMusic(new ScenarioId(scenarioId)) { ModId = null },
                _ => null
            };
        }
    }

    public sealed record BriefingVoice(ScenarioId ScenarioId) : AssetSoundKey
    {
        internal const string Category = "briefing-voice";

        protected override string NeutralId => $"{Category}/{Token(ScenarioId)}";

        internal static BriefingVoice? Parse(IReadOnlyList<string> tokens)
        {
            return tokens switch
            {
                [string scenarioId] => new BriefingVoice(new ScenarioId(scenarioId)) { ModId = null },
                _ => null
            };
        }
    }

    public sealed record VictoryVoice(ScenarioId ScenarioId) : AssetSoundKey
    {
        internal const string Category = "victory-voice";

        protected override string NeutralId => $"{Category}/{Token(ScenarioId)}";

        internal static VictoryVoice? Parse(IReadOnlyList<string> tokens)
        {
            return tokens switch
            {
                [string scenarioId] => new VictoryVoice(new ScenarioId(scenarioId)) { ModId = null },
                _ => null
            };
        }
    }

    public sealed record ScenarioEventVoice(ScenarioId ScenarioId, ScenarioTextId TextId) : AssetSoundKey
    {
        internal const string Category = "scenario-event-voice";

        protected override string NeutralId => $"{Category}/{Token(ScenarioId)}/{Token(TextId)}";

        internal static ScenarioEventVoice? Parse(IReadOnlyList<string> tokens)
        {
            return tokens switch
            {
                [string scenarioId, string textId] => new ScenarioEventVoice(
                    new ScenarioId(scenarioId),
                    new ScenarioTextId(textId)) { ModId = null },
                _ => null
            };
        }
    }

    public sealed record InterfaceOpen : AssetSoundKey
    {
        internal const string Category = "interface-open";

        protected override string NeutralId => Category;
    }

    public sealed record Beep : AssetSoundKey
    {
        internal const string Category = "beep";

        protected override string NeutralId => Category;
    }

    public sealed record BookOpen : AssetSoundKey
    {
        internal const string Category = "book-open";

        protected override string NeutralId => Category;
    }

    public sealed record BookClose : AssetSoundKey
    {
        internal const string Category = "book-close";

        protected override string NeutralId => Category;
    }

    public sealed record TurnStart : AssetSoundKey
    {
        internal const string Category = "turn-start";

        protected override string NeutralId => Category;
    }

    public sealed record WorldBattleStart : AssetSoundKey
    {
        internal const string Category = "world-battle-start";

        protected override string NeutralId => Category;
    }

    public sealed record Occupy : AssetSoundKey
    {
        internal const string Category = "occupy";

        protected override string NeutralId => Category;
    }

    public sealed record RuinEnter : AssetSoundKey
    {
        internal const string Category = "ruin-enter";

        protected override string NeutralId => Category;
    }

    public sealed record RuinLoot : AssetSoundKey
    {
        internal const string Category = "ruin-loot";

        protected override string NeutralId => Category;
    }

    public sealed record BuildingConstruct : AssetSoundKey
    {
        internal const string Category = "building-construct";

        protected override string NeutralId => Category;
    }

    public sealed record CityGrow : AssetSoundKey
    {
        internal const string Category = "city-grow";

        protected override string NeutralId => Category;
    }

    public sealed record CityEnter : AssetSoundKey
    {
        internal const string Category = "city-enter";

        protected override string NeutralId => Category;
    }

    public sealed record CityExit : AssetSoundKey
    {
        internal const string Category = "city-exit";

        protected override string NeutralId => Category;
    }

    public sealed record CityRiotEnd : AssetSoundKey
    {
        internal const string Category = "city-riot-end";

        protected override string NeutralId => Category;
    }

    public sealed record BagPickUp : AssetSoundKey
    {
        internal const string Category = "bag-pick-up";

        protected override string NeutralId => Category;
    }

    public sealed record UnitPurchase : AssetSoundKey
    {
        internal const string Category = "unit-purchase";

        protected override string NeutralId => Category;
    }

    public sealed record SitePurchase : AssetSoundKey
    {
        internal const string Category = "site-purchase";

        protected override string NeutralId => Category;
    }

    public sealed record SiteEnter : AssetSoundKey
    {
        internal const string Category = "site-enter";

        protected override string NeutralId => Category;
    }

    public sealed record ItemUse : AssetSoundKey
    {
        internal const string Category = "item-use";

        protected override string NeutralId => Category;
    }

    public sealed record SpellResearch : AssetSoundKey
    {
        internal const string Category = "spell-research";

        protected override string NeutralId => Category;
    }

    public sealed record ThiefAction : AssetSoundKey
    {
        internal const string Category = "thief-action";

        protected override string NeutralId => Category;
    }

    public sealed record BattleUnitAttack(UnitDefinitionId DefinitionId, int Variant) : AssetSoundKey
    {
        internal const string Category = "battle-unit-attack";

        public const int VariantCount = 6;

        public int Variant { get; } = Variant.Mod(VariantCount);

        protected override string NeutralId => $"{Category}/{Token(DefinitionId)}/{Variant}";

        internal static BattleUnitAttack? Parse(IReadOnlyList<string> tokens)
        {
            return tokens switch
            {
                [string unitId, string variant] => new BattleUnitAttack(
                    new UnitDefinitionId(unitId),
                    ParseInt(variant)) { ModId = null },
                _ => null
            };
        }
    }

    public sealed record BattleUnitHit(UnitDefinitionId DefinitionId, int Variant) : AssetSoundKey
    {
        internal const string Category = "battle-unit-hit";

        public const int VariantCount = 5;

        public int Variant { get; } = Variant.Mod(VariantCount);

        protected override string NeutralId => $"{Category}/{Token(DefinitionId)}/{Variant}";

        internal static BattleUnitHit? Parse(IReadOnlyList<string> tokens)
        {
            return tokens switch
            {
                [string unitId, string variant] => new BattleUnitHit(
                    new UnitDefinitionId(unitId),
                    ParseInt(variant)) { ModId = null },
                _ => null
            };
        }
    }

    public sealed record BattleUnitTouch(UnitDefinitionId DefinitionId, int Variant) : AssetSoundKey
    {
        internal const string Category = "battle-unit-touch";

        public const int VariantCount = 5;

        public int Variant { get; } = Variant.Mod(VariantCount);

        protected override string NeutralId => $"{Category}/{Token(DefinitionId)}/{Variant}";

        internal static BattleUnitTouch? Parse(IReadOnlyList<string> tokens)
        {
            return tokens switch
            {
                [string unitId, string variant] => new BattleUnitTouch(
                    new UnitDefinitionId(unitId),
                    ParseInt(variant)) { ModId = null },
                _ => null
            };
        }
    }

    public sealed record BattleUnitDamaged(UnitDefinitionId DefinitionId, int Variant) : AssetSoundKey
    {
        internal const string Category = "battle-unit-damaged";

        public const int VariantCount = 4;

        public int Variant { get; } = Variant.Mod(VariantCount);

        protected override string NeutralId => $"{Category}/{Token(DefinitionId)}/{Variant}";

        internal static BattleUnitDamaged? Parse(IReadOnlyList<string> tokens)
        {
            return tokens switch
            {
                [string unitId, string variant] => new BattleUnitDamaged(
                    new UnitDefinitionId(unitId),
                    ParseInt(variant)) { ModId = null },
                _ => null
            };
        }
    }

    public closed record BattleEffect : AssetSoundKey
    {
        public sealed record Heal : BattleEffect
        {
            internal const string Category = "battle-effect-sound-heal";

            protected override string NeutralId => Category;
        }

        public sealed record Death : BattleEffect
        {
            internal const string Category = "battle-effect-sound-death";

            protected override string NeutralId => Category;
        }

        public sealed record Status(StatusType Type) : BattleEffect
        {
            internal const string Category = "battle-effect-sound-status";

            protected override string NeutralId => $"{Category}/{Token(Type)}";

            internal static Status? Parse(IReadOnlyList<string> tokens)
            {
                return tokens switch
                {
                    [string type] => new Status(ParseEnum<StatusType>(type)) { ModId = null },
                    _ => null
                };
            }
        }

        public sealed record Potion(PotionType Type) : BattleEffect
        {
            internal const string Category = "battle-effect-sound-potion";

            protected override string NeutralId => $"{Category}/{Token(Type)}";

            internal static Potion? Parse(IReadOnlyList<string> tokens)
            {
                return tokens switch
                {
                    [string type] => new Potion(ParseEnum<PotionType>(type)) { ModId = null },
                    _ => null
                };
            }
        }

        public enum StatusType
        {
            Poison,
            Frostbite,
            Blister,
            ShatterArmor,
            Transform,
            Unsummon
        }

        public enum PotionType
        {
            Boost,
            Heal,
            Revive
        }
    }

    public sealed record StackUnitMove(UnitDefinitionId DefinitionId, int Variant) : AssetSoundKey
    {
        internal const string Category = "stack-unit-move";

        public const int VariantCount = 4;

        public int Variant { get; } = Variant.Mod(VariantCount);

        protected override string NeutralId => $"{Category}/{Token(DefinitionId)}/{Variant}";

        internal static StackUnitMove? Parse(IReadOnlyList<string> tokens)
        {
            return tokens switch
            {
                [string unitId, string variant] => new StackUnitMove(
                    new UnitDefinitionId(unitId),
                    ParseInt(variant)) { ModId = null },
                _ => null
            };
        }
    }

    public sealed record StackBoatMove : AssetSoundKey
    {
        internal const string Category = "stack-boat-move";

        protected override string NeutralId => Category;
    }

    public sealed record StackUnitResponse(UnitDefinitionId DefinitionId, int Variant) : AssetSoundKey
    {
        internal const string Category = "stack-unit-response";

        public const int VariantCount = 4;

        public int Variant { get; } = Variant.Mod(VariantCount);

        protected override string NeutralId => $"{Category}/{Token(DefinitionId)}/{Variant}";

        internal static StackUnitResponse? Parse(IReadOnlyList<string> tokens)
        {
            return tokens switch
            {
                [string unitId, string variant] => new StackUnitResponse(
                    new UnitDefinitionId(unitId),
                    ParseInt(variant)) { ModId = null },
                _ => null
            };
        }
    }

    public sealed record StackUnitAttack(UnitDefinitionId DefinitionId) : AssetSoundKey
    {
        internal const string Category = "stack-unit-attack";

        protected override string NeutralId => $"{Category}/{Token(DefinitionId)}";

        internal static StackUnitAttack? Parse(IReadOnlyList<string> tokens)
        {
            return tokens switch
            {
                [string unitId] => new StackUnitAttack(new UnitDefinitionId(unitId)) { ModId = null },
                _ => null
            };
        }
    }

    public sealed record StackUnitIdle(UnitDefinitionId DefinitionId, int Variant) : AssetSoundKey
    {
        internal const string Category = "stack-unit-idle";

        public const int VariantCount = 2;

        public int Variant { get; } = Variant.Mod(VariantCount);

        protected override string NeutralId => $"{Category}/{Token(DefinitionId)}/{Variant}";

        internal static StackUnitIdle? Parse(IReadOnlyList<string> tokens)
        {
            return tokens switch
            {
                [string unitId, string variant] => new StackUnitIdle(
                    new UnitDefinitionId(unitId),
                    ParseInt(variant)) { ModId = null },
                _ => null
            };
        }
    }

    public sealed record StackUnitDeath(UnitDefinitionId DefinitionId) : AssetSoundKey
    {
        internal const string Category = "stack-unit-death";

        protected override string NeutralId => $"{Category}/{Token(DefinitionId)}";

        internal static StackUnitDeath? Parse(IReadOnlyList<string> tokens)
        {
            return tokens switch
            {
                [string unitId] => new StackUnitDeath(new UnitDefinitionId(unitId)) { ModId = null },
                _ => null
            };
        }
    }

    public sealed record StackDestroy : AssetSoundKey
    {
        internal const string Category = "stack-destroy";

        protected override string NeutralId => Category;
    }

    public sealed record StackSummonDestroy : AssetSoundKey
    {
        internal const string Category = "stack-summon-destroy";

        protected override string NeutralId => Category;
    }

    public sealed record StackCreate : AssetSoundKey
    {
        internal const string Category = "stack-create";

        protected override string NeutralId => Category;
    }

    public sealed record WorldSpellCast(WorldSpellDefinitionId SpellId) : AssetSoundKey
    {
        internal const string Category = "world-spell-cast";

        protected override string NeutralId => $"{Category}/{Token(SpellId)}";

        internal static WorldSpellCast? Parse(IReadOnlyList<string> tokens)
        {
            return tokens switch
            {
                [string spellId] => new WorldSpellCast(new WorldSpellDefinitionId(spellId)) { ModId = null },
                _ => null
            };
        }
    }

    public sealed record Ambient(AmbientSoundType Type) : AssetSoundKey
    {
        internal const string Category = "ambient";

        protected override string NeutralId => $"{Category}/{Token(Type)}";

        internal static Ambient? Parse(IReadOnlyList<string> tokens)
        {
            return tokens switch
            {
                [string type] => new Ambient(ParseEnum<AmbientSoundType>(type)) { ModId = null },
                _ => null
            };
        }
    }

    public sealed record AmbientCapital(WorldRace Race) : AssetSoundKey
    {
        internal const string Category = "ambient-capital";

        protected override string NeutralId => $"{Category}/{Token(Race)}";

        internal static AmbientCapital? Parse(IReadOnlyList<string> tokens)
        {
            return tokens switch
            {
                [string race] => new AmbientCapital(ParseEnum<WorldRace>(race)) { ModId = null },
                _ => null
            };
        }
    }

    public sealed record AmbientRuin(int Variant) : AssetSoundKey
    {
        internal const string Category = "ambient-ruin";

        public const int VariantCount = 4;

        public int Variant { get; } = Variant.Mod(VariantCount);

        protected override string NeutralId => $"{Category}/{Variant}";

        internal static AmbientRuin? Parse(IReadOnlyList<string> tokens)
        {
            return tokens switch
            {
                [string variant] => new AmbientRuin(ParseInt(variant)) { ModId = null },
                _ => null
            };
        }
    }

    public enum AmbientSoundType
    {
        City,
        Waterfall,
        Cemetery,
        Lava,
        Torch,
        Whirlpool,
        CityInFlames,
        GateClosed,
        GateOpen,
        GoldMine,
        MagicTower,
        Windmill
    }

    private const char LanguageSeparator = '@';

    private static readonly FrozenDictionary<string, Func<IReadOnlyList<string>, AssetSoundKey?>> Parsers =
        new Dictionary<string, Func<IReadOnlyList<string>, AssetSoundKey?>>(StringComparer.Ordinal)
        {
            [MenuMusic.Category] = _ => new MenuMusic { ModId = null },
            [WorldMusic.Category] = WorldMusic.Parse,
            [AmbientMusic.Category] = AmbientMusic.Parse,
            [CapitalMusic.Category] = CapitalMusic.Parse,
            [BattleMusic.Category] = BattleMusic.Parse,
            [BriefingMusic.Category] = _ => new BriefingMusic { ModId = null },
            [StartupMusic.Category] = _ => new StartupMusic { ModId = null },
            [VictoryMusic.Category] = VictoryMusic.Parse,
            [BriefingVoice.Category] = BriefingVoice.Parse,
            [VictoryVoice.Category] = VictoryVoice.Parse,
            [ScenarioEventVoice.Category] = ScenarioEventVoice.Parse,
            [InterfaceOpen.Category] = _ => new InterfaceOpen { ModId = null },
            [Beep.Category] = _ => new Beep { ModId = null },
            [BookOpen.Category] = _ => new BookOpen { ModId = null },
            [BookClose.Category] = _ => new BookClose { ModId = null },
            [TurnStart.Category] = _ => new TurnStart { ModId = null },
            [WorldBattleStart.Category] = _ => new WorldBattleStart { ModId = null },
            [Occupy.Category] = _ => new Occupy { ModId = null },
            [RuinEnter.Category] = _ => new RuinEnter { ModId = null },
            [CityEnter.Category] = _ => new CityEnter { ModId = null },
            [CityExit.Category] = _ => new CityExit { ModId = null },
            [RuinLoot.Category] = _ => new RuinLoot { ModId = null },
            [BuildingConstruct.Category] = _ => new BuildingConstruct { ModId = null },
            [CityGrow.Category] = _ => new CityGrow { ModId = null },
            [CityRiotEnd.Category] = _ => new CityRiotEnd { ModId = null },
            [BagPickUp.Category] = _ => new BagPickUp { ModId = null },
            [UnitPurchase.Category] = _ => new UnitPurchase { ModId = null },
            [SitePurchase.Category] = _ => new SitePurchase { ModId = null },
            [SiteEnter.Category] = _ => new SiteEnter { ModId = null },
            [ItemUse.Category] = _ => new ItemUse { ModId = null },
            [SpellResearch.Category] = _ => new SpellResearch { ModId = null },
            [ThiefAction.Category] = _ => new ThiefAction { ModId = null },
            [BattleUnitAttack.Category] = BattleUnitAttack.Parse,
            [BattleUnitHit.Category] = BattleUnitHit.Parse,
            [BattleUnitTouch.Category] = BattleUnitTouch.Parse,
            [BattleUnitDamaged.Category] = BattleUnitDamaged.Parse,
            [BattleEffect.Heal.Category] = _ => new BattleEffect.Heal { ModId = null },
            [BattleEffect.Death.Category] = _ => new BattleEffect.Death { ModId = null },
            [BattleEffect.Status.Category] = BattleEffect.Status.Parse,
            [BattleEffect.Potion.Category] = BattleEffect.Potion.Parse,
            [StackUnitMove.Category] = StackUnitMove.Parse,
            [StackBoatMove.Category] = _ => new StackBoatMove { ModId = null },
            [StackUnitResponse.Category] = StackUnitResponse.Parse,
            [StackUnitAttack.Category] = StackUnitAttack.Parse,
            [StackUnitIdle.Category] = StackUnitIdle.Parse,
            [StackUnitDeath.Category] = StackUnitDeath.Parse,
            [StackDestroy.Category] = _ => new StackDestroy { ModId = null },
            [StackSummonDestroy.Category] = _ => new StackSummonDestroy { ModId = null },
            [StackCreate.Category] = _ => new StackCreate { ModId = null },
            [WorldSpellCast.Category] = WorldSpellCast.Parse,
            [Ambient.Category] = Ambient.Parse,
            [AmbientCapital.Category] = AmbientCapital.Parse,
            [AmbientRuin.Category] = AmbientRuin.Parse
        }.ToFrozenDictionary(StringComparer.Ordinal);

    public Language? Language { get; init; }

    public sealed override string CanonicalId
    {
        get
        {
            if (Language is not null)
            {
                return $"{base.CanonicalId}{LanguageSeparator}{Language.Value.Code}";
            }
            else
            {
                return base.CanonicalId;
            }
        }
    }

    internal static IReadOnlyCollection<string> Categories => Parsers.Keys;

    public new static AssetSoundKey Parse(string s, IFormatProvider? provider)
    {
        if (TryParse(s, provider, out AssetSoundKey? key))
        {
            return key;
        }
        else
        {
            throw new FormatException($"The '{s}' asset key is not valid.");
        }
    }

    public static bool TryParse(
        [NotNullWhen(true)] string? s,
        IFormatProvider? provider,
        [MaybeNullWhen(false)] out AssetSoundKey result)
    {
        AssetSoundKey? key = ParseKey(s);

        if (key is not null && key.CanonicalId == s)
        {
            result = key;

            return true;
        }
        else
        {
            result = null;

            return false;
        }
    }

    private static AssetSoundKey? ParseKey(string? id)
    {
        if (id is null)
        {
            return null;
        }

        int separator = id.LastIndexOf(LanguageSeparator);

        if (separator >= 0)
        {
            AssetSoundKey? key = ParseModKey(id[..separator]);

            if (key is null)
            {
                return null;
            }

            return key with { Language = ParseLanguage(id[(separator + 1)..]) };
        }
        else
        {
            return ParseModKey(id);
        }
    }

    private static AssetSoundKey? ParseModKey(string id)
    {
        (string neutralId, ModId? modId) = ParseModId(id);
        AssetSoundKey? key = ParseNeutralKey(neutralId);

        if (key is null)
        {
            return null;
        }

        return key with { ModId = modId };
    }

    private static Language ParseLanguage(string token)
    {
        foreach (Language language in Enum.GetValues<Language>())
        {
            if (language.Code == token)
            {
                return language;
            }
        }

        return default;
    }

    private static AssetSoundKey? ParseNeutralKey(string id)
    {
        string[] tokens = id.Split('/');

        if (Parsers.TryGetValue(tokens[0], out Func<IReadOnlyList<string>, AssetSoundKey?>? parse))
        {
            return parse(tokens[1..]);
        }
        else
        {
            return null;
        }
    }
}
