using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using PhraseCrafter.Api.Contracts;
using PhraseCrafter.Api.TextModelProviders;

namespace PhraseCrafter.Api.Tests.TextModelProviders;

public class OllamaProviderTests
{
    private const string ValidOutput =
        """{"facts":["Rechnung fehlt"],"recipientName":null,"blocks":[{"type":"body","text":"die Rechnung fehlt noch."}]}""";
    private const int MaxNumberOfTries = 2;
    private static readonly ImproveRequest Request = new("rechnung fehlt", "sachlich", RecipientCount.Multiple, AddressForm.Sie);

    private static OllamaProvider CreateProvider(StubOllamaHandler handler)
    {
        var http = new HttpClient(handler) { BaseAddress = new Uri("http://localhost") };
        var settings = Options.Create(new OllamaSettings { BaseUrl = "http://localhost", Model = "test" });
        return new OllamaProvider(http, settings, NullLogger<OllamaProvider>.Instance);
    }

    [Fact]
    public async Task ImproveAsync_ValidOutput_ReturnsEmailWithFrame()
    {
        var handler = new StubOllamaHandler(ValidOutput);

        var response = await CreateProvider(handler).ImproveAsync(Request);

        Assert.Equal(["Sehr geehrte Damen und Herren,", "die Rechnung fehlt noch.", "Mit freundlichen Grüßen"],
            response.Blocks.Select(b => b.Text));
        Assert.Equal(1, handler.CallCount);
    }

    [Fact]
    public async Task ImproveAsync_FirstOutputInvalid_RetriesOnce()
    {
        var handler = new StubOllamaHandler("""{"facts":[],"recipientName":null,"blocks":[]}""", ValidOutput);

        var response = await CreateProvider(handler).ImproveAsync(Request);

        Assert.Equal(3, response.Blocks.Count);
        Assert.Equal(2, handler.CallCount); // One invalid output, then a valid one
    }

    [Theory]
    [InlineData("""{"facts":[],"recipientName":null,"blocks":[]}""",
        "Model returned no blocks (0 facts found)")]
    [InlineData("""{"facts":["Rechnung fehlt"],"recipientName":null,"blocks":[{"type":"body","text":"  "}]}""",
        "Model returned only empty blocks (1 facts found)")]
    [InlineData("""{"facts":["Rechnung fehlt"],"recipientName":null,"blocks":[{"type":"greeting","text":"Hallo,"}]}""",
        "Model returned only greeting or sign-off blocks (1 facts found)")]
    public async Task ImproveAsync_OutputWithoutContent_ThrowsAfterTwoAttempts(string modelOutput, string expectedMessage)
    {
        var handler = new StubOllamaHandler(modelOutput, modelOutput);

        var ex = await Assert.ThrowsAsync<JsonException>(() => CreateProvider(handler).ImproveAsync(Request));

        Assert.Equal(expectedMessage, ex.Message);
        Assert.Equal(MaxNumberOfTries, handler.CallCount);
    }

    [Fact]
    public async Task ImproveAsync_OllamaReturnsError_ThrowsWithStatusCodeAndDoesNotRetry()
    {
        var handler = new StubOllamaHandler("""{"error":"model not found"}""") { StatusCode = HttpStatusCode.NotFound };

        var ex = await Assert.ThrowsAsync<HttpRequestException>(() => CreateProvider(handler).ImproveAsync(Request));

        Assert.Equal(HttpStatusCode.NotFound, ex.StatusCode);
        Assert.Contains("model not found", ex.Message);
        Assert.Equal(1, handler.CallCount);
    }

    [Fact]
    public async Task ImproveAsync_OllamaUnreachable_ThrowsWithoutStatusCodeAndDoesNotRetry()
    {
        var handler = new StubOllamaHandler { Unreachable = true };

        var ex = await Assert.ThrowsAsync<HttpRequestException>(() => CreateProvider(handler).ImproveAsync(Request));

        Assert.Null(ex.StatusCode);
        Assert.Equal(1, handler.CallCount);
    }

    [Theory]
    [InlineData("Hier ist Ihre E-Mail: Sehr geehrte Damen und Herren")]
    [InlineData("""{"recipientName":null,"blocks":[]}""")]
    public async Task ImproveAsync_OutputNotValidJson_ThrowsAfterTwoAttempts(string modelOutput)
    {
        var handler = new StubOllamaHandler(modelOutput, modelOutput);

        await Assert.ThrowsAsync<JsonException>(() => CreateProvider(handler).ImproveAsync(Request));

        Assert.Equal(MaxNumberOfTries, handler.CallCount);
    }

}