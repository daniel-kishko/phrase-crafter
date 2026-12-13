using System.Text.Json;
using PhraseCrafter.Evals.Api;
using PhraseCrafter.Evals.Cases;
using PhraseCrafter.Evals.Results;

namespace PhraseCrafter.Evals.Checks;

// Extra rules for rephrase: compares the response with the email that was sent
public static class RephraseChecker
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static CheckResult Check(EvalCase evalCase, int status, EmailResponse? response)
    {
        var errors = new List<string>();
        var warnings = new List<string>();

        // EmailChecker already reports a wrong status, and error responses have no blocks to compare
        if (status != 200 || response is null)
        {
            return new CheckResult(errors, warnings);
        }

        var sentBlocks = evalCase.Request["blocks"].Deserialize<List<Block>>(JsonOptions) ?? [];
        var indices = evalCase.Request["indices"].Deserialize<List<int>>(JsonOptions) ?? [];

        // The other rules compare blocks by position, which only works if the structure is the same
        if (!response.Blocks.Select(b => b.Type).SequenceEqual(sentBlocks.Select(b => b.Type)))
        {
            errors.Add("Block count or types changed");
            return new CheckResult(errors, warnings);
        }

        CheckGeneralRules(sentBlocks, response.Blocks, indices, errors);
        CheckExpectations(evalCase.Expect, response.Blocks, indices, errors);

        return new CheckResult(errors, warnings);
    }

    // Rules for a single case, defined in rephrase-cases.json
    private static void CheckExpectations(Expectation expect, IReadOnlyList<Block> blocks, IReadOnlyList<int> indices, List<string> errors)
    {
        var rephrasedText = string.Join(" ", indices.Select(i => blocks[i].Text));

        var missing = (expect.RephrasedMustContain ?? [])
            .Where(text => !rephrasedText.Contains(text, StringComparison.Ordinal))
            .ToList();
        if (missing.Count > 0)
        {
            errors.Add($"Missing in rephrased blocks: {string.Join(", ", missing)}");
        }

        var forbidden = (expect.RephrasedMustNotContainWords ?? [])
            .Where(rephrasedText.ContainsWholeWord)
            .ToList();
        if (forbidden.Count > 0)
        {
            errors.Add($"Forbidden words in rephrased blocks: {string.Join(", ", forbidden)}");
        }
    }

    // Rules every rephrase must follow
    private static void CheckGeneralRules(
        IReadOnlyList<Block> sentBlocks, IReadOnlyList<Block> blocks, IReadOnlyList<int> indices,
        List<string> errors)
    {
        for (var i = 0; i < blocks.Count; i++)
        {
            var unchanged = blocks[i].Text == sentBlocks[i].Text;

            if (!indices.Contains(i) && !unchanged)
            {
                errors.Add($"Fixed block {i} changed");
            }
            else if (indices.Contains(i) && unchanged)
            {
                errors.Add($"Block {i} was not rephrased");
            }
        }
    }
}