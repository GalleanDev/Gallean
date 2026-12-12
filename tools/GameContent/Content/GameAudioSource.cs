using Gallean.Common;
using Gallean.Engine.Contracts;
using static GameContent.GameAssetDescriptor;
using static GameContent.GameResourceNames;

namespace GameContent;

internal sealed partial class GameAudioSource(
    GameMusicSource? music,
    GameMusicSource? briefingVoices,
    GameMusicSource? videos,
    GameUnitSoundsSource? sounds,
    GameDatabase database)
{
    public static IEnumerable<GameAssetDescriptor> ListDescriptors(
        IReadOnlyCollection<UnitDefinitionId> unitIds,
        IReadOnlyCollection<WorldSpellDefinitionId> spellIds,
        IReadOnlyCollection<ScenarioId> scenarioIds)
    {
        yield return OptionalSound(
            new AssetSoundKey.StackDestroy { ModId = null },
            source => source.Audio.GetBankSound(Audio.StackDestroySounds, variant: 0));

        yield return OptionalSound(
            new AssetSoundKey.StackSummonDestroy { ModId = null },
            source => source.Audio.GetBankSound(Audio.StackSummonDestroySounds, variant: 0));

        yield return OptionalSound(
            new AssetSoundKey.StackCreate { ModId = null },
            source => source.Audio.GetBankSound(Audio.StackCreateSounds, variant: 0));

        yield return OptionalSound(
            new AssetSoundKey.StackBoatMove { ModId = null },
            source => source.Audio.GetBankSound(Audio.StackBoatMoveSounds, variant: 0));

        yield return OptionalSound(
            new AssetSoundKey.InterfaceOpen { ModId = null },
            source => source.Audio.GetBankSound(Audio.InterfaceOpenSounds, variant: 0));

        yield return OptionalSound(
            new AssetSoundKey.Beep { ModId = null },
            source => source.Audio.GetBankSound(Audio.BeepSounds, variant: 0));

        yield return OptionalSound(
            new AssetSoundKey.BookOpen { ModId = null },
            source => source.Audio.GetBankSound(Audio.BookOpenSounds, variant: 0));

        yield return OptionalSound(
            new AssetSoundKey.BookClose { ModId = null },
            source => source.Audio.GetBankSound(Audio.BookCloseSounds, variant: 0));

        yield return OptionalSound(
            new AssetSoundKey.TurnStart { ModId = null },
            source => source.Audio.GetBankSound(Audio.TurnStartSounds, variant: 0));

        yield return OptionalSound(
            new AssetSoundKey.WorldBattleStart { ModId = null },
            source => source.Audio.GetBankSound(Audio.WorldBattleStartSounds, variant: 0));

        yield return OptionalSound(
            new AssetSoundKey.Occupy { ModId = null },
            source => source.Audio.GetBankSound(Audio.OccupySounds, variant: 0));

        yield return OptionalSound(
            new AssetSoundKey.RuinEnter { ModId = null },
            source => source.Audio.GetBankSound(Audio.RuinEnterSounds, variant: 0));

        yield return OptionalSound(
            new AssetSoundKey.CityEnter { ModId = null },
            source => source.Audio.GetBankSound(Audio.CityEnterSounds, variant: 0));

        yield return OptionalSound(
            new AssetSoundKey.CityExit { ModId = null },
            source => source.Audio.GetBankSound(Audio.CityExitSounds, variant: 0));

        yield return OptionalSound(
            new AssetSoundKey.RuinLoot { ModId = null },
            source => source.Audio.GetBankSound(Audio.RuinLootSounds, variant: 0));

        yield return OptionalSound(
            new AssetSoundKey.BuildingConstruct { ModId = null },
            source => source.Audio.GetBankSound(Audio.BuildingConstructSounds, variant: 0));

        yield return OptionalSound(
            new AssetSoundKey.CityGrow { ModId = null },
            source => source.Audio.GetBankSound(Audio.CityGrowSounds, variant: 0));

        yield return OptionalSound(
            new AssetSoundKey.CityRiotEnd { ModId = null },
            source => source.Audio.GetBankSound(Audio.CityRiotEndSounds, variant: 0));

        yield return OptionalSound(
            new AssetSoundKey.BagPickUp { ModId = null },
            source => source.Audio.GetBankSound(Audio.BagPickUpSounds, variant: 0));

        yield return OptionalSound(
            new AssetSoundKey.UnitPurchase { ModId = null },
            source => source.Audio.GetBankSound(Audio.UnitPurchaseSounds, variant: 0));

        yield return OptionalSound(
            new AssetSoundKey.SitePurchase { ModId = null },
            source => source.Audio.GetBankSound(Audio.SitePurchaseSounds, variant: 0));

        yield return OptionalSound(
            new AssetSoundKey.SiteEnter { ModId = null },
            source => source.Audio.GetBankSound(Audio.SiteEnterSounds, variant: 0));

        yield return OptionalSound(
            new AssetSoundKey.ItemUse { ModId = null },
            source => source.Audio.GetBankSound(Audio.ItemUseSounds, variant: 0));

        yield return OptionalSound(
            new AssetSoundKey.SpellResearch { ModId = null },
            source => source.Audio.GetBankSound(Audio.SpellResearchSounds, variant: 0));

        yield return OptionalSound(
            new AssetSoundKey.ThiefAction { ModId = null },
            source => source.Audio.GetBankSound(Audio.ThiefActionSounds, variant: 0));

        yield return OptionalSound(
            new AssetSoundKey.MenuMusic { ModId = null },
            source => source.Audio.GetMusic(Audio.MenuMusic, variant: 0));

        for (int variant = 0; variant < AssetSoundKey.BattleMusic.VariantCount; variant++)
        {
            AssetSoundKey.BattleMusic key = new(variant) { ModId = null };

            yield return OptionalSound(key, source => source.Audio.GetMusicTrack(Audio.BattleMusic, key.Variant));
        }

        for (int variant = 0; variant < AssetSoundKey.WorldMusic.VariantCount; variant++)
        {
            AssetSoundKey.WorldMusic key = new(variant) { ModId = null };

            yield return OptionalSound(key, source => source.Audio.GetMusic(Audio.WorldMusic, key.Variant));
        }

        for (int variant = 0; variant < AssetSoundKey.AmbientMusic.VariantCount; variant++)
        {
            AssetSoundKey.AmbientMusic key = new(variant) { ModId = null };

            yield return OptionalSound(key, source => source.Audio.GetMusic(Audio.AmbientMusic, key.Variant));
        }

        yield return OptionalSound(
            new AssetSoundKey.BriefingMusic { ModId = null },
            source => source.Audio.GetMusic(Audio.BriefingMusic, variant: 0));

        foreach (ScenarioId scenarioId in scenarioIds)
        {
            AssetSoundKey.VictoryMusic victoryKey = new(scenarioId) { ModId = null };
            AssetSoundKey.BriefingVoice voiceKey = new(scenarioId) { ModId = null };
            AssetSoundKey.VictoryVoice victoryVoiceKey = new(scenarioId) { ModId = null };

            yield return OptionalSound(victoryKey, source => source.Audio.GetVictoryMusic(victoryKey.ScenarioId));
            yield return OptionalSound(voiceKey, source => source.Audio.GetBriefingVoice(voiceKey.ScenarioId));
            yield return OptionalSound(victoryVoiceKey, source => source.Audio.GetVictoryVoice(victoryVoiceKey.ScenarioId));
        }

        foreach (WorldRace race in Enum.GetValues<WorldRace>())
        {
            for (int variant = 0; variant < AssetSoundKey.CapitalMusic.VariantCount; variant++)
            {
                AssetSoundKey.CapitalMusic key = new(race, variant) { ModId = null };

                yield return OptionalSound(key, source => source.Audio.GetMusicTrack(Audio.CapitalMusic(key.Race), key.Variant));
            }
        }

        yield return OptionalSound(
            new AssetSoundKey.BattleEffect.Heal { ModId = null },
            source => source.Audio.GetBankSound(Audio.BattleHealSounds, variant: 0));

        yield return OptionalSound(
            new AssetSoundKey.BattleEffect.Death { ModId = null },
            source => source.Audio.GetBankSound(Audio.BattleDeathSounds, variant: 0));

        foreach (AssetSoundKey.BattleEffect.StatusType status in Enum.GetValues<AssetSoundKey.BattleEffect.StatusType>())
        {
            AssetSoundKey.BattleEffect.Status key = new(status) { ModId = null };

            yield return OptionalSound(key, source => source.Audio.GetBankSound(Audio.BattleStatusSounds(key.Type), variant: 0));
        }

        foreach (AssetSoundKey.BattleEffect.PotionType potion in Enum.GetValues<AssetSoundKey.BattleEffect.PotionType>())
        {
            AssetSoundKey.BattleEffect.Potion key = new(potion) { ModId = null };

            yield return OptionalSound(key, source => source.Audio.GetBankSound(Audio.BattlePotionSounds(key.Type), variant: 0));
        }

        foreach (UnitDefinitionId unitId in unitIds)
        {
            for (int variant = 0; variant < AssetSoundKey.BattleUnitAttack.VariantCount; variant++)
            {
                AssetSoundKey.BattleUnitAttack key = new(unitId, variant) { ModId = null };

                yield return OptionalSound(
                    key,
                    source => source.Audio.GetUnitSound(key.DefinitionId, UnitSoundType.Attack, key.Variant));
            }

            for (int variant = 0; variant < AssetSoundKey.BattleUnitHit.VariantCount; variant++)
            {
                AssetSoundKey.BattleUnitHit key = new(unitId, variant) { ModId = null };

                yield return OptionalSound(
                    key,
                    source => source.Audio.GetUnitSound(key.DefinitionId, UnitSoundType.Hit, key.Variant));
            }

            for (int variant = 0; variant < AssetSoundKey.BattleUnitTouch.VariantCount; variant++)
            {
                AssetSoundKey.BattleUnitTouch key = new(unitId, variant) { ModId = null };

                yield return OptionalSound(
                    key,
                    source => source.Audio.GetUnitSound(key.DefinitionId, UnitSoundType.Touch, key.Variant));
            }

            for (int variant = 0; variant < AssetSoundKey.BattleUnitDamaged.VariantCount; variant++)
            {
                AssetSoundKey.BattleUnitDamaged key = new(unitId, variant) { ModId = null };

                yield return OptionalSound(
                    key,
                    source => source.Audio.GetUnitSound(key.DefinitionId, UnitSoundType.Damaged, key.Variant));
            }

            for (int variant = 0; variant < AssetSoundKey.StackUnitMove.VariantCount; variant++)
            {
                AssetSoundKey.StackUnitMove key = new(unitId, variant) { ModId = null };

                yield return OptionalSound(
                    key,
                    source => source.Audio.GetUnitSound(key.DefinitionId, UnitSoundType.Walk, key.Variant));
            }

            for (int variant = 0; variant < AssetSoundKey.StackUnitResponse.VariantCount; variant++)
            {
                AssetSoundKey.StackUnitResponse key = new(unitId, variant) { ModId = null };

                yield return OptionalSound(key, source => source.Audio.GetBankSound(Audio.StackUnitResponseSounds(key.DefinitionId), key.Variant));
            }

            AssetSoundKey.StackUnitAttack attackKey = new(unitId) { ModId = null };

            yield return OptionalSound(
                attackKey,
                source => source.Audio.GetBankSound(Audio.StackUnitAttackSounds(attackKey.DefinitionId), variant: 0));

            for (int variant = 0; variant < AssetSoundKey.StackUnitIdle.VariantCount; variant++)
            {
                AssetSoundKey.StackUnitIdle key = new(unitId, variant) { ModId = null };

                yield return OptionalSound(key, source => source.Audio.GetBankSound(Audio.StackUnitIdleSounds(key.DefinitionId), key.Variant));
            }

            AssetSoundKey.StackUnitDeath deathKey = new(unitId) { ModId = null };

            yield return OptionalSound(
                deathKey,
                source => source.Audio.GetBankSound(Audio.StackUnitDeathSounds(deathKey.DefinitionId), variant: 0));
        }

        foreach (WorldSpellDefinitionId spellId in spellIds)
        {
            AssetSoundKey.WorldSpellCast key = new(spellId) { ModId = null };

            yield return OptionalSound(key, source => source.Audio.GetBankSound(Spells.CastSounds(key.SpellId), variant: 0));
        }

        foreach (AssetSoundKey.AmbientSoundType ambient in Enum.GetValues<AssetSoundKey.AmbientSoundType>())
        {
            AssetSoundKey.Ambient key = new(ambient) { ModId = null };

            yield return OptionalSound(key, source => source.Audio.GetBankSound(Audio.AmbientSounds(key.Type), variant: 0));
        }

        foreach (WorldRace race in Enum.GetValues<WorldRace>())
        {
            AssetSoundKey.AmbientCapital key = new(race) { ModId = null };

            yield return OptionalSound(key, source => source.Audio.GetBankSound(Audio.AmbientCapitalSounds(key.Race), variant: 0));
        }

        for (int variant = 0; variant < AssetSoundKey.AmbientRuin.VariantCount; variant++)
        {
            AssetSoundKey.AmbientRuin key = new(variant) { ModId = null };

            yield return OptionalSound(key, source => source.Audio.GetBankSound(Audio.AmbientRuinSounds, key.Variant));
        }
    }

    private AssetSound? GetVictoryMusic(ScenarioId scenarioId)
    {
        if (music is not null && database.VictoryMusic.TryGetValue(scenarioId, out string? name))
        {
            return PickVariant(music.GetMusic(Audio.VictoryMusic(name)), variant: 0);
        }
        else
        {
            return null;
        }
    }

    private AssetSound? GetBriefingVoice(ScenarioId scenarioId)
    {
        if (briefingVoices is null)
        {
            return null;
        }

        if (Audio.ElfBriefingVoices.TryGetValue(scenarioId, out string? name))
        {
            return GetBriefingRecording(briefingVoices, name);
        }
        else if (database.BriefingVideos.TryGetValue(scenarioId, out string? video))
        {
            return GetBriefingVideoSound(briefingVoices, video);
        }
        else
        {
            return null;
        }
    }

    private static AssetSound? GetBriefingRecording(GameMusicSource briefingVoices, string name)
    {
        AssetSound? voice = PickVariant(briefingVoices.GetMusic([name]), variant: 0);

        if (voice is null)
        {
            return null;
        }

        return WithVoiceStartInfo(voice, name);
    }

    private static AssetSound? GetBriefingVideoSound(GameMusicSource briefingVoices, string video)
    {
        AssetSound? sound = GetVideoSound(briefingVoices, video);

        if (sound is null)
        {
            return null;
        }

        return WithVoiceStartInfo(sound, Audio.Video(video));
    }

    private AssetSound? GetVictoryVoice(ScenarioId scenarioId)
    {
        AssetSound? winSound = GetVideoSound(briefingVoices, database.VictoryVideos, scenarioId);

        if (winSound is not null)
        {
            return winSound;
        }
        else
        {
            return GetVideoSound(videos, database.ConclusionVideos, scenarioId);
        }
    }

    private static AssetSound? GetVideoSound(
        GameMusicSource? files,
        IReadOnlyDictionary<ScenarioId, string> videos,
        ScenarioId scenarioId)
    {
        if (files is null || !videos.TryGetValue(scenarioId, out string? video))
        {
            return null;
        }

        return GetVideoSound(files, video);
    }

    private static AssetSound? GetVideoSound(GameMusicSource files, string video)
    {
        AssetSound? sound = PickVariant(files.GetMusic([Audio.Video(video)]), variant: 0);

        if (sound is null)
        {
            return null;
        }

        using Stream stream = sound.Data.Open();
        byte[]? wave = BinkAudioExtractor.ExtractWave(stream);

        if (wave is null)
        {
            return null;
        }

        return sound with { Data = AssetStream.FromBytes(wave) };
    }

    private static AssetSound WithVoiceStartInfo(AssetSound voice, string name)
    {
        TimeSpan startTime = BriefingVoiceStarts.ByName[name];

        return voice with { Metadata = voice.Metadata with { StartTime = startTime } };
    }

    private AssetSound? GetMusic(IReadOnlyList<string> names, int variant)
    {
        if (music is not null)
        {
            return PickVariant(music.GetMusic(names), variant);
        }
        else
        {
            return null;
        }
    }

    private AssetSound? GetMusicTrack(IReadOnlyList<string> names, int variant)
    {
        if (variant < names.Count)
        {
            return GetMusic([names[variant]], variant: 0);
        }
        else
        {
            return null;
        }
    }

    private AssetSound? GetBankSound(IReadOnlyList<string> names, int variant)
    {
        if (sounds is not null)
        {
            return PickVariant(sounds.GetSounds(names), variant);
        }
        else
        {
            return null;
        }
    }

    private AssetSound? GetUnitSound(UnitDefinitionId unitDefinitionId, UnitSoundType type, int variant)
    {
        if (sounds is not null)
        {
            UnitDefinitionId soundUnitId = type switch
            {
                UnitSoundType.Attack or UnitSoundType.Hit or UnitSoundType.Touch or UnitSoundType.Damaged => ResolveRecordUnitId(unitDefinitionId),
                UnitSoundType.Walk => ResolveWalkSoundUnitId(sounds, unitDefinitionId)
            };

            return PickVariant(sounds.GetUnitSounds(soundUnitId.Value, type), variant);
        }
        else
        {
            return null;
        }
    }

    private static AssetSound? PickVariant(IReadOnlyList<AssetSound>? variants, int variant)
    {
        if (variants is { Count: > 0 })
        {
            return variants[variant.Mod(variants.Count)];
        }
        else
        {
            return null;
        }
    }

    public GameUnitAttackTriggers GetUnitAttackTriggers(UnitDefinitionId unitDefinitionId)
    {
        if (sounds is null)
        {
            throw new InvalidOperationException($"Unit '{unitDefinitionId}' has no attack triggers without the battle sound mapping.");
        }

        UnitDefinitionId recordUnitId = ResolveRecordUnitId(unitDefinitionId);

        return sounds.GetAttackTriggers(recordUnitId.Value);
    }

    private UnitDefinitionId ResolveRecordUnitId(UnitDefinitionId unitDefinitionId)
    {
        return database.BaseUnits.GetValueOrDefault(unitDefinitionId, unitDefinitionId);
    }

    private UnitDefinitionId ResolveWalkSoundUnitId(GameUnitSoundsSource source, UnitDefinitionId unitDefinitionId)
    {
        UnitDefinitionId current = unitDefinitionId;

        for (int step = 0; step < 8; step++)
        {
            if (source.HasUnitSounds(current.Value, UnitSoundType.Walk))
            {
                break;
            }

            if (database.BaseUnits.TryGetValue(current, out UnitDefinitionId next))
            {
                current = next;
            }
            else
            {
                break;
            }
        }

        return current;
    }
}
