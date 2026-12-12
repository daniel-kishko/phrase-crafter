namespace PhraseCrafter.Api.Contracts;

public record RephraseResponse(IReadOnlyList<PhraseBlock> Blocks);