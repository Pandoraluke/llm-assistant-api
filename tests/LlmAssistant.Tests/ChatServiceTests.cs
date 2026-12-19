using LlmAssistant.Api.Chat;
using LlmAssistant.Api.Llm;
using LlmAssistant.Api.Tools;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace LlmAssistant.Tests;

public class ChatServiceTests
{
    [Fact]
    public async Task ChatAsync_WithoutToolCalls_ReturnsModelReply()
    {
        var llm = new FakeLlmClient(new ChatMessage("assistant", "Hello!"));

        var result = await CreateService(llm).ChatAsync("Hi", CancellationToken.None);

        Assert.Equal("Hello!", result.Reply);
        Assert.Empty(result.ToolCalls);
        Assert.False(result.StoppedEarly);
    }

    [Fact]
    public async Task ChatAsync_RunsRequestedTool_AndSendsResultBack()
    {
        var llm = new FakeLlmClient(
            ToolCallReply("calculate_subnet", """{"cidr":"10.0.0.0/30"}"""),
            new ChatMessage("assistant", "Usable hosts are 10.0.0.1 to 10.0.0.2."));

        var result = await CreateService(llm).ChatAsync("Hosts in 10.0.0.0/30?", CancellationToken.None);

        Assert.Equal("Usable hosts are 10.0.0.1 to 10.0.0.2.", result.Reply);
        var trace = Assert.Single(result.ToolCalls);
        Assert.Equal("calculate_subnet", trace.Tool);
        Assert.Contains("10.0.0.1", trace.Result);

        // The second request must contain the tool result, linked to the tool call ID.
        Assert.Equal(2, llm.Requests.Count);
        var lastMessage = llm.Requests[1][^1];
        Assert.Equal("tool", lastMessage.Role);
        Assert.Equal("call_1", lastMessage.ToolCallId);
    }

    [Fact]
    public async Task ChatAsync_UnknownTool_SendsErrorToModel()
    {
        var llm = new FakeLlmClient(
            ToolCallReply("delete_everything", "{}"),
            new ChatMessage("assistant", "Sorry, I can't do that."));

        var result = await CreateService(llm).ChatAsync("Delete all", CancellationToken.None);

        Assert.Contains("Unknown tool", Assert.Single(result.ToolCalls).Result);
    }

    [Fact]
    public async Task ChatAsync_InvalidJsonArguments_SendsErrorToModel()
    {
        var llm = new FakeLlmClient(
            ToolCallReply("calculate_subnet", "{not json"),
            new ChatMessage("assistant", "Something went wrong."));

        var result = await CreateService(llm).ChatAsync("Subnet?", CancellationToken.None);

        Assert.Contains("not valid JSON", Assert.Single(result.ToolCalls).Result);
    }

    [Fact]
    public async Task ChatAsync_ModelKeepsCallingTools_StopsAtLimit()
    {
        // The fake repeats its last reply, so the model asks for a tool forever.
        var llm = new FakeLlmClient(ToolCallReply("get_site_status", "{}"));

        var result = await CreateService(llm, maxToolRounds: 3).ChatAsync("Loop", CancellationToken.None);

        Assert.True(result.StoppedEarly);
        Assert.Equal(3, result.ToolCalls.Count);
    }

    private static ChatService CreateService(ILlmClient llm, int maxToolRounds = 5)
    {
        var tools = new ToolRegistry(new ITool[]
        {
            new SubnetCalculatorTool(),
            new SiteStatusTool(),
            new CurrentTimeTool(TimeProvider.System)
        });

        return new ChatService(
            llm,
            tools,
            Options.Create(new LlmOptions { MaxToolRounds = maxToolRounds }),
            NullLogger<ChatService>.Instance);
    }

    private static ChatMessage ToolCallReply(string toolName, string arguments)
        => new("assistant", null, [new ToolCall("call_1", "function", new FunctionCall(toolName, arguments))]);

    /// <summary>Stands in for the real LLM: returns prepared replies and records every request.</summary>
    private sealed class FakeLlmClient : ILlmClient
    {
        private readonly Queue<ChatMessage> _replies;
        private ChatMessage _lastReply;

        public FakeLlmClient(params ChatMessage[] replies)
        {
            _replies = new Queue<ChatMessage>(replies);
            _lastReply = replies[^1];
        }

        public List<IReadOnlyList<ChatMessage>> Requests { get; } = [];

        public Task<ChatMessage> CompleteAsync(
            IReadOnlyList<ChatMessage> messages,
            IReadOnlyList<ToolDefinition> tools,
            CancellationToken cancellationToken)
        {
            Requests.Add(messages.ToList());
            if (_replies.Count > 0)
            {
                _lastReply = _replies.Dequeue();
            }

            return Task.FromResult(_lastReply);
        }
    }
}
