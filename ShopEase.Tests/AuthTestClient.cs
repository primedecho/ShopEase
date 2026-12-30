using System.Net.Http.Json;
using ShopEase.Shared.Contracts;

namespace ShopEase.Tests;

internal static class AuthTestClient
{
    public const string Password = "ShopEase1!";
    public const string AntiforgeryHeaderName = "X-XSRF-TOKEN";

    public static string NewEmail(string prefix = "user")
    {
        return $"{prefix}.{Guid.NewGuid():N}@example.com";
    }

    public static async Task<string> GetAntiforgeryTokenAsync(HttpClient client)
    {
        AntiforgeryTokenDto? payload = await client.GetFromJsonAsync<AntiforgeryTokenDto>("/api/auth/antiforgery");
        Assert.That(payload, Is.Not.Null);
        Assert.That(payload!.Token, Is.Not.Empty);
        return payload.Token;
    }

    public static async Task AttachAntiforgeryAsync(HttpClient client, HttpRequestMessage request)
    {
        request.Headers.Remove(AntiforgeryHeaderName);
        request.Headers.Add(AntiforgeryHeaderName, await GetAntiforgeryTokenAsync(client));
    }

    public static async Task<HttpResponseMessage> PostJsonAsync(HttpClient client, string url, object body, bool includeAntiforgery = true)
    {
        using HttpRequestMessage request = new(HttpMethod.Post, url)
        {
            Content = JsonContent.Create(body)
        };
        if (includeAntiforgery)
        {
            await AttachAntiforgeryAsync(client, request);
        }

        return await client.SendAsync(request);
    }

    public static async Task<HttpResponseMessage> DeleteAsync(HttpClient client, string url, bool includeAntiforgery = true)
    {
        using HttpRequestMessage request = new(HttpMethod.Delete, url);
        if (includeAntiforgery)
        {
            await AttachAntiforgeryAsync(client, request);
        }

        return await client.SendAsync(request);
    }

    public static async Task<UserDto> RegisterAsync(HttpClient client, string? email = null, string? password = null)
    {
        email ??= NewEmail();
        password ??= Password;
        HttpResponseMessage response = await PostJsonAsync(client, "/api/auth/register", new RegisterRequest
        {
            Email = email,
            Password = password,
            ConfirmPassword = password
        });
        Assert.That(response.IsSuccessStatusCode, Is.True, await response.Content.ReadAsStringAsync());
        UserDto? user = await response.Content.ReadFromJsonAsync<UserDto>();
        Assert.That(user, Is.Not.Null);
        return user!;
    }

    public static async Task LoginAsync(HttpClient client, string email, string password = Password)
    {
        HttpResponseMessage response = await PostJsonAsync(client, "/api/auth/login", new LoginRequest
        {
            Email = email,
            Password = password
        });
        Assert.That(response.IsSuccessStatusCode, Is.True, await response.Content.ReadAsStringAsync());
    }

    public static async Task LogoutAsync(HttpClient client)
    {
        HttpResponseMessage response = await PostJsonAsync(client, "/api/auth/logout", new { });
        Assert.That((int)response.StatusCode, Is.AnyOf(204, 200));
    }
}
