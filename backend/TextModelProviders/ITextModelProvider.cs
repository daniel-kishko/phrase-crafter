using PhraseCrafter.Api.Contracts;

namespace PhraseCrafter.Api.TextModelProviders;

public interface ITextModelProvider
{
    Task<ImproveResponse> ImproveAsync(ImproveRequest request, CancellationToken ct = default);
    Task<RephraseResponse> RephraseAsync(RephraseRequest request, CancellationToken ct = default);
}