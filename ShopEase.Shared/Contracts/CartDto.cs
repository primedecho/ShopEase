namespace ShopEase.Shared.Contracts;

public class CartDto
{
    public IReadOnlyList<CartItemDto> Items { get; set; } = [];

    public decimal Total { get; set; }
}
