using System.Net;
using System.Text.Json;
using EquipFlow.Application.Options;
using EquipFlow.Application.Ports.LLM;
using EquipFlow.Infrastructure.LLM;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace EquipFlow.Infrastructure.Tests.LLM;

public sealed class OllamaLLMGenerationAdapterTests
{
    [Fact]
    public async Task CompleteAsync_SendsMaxTokensAsNumPredict()
    {
        var handler = new CapturingHttpMessageHandler();
        using var httpClient = new HttpClient(handler);
        var adapter = new OllamaLLMGenerationAdapter(
            Options.Create(new OllamaOptions()),
            httpClient,
            NullLogger<OllamaLLMGenerationAdapter>.Instance);
        var request = new LLMRequest(
            [new ChatMessage(ChatRole.User, "Question", null, null)],
            Tools: null,
            Temperature: 0.2,
            MaxTokens: 512,
            ReservationId: Guid.NewGuid().ToString());

        await adapter.CompleteAsync(request, CancellationToken.None);

        using var payload = JsonDocument.Parse(handler.RequestBody!);
        Assert.Equal(512, payload.RootElement.GetProperty("options").GetProperty("num_predict").GetInt32());
    }

    [Fact]
    public async Task CompleteAsync_UsesTheModelTheRequestNamesOverTheConfiguredOne()
    {
        var handler = new CapturingHttpMessageHandler();
        using var httpClient = new HttpClient(handler);
        var adapter = new OllamaLLMGenerationAdapter(
            Options.Create(new OllamaOptions { Model = "configured-model" }),
            httpClient,
            NullLogger<OllamaLLMGenerationAdapter>.Instance);
        var request = new LLMRequest(
            [new ChatMessage(ChatRole.User, "Question", null, null)],
            Tools: null,
            Temperature: 0.2,
            MaxTokens: 256,
            ReservationId: Guid.NewGuid().ToString(),
            Model: "requested-model");

        var result = await adapter.CompleteAsync(request, CancellationToken.None);

        using var payload = JsonDocument.Parse(handler.RequestBody!);
        Assert.Equal("requested-model", payload.RootElement.GetProperty("model").GetString());
        Assert.Equal("requested-model", result.ModelIdentifier);
    }

    [Fact]
    public async Task CompleteAsync_FallsBackToTheConfiguredModelWhenTheRequestNamesNone()
    {
        var handler = new CapturingHttpMessageHandler();
        using var httpClient = new HttpClient(handler);
        var adapter = new OllamaLLMGenerationAdapter(
            Options.Create(new OllamaOptions { Model = "configured-model" }),
            httpClient,
            NullLogger<OllamaLLMGenerationAdapter>.Instance);
        var request = new LLMRequest(
            [new ChatMessage(ChatRole.User, "Question", null, null)],
            Tools: null,
            Temperature: 0.2,
            MaxTokens: 256,
            ReservationId: Guid.NewGuid().ToString());

        var result = await adapter.CompleteAsync(request, CancellationToken.None);

        using var payload = JsonDocument.Parse(handler.RequestBody!);
        Assert.Equal("configured-model", payload.RootElement.GetProperty("model").GetString());
        Assert.Equal("configured-model", result.ModelIdentifier);
    }

    [Fact]
    public async Task CompleteAsync_SendsTheConfiguredContextWindowAsNumCtx()
    {
        var handler = new CapturingHttpMessageHandler();
        using var httpClient = new HttpClient(handler);
        var adapter = new OllamaLLMGenerationAdapter(
            Options.Create(new OllamaOptions { ContextWindow = 8192 }),
            httpClient,
            NullLogger<OllamaLLMGenerationAdapter>.Instance);
        var request = new LLMRequest(
            [new ChatMessage(ChatRole.User, "Question", null, null)],
            Tools: null,
            Temperature: 0.2,
            MaxTokens: 1200,
            ReservationId: Guid.NewGuid().ToString());

        await adapter.CompleteAsync(request, CancellationToken.None);

        using var payload = JsonDocument.Parse(handler.RequestBody!);
        Assert.Equal(8192, payload.RootElement.GetProperty("options").GetProperty("num_ctx").GetInt32());
        Assert.Equal(1200, payload.RootElement.GetProperty("options").GetProperty("num_predict").GetInt32());
    }

    [Fact]
    public async Task CompleteAsync_ReportsALengthStopWhenOllamaCutTheGeneration()
    {
        var handler = new CapturingHttpMessageHandler(
            """{"message":{"content":"Answer cut off mid"},"prompt_eval_count":10,"eval_count":512,"done_reason":"length"}""");
        using var httpClient = new HttpClient(handler);
        var adapter = new OllamaLLMGenerationAdapter(
            Options.Create(new OllamaOptions()),
            httpClient,
            NullLogger<OllamaLLMGenerationAdapter>.Instance);
        var request = new LLMRequest(
            [new ChatMessage(ChatRole.User, "Question", null, null)],
            Tools: null,
            Temperature: 0.2,
            MaxTokens: 512,
            ReservationId: Guid.NewGuid().ToString());

        var result = await adapter.CompleteAsync(request, CancellationToken.None);

        Assert.Equal("length", result.FinishReason);
    }

    private sealed class CapturingHttpMessageHandler : HttpMessageHandler
    {
        private readonly string _responseBody;

        public CapturingHttpMessageHandler(
            string responseBody = """{"message":{"content":"Answer"},"prompt_eval_count":10,"eval_count":5}""")
        {
            _responseBody = responseBody;
        }

        public string? RequestBody { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            RequestBody = await request.Content!.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(_responseBody)
            };
        }
    }
}
