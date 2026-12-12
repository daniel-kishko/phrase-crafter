using PhraseCrafter.Api.Contracts;
using PhraseCrafter.Api.Prompting;

namespace PhraseCrafter.Api.Tests.Prompting;

public class RephrasePromptTests
{
    private static readonly PhraseBlock[] Blocks =
    [
        new(PhraseBlockType.Greeting, "Hallo,"),
        new(PhraseBlockType.Body, "die Rechnung fehlt."),
        new(PhraseBlockType.Request, "Schickst du sie mir?"),
        new(PhraseBlockType.SignOff, "Viele Grüße"),
    ];

    [Fact]
    public void BuildSystemPrompt_AllCombinations_DoesNotThrow()
    {
        foreach (var tone in PromptParts.Tones.Keys)
        foreach (var addressForm in Enum.GetValues<AddressForm>())
        foreach (var recipientCount in Enum.GetValues<RecipientCount>())
        {
            Assert.NotEmpty(RephrasePrompt.BuildSystemPrompt(tone, addressForm, recipientCount));
        }
    }

    [Fact]
    public void BuildUserMessage_ListsFactsAsBullets()
    {
        var message = RephrasePrompt.BuildUserMessage(["Rechnung fehlt", "Wartezeit: 2 Wochen"], Blocks, [1]);

        Assert.Contains("<fakten>\n- Rechnung fehlt\n- Wartezeit: 2 Wochen\n</fakten>", message);
    }

    [Fact]
    public void BuildUserMessage_MarksSelectedBlocks()
    {
        var message = RephrasePrompt.BuildUserMessage(["Rechnung fehlt"], Blocks, [1]);

        Assert.Contains("greeting, fest: Hallo,", message);
        Assert.Contains("body, neu formulieren: die Rechnung fehlt.", message);
        Assert.Contains("request, fest: Schickst du sie mir?", message);
        Assert.Contains("signOff, fest: Viele Grüße", message);
    }

    [Fact]
    public void BuildUserMessage_MarksSeveralBlocks()
    {
        var message = RephrasePrompt.BuildUserMessage(["Rechnung fehlt"], Blocks, [1, 2]);

        Assert.Contains("body, neu formulieren: die Rechnung fehlt.", message);
        Assert.Contains("request, neu formulieren: Schickst du sie mir?", message);
    }
}
