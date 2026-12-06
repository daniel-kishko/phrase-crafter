using PhraseCrafter.Api.Contracts;
using PhraseCrafter.Api.PostProcessing;

namespace PhraseCrafter.Api.Tests.PostProcessing;

public class PhraseBlockPostProcessorTests
{
    private static PhraseBlock Body(string text) => new(PhraseBlockType.Body, text);

    // Processes several blocks and returns their texts
    private static string[] ProcessTexts(params string[] texts) =>
        PhraseBlockPostProcessor.Process(texts.Select(Body)).Select(b => b.Text).ToArray();

    // Processes a single block and returns its text
    private static string ProcessSingle(string text) =>
        Assert.Single(PhraseBlockPostProcessor.Process([Body(text)])).Text;

    // Rules 1 and 2: trimming and empty blocks

    [Fact]
    public void Process_EmptyInput_ReturnsEmptyList()
    {
        Assert.Empty(PhraseBlockPostProcessor.Process([]));
    }

    [Fact]
    public void Process_TrimsWhitespace()
    {
        Assert.Equal("ich komme später.", ProcessSingle("  ich komme später.  "));
    }

    [Fact]
    public void Process_RemovesEmptyAndWhitespaceBlocks()
    {
        Assert.Equal(["Erster Satz.", "Zweiter Satz."], ProcessTexts("Erster Satz.", "", "   ", "Zweiter Satz."));
    }

    [Fact]
    public void Process_KeepsTypesAndOrder()
    {
        PhraseBlock[] blocks =
        [
            new(PhraseBlockType.Body, "Die Rechnung fehlt."),
            new(PhraseBlockType.Request, "Bitte schicken Sie sie."),
            new(PhraseBlockType.Closing, "Vielen Dank."),
        ];

        Assert.Equal(blocks, PhraseBlockPostProcessor.Process(blocks));
    }

    // Rule 3: sentence starts inside a block

    [Theory]
    [InlineData("bedanken. es war super.", "bedanken. Es war super.")]
    [InlineData("Wirklich! das war super.", "Wirklich! Das war super.")]
    [InlineData("Kommst du? ich warte.", "Kommst du? Ich warte.")]
    [InlineData("eins. zwei. drei.", "eins. Zwei. Drei.")]
    [InlineData("Satz eins. überschrift.", "Satz eins. Überschrift.")]
    [InlineData("Die Zahlen sind von Q3. ich schicke sie morgen.", "Die Zahlen sind von Q3. Ich schicke sie morgen.")]
    public void Process_CapitalizesSentenceStartsInsideBlock(string input, string expected)
    {
        Assert.Equal(expected, ProcessSingle(input));
    }

    [Theory]
    [InlineData("ich brauche z. B. die Folien.")]
    [InlineData("ich komme später, d. h. ich verpasse den Anfang.")]
    [InlineData("passt es am 3. oder 4. März?")]
    [InlineData("passt es am 12. oder 13. März?")]
    [InlineData("ich schicke die Folien bzw. die Zahlen.")]
    [InlineData("es dauert ca. zehn Minuten.")]
    [InlineData("Ca. zehn Leute kommen.")]
    [InlineData("ich schicke ggf. noch etwas nach.")]
    [InlineData("Die Rechnung ist angekommen. Vielen Dank.")]
    [InlineData("ich melde mich morgen")]
    [InlineData("ich brauche z.B. die Folien.")]
    [InlineData("ich komme später, d.h. ich verpasse den Anfang.")]
    [InlineData("naja... ich weiß nicht.")]
    public void Process_KeepsTextWithoutSentenceStartUnchanged(string text)
    {
        Assert.Equal(text, ProcessSingle(text));
    }

    // Rule 4: start of a block

    [Theory]
    [InlineData(".")]
    [InlineData("!")]
    [InlineData("?")]
    public void Process_CapitalizesBlockAfterSentenceEnd(string punctuation)
    {
        Assert.Equal(["Erster Satz" + punctuation, "Zweiter Satz."], ProcessTexts("Erster Satz" + punctuation, "zweiter Satz."));
    }

    [Theory]
    [InlineData("vielen Dank,")]
    [InlineData("ich brauche z. B.")]
    [InlineData("passt es am 12.")]
    public void Process_KeepsBlockLowercaseWhenPreviousDoesNotEndSentence(string previous)
    {
        Assert.Equal([previous, "ich melde mich."], ProcessTexts(previous, "ich melde mich."));
    }

    [Fact]
    public void Process_KeepsBlockAfterCommaLowercase()
    {
        Assert.Equal(["vielen Dank,", "ich melde mich."], ProcessTexts("vielen Dank,", "ich melde mich."));
    }

    [Fact]
    public void Process_UsesLastKeptBlockAsPrevious()
    {
        Assert.Equal(["Erster Satz.", "Zweiter Satz."], ProcessTexts("Erster Satz.", "  ", "zweiter Satz."));
    }

}