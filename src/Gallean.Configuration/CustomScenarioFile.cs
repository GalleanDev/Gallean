using Gallean.Engine.Contracts;

namespace Gallean.Configuration;

public sealed record CustomScenarioFile(
    ModId? ModId,
    CustomScenarioId Id,
    CustomScenarioType Type,
    byte[] Data)
{
    public static CustomScenarioFile Create(ModId? modId, CustomScenarioType type, byte[] data)
    {
        return new CustomScenarioFile(modId, CustomScenarioId.FromContent(data), type, data);
    }
}
