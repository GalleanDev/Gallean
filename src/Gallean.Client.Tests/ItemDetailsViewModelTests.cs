using Gallean.Common;
using Gallean.Engine;
using Gallean.Engine.Tests;

namespace Gallean.Client.Tests;

public sealed class ItemDetailsViewModelTests
{
    [Test]
    public void MarkupTest()
    {
        ItemDefinition ruby = new(
            new ItemDefinitionId("ruby"),
            new GlobalTextId(@"Ruby \c000;128;000;[Fine]\c000;000;000;"),
            new GlobalTextId(@"\fMedBold;Cut in the north.\fNormal;\nMerchants pay well for it."),
            ItemCategory.Valuable,
            WorldResourceSet.Empty with { Gold = 300 },
            EquipmentModifierId: null,
            EquipmentAttackId: null,
            Effect: null,
            AnimationUnitId: null);

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddItem(ruby)
            .Build();

        ItemDetailsViewModel details = ItemDetailsViewModel.Create(ruby.Id, charges: null, WorldResourceSet.Empty, definitions, TestGameTextProvider.Instance);

        Assert.That(details, Is.EqualTo(new ItemDetailsViewModel(
            new AssetSpriteKey.ItemIcon(new AssetSpriteKey.ItemIconSource.Item(ruby.Id)) { ModId = null },
            new TextSpans([new TextSpan("Ruby ", TextStyle.None), new TextSpan("[Fine]", TextStyle.Green)]),
            "Valuable",
            new TextSpans([new TextSpan("Cut in the north.", TextStyle.Bold), new TextSpan("\nMerchants pay well for it.", TextStyle.None)]),
            Attack: null,
            Summons: [],
            [],
            SpellEffect: null,
            CastingCost: null,
            new ResourceSetViewModel(WorldResourceSet.Empty with { Gold = 300 }, ResourceSetProjection.All))));
    }
}
