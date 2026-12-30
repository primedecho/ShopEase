using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace ShopEase.Api.Data.Entities;

[Table("Products")]
[Index(nameof(CartKey))]
[Index(nameof(CartKey), nameof(ProductID), IsUnique = true)]
public class CartItemEntity
{
    [Key]
    public int CartItemId { get; set; }

    [Required]
    [MaxLength(64)]
    public string CartKey { get; set; } = string.Empty;

    public int ProductID { get; set; }

    public int Quantity { get; set; }

    [Precision(18, 2)]
    public decimal UnitPrice { get; set; }

    public CatalogProductEntity CatalogProduct { get; set; } = null!;
}
