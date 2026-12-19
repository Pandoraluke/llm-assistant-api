using LlmAssistant.Api.Chat;
using LlmAssistant.Api.Errors;
using LlmAssistant.Api.Llm;
using LlmAssistant.Api.Tools;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

// LLM settings, checked at startup so a bad config fails fast.
builder.Services.AddOptions<LlmOptions>()
    .Bind(builder.Configuration.GetSection(LlmOptions.SectionName))
    .Validate(o => Uri.TryCreate(o.BaseUrl, UriKind.Absolute, out _), "Llm:BaseUrl must be an absolute URL.")
    .Validate(o => !string.IsNullOrWhiteSpace(o.Model), "Llm:Model is required.")
    .ValidateOnStart();

// Typed HttpClient for the OpenAI-compatible API.
builder.Services.AddHttpClient<ILlmClient, OpenAiCompatibleClient>((services, http) =>
{
    var options = services.GetRequiredService<IOptions<LlmOptions>>().Value;
    http.BaseAddress = new Uri(options.BaseUrl.EndsWith('/') ? options.BaseUrl : options.BaseUrl + "/");
    http.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);

    if (!string.IsNullOrWhiteSpace(options.ApiKey))
    {
        http.DefaultRequestHeaders.Authorization = new("Bearer", options.ApiKey);
    }
});

// Tools the model may call. Add a new tool by writing a class that implements ITool and registering it here.
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<ITool, SubnetCalculatorTool>();
builder.Services.AddSingleton<ITool, SiteStatusTool>();
builder.Services.AddSingleton<ITool, CurrentTimeTool>();
builder.Services.AddSingleton<ToolRegistry>();
builder.Services.AddScoped<ChatService>();

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<LlmExceptionHandler>();

var app = builder.Build();

app.UseExceptionHandler();

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

app.MapGet("/api/tools", (ToolRegistry registry) =>
    registry.Tools.Select(tool => new { tool.Name, tool.Description }));

app.MapPost("/api/chat", async (ChatRequest request, ChatService chat, CancellationToken cancellationToken) =>
{
    if (string.IsNullOrWhiteSpace(request.Message) || request.Message.Length > 2000)
    {
        return Results.ValidationProblem(new Dictionary<string, string[]>
        {
            ["message"] = ["Message is required and must be at most 2000 characters."]
        });
    }

    var result = await chat.ChatAsync(request.Message, cancellationToken);
    return Results.Ok(result);
});

app.Run();
