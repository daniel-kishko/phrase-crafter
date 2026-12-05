namespace PhraseCrafter.Evals.Models;

public record EvalResult(
    EvalCase Case,
    int Run,
    int Status,
    TimeSpan Duration,
    ImproveResponse? Response,
    string RawBody,
    CheckResult Check);