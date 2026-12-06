using System.Net;
using System.Text.Json;

namespace PhraseCrafter.Api.Tests.TextModelProviders;

// Answers every request with the next prepared model output, like Ollama's /api/chat would
public class StubOllamaHandler(params string[] modelOutputs) : HttpMessageHandler
{
    private readonly Queue<string> outputs = new(modelOutputs);

    public int CallCount { get; private set; }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        CallCount++;

        var body = JsonSerializer.Serialize(new { message = new { content = outputs.Dequeue() } });
        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body) });
    }
}