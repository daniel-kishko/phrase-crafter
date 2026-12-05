namespace PhraseCrafter.Evals.Models;

public record ImproveResponse(IReadOnlyList<Block> Blocks);

public record Block(string Type, string Text);