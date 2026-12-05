namespace PhraseCrafter.Api.Contracts;

public record ImproveRequest(
    string Text,
    string Tone,
    RecipientCount RecipientCount,
    AddressForm? AddressForm = null);