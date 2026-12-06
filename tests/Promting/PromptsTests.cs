using PhraseCrafter.Api.Contracts;
using PhraseCrafter.Api.Prompting;

namespace PhraseCrafter.Api.Tests.Prompting;

public class PromptsTests
{
    [Fact]
    public void EveryToneHasDefaultAddressForm()
    {
        Assert.Equal(Prompts.Tones.Keys.Order(), Prompts.DefaultAddressForms.Keys.Order());
    }

    [Fact]
    public void BuildSystemPrompt_AllCombinations_DoesNotThrow()
    {
        foreach (var tone in Prompts.Tones.Keys)
            foreach (var addressForm in Enum.GetValues<AddressForm>())
                foreach (var recipientCount in Enum.GetValues<RecipientCount>())
                {
                    Assert.NotEmpty(Prompts.BuildSystemPrompt(tone, addressForm, recipientCount));
                }
    }
}