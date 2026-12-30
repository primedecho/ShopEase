using System.Net.Http.Json;
using ShopEase.Shared.Contracts;

namespace ShopEase.Client.Services;

public class CartApiService
{
    private readonly HttpClient _httpClient;
    private readonly CartKeyService _cartKeyService;

    public CartApiService(HttpClient httpClient, CartKeyService cartKeyService)
    {
        _httpClient = httpClient;
        _cartKeyService = cartKeyService;
    }

    public async Task<CartDto> GetCartAsync(CancellationToken cancellationToken = default)
    {
        using HttpRequestMessage request = await CreateRequestAsync(HttpMethod.Get, "api/cart");
        using HttpResponseMessage response = await _httpClient.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<CartDto>(cancellationToken) ?? new CartDto();
    }

    public async Task<CartDto> AddProductAsync(int productId, CancellationToken cancellationToken = default)
    {
        using HttpRequestMessage request = await CreateRequestAsync(HttpMethod.Post, "api/cart/items");
        request.Content = JsonContent.Create(new AddCartItemRequest { ProductID = productId });
        using HttpResponseMessage response = await _httpClient.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<CartDto>(cancellationToken) ?? new CartDto();
    }

    public async Task<CartDto> RemoveProductAsync(int productId, CancellationToken cancellationToken = default)
    {
        using HttpRequestMessage request = await CreateRequestAsync(HttpMethod.Delete, $"api/cart/items/{productId}");
        using HttpResponseMessage response = await _httpClient.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<CartDto>(cancellationToken) ?? new CartDto();
    }

    public async Task<decimal> GetTotalAsync(CancellationToken cancellationToken = default)
    {
        using HttpRequestMessage request = await CreateRequestAsync(HttpMethod.Get, "api/cart/total");
        using HttpResponseMessage response = await _httpClient.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        CartTotalDto? total = await response.Content.ReadFromJsonAsync<CartTotalDto>(cancellationToken);
        return total?.Total ?? 0m;
    }

    private async Task<HttpRequestMessage> CreateRequestAsync(HttpMethod method, string url)
    {
        string cartKey = await _cartKeyService.GetOrCreateAsync();
        HttpRequestMessage request = new(method, url);
        request.Headers.Add("X-ShopEase-Cart-Key", cartKey);
        return request;
    }
}
