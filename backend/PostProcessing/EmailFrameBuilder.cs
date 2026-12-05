using PhraseCrafter.Api.Contracts;

namespace PhraseCrafter.Api.PostProcessing;

public static class EmailFrameBuilder
{
    public const string NamePlaceholder = "[Name]";

    public static IReadOnlyList<PhraseBlock> Apply(
        IEnumerable<PhraseBlock> blocks,
        AddressForm addressForm,
        RecipientCount recipientCount,
        string? recipientName)
    {
        recipientName = string.IsNullOrWhiteSpace(recipientName) ? null : recipientName.Trim();
        var content = blocks.Where(b => b.Type is not (PhraseBlockType.Greeting or PhraseBlockType.SignOff));

        return
        [
            new PhraseBlock(PhraseBlockType.Greeting, BuildGreeting(addressForm, recipientCount, recipientName)),
            .. content,
            new PhraseBlock(PhraseBlockType.SignOff, BuildSignOff(addressForm)),
        ];
    }

    private static string BuildGreeting(AddressForm addressForm, RecipientCount recipientCount, string? recipientName) =>
        (addressForm, recipientCount) switch
        {
            (AddressForm.Sie, RecipientCount.Multiple) => "Sehr geehrte Damen und Herren,",
            (AddressForm.Sie, RecipientCount.Single) => BuildFormalGreeting(recipientName),
            (AddressForm.Du, RecipientCount.Multiple) => "Hallo zusammen,",
            (AddressForm.Du, RecipientCount.Single) => recipientName is null ? "Hallo," : $"Hallo {recipientName},",
            _ => throw new ArgumentOutOfRangeException(nameof(addressForm)),
        };

    private static string BuildFormalGreeting(string? recipientName) => recipientName switch
    {
        null => $"Sehr geehrte/r {NamePlaceholder},",
        _ when recipientName.StartsWith("Frau ") => $"Sehr geehrte {recipientName},",
        _ when recipientName.StartsWith("Herr ") => $"Sehr geehrter {recipientName},",
        _ => $"Guten Tag {recipientName},",
    };

    private static string BuildSignOff(AddressForm addressForm) => addressForm switch
    {
        AddressForm.Sie => "Mit freundlichen Grüßen",
        AddressForm.Du => "Viele Grüße",
        _ => throw new ArgumentOutOfRangeException(nameof(addressForm)),
    };
}