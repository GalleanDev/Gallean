using System.Collections.Frozen;
using System.Diagnostics.CodeAnalysis;
using Gallean.Engine.Contracts;

namespace Gallean.Assets;

public closed record AssetIconKey : AssetKey, IParsable<AssetIconKey>
{
    public sealed record AttackSource(UnitAttackSource Source) : AssetIconKey
    {
        internal const string Category = "attack-source-icon";

        protected override string NeutralId => $"{Category}/{Source.Value}";

        internal static AttackSource? Parse(IReadOnlyList<string> tokens)
        {
            return tokens switch
            {
                [string source] => new AttackSource(new UnitAttackSource(ParseInt(source))) { ModId = null },
                _ => null
            };
        }
    }

    public sealed record Modifier(UnitModifierDefinitionId ModifierId) : AssetIconKey
    {
        internal const string Category = "modifier-icon";

        protected override string NeutralId => $"{Category}/{Token(ModifierId)}";

        internal static Modifier? Parse(IReadOnlyList<string> tokens)
        {
            return tokens switch
            {
                [string modifierId] => new Modifier(new UnitModifierDefinitionId(modifierId)) { ModId = null },
                _ => null
            };
        }
    }

    private static readonly FrozenDictionary<string, Func<IReadOnlyList<string>, AssetIconKey?>> Parsers =
        new Dictionary<string, Func<IReadOnlyList<string>, AssetIconKey?>>(StringComparer.Ordinal)
        {
            [AttackSource.Category] = AttackSource.Parse,
            [Modifier.Category] = Modifier.Parse
        }.ToFrozenDictionary(StringComparer.Ordinal);

    internal static IReadOnlyCollection<string> Categories => Parsers.Keys;

    public new static AssetIconKey Parse(string s, IFormatProvider? provider)
    {
        if (TryParse(s, provider, out AssetIconKey? key))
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
        [MaybeNullWhen(false)] out AssetIconKey result)
    {
        AssetIconKey? key = ParseKey(s);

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

    private static AssetIconKey? ParseKey(string? id)
    {
        if (id is null)
        {
            return null;
        }

        (string neutralId, ModId? modId) = ParseModId(id);
        AssetIconKey? key = ParseNeutralKey(neutralId);

        if (key is null)
        {
            return null;
        }

        return key with { ModId = modId };
    }

    private static AssetIconKey? ParseNeutralKey(string id)
    {
        string[] tokens = id.Split('/');

        if (Parsers.TryGetValue(tokens[0], out Func<IReadOnlyList<string>, AssetIconKey?>? parse))
        {
            return parse(tokens[1..]);
        }
        else
        {
            return null;
        }
    }
}
