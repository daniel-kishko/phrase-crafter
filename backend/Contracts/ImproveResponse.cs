namespace PhraseCrafter.Api.Contracts;

public record ImproveResponse(IReadOnlyList<PhraseBlock> Blocks, IReadOnlyList<string> Facts);