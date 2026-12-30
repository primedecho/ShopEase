using ShopEase.Core.Models;
using ShopEase.Shared.Contracts;

namespace ShopEase.Api.Mapping;

public static class ContractMapper
{
    public static ProductDto ToDto(Product product)
    {
        return new ProductDto
        {
            ProductID = product.ProductID,
            Name = product.Name,
            Price = product.Price,
            Category = product.Category
        };
    }

    public static CartItemDto ToDto(CartLine line)
    {
        return new CartItemDto
        {
            ProductID = line.Product.ProductID,
            Name = line.Product.Name,
            Price = line.Product.Price,
            Category = line.Product.Category,
            Quantity = line.Quantity,
            LineTotal = line.LineTotal
        };
    }
}
