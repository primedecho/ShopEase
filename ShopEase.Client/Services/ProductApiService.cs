using System.Net.Http.Json;
using ShopEase.Client.Models;
using ShopEase.Shared.Contracts;

namespace ShopEase.Client.Services;

public class ProductApiService
{
    private readonly HttpClient _httpClient;

    public ProductApiService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<IReadOnlyList<Product>> GetProductsAsync(CancellationToken cancellationToken = default)
    {
        List<ProductDto>? products = await _httpClient.GetFromJsonAsync<List<ProductDto>>("api/products", cancellationToken);
        return (products ?? []).Select(Map).ToList();
    }

    public async Task<Product?> GetProductByIdAsync(int productId, CancellationToken cancellationToken = default)
    {
        HttpResponseMessage response = await _httpClient.GetAsync($"api/products/{productId}", cancellationToken);
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        ProductDto? product = await response.Content.ReadFromJsonAsync<ProductDto>(cancellationToken);
        return product is null ? null : Map(product);
    }

    private static Product Map(ProductDto dto)
    {
        return new Product
        {
            ProductID = dto.ProductID,
            Name = dto.Name,
            Price = dto.Price,
            Category = dto.Category,
            ImageUrl = $"images/{dto.Category.ToLowerInvariant().Replace(' ', '-')}.svg"
        };
    }
}
