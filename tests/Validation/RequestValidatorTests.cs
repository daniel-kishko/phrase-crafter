using PhraseCrafter.Api.Contracts;
using PhraseCrafter.Api.Validation;

namespace PhraseCrafter.Api.Tests.Validation;

public class RequestValidatorTests
{
    private const string TooLong = "Input text is too long (max. 5000 characters).";

    private static readonly ImproveRequest ValidImprove = new("rechnung fehlt", "sachlich", RecipientCount.Single);

    private static readonly RephraseRequest ValidRephrase = new(
        ["Rechnung fehlt"],
        "locker",
        RecipientCount.Single,
        [
            new(PhraseBlockType.Greeting, "Hallo,"),
            new(PhraseBlockType.Body, "die Rechnung fehlt."),
            new(PhraseBlockType.Request, "Schickst du sie mir?"),
            new(PhraseBlockType.SignOff, "Viele Grüße"),
        ],
        [1]);

    [Fact]
    public void Validate_ValidImproveRequest_ReturnsNull()
    {
        Assert.Null(RequestValidator.Validate(ValidImprove));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_ImproveWithEmptyText_ReturnsError(string text)
    {
        Assert.Equal("Text must not be empty.", RequestValidator.Validate(ValidImprove with { Text = text }));
    }

    [Fact]
    public void Validate_ImproveWithTextAtLimit_ReturnsNull()
    {
        var request = ValidImprove with { Text = new string('a', RequestValidator.MaxTextLength) };

        Assert.Null(RequestValidator.Validate(request));
    }

    [Fact]
    public void Validate_ImproveWithTextOverLimit_ReturnsError()
    {
        var request = ValidImprove with { Text = new string('a', RequestValidator.MaxTextLength + 1) };

        Assert.Equal(TooLong, RequestValidator.Validate(request));
    }

    [Theory]
    [InlineData("unbekannt")]
    [InlineData("Sachlich")]
    [InlineData(null)]
    public void Validate_ImproveWithUnknownTone_ReturnsError(string? tone)
    {
        var error = RequestValidator.Validate(ValidImprove with { Tone = tone! });

        Assert.StartsWith("Unknown tone.", error);
    }

    [Fact]
    public void Validate_ValidRephraseRequest_ReturnsNull()
    {
        Assert.Null(RequestValidator.Validate(ValidRephrase));
    }

    [Fact]
    public void Validate_RephraseSeveralBlocks_ReturnsNull()
    {
        Assert.Null(RequestValidator.Validate(ValidRephrase with { Indices = [2, 1] }));
    }

    [Fact]
    public void Validate_RephraseWithoutFacts_ReturnsError()
    {
        Assert.Equal("Facts must not be empty.", RequestValidator.Validate(ValidRephrase with { Facts = [] }));
    }

    [Fact]
    public void Validate_RephraseWithoutBlocks_ReturnsError()
    {
        Assert.Equal("Blocks must not be empty.", RequestValidator.Validate(ValidRephrase with { Blocks = [] }));
    }

    [Fact]
    public void Validate_RephraseWithEmptyFixedBlock_ReturnsError()
    {
        var request = ValidRephrase with
        {
            Blocks = [new(PhraseBlockType.Greeting, "Hallo,"), new(PhraseBlockType.Body, "die Rechnung fehlt."), new(PhraseBlockType.Request, " ")],
        };

        Assert.Equal("Blocks must not have empty text.", RequestValidator.Validate(request));
    }

    [Fact]
    public void Validate_RephraseWithLongFacts_CountsFactsTowardsLimit()
    {
        // The blocks alone are short, but the facts push the input over the limit
        var request = ValidRephrase with { Facts = [new string('a', RequestValidator.MaxTextLength)] };

        Assert.Equal(TooLong, RequestValidator.Validate(request));
    }

    [Fact]
    public void Validate_RephraseWithoutIndices_ReturnsError()
    {
        Assert.Equal("Select at least one block to rephrase.", RequestValidator.Validate(ValidRephrase with { Indices = [] }));
    }

    [Fact]
    public void Validate_RephraseWithRepeatedIndex_ReturnsError()
    {
        Assert.Equal("Indices must not repeat.", RequestValidator.Validate(ValidRephrase with { Indices = [1, 1] }));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(4)]
    public void Validate_RephraseWithIndexOutOfRange_ReturnsError(int index)
    {
        Assert.Equal("Index out of range.", RequestValidator.Validate(ValidRephrase with { Indices = [index] }));
    }

    [Theory]
    [InlineData(0)] // Greeting
    [InlineData(3)] // Sign-off
    public void Validate_RephraseGreetingOrSignOff_ReturnsError(int index)
    {
        Assert.Equal("Greeting and sign-off cannot be rephrased.", RequestValidator.Validate(ValidRephrase with { Indices = [index] }));
    }

    [Fact]
    public void Validate_RephraseWithUnknownTone_ReturnsError()
    {
        Assert.StartsWith("Unknown tone.", RequestValidator.Validate(ValidRephrase with { Tone = "unbekannt" }));
    }
}
