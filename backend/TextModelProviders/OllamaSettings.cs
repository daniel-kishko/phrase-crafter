using System.ComponentModel.DataAnnotations;

namespace PhraseCrafter.Api.TextModelProviders;

public class OllamaSettings
{
    public const string SectionName = "Ollama";

    [Required, Url]
    public string BaseUrl { get; set; } = string.Empty;

    [Required]
    public string Model { get; set; } = string.Empty;
}