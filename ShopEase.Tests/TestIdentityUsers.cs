using Microsoft.AspNetCore.Identity;
using ShopEase.Api.Data;

namespace ShopEase.Tests;

internal static class TestIdentityUsers
{
    public static async Task<string> CreateAsync(ShopEaseDbContext context, string? email = null)
    {
        email ??= AuthTestClient.NewEmail("persist");
        var user = new IdentityUser
        {
            Id = Guid.NewGuid().ToString(),
            UserName = email,
            NormalizedUserName = email.ToUpperInvariant(),
            Email = email,
            NormalizedEmail = email.ToUpperInvariant(),
            EmailConfirmed = true,
            SecurityStamp = Guid.NewGuid().ToString(),
            ConcurrencyStamp = Guid.NewGuid().ToString(),
            LockoutEnabled = true
        };

        context.Users.Add(user);
        await context.SaveChangesAsync();
        return user.Id;
    }

    public static async Task DeleteAsync(ShopEaseDbContext context, string userId)
    {
        IdentityUser? user = await context.Users.FindAsync(userId);
        if (user is not null)
        {
            context.Users.Remove(user);
            await context.SaveChangesAsync();
        }
    }
}
