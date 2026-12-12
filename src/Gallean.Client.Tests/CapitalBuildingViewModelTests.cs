using Gallean.Common;
using Gallean.Engine;
using Gallean.Engine.Tests;

namespace Gallean.Client.Tests;

public sealed class CapitalBuildingViewModelTests
{
    [Test]
    public void MarkupTest()
    {
        WorldPlayerBuildingDefinition guild = new(
            Id: new WorldPlayerBuildingDefinitionId("G000BB0001"),
            NameTextId: new GlobalTextId("Guild"),
            DescriptionTextId: new GlobalTextId(@"\fMedBold;Guild\fNormal;\nTrains \c000;000;255;archers\c000;000;000;."),
            RequiredId: null,
            Category: WorldPlayerBuildingCategory.Unit,
            UnitBranch: null,
            IsSideshow: false,
            Level: 1,
            Cost: WorldResourceSet.Empty,
            UnitIds: []);

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddTechBuilding(guild)
            .Build();

        CapitalBuildingViewModel building = CapitalBuildingViewModel.Create(guild.Id, definitions, TestGameTextProvider.Instance);

        Assert.That(building, Is.EqualTo(new CapitalBuildingViewModel(
            new AssetSpriteKey.BuildingIcon(guild.Id) { ModId = null },
            "Guild",
            new TextSpans(
            [
                new TextSpan("Guild", TextStyle.Bold),
                new TextSpan("\nTrains ", TextStyle.None),
                new TextSpan("archers", TextStyle.Blue),
                new TextSpan(".", TextStyle.None)
            ]),
            [])));
    }
}
