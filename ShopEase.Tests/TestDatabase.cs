using Microsoft.EntityFrameworkCore;
using Microting.EntityFrameworkCore.MySql.Infrastructure;
using ShopEase.Api.Data;

namespace ShopEase.Tests;

internal static class TestDatabase
{
    public static string GetConnectionString()
    {
        LoadDotEnv();

        string? configured = Environment.GetEnvironmentVariable("ConnectionStrings__ShopEase");
        if (!string.IsNullOrWhiteSpace(configured) && configured.Contains("Password=", StringComparison.OrdinalIgnoreCase))
        {
            return configured;
        }

        string? password = Environment.GetEnvironmentVariable("SHOPEASE_DB_PASSWORD");
        string user = Environment.GetEnvironmentVariable("SHOPEASE_DB_USER") ?? "shopease";
        string host = Environment.GetEnvironmentVariable("SHOPEASE_DB_HOST") ?? "localhost";
        string port = Environment.GetEnvironmentVariable("SHOPEASE_DB_PORT") ?? "3306";
        string database = Environment.GetEnvironmentVariable("SHOPEASE_TEST_DB_NAME") ?? "Shop";

        if (string.IsNullOrWhiteSpace(password))
        {
            Assert.Fail("Set SHOPEASE_DB_PASSWORD or ConnectionStrings__ShopEase before running database tests.");
        }

        return $"Server={host};Port={port};Database={database};User={user};Password={password};SslMode=None;AllowPublicKeyRetrieval=True";
    }

    public static ShopEaseDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ShopEaseDbContext>()
            .UseMySql(GetConnectionString(), new MySqlServerVersion(new Version(8, 4, 0)))
            .Options;

        return new ShopEaseDbContext(options);
    }

    public static async Task EnsureReadyAsync()
    {
        await using ShopEaseDbContext context = CreateContext();
        await context.Database.MigrateAsync();
        await CatalogSeeder.SeedAsync(context);
    }

    private static void LoadDotEnv()
    {
        string? directory = TestContext.CurrentContext.TestDirectory;
        while (!string.IsNullOrWhiteSpace(directory))
        {
            string candidate = Path.Combine(directory, ".env");
            if (File.Exists(candidate))
            {
                foreach (string line in File.ReadAllLines(candidate))
                {
                    if (string.IsNullOrWhiteSpace(line) || line.TrimStart().StartsWith('#') || !line.Contains('='))
                    {
                        continue;
                    }

                    int separator = line.IndexOf('=');
                    string key = line[..separator].Trim();
                    string value = line[(separator + 1)..].Trim();
                    if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(key)))
                    {
                        Environment.SetEnvironmentVariable(key, value);
                    }
                }

                return;
            }

            directory = Directory.GetParent(directory)?.FullName;
        }
    }
}
