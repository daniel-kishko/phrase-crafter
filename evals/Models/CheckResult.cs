namespace PhraseCrafter.Evals.Models;

public record CheckResult(IReadOnlyList<string> Errors, IReadOnlyList<string> Warnings)
{
    public bool Passed => Errors.Count == 0;
}