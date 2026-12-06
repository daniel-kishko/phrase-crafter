using System.Text;
using PhraseCrafter.Evals.Results;

namespace PhraseCrafter.Evals;

public static class ReportWriter
{
    public static string Write(IReadOnlyList<EvalResult> results, string label, DateTime createdAt)
    {
        var report = new StringBuilder();

        WriteOverview(report, results, label, createdAt);
        WriteSummaryPerCase(report, results);
        WriteAllRuns(report, results);
        WriteResponses(report, results);

        return report.ToString();
    }

    private static void WriteOverview(StringBuilder report, IReadOnlyList<EvalResult> results, string label, DateTime createdAt)
    {
        var passed = results.Count(r => r.Check.Passed);
        var withWarnings = results.Count(r => r.Check.Passed && r.Check.Warnings.Count > 0);
        var answered = results.Where(r => r.Status == 200).ToList();

        report.AppendLine($"# Eval report: {label}");
        report.AppendLine();
        report.AppendLine($"- Date: {createdAt:yyyy-MM-dd HH:mm}");
        report.AppendLine($"- Passed: {passed}/{results.Count}, of which with warnings: {withWarnings}");
        if (answered.Count > 0)
        {
            report.AppendLine($"- Average response time: {answered.Average(r => r.Duration.TotalSeconds):0.0} s");
        }
    }

    private static void WriteSummaryPerCase(StringBuilder report, IReadOnlyList<EvalResult> results)
    {
        report.AppendLine();
        report.AppendLine("## Summary per case");
        report.AppendLine();
        report.AppendLine("| # | Case | Passed | Warnings | Avg. time |");
        report.AppendLine("| --- | --- | --- | --- | --- |");

        foreach (var group in results.GroupBy(r => r.Case.Id))
        {
            var first = group.First();
            var casePassed = group.Count(r => r.Check.Passed);
            var caseWarnings = group.Count(r => r.Check.Warnings.Count > 0);
            var avgTime = group.Average(r => r.Duration.TotalSeconds);
            report.AppendLine($"| {first.Case.Id} | {first.Case.Name} | {casePassed}/{group.Count()} | {caseWarnings} | {avgTime:0.0} s |");
        }
    }

    private static void WriteAllRuns(StringBuilder report, IReadOnlyList<EvalResult> results)
    {
        report.AppendLine();
        report.AppendLine("## All runs");
        report.AppendLine();
        report.AppendLine("| # | Case | Run | Result | Time |");
        report.AppendLine("| --- | --- | --- | --- | --- |");

        foreach (var r in results)
        {
            report.AppendLine($"| {r.Case.Id} | {r.Case.Name} | {r.Run} | {FormatCheck(r.Check)} | {r.Duration.TotalSeconds:0.0} s |");
        }
    }

    private static void WriteResponses(StringBuilder report, IReadOnlyList<EvalResult> results)
    {
        report.AppendLine();
        report.AppendLine("## Responses");

        foreach (var r in results)
        {
            report.AppendLine();
            report.AppendLine($"### {r.Case.Id}. {r.Case.Name} (run {r.Run})");
            report.AppendLine();
            report.AppendLine($"Draft: {r.Case.Request["text"]}");
            report.AppendLine();
            report.AppendLine("```");
            report.AppendLine(FormatEmail(r));
            report.AppendLine("```");
        }
    }

    private static string FormatCheck(CheckResult check) => check switch
    {
        { Passed: false } => "❌ " + string.Join("; ", check.Errors),
        { Warnings.Count: > 0 } => "⚠️ " + string.Join("; ", check.Warnings),
        _ => "✅",
    };

    private static string FormatEmail(EvalResult result)
    {
        // Show the raw body for errors and for answers without blocks, so the report never crashes
        if (result.Response is null || result.Response.Blocks.Count == 0)
        {
            return $"Status {result.Status}: {result.RawBody.Split('\n')[0]}";
        }

        var blocks = result.Response.Blocks;
        var lines = new List<string> { blocks[0].Text, "" };
        lines.AddRange(blocks.Skip(1).SkipLast(1).Select(b => b.Text));
        lines.AddRange(["", blocks[^1].Text]);

        return string.Join(Environment.NewLine, lines);
    }
}