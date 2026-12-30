using System.Net.Http.Json;
using ShopEase.Shared.Contracts;

namespace ShopEase.Client.Services;

public class CheckoutApiService
{
    private readonly HttpClient _httpClient;
    private readonly AntiforgeryService _antiforgeryService;

    public CheckoutApiService(HttpClient httpClient, AntiforgeryService antiforgeryService)
    {
        _httpClient = httpClient;
        _antiforgeryService = antiforgeryService;
    }

    public async Task<OrderDto> CheckoutAsync(CancellationToken cancellationToken = default)
    {
        using HttpRequestMessage request = new(HttpMethod.Post, "api/checkout");
        await _antiforgeryService.AttachAsync(request, cancellationToken);
        using HttpResponseMessage response = await _httpClient.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            ApiErrorDto? error = await response.Content.ReadFromJsonAsync<ApiErrorDto>(cancellationToken);
            throw new InvalidOperationException(error?.Message ?? "Checkout could not be completed.");
        }

        return await response.Content.ReadFromJsonAsync<OrderDto>(cancellationToken)
            ?? throw new InvalidOperationException("Checkout did not return an order.");
    }

    public async Task<OrderDto?> GetOrderAsync(int orderId, CancellationToken cancellationToken = default)
    {
        using HttpResponseMessage response = await _httpClient.GetAsync($"api/orders/{orderId}", cancellationToken);
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<OrderDto>(cancellationToken);
    }
}
