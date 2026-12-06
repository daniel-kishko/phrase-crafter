using PhraseCrafter.Api.Contracts;
using PhraseCrafter.Api.PostProcessing;

namespace PhraseCrafter.Api.Tests.PostProcessing;

public class EmailFrameBuilderTests
{
    private static string Greeting(AddressForm addressForm, RecipientCount recipientCount, string? recipientName) =>
        EmailFrameBuilder.Apply([], addressForm, recipientCount, recipientName)[0].Text;

    // Greeting

    [Theory]
    [InlineData(AddressForm.Sie, RecipientCount.Multiple, null, "Sehr geehrte Damen und Herren,")]
    [InlineData(AddressForm.Sie, RecipientCount.Single, null, "Sehr geehrte/r [Name],")]
    [InlineData(AddressForm.Sie, RecipientCount.Single, "Frau Müller", "Sehr geehrte Frau Müller,")]
    [InlineData(AddressForm.Sie, RecipientCount.Single, "Herr Schmidt", "Sehr geehrter Herr Schmidt,")]
    [InlineData(AddressForm.Sie, RecipientCount.Single, "Anna Weber", "Guten Tag Anna Weber,")]
    [InlineData(AddressForm.Du, RecipientCount.Multiple, null, "Hallo zusammen,")]
    [InlineData(AddressForm.Du, RecipientCount.Single, null, "Hallo,")]
    [InlineData(AddressForm.Du, RecipientCount.Single, "Anna", "Hallo Anna,")]
    public void Apply_BuildsGreeting(AddressForm addressForm, RecipientCount recipientCount, string? recipientName, string expected)
    {
        Assert.Equal(expected, Greeting(addressForm, recipientCount, recipientName));
    }

    [Theory]
    [InlineData(AddressForm.Sie, "Sehr geehrte/r [Name],")]
    [InlineData(AddressForm.Du, "Hallo,")]
    public void Apply_WhitespaceName_TreatedAsNoName(AddressForm addressForm, string expected)
    {
        Assert.Equal(expected, Greeting(addressForm, RecipientCount.Single, "   "));
    }

    [Fact]
    public void Apply_TrimsName()
    {
        Assert.Equal("Hallo Anna,", Greeting(AddressForm.Du, RecipientCount.Single, "  Anna  "));
    }

    [Fact]
    public void Apply_MultipleRecipients_IgnoresName()
    {
        Assert.Equal("Sehr geehrte Damen und Herren,", Greeting(AddressForm.Sie, RecipientCount.Multiple, "Frau Müller"));
    }

    // Sign-off

    [Theory]
    [InlineData(AddressForm.Sie, "Mit freundlichen Grüßen")]
    [InlineData(AddressForm.Du, "Viele Grüße")]
    public void Apply_BuildsSignOff(AddressForm addressForm, string expected)
    {
        var blocks = EmailFrameBuilder.Apply([], addressForm, RecipientCount.Single, null);

        Assert.Equal(expected, blocks[^1].Text);
    }

    // Content

    [Fact]
    public void Apply_ReplacesGreetingAndSignOffFromModel()
    {
        PhraseBlock[] modelBlocks =
        [
            new(PhraseBlockType.Greeting, "Hi,"),
            new(PhraseBlockType.Body, "die Rechnung fehlt noch."),
            new(PhraseBlockType.SignOff, "Tschüss"),
        ];

        var blocks = EmailFrameBuilder.Apply(modelBlocks, AddressForm.Du, RecipientCount.Single, null);

        PhraseBlock[] expected =
        [
            new(PhraseBlockType.Greeting, "Hallo,"),
            new(PhraseBlockType.Body, "die Rechnung fehlt noch."),
            new(PhraseBlockType.SignOff, "Viele Grüße"),
        ];
        Assert.Equal(expected, blocks);
    }

    [Fact]
    public void Apply_KeepsContentBlocksInOrder()
    {
        PhraseBlock[] content =
        [
            new(PhraseBlockType.Introduction, "ich melde mich wegen der Rechnung."),
            new(PhraseBlockType.Body, "Sie fehlt noch."),
            new(PhraseBlockType.Request, "Können Sie sie schicken?"),
            new(PhraseBlockType.Closing, "Vielen Dank."),
        ];

        var blocks = EmailFrameBuilder.Apply(content, AddressForm.Sie, RecipientCount.Multiple, null);

        Assert.Equal(content, blocks.Skip(1).SkipLast(1));
    }
}