using PhraseCrafter.Api.Contracts;

namespace PhraseCrafter.Api.PostProcessing;

public static class PhraseBlockPostProcessor
{
    // A period after these words does not end a sentence, e.g. "bzw. die Rechnung"
    private static readonly HashSet<string> Abbreviations = new(StringComparer.OrdinalIgnoreCase)
    {
        "bspw", "bzw", "ca", "Dr", "evtl", "ggf", "inkl", "Nr", "sog", "usw", "vgl",
    };

    public static IReadOnlyList<PhraseBlock> Process(IEnumerable<PhraseBlock> blocks)
    {
        var result = new List<PhraseBlock>();

        foreach (var block in blocks)
        {
            var text = block.Text.Trim();
            if (text.Length == 0)
            {
                continue; // Models sometimes return empty blocks
            }

            text = CapitalizeWithinBlock(text);

            if (result.Count > 0 && EndsSentence(LastWord(result[^1].Text)))
            {
                text = Capitalize(text);
            }

            result.Add(block with { Text = text });
        }

        return result;
    }

    private static string CapitalizeWithinBlock(string text)
    {
        var words = text.Split(' ');
        for (var i = 1; i < words.Length; i++)
        {
            if (EndsSentence(words[i - 1]))
            {
                words[i] = Capitalize(words[i]);
            }
        }

        return string.Join(' ', words);
    }

    private static string LastWord(string text) => text[(text.LastIndexOf(' ') + 1)..];

    private static string Capitalize(string word) =>
        word.Length == 0 ? word : char.ToUpper(word[0]) + word[1..];

    private static bool EndsSentence(string word)
    {
        if (word.Length == 0 || word[^1] is not ('.' or '!' or '?'))
        {
            return false;
        }

        if (word[^1] is '!' or '?')
        {
            return true;
        }

        var wordBeforePeriod = word[..^1];
        return wordBeforePeriod.Length > 1                  // "z. B.", "d. h."
            && !wordBeforePeriod.Contains('.')              // "z.B.", "d.h.", "naja..."
            && !wordBeforePeriod.All(char.IsAsciiDigit)     // Ordinal number, e.g. "12."
            && !Abbreviations.Contains(wordBeforePeriod);   // "bzw.", "ca."
    }
}