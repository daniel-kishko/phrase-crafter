using System.Text.Json.Nodes;

namespace PhraseCrafter.Evals.Models;

public record EvalCase(int Id, string Name, JsonObject Request, Expectation Expect);