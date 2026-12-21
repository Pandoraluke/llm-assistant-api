# LLM Assistant API

A small **ASP.NET Core (.NET 10) Web API** that lets a large language model call **C# functions** (tool/function calling).
The assistant answers questions for a fictional mobile network operations team: it can check cell site status,
calculate IPv4 subnets and tell the current time in any time zone. To do that, it calls real code instead of guessing.

> **Status:** work in progress. The core tool-calling loop, three tools, 26 passing unit tests, Docker and CI are in place,
> and the API has been tested end to end with a local model (see [real results](#real-results)).
> See the [roadmap](#roadmap) for what comes next.

## Why this project

LLMs are good at language but bad at exact facts and maths, and they do not know live data.
Tool calling solves this: the model decides *which* function to call and with *which* arguments,
the API runs the function, and the model writes the answer from the real result.
I built this to learn how that loop works under the hood, without a framework hiding it.

## How tool calling works here

```mermaid
sequenceDiagram
    participant U as User
    participant A as LLM Assistant API
    participant M as LLM (Ollama / OpenAI-compatible)
    participant T as C# tool

    U->>A: POST /api/chat "Is site ZG-014 OK?"
    A->>M: conversation + list of tools (JSON schema)
    M-->>A: tool_call get_site_status {"siteId":"ZG-014"}
    A->>T: run tool
    T-->>A: {"status":"degraded", ...}
    A->>M: conversation + tool result
    M-->>A: "ZG-014 is degraded: high packet loss on the backhaul link."
    A-->>U: reply + trace of tool calls
```

1. The API sends the conversation and the tool definitions (name, description, JSON schema) to the model.
2. If the model answers with `tool_calls`, the API runs each tool and sends the results back as `tool` messages.
3. This repeats until the model gives a normal answer. A round limit (`MaxToolRounds`) stops endless loops.
4. Tool errors (unknown tool, invalid JSON arguments, bad input) are returned to the model as JSON, so it can explain the problem instead of crashing.

## Features

- **Tool calling from scratch** over the OpenAI-compatible `/chat/completions` REST API, using `HttpClient` and `System.Text.Json`
- **Works with any OpenAI-compatible provider:** Ollama (local, free), OpenAI, Groq and others, by changing configuration only
- **Three tools:** `calculate_subnet`, `get_site_status` (mock data), `get_current_time`
- **Clear HTTP errors:** 400 for invalid input, 502 when the LLM API fails or cannot be reached, 504 on timeout (ProblemDetails)
- **Unit tests** (xUnit) for the tools, the tool-calling loop (with a fake LLM) and the HTTP client (with a fake HTTP handler)
- **Docker** multi-stage image running as a non-root user
- **GitHub Actions CI:** restore, build, test and Docker build on every push

## Project structure

```
src/LlmAssistant.Api
  Program.cs                 # DI setup and endpoints
  Llm/                       # OpenAI-compatible client, request/response models, options
  Tools/                     # ITool interface, registry and the three tools
  Chat/ChatService.cs        # the tool-calling loop
  Errors/                    # maps LLM failures to 502/504 responses
tests/LlmAssistant.Tests     # xUnit tests
```

## Getting started

### 1. Run a local model with Ollama

Install [Ollama](https://ollama.com), then pull a model that supports tool calling:

```bash
ollama pull nemotron-3.5-bolt:e4b
```

The model is about 8 GB and fits in 12 GB of GPU memory.

Any tool-capable model works. If one model does not call tools reliably, try another (for example `llama3.1:8b` or `qwen3:8b`)
and set it in `appsettings.json` under `Llm:Model`.

### 2. Run the API

Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download).

```bash
dotnet run --project src/LlmAssistant.Api
```

The API listens on `http://localhost:5080`.

### 3. Try it

Open `src/LlmAssistant.Api/LlmAssistant.Api.http` in Visual Studio or VS Code, or use curl:

```bash
curl -X POST http://localhost:5080/api/chat \
  -H "Content-Type: application/json" \
  -d '{"message":"What is the usable host range of 192.168.10.0/26?"}'
```

PowerShell:

```powershell
Invoke-RestMethod -Method Post -Uri http://localhost:5080/api/chat `
  -ContentType "application/json" `
  -Body '{"message":"Is site ZG-014 working normally?"}'
```

The response contains the answer and a trace of every tool call, which makes it easy to see what the model did.

### Real results

Run locally with `nemotron-3.5-bolt:e4b` in Ollama on an NVIDIA RTX 3060 (12 GB). The wording of `reply` depends on the model.

**"Is site ZG-014 working normally?"**

```json
{
  "reply": "No, site ZG-014 is in a **degraded** status. There is high packet loss on the backhaul link since 08:40.",
  "toolCalls": [
    {
      "tool": "get_site_status",
      "arguments": "{\"siteId\":\"ZG-014\"}",
      "result": "{\"id\":\"ZG-014\",\"name\":\"Zagreb Jankomir\",\"city\":\"Zagreb\",\"technology\":\"4G\",\"status\":\"degraded\",\"note\":\"High packet loss on the backhaul link since 08:40.\"}"
    }
  ],
  "stoppedEarly": false
}
```

**"What is the usable host range of 192.168.10.0/26?"**

```json
{
  "reply": "The usable host range for 192.168.10.0/26 is 192.168.10.1 to 192.168.10.62.",
  "toolCalls": [
    {
      "tool": "calculate_subnet",
      "arguments": "{\"cidr\":\"192.168.10.0/26\"}",
      "result": "{\"cidr\":\"192.168.10.0/26\",\"networkAddress\":\"192.168.10.0\",\"broadcastAddress\":\"192.168.10.63\",\"subnetMask\":\"255.255.255.192\",\"firstUsableHost\":\"192.168.10.1\",\"lastUsableHost\":\"192.168.10.62\",\"usableHosts\":62}"
    }
  ],
  "stoppedEarly": false
}
```

**"What time is it in New York right now?"**

The question says "New York"; the model turned it into the IANA time zone ID `America/New_York` before calling the tool.

```json
{
  "reply": "The current time in New York is 2026-12-19 12:22:25 -05:00.",
  "toolCalls": [
    {
      "tool": "get_current_time",
      "arguments": "{\"timeZone\":\"America/New_York\"}",
      "result": "{\"timeZone\":\"America/New_York\",\"localTime\":\"2026-12-19 12:22:25 -05:00\"}"
    }
  ],
  "stoppedEarly": false
}
```

### Using a hosted provider instead of Ollama

Set the base URL, model and API key with environment variables, so the key never ends up in Git:

```powershell
$env:Llm__BaseUrl = "https://api.openai.com/v1/"
$env:Llm__Model   = "<model name>"
$env:Llm__ApiKey  = "<your key>"
dotnet run --project src/LlmAssistant.Api
```

## Run in Docker

Ollama keeps running on your machine; the container reaches it through `host.docker.internal`.

```bash
docker compose up --build
```

The API is then on `http://localhost:8080`.

## Tests

```bash
dotnet test
```

The tests do not need a running model: the tool-calling loop is tested with a fake LLM client,
and the HTTP client with a fake HTTP handler that returns prepared JSON and error status codes.

## Design decisions

- **No AI framework (yet).** Writing the loop by hand shows exactly what is sent to the model and back.
  Moving to Semantic Kernel later is on the roadmap.
- **Tools behind an interface.** Adding a tool means writing one class that implements `ITool` and registering it in `Program.cs`.
- **Tool results are JSON.** Models read structured data more reliably than free text, and errors are explicit (`{"error": ...}`).
- **The system prompt tells the model not to invent data.** Small local models can still hallucinate or skip a tool,
  which is why the response includes the tool-call trace, so you can check what really happened.

## Limitations

- Site data is mock data kept in memory.
- Small local models sometimes answer without calling a tool or send wrong arguments; results depend on the model.
- No conversation history between requests yet: each request is a new conversation.
- No authentication on the API; it is meant to run locally.

## Roadmap

- [ ] Conversation history stored in MongoDB
- [ ] A Semantic Kernel version of the same tools, to compare with the hand-written loop
- [ ] Integration tests with `WebApplicationFactory`
- [ ] Deploy to Azure Container Apps from the CI pipeline
- [ ] Simple evaluation set: questions with expected tool calls, to compare models

## Author

Noa Nemaz, Software Developer student at Algebra Bernays University, Zagreb.


