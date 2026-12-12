using Gallean.Common;

namespace Gallean.Client.Tests;

public sealed class MusicQueueTests
{
    private static IReadOnlyList<AssetSoundKey> WorldTracks(int count)
    {
        List<AssetSoundKey> tracks = [];

        for (int variant = 0; variant < count; variant++)
        {
            tracks.Add(new AssetSoundKey.WorldMusic(variant) { ModId = null });
        }

        return tracks;
    }

    private static IReadOnlyList<AssetSoundKey> AmbientTracks(int count)
    {
        List<AssetSoundKey> tracks = [];

        for (int variant = 0; variant < count; variant++)
        {
            tracks.Add(new AssetSoundKey.AmbientMusic(variant) { ModId = null });
        }

        return tracks;
    }

    [Test]
    public void OrderedPlaylistTest()
    {
        MusicQueue queue = MusicQueue.Create(WorldTracks(4), isLooping: true);

        IReadOnlyList<AssetSoundKey> expected =
        [
            new AssetSoundKey.WorldMusic(0) { ModId = null },
            new AssetSoundKey.WorldMusic(1) { ModId = null },
            new AssetSoundKey.WorldMusic(2) { ModId = null },
            new AssetSoundKey.WorldMusic(3) { ModId = null }
        ];

        Assert.That(queue.Tracks, Is.EqualTo(expected));
    }

    [Test]
    public void SinglePlaylistTest()
    {
        MusicQueue queue = new MusicQueue.Builder(new RandomProvider(0))
            .AddShuffled(WorldTracks(4))
            .Build();

        IReadOnlyList<AssetSoundKey> expected =
        [
            new AssetSoundKey.WorldMusic(2) { ModId = null },
            new AssetSoundKey.WorldMusic(3) { ModId = null },
            new AssetSoundKey.WorldMusic(1) { ModId = null },
            new AssetSoundKey.WorldMusic(0) { ModId = null }
        ];

        Assert.That(queue.Tracks, Is.EqualTo(expected));
    }

    [Test]
    public void RoundRobinTest()
    {
        MusicQueue queue = new MusicQueue.Builder(new RandomProvider(0))
            .AddShuffled(WorldTracks(4))
            .AddShuffled(AmbientTracks(4))
            .Build();

        IReadOnlyList<AssetSoundKey> expected =
        [
            new AssetSoundKey.AmbientMusic(2) { ModId = null },
            new AssetSoundKey.WorldMusic(2) { ModId = null },
            new AssetSoundKey.AmbientMusic(1) { ModId = null },
            new AssetSoundKey.WorldMusic(3) { ModId = null },
            new AssetSoundKey.AmbientMusic(3) { ModId = null },
            new AssetSoundKey.WorldMusic(1) { ModId = null },
            new AssetSoundKey.AmbientMusic(0) { ModId = null },
            new AssetSoundKey.WorldMusic(0) { ModId = null }
        ];

        Assert.That(queue.Tracks, Is.EqualTo(expected));
    }

    [Test]
    public void UnevenPlaylistsTest()
    {
        MusicQueue queue = new MusicQueue.Builder(new RandomProvider(0))
            .AddShuffled(WorldTracks(4))
            .AddShuffled(AmbientTracks(2))
            .Build();

        IReadOnlyList<AssetSoundKey> expected =
        [
            new AssetSoundKey.WorldMusic(2) { ModId = null },
            new AssetSoundKey.AmbientMusic(1) { ModId = null },
            new AssetSoundKey.WorldMusic(3) { ModId = null },
            new AssetSoundKey.AmbientMusic(0) { ModId = null },
            new AssetSoundKey.WorldMusic(1) { ModId = null },
            new AssetSoundKey.WorldMusic(0) { ModId = null }
        ];

        Assert.That(queue.Tracks, Is.EqualTo(expected));
    }
}
