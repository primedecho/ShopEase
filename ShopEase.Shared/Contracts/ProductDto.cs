namespace ShopEase.Shared.Contracts;

public class ProductDto
{
    public int ProductID { get; set; }

    public string Name { get; set; } = string.Empty;

    public decimal Price { get; set; }

    public string Category { get; set; } = string.Empty;
}
