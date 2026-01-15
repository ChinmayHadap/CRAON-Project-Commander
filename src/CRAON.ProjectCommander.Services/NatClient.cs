using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using CRAON.ProjectCommander.Core.Interfaces;
using CRAON.ProjectCommander.Core.Contracts;

namespace CRAON.ProjectCommander.Services;

public class NatClient : INatClient
{
    private readonly HttpClient _http;
    private readonly JsonSerializerOptions _json;

    public NatClient(HttpClient http)
    {
        _http = http;
        _json = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true
        };
    }

    public async Task<NatEnvelope<T>> GenerateAsync<T>(string text, CancellationToken ct = default)
    {
        try
        {
            var payload = new { text };
            using var resp = await _http.PostAsJsonAsync("/generate", payload, _json, ct);
            resp.EnsureSuccessStatusCode();

            var envelope = await resp.Content.ReadFromJsonAsync<NatEnvelope<T>>(_json, ct);
            return envelope ?? new NatEnvelope<T>();
        }
        catch (HttpRequestException)
        {
            // NAT is not available
            return new NatEnvelope<T>();
        }
        catch (TaskCanceledException)
        {
            // Timeout
            return new NatEnvelope<T>();
        }
    }

    public async Task<bool> IsAvailableAsync(CancellationToken ct = default)
    {
        try
        {
            var env = await GenerateAsync<object>("ping", ct);
            return env.Value != null;
        }
        catch
        {
            return false;
        }
    }
}
