using PhraseCrafter.Api.Contracts;

namespace PhraseCrafter.Api.PostProcessing;

public static class PhraseBlockPostProcessor
{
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

            var previousText = result.Count > 0 ? result[^1].Text : null;
            result.Add(block with { Text = CapitalizeAfterSentenceEnd(text, previousText) });
        }

        return result;
    }

    private static string CapitalizeAfterSentenceEnd(string text, string? previousText)
    {
        if (previousText is null || previousText[^1] is not ('.' or '!' or '?'))
        {
            return text;
        }

        return char.ToUpper(text[0]) + text[1..];
    }
}