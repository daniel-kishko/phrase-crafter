namespace PhraseCrafter.Evals.Results;

public record CheckResult(IReadOnlyList<string> Errors, IReadOnlyList<string> Warnings)
{
    public bool Passed => Errors.Count == 0;

    public CheckResult Combine(CheckResult other) =>
        new([.. Errors, .. other.Errors], [.. Warnings, .. other.Warnings]);
}