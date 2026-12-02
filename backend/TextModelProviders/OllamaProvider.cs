using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Schema;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Microsoft.Extensions.Options;
using PhraseCrafter.Api.Contracts;
using PhraseCrafter.Api.Prompting;

namespace PhraseCrafter.Api.TextModelProviders;

public class OllamaProvider(
    HttpClient http,
    IOptions<OllamaSettings> ollamaOptions,
    ILogger<OllamaProvider> logger) : ITextModelProvider
{
    private readonly OllamaSettings settings = ollamaOptions.Value;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        TypeInfoResolver = new DefaultJsonTypeInfoResolver(),
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    private static readonly JsonNode Schema = JsonOptions.GetJsonSchemaAsNode(typeof(ImproveResponse));

    public async Task<ImproveResponse> ImproveAsync(ImproveRequest request, CancellationToken ct = default)
    {
        const int maxAttempts = 2; // Allow multiple tries, because model might return invalid JSON

        for (var attempt = 1; ; attempt++)
        {
            var content = await ChatAsync(Prompts.BuildSystemPrompt(request.Tone), request.Text, ct);

            try
            {
                var result = JsonSerializer.Deserialize<ImproveResponse>(content, JsonOptions);
                if (result?.Blocks is { Count: > 0 })
                {
                    return result;
                }

                throw new JsonException("No blocks in model response.");
            }
            catch (JsonException ex) when (attempt < maxAttempts)
            {
                logger.LogWarning(ex, "Invalid model response (attempt {Attempt}), retrying.", attempt);
            }
        }
    }

    private async Task<string> ChatAsync(string systemPrompt, string userText, CancellationToken ct)
    {
        var body = new
        {
            model = settings.Model,
            stream = false, // Return the whole response at once instead of word by word
            format = Schema, // Force the model to use this format
            options = new { temperature = 0.3 }, // Low temperature for consistent, less random wording
            messages = new[]
            {
                new { role = "system", content = systemPrompt },
                new { role = "user", content = userText },
            },
        };

        using var response = await http.PostAsJsonAsync("/api/chat", body, JsonOptions, ct);
        response.EnsureSuccessStatusCode();

        var chat = await response.Content.ReadFromJsonAsync<OllamaChatResponse>(JsonOptions, ct);
        return chat?.Message?.Content ?? throw new JsonException("Empty response from Ollama.");
    }

    private record OllamaChatResponse(OllamaMessage? Message);
    private record OllamaMessage(string Role, string Content);
}