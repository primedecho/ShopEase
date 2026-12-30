namespace ShopEase.Shared.Contracts;

public class OrderItemDto
{
    public int ProductID { get; set; }

    public string Name { get; set; } = string.Empty;

    public int Quantity { get; set; }

    public decimal UnitPrice { get; set; }

    public decimal LineTotal { get; set; }
}
