using System.Text.RegularExpressions;

namespace ShopEase.Api.Cart;

public static class DevelopmentCartKey
{
    public const string HeaderName = "X-ShopEase-Cart-Key";
    public const string CookieName = "ShopEase.DevelopmentCart";

    private static readonly Regex ValidKey = new("^[A-Za-z0-9_-]{8,64}$", RegexOptions.Compiled);

    public static string Resolve(HttpContext context)
    {
        if (context.Request.Headers.TryGetValue(HeaderName, out var headerValues))
        {
            string? headerKey = headerValues.FirstOrDefault();
            if (IsValid(headerKey))
            {
                return headerKey!;
            }
        }

        if (context.Request.Cookies.TryGetValue(CookieName, out string? cookieKey) && IsValid(cookieKey))
        {
            return cookieKey;
        }

        string generated = Guid.NewGuid().ToString("N");
        context.Response.Cookies.Append(CookieName, generated, new CookieOptions
        {
            HttpOnly = true,
            IsEssential = true,
            SameSite = SameSiteMode.Lax,
            Secure = context.Request.IsHttps
        });
        return generated;
    }

    public static bool IsValid(string? cartKey)
    {
        return !string.IsNullOrWhiteSpace(cartKey) && ValidKey.IsMatch(cartKey);
    }
}
