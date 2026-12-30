using System.ComponentModel.DataAnnotations;

namespace ShopEase.Shared.Contracts;

public class AddCartItemRequest
{
    [Range(1, int.MaxValue)]
    public int ProductID { get; set; }

    [Range(1, 99)]
    public int Quantity { get; set; } = 1;
}
