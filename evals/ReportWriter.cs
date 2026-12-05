using System.Text;
using PhraseCrafter.Evals.Models;

namespace PhraseCrafter.Evals;

public static class ReportWriter
{
    public static string Write(IReadOnlyList<EvalResult> results, string label)
    {
        var report = new StringBuilder();
        var passed = results.Count(r => r.Check.Passed);
        var withWarnings = results.Count(r => r.Check.Passed && r.Check.Warnings.Count > 0);
        var answered = results.Where(r => r.Status == 200).ToList();

        report.AppendLine($"# Eval report: {label}");
        report.AppendLine();
        report.AppendLine($"- Date: {DateTime.Now:yyyy-MM-dd HH:mm}");
        report.AppendLine($"- Passed: {passed}/{results.Count}, of which with warnings: {withWarnings}");
        if (answered.Count > 0)
        {
            report.AppendLine($"- Average response time: {answered.Average(r => r.Duration.TotalSeconds):0.0} s");
        }

        report.AppendLine();
        report.AppendLine("| # | Case | Run | Result | Time |");
        report.AppendLine("| --- | --- | --- | --- | --- |");
        foreach (var result in results)
        {
            report.AppendLine($"| {result.Case.Id} | {result.Case.Name} | {result.Run} | {FormatCheck(result.Check)} | {result.Duration.TotalSeconds:0.0} s |");
        }

        report.AppendLine();
        report.AppendLine("## Responses");
        foreach (var result in results)
        {
            report.AppendLine();
            report.AppendLine($"### {result.Case.Id}. {result.Case.Name} (run {result.Run})");
            report.AppendLine();
            report.AppendLine($"Draft: {result.Case.Request["text"]}");
            report.AppendLine();
            report.AppendLine("```");
            report.AppendLine(FormatEmail(result));
            report.AppendLine("```");
        }

        return report.ToString();
    }

    private static string FormatCheck(CheckResult check) => check switch
    {
        { Passed: false } => "❌ " + string.Join("; ", check.Errors),
        { Warnings.Count: > 0 } => "⚠️ " + string.Join("; ", check.Warnings),
        _ => "✅",
    };

    private static string FormatEmail(EvalResult result)
    {
        if (result.Response is null)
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