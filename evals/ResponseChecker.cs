using System.Text.RegularExpressions;
using PhraseCrafter.Evals.Api;
using PhraseCrafter.Evals.Cases;
using PhraseCrafter.Evals.Results;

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
        }
        else if (status == 200) // Error cases like 400 have no blocks to check
        {
            if (response is null || response.Blocks.Count < 3)
            {
                errors.Add("Response needs at least greeting, content and sign-off");
            }
            else
            {
                CheckExpectations(expect, response.Blocks, errors);
                CheckGeneralRules(response.Blocks, errors, warnings);
            }
        }

        return new CheckResult(errors, warnings);
    }

    // Rules for a single case, defined in cases.json
    private static void CheckExpectations(Expectation expect, IReadOnlyList<Block> blocks, List<string> errors)
    {
        var greeting = blocks[0];
        var signOff = blocks[^1];
        var fullText = string.Join(" ", blocks.Select(b => b.Text));

        if (expect.Greeting is not null && greeting.Text != expect.Greeting)
        {
            errors.Add($"Greeting: expected \"{expect.Greeting}\", got \"{greeting.Text}\"");
        }

        if (expect.SignOff is not null && signOff.Text != expect.SignOff)
        {
            errors.Add($"Sign-off: expected \"{expect.SignOff}\", got \"{signOff.Text}\"");
        }

        var missing = (expect.MustContain ?? [])
            .Where(text => !fullText.Contains(text, StringComparison.Ordinal))
            .ToList();
        if (missing.Count > 0)
        {
            errors.Add($"Missing: {string.Join(", ", missing)}");
        }

        var forbidden = (expect.MustNotContainWords ?? [])
            .Where(word => ContainsWholeWord(fullText, word))
            .ToList();
        if (forbidden.Count > 0)
        {
            errors.Add($"Forbidden words: {string.Join(", ", forbidden)}");
        }
    }

    // True if the text contains the word or phrase as a whole, e.g. "dank" but not "danke"
    private static bool ContainsWholeWord(string text, string word) =>
        Regex.IsMatch(text, $@"\b{Regex.Escape(word)}\b");

    // Rules every email must follow
    private static void CheckGeneralRules(IReadOnlyList<Block> blocks, List<string> errors, List<string> warnings)
    {
        var greeting = blocks[0];
        var signOff = blocks[^1];
        var content = blocks.Skip(1).SkipLast(1).ToList();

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
    }
}