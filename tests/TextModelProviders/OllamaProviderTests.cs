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

    private static readonly PhraseBlock[] Email =
    [
        new(PhraseBlockType.Greeting, "Hallo,"),
        new(PhraseBlockType.Body, "die Rechnung fehlt."),
        new(PhraseBlockType.Request, "Schickst du sie mir?"),
        new(PhraseBlockType.SignOff, "Viele Grüße"),
    ];

    private static OllamaProvider CreateProvider(StubOllamaHandler handler)
    {
        var http = new HttpClient(handler) { BaseAddress = new Uri("http://localhost") };
        var settings = Options.Create(new OllamaSettings { BaseUrl = "http://localhost", Model = "test" });
        return new OllamaProvider(http, settings, NullLogger<OllamaProvider>.Instance);
    }
    private static RephraseRequest RephraseRequestFor(params int[] indices) =>
        new(["Rechnung fehlt", "Bitte um Zusendung"], "locker", RecipientCount.Single, Email, indices, AddressForm.Du);

    [Fact]
    public async Task ImproveAsync_ValidOutput_ReturnsEmailWithFrameAndFacts()
    {
        var handler = new StubOllamaHandler(ValidOutput);

        var response = await CreateProvider(handler).ImproveAsync(Request);

        Assert.Equal(["Sehr geehrte Damen und Herren,", "die Rechnung fehlt noch.", "Mit freundlichen Grüßen"],
            response.Blocks.Select(b => b.Text));
        Assert.Equal(["Rechnung fehlt"], response.Facts);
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

    [Fact]
    public async Task RephraseAsync_OneBlock_ReplacesOnlyThatBlock()
    {
        var handler = new StubOllamaHandler("""{"texts":["die Rechnung ist noch nicht bei mir angekommen."]}""");

        var response = await CreateProvider(handler).RephraseAsync(RephraseRequestFor(1));

        Assert.Equal(["Hallo,", "die Rechnung ist noch nicht bei mir angekommen.", "Schickst du sie mir?", "Viele Grüße"],
            response.Blocks.Select(b => b.Text));
        Assert.Equal(Email.Select(b => b.Type), response.Blocks.Select(b => b.Type));
        Assert.Equal("die Rechnung fehlt.", Email[1].Text); // The request itself stays unchanged
        Assert.Equal(1, handler.CallCount);
    }

    [Fact]
    public async Task RephraseAsync_IndicesOutOfOrder_AssignsTextsInEmailOrder()
    {
        var handler = new StubOllamaHandler("""{"texts":["mir fehlt noch die Rechnung.","Kannst du sie mir schicken?"]}""");

        var response = await CreateProvider(handler).RephraseAsync(RephraseRequestFor(2, 1));

        Assert.Equal("mir fehlt noch die Rechnung.", response.Blocks[1].Text);
        Assert.Equal("Kannst du sie mir schicken?", response.Blocks[2].Text);
    }

    [Fact]
    public async Task RephraseAsync_NewTextAfterSentenceEnd_IsCapitalized()
    {
        var handler = new StubOllamaHandler("""{"texts":["kannst du sie mir schicken?"]}""");

        var response = await CreateProvider(handler).RephraseAsync(RephraseRequestFor(2));

        Assert.Equal("Kannst du sie mir schicken?", response.Blocks[2].Text);
    }

    [Fact]
    public async Task RephraseAsync_FirstOutputInvalid_RetriesOnce()
    {
        var handler = new StubOllamaHandler("""{"texts":[]}""", """{"texts":["mir fehlt noch die Rechnung."]}""");

        var response = await CreateProvider(handler).RephraseAsync(RephraseRequestFor(1));

        Assert.Equal("mir fehlt noch die Rechnung.", response.Blocks[1].Text);
        Assert.Equal(2, handler.CallCount); // One invalid output, then a valid one
    }

    [Theory]
    [InlineData("""{"texts":[]}""", "Model returned 0 texts for 1 blocks")]
    [InlineData("""{"texts":["mir fehlt noch die Rechnung.","Kannst du sie mir schicken?"]}""", "Model returned 2 texts for 1 blocks")]
    [InlineData("""{"texts":["  "]}""", "Model returned empty texts")]
    public async Task RephraseAsync_UnusableTexts_ThrowsAfterTwoAttempts(string modelOutput, string expectedMessage)
    {
        var handler = new StubOllamaHandler(modelOutput, modelOutput);

        var ex = await Assert.ThrowsAsync<JsonException>(() => CreateProvider(handler).RephraseAsync(RephraseRequestFor(1)));

        Assert.Equal(expectedMessage, ex.Message);
        Assert.Equal(MaxNumberOfTries, handler.CallCount);
    }

    [Theory]
    [InlineData("Hier ist der neue Text: mir fehlt noch die Rechnung.")]
    [InlineData("""{"text":"mir fehlt noch die Rechnung."}""")]
    public async Task RephraseAsync_OutputNotValidJson_ThrowsAfterTwoAttempts(string modelOutput)
    {
        var handler = new StubOllamaHandler(modelOutput, modelOutput);

        await Assert.ThrowsAsync<JsonException>(() => CreateProvider(handler).RephraseAsync(RephraseRequestFor(1)));

        Assert.Equal(MaxNumberOfTries, handler.CallCount);
    }
}