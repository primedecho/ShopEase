namespace ShopEase.Api.Security;

public static class InputNormalizer
{
    public static string NormalizeEmail(string? email)
    {
        return (email ?? string.Empty).Trim().ToLowerInvariant();
    }
}
