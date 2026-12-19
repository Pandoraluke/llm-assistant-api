using System.Diagnostics.CodeAnalysis;
using LlmAssistant.Api.Llm;

namespace LlmAssistant.Api.Tools;

/// <summary>Holds every registered tool and builds the tool list that is sent to the model.</summary>
public sealed class ToolRegistry
{
    private readonly Dictionary<string, ITool> _tools;

    public ToolRegistry(IEnumerable<ITool> tools)
    {
        _tools = tools.ToDictionary(tool => tool.Name, StringComparer.OrdinalIgnoreCase);
        Definitions = _tools.Values
            .Select(tool => new ToolDefinition(
                "function",
                new FunctionDefinition(tool.Name, tool.Description, tool.ParametersSchema)))
            .ToList();
    }

    public IReadOnlyCollection<ITool> Tools => _tools.Values;

    public IReadOnlyList<ToolDefinition> Definitions { get; }

    public bool TryGet(string name, [NotNullWhen(true)] out ITool? tool) => _tools.TryGetValue(name, out tool);
}
