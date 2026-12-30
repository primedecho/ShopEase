using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace ShopEase.Api.Data.Entities;

[Table("CatalogProducts")]
[Index(nameof(Category))]
[Index(nameof(Name))]
public class CatalogProductEntity
{
    [Key]
    public int ProductID { get; set; }

    [Required]
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [Precision(18, 2)]
    public decimal Price { get; set; }

    [Required]
    [MaxLength(100)]
    public string Category { get; set; } = string.Empty;

    public ICollection<CartItemEntity> CartItems { get; set; } = [];
}
