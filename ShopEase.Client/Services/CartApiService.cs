using System.Net.Http.Json;
using ShopEase.Shared.Contracts;

namespace ShopEase.Client.Services;

public class CartApiService
{
    private readonly HttpClient _httpClient;
    private readonly AntiforgeryService _antiforgeryService;

    public CartApiService(HttpClient httpClient, AntiforgeryService antiforgeryService)
    {
        _httpClient = httpClient;
        _antiforgeryService = antiforgeryService;
    }

    public async Task<CartDto> GetCartAsync(CancellationToken cancellationToken = default)
    {
        using HttpResponseMessage response = await _httpClient.GetAsync("api/cart", cancellationToken);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<CartDto>(cancellationToken) ?? new CartDto();
    }

    public async Task<CartDto> AddProductAsync(int productId, int quantity = 1, CancellationToken cancellationToken = default)
    {
        using HttpRequestMessage request = new(HttpMethod.Post, "api/cart/items")
        {
            Content = JsonContent.Create(new AddCartItemRequest { ProductID = productId, Quantity = quantity })
        };
        await _antiforgeryService.AttachAsync(request, cancellationToken);
        using HttpResponseMessage response = await _httpClient.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<CartDto>(cancellationToken) ?? new CartDto();
    }

    public async Task<CartDto> RemoveProductAsync(int productId, CancellationToken cancellationToken = default)
    {
        using HttpRequestMessage request = new(HttpMethod.Delete, $"api/cart/items/{productId}");
        await _antiforgeryService.AttachAsync(request, cancellationToken);
        using HttpResponseMessage response = await _httpClient.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<CartDto>(cancellationToken) ?? new CartDto();
    }

    public async Task<decimal> GetTotalAsync(CancellationToken cancellationToken = default)
    {
        using HttpResponseMessage response = await _httpClient.GetAsync("api/cart/total", cancellationToken);
        response.EnsureSuccessStatusCode();
        CartTotalDto? total = await response.Content.ReadFromJsonAsync<CartTotalDto>(cancellationToken);
        return total?.Total ?? 0m;
    }
}
