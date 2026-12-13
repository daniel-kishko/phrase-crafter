using System.Text;
using System.Text.Json;
using PhraseCrafter.Evals.Api;
using PhraseCrafter.Evals.Results;

namespace PhraseCrafter.Evals;

public static class ReportWriter
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static string Write(IReadOnlyList<EvalResult> results, string label, DateTime createdAt)
    {
        var report = new StringBuilder();
        var suites = results.GroupBy(r => r.Suite).ToList();

        WriteOverview(report, suites, label, createdAt);
        WriteSummaryPerCase(report, suites);
        WriteAllRuns(report, suites);
        WriteResponses(report, suites);

        return report.ToString();
    }

    private static void WriteOverview(StringBuilder report, List<IGrouping<string, EvalResult>> suites, string label, DateTime createdAt)
    {
        report.AppendLine($"# Eval report: {label}");
        report.AppendLine();
        report.AppendLine($"- Date: {createdAt:yyyy-MM-dd HH:mm}");

        // Each suite gets its own totals, so improve results stay comparable with older reports
        foreach (var suite in suites)
        {
            var passed = suite.Count(r => r.Check.Passed);
            var withWarnings = suite.Count(r => r.Check.Passed && r.Check.Warnings.Count > 0);
            var answered = suite.Where(r => r.Status == 200).ToList();

            report.AppendLine($"- Passed ({suite.Key}): {passed}/{suite.Count()}, of which with warnings: {withWarnings}");
            if (answered.Count > 0)
            {
                report.AppendLine($"- Average response time ({suite.Key}): {answered.Average(r => r.Duration.TotalSeconds):0.0} s");
            }
        }
    }

    private static void WriteSummaryPerCase(StringBuilder report, List<IGrouping<string, EvalResult>> suites)
    {
        report.AppendLine();
        report.AppendLine("## Summary per case");

        foreach (var suite in suites)
        {
            report.AppendLine();
            report.AppendLine(SuiteHeading(suite.Key));
            report.AppendLine();
            report.AppendLine("| # | Case | Passed | Warnings | Avg. time |");
            report.AppendLine("| --- | --- | --- | --- | --- |");

            foreach (var group in suite.GroupBy(r => r.Case.Id))
            {
                var first = group.First();
                var casePassed = group.Count(r => r.Check.Passed);
                var caseWarnings = group.Count(r => r.Check.Warnings.Count > 0);
                var avgTime = group.Average(r => r.Duration.TotalSeconds);
                report.AppendLine($"| {first.Case.Id} | {first.Case.Name} | {casePassed}/{group.Count()} | {caseWarnings} | {avgTime:0.0} s |");
            }
        }
    }

    private static void WriteAllRuns(StringBuilder report, List<IGrouping<string, EvalResult>> suites)
    {
        report.AppendLine();
        report.AppendLine("## All runs");

        foreach (var suite in suites)
        {
            report.AppendLine();
            report.AppendLine(SuiteHeading(suite.Key));
            report.AppendLine();
            report.AppendLine("| # | Case | Run | Result | Time |");
            report.AppendLine("| --- | --- | --- | --- | --- |");

            foreach (var r in suite)
            {
                report.AppendLine($"| {r.Case.Id} | {r.Case.Name} | {r.Run} | {FormatCheck(r.Check)} | {r.Duration.TotalSeconds:0.0} s |");
            }
        }
    }

    private static void WriteResponses(StringBuilder report, List<IGrouping<string, EvalResult>> suites)
    {
        report.AppendLine();
        report.AppendLine("## Responses");

        foreach (var suite in suites)
        {
            report.AppendLine();
            report.AppendLine(SuiteHeading(suite.Key));

            foreach (var r in suite)
            {
                report.AppendLine();
                report.AppendLine($"#### {r.Case.Id}. {r.Case.Name} (run {r.Run})");
                report.AppendLine();
                WriteInput(report, r);
                report.AppendLine("```");
                report.AppendLine(FormatResponse(r));
                report.AppendLine("```");
            }
        }
    }

    private static void WriteInput(StringBuilder report, EvalResult result)
    {
        if (result.Suite == "improve")
        {
            report.AppendLine($"Draft: {result.Case.Request["text"]}");
            report.AppendLine();
            return;
        }

        var sentBlocks = result.Case.Request["blocks"].Deserialize<List<Block>>(JsonOptions) ?? [];

        report.AppendLine("Before:");
        report.AppendLine();
        report.AppendLine("```");
        report.AppendLine(FormatEmail(sentBlocks, RephrasedIndices(result)));
        report.AppendLine("```");
        report.AppendLine();
        report.AppendLine("After:");
        report.AppendLine();
    }

    private static List<int> RephrasedIndices(EvalResult result) =>
        result.Suite == "rephrase"
            ? result.Case.Request["indices"].Deserialize<List<int>>(JsonOptions) ?? []
            : [];

    private static string FormatCheck(CheckResult check) => check switch
    {
        { Passed: false } => "❌ " + string.Join("; ", check.Errors),
        { Warnings.Count: > 0 } => "⚠️ " + string.Join("; ", check.Warnings),
        _ => "✅",
    };

    private static string FormatResponse(EvalResult result)
    {
        // Show the raw body for errors and for answers without blocks, so the report never crashes
        if (result.Response is null || result.Response.Blocks.Count == 0)
        {
            return $"Status {result.Status}: {result.RawBody.Split('\n')[0]}";
        }

        return FormatEmail(result.Response.Blocks, RephrasedIndices(result));
    }

    // Marks rephrased blocks, so before and after can be compared line by line
    private static string FormatEmail(IReadOnlyList<Block> blocks, IReadOnlyList<int> marked)
    {
        if (blocks.Count == 0)
        {
            return "(no blocks)";
        }

        var lines = new List<string>();
        for (var i = 0; i < blocks.Count; i++)
        {
            lines.Add(marked.Contains(i) ? $"-> {blocks[i].Text}" : blocks[i].Text);

            // Empty line after the greeting and before the sign-off, like in a real email
            if (i == 0 || i == blocks.Count - 2)
            {
                lines.Add("");
            }
        }

        return string.Join(Environment.NewLine, lines);
    }

    private static string SuiteHeading(string suite) => suite switch
    {
        "improve" => "### Improve cases",
        "rephrase" => "### Rephrase cases",
        _ => $"### {suite}",
    };
}