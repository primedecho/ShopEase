using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microting.EntityFrameworkCore.MySql.Infrastructure;

namespace ShopEase.Api.Data;

public class ShopEaseDbContextFactory : IDesignTimeDbContextFactory<ShopEaseDbContext>
{
    public ShopEaseDbContext CreateDbContext(string[] args)
    {
        DotEnv.Load();
        string? connectionString = DatabaseConnection.ResolveFromEnvironment();
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Set ConnectionStrings__ShopEase or the SHOPEASE_DB_* environment variables before running EF Core tools.");
        }

        var options = new DbContextOptionsBuilder<ShopEaseDbContext>()
            .UseMySql(connectionString, new MySqlServerVersion(new Version(8, 4, 0)))
            .Options;

        return new ShopEaseDbContext(options);
    }
}
