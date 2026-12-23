using Gallean.Engine.Contracts;

namespace Packer.Tests;

public sealed class RefinePromptHashTests
{
    [Test]
    public void EmptyPromptTest()
    {
        Assert.That(RefinePromptHash.Get("empty").ToString(), Is.EqualTo("e3b0c44298fc1c149afbf4c8"));
    }

    [Test]
    public void UnitPromptTest()
    {
        Assert.That(RefinePromptHash.Get("battle-unit/g000uu0001/attacker").Value.Length, Is.EqualTo(12));
    }

    [Test]
    public void MissingPromptTest()
    {
        KeyNotFoundException ex = Assert.Throws<KeyNotFoundException>(() => RefinePromptHash.Get("battle-unit/nothing/attacker"));

        Assert.That(ex.Message, Is.EqualTo("No prompt found for key 'battle-unit/nothing/attacker'."));
    }

    [Test]
    public void BriefingVideoTest()
    {
        AssetAnimationKey key = new AssetAnimationKey.BriefingVideo(new ScenarioId("S100SC0000")) { ModId = null };

        Assert.That(RefinePromptHash.Get(key).ToString(), Is.EqualTo("e3b0c44298fc1c149afbf4c8"));
    }

    [Test]
    public void SpiritEffectTest()
    {
        AssetAnimationKey key = new AssetAnimationKey.BattleEffect.Attack(new UnitDefinitionId("g000uu0150"), AssetAnimationKey.BattleEffect.AttackType.Touch, AssetAnimationKey.BattleLayer.Body, AssetAnimationKey.BattleEffect.AttackSide.Both, 0) { ModId = null };

        Assert.That(RefinePromptHash.Get(key).ToString(), Is.EqualTo("58fed781e114621c3f949559"));
    }

    [Test]
    public void AttackEffectTest()
    {
        AssetAnimationKey key = new AssetAnimationKey.BattleEffect.Attack(new UnitDefinitionId("g000uu0161"), AssetAnimationKey.BattleEffect.AttackType.Touch, AssetAnimationKey.BattleLayer.Body, AssetAnimationKey.BattleEffect.AttackSide.Both, 0) { ModId = null };
    }

    [Test]
    public void PotionEffectTest()
    {
        AssetAnimationKey key = new AssetAnimationKey.BattleEffect.Item(AssetAnimationKey.BattleEffect.ItemType.Potion) { ModId = null };

        Assert.That(RefinePromptHash.Get(key).ToString(), Is.EqualTo("f99f031c225e96ebd416fb0f"));
    }

    [Test]
    public void OrbEffectTest()
    {
        AssetAnimationKey key = new AssetAnimationKey.BattleEffect.Item(AssetAnimationKey.BattleEffect.ItemType.Orb) { ModId = null };

        Assert.That(RefinePromptHash.Get(key).ToString(), Is.EqualTo("e3b0c44298fc1c149afbf4c8"));
    }
}
