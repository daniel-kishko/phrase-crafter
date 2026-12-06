using System.Net;
using System.Text.Json;

namespace PhraseCrafter.Api.Tests.TextModelProviders;

public class StubOllamaHandler(params string[] modelOutputs) : HttpMessageHandler
{
    private readonly Queue<string> outputs = new(modelOutputs);

    public int CallCount { get; private set; }

    // Set to simulate an Ollama that is not running
    public bool Unreachable { get; init; }

    public HttpStatusCode StatusCode { get; init; } = HttpStatusCode.OK;

    // Answers every request with the next prepared model output, like Ollama's /api/chat would.
    // For error status codes, each prepared text is the raw error body Ollama would send.
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        CallCount++;

        if (Unreachable)
        {
            throw new HttpRequestException("No connection could be made.");
        }

        var output = outputs.Dequeue();
        var body = StatusCode == HttpStatusCode.OK
            ? JsonSerializer.Serialize(new { message = new { content = output } })
            : output;

        return Task.FromResult(new HttpResponseMessage(StatusCode) { Content = new StringContent(body) });
    }
}