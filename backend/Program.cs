using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;
using PhraseCrafter.Api.Contracts;
using PhraseCrafter.Api.TextModelProviders;
using PhraseCrafter.Api.Validation;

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
    var errorMessage = RequestValidator.Validate(request);
    if (errorMessage != null)
        return Results.BadRequest(errorMessage);

    return await CallModelAsync(() => provider.ImproveAsync(request, ct), logger, ct);
});

app.MapPost("/api/rephrase", async (RephraseRequest request, ITextModelProvider provider, ILogger<Program> logger, CancellationToken ct) =>
{
    var errorMessage = RequestValidator.Validate(request);
    if (errorMessage != null)
        return Results.BadRequest(errorMessage);

    return await CallModelAsync(() => provider.RephraseAsync(request, ct), logger, ct);
});

app.Run();

// Turns the model call into an HTTP response, with the same error codes for every endpoint
static async Task<IResult> CallModelAsync<T>(Func<Task<T>> call, ILogger logger, CancellationToken ct)
{
    try
    {
        return Results.Ok(await call());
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
}