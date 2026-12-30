namespace ShopEase.Api.Data;

public static class DatabaseConnection
{
    public const string ConnectionStringName = "ShopEase";

    public static string? Resolve(IConfiguration configuration)
    {
        string? configured = configuration.GetConnectionString(ConnectionStringName);
        if (!string.IsNullOrWhiteSpace(configured) && HasPassword(configured))
        {
            return configured;
        }

        return Build(
            configuration["SHOPEASE_DB_HOST"] ?? configuration["Database:Host"],
            configuration["SHOPEASE_DB_PORT"] ?? configuration["Database:Port"],
            configuration["SHOPEASE_DB_NAME"] ?? configuration["Database:Name"],
            configuration["SHOPEASE_DB_USER"] ?? configuration["Database:User"],
            configuration["SHOPEASE_DB_PASSWORD"] ?? configuration["Database:Password"]);
    }

    public static string? ResolveFromEnvironment()
    {
        string? configured = Environment.GetEnvironmentVariable("ConnectionStrings__ShopEase");
        if (!string.IsNullOrWhiteSpace(configured) && HasPassword(configured))
        {
            return configured;
        }

        return Build(
            Environment.GetEnvironmentVariable("SHOPEASE_DB_HOST"),
            Environment.GetEnvironmentVariable("SHOPEASE_DB_PORT"),
            Environment.GetEnvironmentVariable("SHOPEASE_DB_NAME"),
            Environment.GetEnvironmentVariable("SHOPEASE_DB_USER"),
            Environment.GetEnvironmentVariable("SHOPEASE_DB_PASSWORD"));
    }

    private static string? Build(string? host, string? port, string? database, string? user, string? password)
    {
        if (string.IsNullOrWhiteSpace(password) || string.IsNullOrWhiteSpace(user))
        {
            return null;
        }

        host = string.IsNullOrWhiteSpace(host) ? "localhost" : host;
        port = string.IsNullOrWhiteSpace(port) ? "3306" : port;
        database = string.IsNullOrWhiteSpace(database) ? "Shop" : database;

        return $"Server={host};Port={port};Database={database};User={user};Password={password};SslMode=None;AllowPublicKeyRetrieval=True";
    }

    private static bool HasPassword(string connectionString)
    {
        return connectionString.Contains("Password=", StringComparison.OrdinalIgnoreCase)
            || connectionString.Contains("Pwd=", StringComparison.OrdinalIgnoreCase);
    }
}
