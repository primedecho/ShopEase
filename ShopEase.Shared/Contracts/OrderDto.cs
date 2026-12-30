namespace ShopEase.Shared.Contracts;

public class OrderDto
{
    public int OrderId { get; set; }

    public DateTime CreatedUtc { get; set; }

    public decimal Total { get; set; }

    public bool IsDemonstration { get; set; } = true;

    public IReadOnlyList<OrderItemDto> Items { get; set; } = [];
}
