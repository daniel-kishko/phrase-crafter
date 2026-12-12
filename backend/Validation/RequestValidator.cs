using PhraseCrafter.Api.Contracts;
using PhraseCrafter.Api.Prompting;

namespace PhraseCrafter.Api.Validation;

// Checks requests before they reach the model. Returns an error message, or null if the request is valid
public static class RequestValidator
{
    public const int MaxTextLength = 5000;

    public static string? Validate(ImproveRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Text))
            return "Text must not be empty.";
        if (request.Text.Length > MaxTextLength)
            return $"Input text is too long (max. {MaxTextLength} characters).";

        return ValidateTone(request.Tone);
    }

    public static string? Validate(RephraseRequest request)
    {
        if (request.Facts is null or [])
            return "Facts must not be empty.";
        if (request.Blocks is null or [])
            return "Blocks must not be empty.";
        // The post-processor removes empty blocks, which would shift the indices
        if (request.Blocks.Any(b => string.IsNullOrWhiteSpace(b.Text)))
            return "Blocks must not have empty text.";
        if (request.Facts.Sum(f => f.Length) + request.Blocks.Sum(b => b.Text.Length) > MaxTextLength)
            return $"Input text is too long (max. {MaxTextLength} characters).";
        if (request.Indices is null or [])
            return "Select at least one block to rephrase.";
        if (request.Indices.Distinct().Count() != request.Indices.Count)
            return "Indices must not repeat.";
        if (request.Indices.Any(i => i < 0 || i >= request.Blocks.Count))
            return "Index out of range.";
        // Greeting and sign-off come from EmailFrameBuilder, not from the model
        if (request.Indices.Any(i => request.Blocks[i].Type is PhraseBlockType.Greeting or PhraseBlockType.SignOff))
            return "Greeting and sign-off cannot be rephrased.";

        return ValidateTone(request.Tone);
    }

    private static string? ValidateTone(string? tone) =>
        tone is not null && PromptParts.Tones.ContainsKey(tone)
            ? null
            : $"Unknown tone. Allowed: {string.Join(", ", PromptParts.Tones.Keys)}";
}