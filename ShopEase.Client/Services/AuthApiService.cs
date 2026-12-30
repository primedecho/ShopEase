using System.Net;
using System.Net.Http.Json;
using ShopEase.Shared.Contracts;

namespace ShopEase.Client.Services;

public class AuthApiService
{
    private readonly HttpClient _httpClient;
    private readonly AntiforgeryService _antiforgeryService;

    public AuthApiService(HttpClient httpClient, AntiforgeryService antiforgeryService)
    {
        _httpClient = httpClient;
        _antiforgeryService = antiforgeryService;
    }

    public async Task<UserDto?> GetCurrentUserAsync(CancellationToken cancellationToken = default)
    {
        using HttpResponseMessage response = await _httpClient.GetAsync("api/auth/me", cancellationToken);
        if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<UserDto>(cancellationToken);
    }

    public Task<AuthResult> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default)
    {
        return SendAsync("api/auth/register", request, cancellationToken);
    }

    public Task<AuthResult> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        return SendAsync("api/auth/login", request, cancellationToken);
    }

    public async Task LogoutAsync(CancellationToken cancellationToken = default)
    {
        using HttpRequestMessage request = new(HttpMethod.Post, "api/auth/logout");
        await _antiforgeryService.AttachAsync(request, cancellationToken);
        using HttpResponseMessage response = await _httpClient.SendAsync(request, cancellationToken);
        _antiforgeryService.Invalidate();
        if (!response.IsSuccessStatusCode && response.StatusCode != HttpStatusCode.Unauthorized)
        {
            response.EnsureSuccessStatusCode();
        }
    }

    private async Task<AuthResult> SendAsync<TRequest>(string url, TRequest body, CancellationToken cancellationToken)
    {
        using HttpRequestMessage request = new(HttpMethod.Post, url)
        {
            Content = JsonContent.Create(body)
        };
        await _antiforgeryService.AttachAsync(request, cancellationToken);
        using HttpResponseMessage response = await _httpClient.SendAsync(request, cancellationToken);
        _antiforgeryService.Invalidate();

        if (response.IsSuccessStatusCode)
        {
            UserDto? user = await response.Content.ReadFromJsonAsync<UserDto>(cancellationToken);
            return AuthResult.Success(user);
        }

        ApiErrorDto? error = null;
        try
        {
            error = await response.Content.ReadFromJsonAsync<ApiErrorDto>(cancellationToken);
        }
        catch (Exception)
        {
            // Fall back to a generic message when the API does not return a JSON error body.
        }

        return AuthResult.Failure(error?.Message ?? "The request could not be completed.");
    }
}

public sealed class AuthResult
{
    public bool Succeeded { get; private init; }

    public UserDto? User { get; private init; }

    public string? ErrorMessage { get; private init; }

    public static AuthResult Success(UserDto? user) => new() { Succeeded = true, User = user };

    public static AuthResult Failure(string message) => new() { Succeeded = false, ErrorMessage = message };
}
