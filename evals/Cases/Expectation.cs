namespace PhraseCrafter.Evals.Cases;

public record Expectation(
    int Status,
    string? Greeting = null,
    string? SignOff = null,
    IReadOnlyList<string>? MustContain = null,
    IReadOnlyList<string>? MustNotContainWords = null,
    IReadOnlyList<string>? RephrasedMustContain = null,           // Only checks the rephrased blocks
    IReadOnlyList<string>? RephrasedMustNotContainWords = null);  // e.g. a fact that is already in a fixed block