using System.Net.Http.Json;
using ShopEase.Shared.Contracts;

namespace ShopEase.Client.Services;

public class AntiforgeryService
{
    public const string HeaderName = "X-XSRF-TOKEN";

    private readonly HttpClient _httpClient;
    private string? _token;

    public AntiforgeryService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task AttachAsync(HttpRequestMessage request, CancellationToken cancellationToken = default)
    {
        if (request.Method == HttpMethod.Get || request.Method == HttpMethod.Head)
        {
            return;
        }

        string token = await GetTokenAsync(cancellationToken);
        request.Headers.Remove(HeaderName);
        request.Headers.Add(HeaderName, token);
    }

    public void Invalidate()
    {
        _token = null;
    }

    private async Task<string> GetTokenAsync(CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(_token))
        {
            return _token;
        }

        AntiforgeryTokenDto? payload = await _httpClient.GetFromJsonAsync<AntiforgeryTokenDto>(
            "api/auth/antiforgery",
            cancellationToken);
        _token = payload?.Token ?? string.Empty;
        return _token;
    }
}
