using System.Net;
using System.Text;
using LlmAssistant.Api.Llm;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace LlmAssistant.Tests;

public class OpenAiCompatibleClientTests
{
    [Fact]
    public async Task CompleteAsync_ParsesToolCall_WithStringArguments()
    {
        const string response = """
            {"choices":[{"message":{"role":"assistant","content":null,"tool_calls":[
              {"id":"call_9","type":"function","function":{"name":"get_site_status","arguments":"{\"siteId\":\"ZG-001\"}"}}
            ]},"finish_reason":"tool_calls"}]}
            """;
        var (client, handler) = CreateClient(HttpStatusCode.OK, response);

        var message = await client.CompleteAsync([ChatMessage.FromUser("Status of ZG-001?")], [], CancellationToken.None);

        var call = Assert.Single(message.ToolCalls!);
        Assert.Equal("call_9", call.Id);
        Assert.Equal("get_site_status", call.Function.Name);
        Assert.Equal("""{"siteId":"ZG-001"}""", call.Function.Arguments);

        // Request body: right model, and empty optional fields are left out.
        Assert.Contains("\"model\":\"test-model\"", handler.LastRequestBody);
        Assert.DoesNotContain("tool_call_id", handler.LastRequestBody);
        Assert.DoesNotContain("\"tools\"", handler.LastRequestBody);
    }

    [Fact]
    public async Task CompleteAsync_AcceptsArgumentsAsJsonObject()
    {
        const string response = """
            {"choices":[{"message":{"role":"assistant","tool_calls":[
              {"id":"call_1","type":"function","function":{"name":"get_site_status","arguments":{"siteId":"ZG-001"}}}
            ]}}]}
            """;
        var (client, _) = CreateClient(HttpStatusCode.OK, response);

        var message = await client.CompleteAsync([ChatMessage.FromUser("x")], [], CancellationToken.None);

        Assert.Contains("ZG-001", Assert.Single(message.ToolCalls!).Function.Arguments);
    }

    [Fact]
    public async Task CompleteAsync_ErrorStatus_ThrowsWithStatusCode()
    {
        var (client, _) = CreateClient(HttpStatusCode.Unauthorized, """{"error":"invalid api key"}""");

        var ex = await Assert.ThrowsAsync<LlmException>(
            () => client.CompleteAsync([ChatMessage.FromUser("x")], [], CancellationToken.None));

        Assert.Equal(401, ex.StatusCode);
    }

    [Fact]
    public async Task CompleteAsync_NoChoices_Throws()
    {
        var (client, _) = CreateClient(HttpStatusCode.OK, """{"choices":[]}""");

        await Assert.ThrowsAsync<LlmException>(
            () => client.CompleteAsync([ChatMessage.FromUser("x")], [], CancellationToken.None));
    }

    private static (OpenAiCompatibleClient Client, StubHandler Handler) CreateClient(HttpStatusCode status, string body)
    {
        var handler = new StubHandler(status, body);
        var http = new HttpClient(handler) { BaseAddress = new Uri("http://llm.test/v1/") };
        var client = new OpenAiCompatibleClient(
            http,
            Options.Create(new LlmOptions { Model = "test-model" }),
            NullLogger<OpenAiCompatibleClient>.Instance);
        return (client, handler);
    }

    /// <summary>Fake HTTP server: returns a fixed response and remembers the last request body.</summary>
    private sealed class StubHandler(HttpStatusCode status, string body) : HttpMessageHandler
    {
        public string LastRequestBody { get; private set; } = string.Empty;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (request.Content is not null)
            {
                LastRequestBody = await request.Content.ReadAsStringAsync(cancellationToken);
            }

            return new HttpResponseMessage(status)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json")
            };
        }
    }
}
