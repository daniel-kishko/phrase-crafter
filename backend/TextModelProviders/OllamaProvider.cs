using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Schema;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Microsoft.Extensions.Options;
using PhraseCrafter.Api.Contracts;
using PhraseCrafter.Api.PostProcessing;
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

    private static readonly JsonNode Schema = JsonOptions.GetJsonSchemaAsNode(typeof(ModelOutput));

    public async Task<ImproveResponse> ImproveAsync(ImproveRequest request, CancellationToken ct = default)
    {
        var addressForm = request.AddressForm
            ?? throw new InvalidOperationException("Address form must be resolved before calling the provider.");

        const int maxAttempts = 2; // Allow multiple tries, because model might return invalid JSON

        for (var attempt = 1; ; attempt++)
        {
            var content = await ChatAsync(Prompts.BuildSystemPrompt(request.Tone, addressForm, request.RecipientCount), request.Text, ct);

            try
            {
                var output = JsonSerializer.Deserialize<ModelOutput>(content, JsonOptions);
                var blocks = PhraseBlockPostProcessor.Process(output?.Blocks ?? []);
                var hasContent = blocks.Any(b => b.Type is not (PhraseBlockType.Greeting or PhraseBlockType.SignOff));

                if (hasContent)
                {
                    logger.LogDebug("Facts: {Facts}, recipient: {RecipientName}", output?.Facts, output?.RecipientName);

                    var framed = EmailFrameBuilder.Apply(blocks, addressForm, request.RecipientCount, output?.RecipientName);
                    return new ImproveResponse(framed);
                }

                throw new JsonException(DescribeMissingContent(output));
            }
            catch (JsonException ex)
            {
                logger.LogWarning(ex, "Invalid model response (attempt {Attempt}/{MaxAttempts})", attempt, maxAttempts);

                if (attempt == maxAttempts)
                {
                    throw;
                }
            }
        }
    }

    private async Task<string> ChatAsync(string systemPrompt, string userText, CancellationToken ct)
    {
        var body = new
        {
            model = settings.Model,
            stream = false,                         // Return the whole response at once instead of word by word
            format = Schema,                        // Force the model to use this format
            options = new { temperature = 0.3 },    // Low temperature for consistent, less random wording
            think = true,                           // Slower (about 85 % of the time), but without it the model drops facts and questions
            messages = new[]
            {
                new { role = "system", content = systemPrompt },
                new { role = "user", content = $"<entwurf>\n{userText}\n</entwurf>" },
            },
        };

        using var response = await http.PostAsJsonAsync("/api/chat", body, JsonOptions, ct);
        
        if (!response.IsSuccessStatusCode)
        {
            // Ollama explains the problem in the body, e.g. a model that is not installed
            var error = await response.Content.ReadAsStringAsync(ct);
            throw new HttpRequestException($"Ollama returned {(int)response.StatusCode}: {error}", null, response.StatusCode);
        }

        var chat = await response.Content.ReadFromJsonAsync<OllamaChatResponse>(JsonOptions, ct);

        LogPerformance(chat);

        return chat?.Message?.Content ?? throw new JsonException("Empty response from Ollama.");
    }

    // Explains why a response has no content blocks, without logging the email text
    private static string DescribeMissingContent(ModelOutput? output)
    {
        var reason = output?.Blocks switch
        {
            null or [] => "Model returned no blocks",
            var modelBlocks when modelBlocks.All(b => string.IsNullOrWhiteSpace(b.Text)) => "Model returned only empty blocks",
            _ => "Model returned only greeting or sign-off blocks",
        };

        return $"{reason} ({output?.Facts.Count ?? 0} facts found)";
    }

    private void LogPerformance(OllamaChatResponse? chat)
    {
        if (chat is not null)
        {
            logger.LogDebug(
                "Ollama timing: loaded model: {LoadMs} ms, read prompt: {PromptTokens} tokens in {PromptMs} ms, generated output: {OutputTokens} tokens in {OutputMs} ms",
                ToMilliseconds(chat.LoadDuration),
                chat.PromptEvalCount, ToMilliseconds(chat.PromptEvalDuration),
                chat.EvalCount, ToMilliseconds(chat.EvalDuration));
        }
    }
    private static long ToMilliseconds(long nanoseconds) => nanoseconds / 1_000_000;

    private record OllamaChatResponse(
        OllamaMessage? Message,
        [property: JsonPropertyName("load_duration")] long LoadDuration = 0,
        [property: JsonPropertyName("prompt_eval_count")] int PromptEvalCount = 0,
        [property: JsonPropertyName("prompt_eval_duration")] long PromptEvalDuration = 0,
        [property: JsonPropertyName("eval_count")] int EvalCount = 0,
        [property: JsonPropertyName("eval_duration")] long EvalDuration = 0);
    private record OllamaMessage(string Content);
    private record ModelOutput(
    IReadOnlyList<string> Facts,
    string? RecipientName,
    IReadOnlyList<PhraseBlock> Blocks);
}