using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;
using PhraseCrafter.Api.Contracts;
using PhraseCrafter.Api.Prompting;
using PhraseCrafter.Api.TextModelProviders;

const int MaxTextLength = 5000;

var builder = WebApplication.CreateBuilder(args);

// Services
builder.Services.AddOptions<OllamaSettings>()
    .Bind(builder.Configuration.GetSection(OllamaSettings.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddHttpClient<ITextModelProvider, OllamaProvider>((services, client) =>
{
    var settings = services.GetRequiredService<IOptions<OllamaSettings>>().Value;
    client.BaseAddress = new Uri(settings.BaseUrl);
    client.Timeout = TimeSpan.FromMinutes(3); // First call loads the model into memory, which can take a while
});

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.RespectRequiredConstructorParameters = true;
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase));
});

var app = builder.Build();

// Endpoints
app.MapGet("/", () => "Phrase Crafter API is running.");

app.MapPost("/api/improve", async (ImproveRequest request, ITextModelProvider provider, ILogger<Program> logger, CancellationToken ct) =>
{
    if (string.IsNullOrWhiteSpace(request.Text))
        return Results.BadRequest("Text must not be empty.");
    if (request.Text.Length > MaxTextLength)
        return Results.BadRequest($"Text is too long (max. {MaxTextLength} characters).");
    if (request.Tone is null || !Prompts.Tones.ContainsKey(request.Tone))
        return Results.BadRequest($"Unknown tone. Allowed: {string.Join(", ", Prompts.Tones.Keys)}");

    var resolvedRequest = request with
    {
        AddressForm = request.AddressForm ?? Prompts.DefaultAddressForms[request.Tone],
    };

    try
    {
        return Results.Ok(await provider.ImproveAsync(resolvedRequest, ct));
    }
    catch (HttpRequestException ex) when (ex.StatusCode is null)
    {
        logger.LogWarning(ex, "Ollama is not reachable");
        return Results.Problem("Ollama is not reachable. Is it running?", statusCode: 503);
    }
    catch (HttpRequestException ex)
    {
        logger.LogError(ex, "Ollama returned an error");
        return Results.Problem("Ollama returned an error. Check the model name in appsettings.json and the backend log.", statusCode: 502);
    }
    catch (TaskCanceledException) when (!ct.IsCancellationRequested)
    {
        return Results.Problem("Ollama took too long to respond.", statusCode: 504);
    }
    catch (JsonException)
    {
        return Results.Problem("The model did not return a valid response.", statusCode: 502);
    }
});

app.Run();