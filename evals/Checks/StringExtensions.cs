using System.Text.RegularExpressions;

namespace PhraseCrafter.Evals.Checks;

public static class StringExtensions
{
    // True if the text contains the word or phrase as a whole, e.g. "dank" but not "danke"
    public static bool ContainsWholeWord(this string text, string word) =>
        Regex.IsMatch(text, $@"\b{Regex.Escape(word)}\b");
}