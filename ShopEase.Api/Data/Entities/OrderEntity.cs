using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace ShopEase.Api.Data.Entities;

[Table("Orders")]
[Index(nameof(UserId))]
public class OrderEntity
{
    [Key]
    public int OrderId { get; set; }

    [Required]
    [MaxLength(255)]
    public string UserId { get; set; } = string.Empty;

    public DateTime CreatedUtc { get; set; }

    [Precision(18, 2)]
    public decimal Total { get; set; }

    public bool IsDemonstration { get; set; } = true;

    public ICollection<OrderItemEntity> Items { get; set; } = [];
}
