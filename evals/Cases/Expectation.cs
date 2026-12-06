namespace PhraseCrafter.Evals.Cases;

public record Expectation(
    int Status,
    string? Greeting = null,
    string? SignOff = null,
    IReadOnlyList<string>? MustContain = null,
    IReadOnlyList<string>? MustNotContainWords = null);