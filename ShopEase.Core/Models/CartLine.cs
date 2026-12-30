namespace ShopEase.Core.Models;

public class CartLine
{
    public Product Product { get; set; } = new();

    public int Quantity { get; set; }

    public decimal LineTotal => Product.Price * Quantity;
}
