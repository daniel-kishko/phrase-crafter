using PhraseCrafter.Api.Contracts;
using PhraseCrafter.Api.Prompting;

namespace PhraseCrafter.Api.Tests.Prompting;

public class ImprovePromptTests
{
    [Fact]
    public void BuildSystemPrompt_AllCombinations_DoesNotThrow()
    {
        foreach (var tone in PromptParts.Tones.Keys)
        foreach (var addressForm in Enum.GetValues<AddressForm>())
        foreach (var recipientCount in Enum.GetValues<RecipientCount>())
        {
            Assert.NotEmpty(ImprovePrompt.BuildSystemPrompt(tone, addressForm, recipientCount));
        }
    }

    [Fact]
    public void BuildUserMessage_WrapsDraftInTags()
    {
        Assert.Equal("<entwurf>\nrechnung fehlt\n</entwurf>", ImprovePrompt.BuildUserMessage("rechnung fehlt"));
    }
}
