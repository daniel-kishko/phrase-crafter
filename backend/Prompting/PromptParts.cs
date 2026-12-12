using System.Text.Json;
using PhraseCrafter.Api.Contracts;

namespace PhraseCrafter.Api.Prompting;

// Parts shared by all prompts
public static class PromptParts
{
    public static readonly IReadOnlyDictionary<string, string> Tones = new Dictionary<string, string>
    {
        ["sachlich"] = "sachlich, klar und neutral",
        ["freundlich"] = "freundlich, warm und höflich",
        ["foermlich"] = "förmlich und respektvoll",
        ["locker"] = "locker und persönlich",
    };

    public static readonly IReadOnlyDictionary<string, AddressForm> DefaultAddressForms = new Dictionary<string, AddressForm>
    {
        ["sachlich"] = AddressForm.Sie,
        ["freundlich"] = AddressForm.Sie,
        ["foermlich"] = AddressForm.Sie,
        ["locker"] = AddressForm.Du,
    };

    internal const string StyleRules = """
        - Schreibe kurze, natürliche Sätze, wie man sie im Berufsalltag schreibt.
        - Verbinde zusammengehörige Punkte zu einem flüssigen Text, statt sie nur aneinanderzureihen.
        - Verwende durchgehend die angegebene Anredeform.
        - Nomen und die Höflichkeitsform schreibst du immer groß.
        """;

    internal static string DescribeRecipient(AddressForm addressForm, RecipientCount recipientCount) =>
        (addressForm, recipientCount) switch
        {
            (AddressForm.Du, RecipientCount.Single) => "eine Person, geduzt (du, dich, dir)",
            (AddressForm.Sie, RecipientCount.Single) => "eine Person, gesiezt (Sie, Ihnen)",
            (AddressForm.Du, RecipientCount.Multiple) => "mehrere Personen, z. B. ein Team, geduzt (ihr, euch)",
            (AddressForm.Sie, RecipientCount.Multiple) => "mehrere Personen, z. B. eine Firma oder ein Team, gesiezt (Sie, Ihnen)",
            _ => throw new ArgumentOutOfRangeException(nameof(addressForm)),
        };

    // Same spelling as in the JSON schema, e.g. "signOff"
    internal static string TypeName(PhraseBlockType type) => JsonNamingPolicy.CamelCase.ConvertName(type.ToString());

    // Without an explicitly chosen address form, the tone's default is used
    internal static AddressForm ResolveAddressForm(string tone, AddressForm? addressForm) =>
        addressForm ?? DefaultAddressForms[tone];
}