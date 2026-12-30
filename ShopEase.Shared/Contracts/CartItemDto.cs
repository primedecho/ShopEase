namespace ShopEase.Shared.Contracts;

public class CartItemDto
{
    public int ProductID { get; set; }

    public string Name { get; set; } = string.Empty;

    public decimal Price { get; set; }

    public string Category { get; set; } = string.Empty;

    public int Quantity { get; set; }

    public decimal LineTotal { get; set; }
}
