using System.Diagnostics.CodeAnalysis;

namespace Gallean.Engine;

internal static partial class ScenarioScriptInterpreter
{
    private sealed class Scope(Scope? parent)
    {
        private readonly Dictionary<string, Value> variables = [];

        public void Declare(string name, Value value)
        {
            variables[name] = value;
        }

        public void Assign(string name, Value value)
        {
            if (parent is null || variables.ContainsKey(name))
            {
                variables[name] = value;
            }
            else
            {
                parent.Assign(name, value);
            }
        }

        public bool TryGet(string name, [NotNullWhen(true)] out Value? value)
        {
            if (variables.TryGetValue(name, out value))
            {
                return true;
            }
            else if (parent is not null)
            {
                return parent.TryGet(name, out value);
            }
            else
            {
                return false;
            }
        }
    }
}
