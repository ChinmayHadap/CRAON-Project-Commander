using CRAON.ProjectCommander.Core.Contracts;

namespace CRAON.ProjectCommander.Core.Interfaces;

public interface INatClient
{
    Task<NatEnvelope<T>> GenerateAsync<T>(string text, CancellationToken ct = default);
    Task<bool> IsAvailableAsync(CancellationToken ct = default);
}
