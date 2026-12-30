using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using ShopEase.Shared.Contracts;

namespace ShopEase.Client.Services;

public class CookieAuthenticationStateProvider : AuthenticationStateProvider
{
    private readonly AuthApiService _authApiService;

    public CookieAuthenticationStateProvider(AuthApiService authApiService)
    {
        _authApiService = authApiService;
    }

    public override async Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        UserDto? user = await _authApiService.GetCurrentUserAsync();
        return new AuthenticationState(CreatePrincipal(user));
    }

    public void NotifyUserChanged()
    {
        NotifyAuthenticationStateChanged(LoadCurrentStateAsync());
    }

    private async Task<AuthenticationState> LoadCurrentStateAsync()
    {
        UserDto? user = await _authApiService.GetCurrentUserAsync();
        return new AuthenticationState(CreatePrincipal(user));
    }

    private static ClaimsPrincipal CreatePrincipal(UserDto? user)
    {
        if (user is null || string.IsNullOrWhiteSpace(user.Email))
        {
            return new ClaimsPrincipal(new ClaimsIdentity());
        }

        var identity = new ClaimsIdentity(
            [new Claim(ClaimTypes.Name, user.Email), new Claim(ClaimTypes.Email, user.Email)],
            authenticationType: "Cookies");
        return new ClaimsPrincipal(identity);
    }
}
