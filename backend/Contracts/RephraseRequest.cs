namespace PhraseCrafter.Api.Contracts;

public record RephraseRequest(
    IReadOnlyList<string> Facts,
    string Tone,
    RecipientCount RecipientCount,
    IReadOnlyList<PhraseBlock> Blocks,
    IReadOnlyList<int> Indices,
    AddressForm? AddressForm = null);