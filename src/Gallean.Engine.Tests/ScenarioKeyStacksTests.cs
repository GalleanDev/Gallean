using Gallean.Entities.GameData;

namespace Gallean.Engine.Tests;

public sealed class ScenarioKeyStacksTests
{
    [Test]
    public void ReferencesExistTest()
    {
        GlobalDatabase globalDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);
        ScenarioDatabase scenarioDb = ScenarioDatabaseLoader.Load(GameDataCommon.Path);
        CampaignDatabase campaignDb = CampaignDatabaseLoader.Load(GameDataCommon.Path);
        GameDefinitionProvider definitions = new(globalDb, modId: null);
        GlobalVariables globals = new();
        List<string> missing = [];

        foreach (ScenarioStackReference reference in globals.ScenarioKeyStacks)
        {
            string id = reference switch
            {
                ScenarioStackReference.Stack stack => stack.StackId.Value,
                ScenarioStackReference.Template template => template.TemplateId.Value
            };
            Scenario scenario = ScenarioLoader.Load(globalDb, scenarioDb, campaignDb, new ScenarioId($"{id[..4]}SC0000"), definitions, globals);
            bool exists = reference switch
            {
                ScenarioStackReference.Stack stack => scenario.State.Stacks.ContainsKey(stack.StackId),
                ScenarioStackReference.Template template => scenario.Provider.StackTemplates.Any(definition => definition.Id == template.TemplateId)
            };

            if (!exists)
            {
                missing.Add(id);
            }
        }

        Assert.That(missing, Is.Empty);
    }
}
