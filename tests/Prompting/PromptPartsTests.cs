using PhraseCrafter.Api.Prompting;

namespace PhraseCrafter.Api.Tests.Prompting;

public class PromptPartsTests
{
    [Fact]
    public void EveryToneHasDefaultAddressForm()
    {
        Assert.Equal(PromptParts.Tones.Keys.Order(), PromptParts.DefaultAddressForms.Keys.Order());
    }
}
