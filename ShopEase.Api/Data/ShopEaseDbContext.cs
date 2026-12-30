using Microsoft.EntityFrameworkCore;

namespace ShopEase.Api.Data;

public class ShopEaseDbContext : DbContext
{
    public ShopEaseDbContext(DbContextOptions<ShopEaseDbContext> options)
        : base(options)
    {
    }
}
