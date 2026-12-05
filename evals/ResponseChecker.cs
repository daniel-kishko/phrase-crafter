using System.Text.RegularExpressions;
using PhraseCrafter.Evals.Models;

namespace PhraseCrafter.Evals;

public static class ResponseChecker
{
    private const string NamePlaceholder = "[Name]";

    // The formal address is always capitalized, so these words are fine at the start
    private static readonly HashSet<string> FormalWords = ["Sie", "Ihnen", "Ihr", "Ihre", "Ihren", "Ihrem", "Ihrer"];

    public static CheckResult Check(Expectation expect, int status, ImproveResponse? response)
    {
        var errors = new List<string>();
        var warnings = new List<string>();

        if (status != expect.Status)
        {
            errors.Add($"Expected status {expect.Status}, got {status}");
            return new CheckResult(errors, warnings);
        }

        // Error cases like 400 have no blocks to check
        if (status != 200)
        {
            return new CheckResult(errors, warnings);
        }

        if (response is null || response.Blocks.Count < 3)
        {
            errors.Add("Response needs at least greeting, content and sign-off");
            return new CheckResult(errors, warnings);
        }

        var blocks = response.Blocks;
        var greeting = blocks[0];
        var signOff = blocks[^1];
        var content = blocks.Skip(1).SkipLast(1).ToList();
        var fullText = string.Join(" ", blocks.Select(b => b.Text));

        // Expectations from cases.json
        if (expect.Greeting is not null && greeting.Text != expect.Greeting)
        {
            errors.Add($"Greeting: expected \"{expect.Greeting}\", got \"{greeting.Text}\"");
        }

        if (expect.SignOff is not null && signOff.Text != expect.SignOff)
        {
            errors.Add($"Sign-off: expected \"{expect.SignOff}\", got \"{signOff.Text}\"");
        }

        var missing = (expect.MustContain ?? []).Where(text => !fullText.Contains(text, StringComparison.Ordinal)).ToList();
        if (missing.Count > 0)
        {
            errors.Add($"Missing: {string.Join(", ", missing)}");
        }

        var forbidden = (expect.MustNotContainWords ?? [])
            .Where(word => Regex.IsMatch(fullText, $@"\b{Regex.Escape(word)}\b"))
            .ToList();
        if (forbidden.Count > 0)
        {
            errors.Add($"Forbidden words: {string.Join(", ", forbidden)}");
        }

        // General rules for every email
        if (greeting.Type != "greeting" || signOff.Type != "signOff")
        {
            errors.Add("First block must be greeting, last block must be signOff");
        }

        if (blocks.Any(b => string.IsNullOrWhiteSpace(b.Text)))
        {
            errors.Add("Contains an empty block");
        }

        if (greeting.Text.Replace(NamePlaceholder, "").Contains('['))
        {
            errors.Add("Greeting contains a placeholder other than [Name]");
        }

        if (content.Any(b => b.Text.Contains('[')))
        {
            warnings.Add("Content contains a placeholder");
        }

        var firstWord = content[0].Text.Split(' ', 2)[0].TrimEnd(',', '.', '!', '?');
        if (firstWord.Length > 0 && char.IsUpper(firstWord[0]) && !FormalWords.Contains(firstWord))
        {
            warnings.Add($"First word after greeting is capitalized: \"{firstWord}\"");
        }

        if (content.Any(b => Regex.IsMatch(b.Text, "hallo|sehr geehrte|freundlichen grüßen|viele grüße", RegexOptions.IgnoreCase)))
        {
            errors.Add("Content contains a greeting or sign-off");
        }

        if (blocks.Any(b => Regex.IsMatch(b.Text, @"[.!?]\s+\p{Ll}")))
        {
            errors.Add("Lowercase letter after sentence end");
        }

        return new CheckResult(errors, warnings);
    }
}