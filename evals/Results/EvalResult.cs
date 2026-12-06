using PhraseCrafter.Evals.Api;
using PhraseCrafter.Evals.Cases;

namespace PhraseCrafter.Evals.Results;

public record EvalResult(
    EvalCase Case,
    int Run,                    // counts repeated runs of the same case
    int Status,
    TimeSpan Duration,          // Full HTTP round trip as measured by the eval program
    ImproveResponse? Response,  // Null if status is not 200, e.g. 400 for invalid input
    string RawBody,             // Unparsed body, shows the error message in the report if Response is null
    CheckResult Check);