using Microsoft.EntityFrameworkCore;
using Microting.EntityFrameworkCore.MySql.Infrastructure;
using ShopEase.Api.Data;
using ShopEase.Api.Repositories;
using ShopEase.Core.Abstractions;
using ShopEase.Core.Services;

var builder = WebApplication.CreateBuilder(args);

string[] clientOrigins = builder.Configuration
    .GetSection("Cors:ClientOrigins")
    .Get<string[]>() ?? [];

string? connectionString = DatabaseConnection.Resolve(builder.Configuration);
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "Database credentials are required. Set ConnectionStrings:ShopEase in user secrets or the SHOPEASE_DB_* environment variables.");
}

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddCors(options =>
{
    options.AddPolicy("ShopEaseClient", policy =>
    {
        if (clientOrigins.Length == 0)
        {
            return;
        }

        policy.WithOrigins(clientOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

var serverVersion = new MySqlServerVersion(new Version(8, 4, 0));
builder.Services.AddDbContext<ShopEaseDbContext>(options =>
    options.UseMySql(connectionString, serverVersion));
builder.Services.AddScoped<ICatalogRepository, CatalogRepository>();
builder.Services.AddScoped<ICartRepository, CartRepository>();
builder.Services.AddScoped<ICatalogService, CatalogService>();
builder.Services.AddScoped<ICartService, CartService>();

var app = builder.Build();

using (IServiceScope scope = app.Services.CreateScope())
{
    ShopEaseDbContext context = scope.ServiceProvider.GetRequiredService<ShopEaseDbContext>();
    await context.Database.MigrateAsync();
    await CatalogSeeder.SeedAsync(context);
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "ShopEase API v1");
        options.RoutePrefix = "swagger";
    });
}

app.UseHttpsRedirection();
app.UseCors("ShopEaseClient");
app.UseAuthorization();
app.MapControllers();
app.MapStaticAssets();
app.MapFallbackToFile(
    "{*path:regex(^(?!api(/|$)|swagger(/|$)|openapi(/|$)|_framework(/|$)).*)}",
    "index.html");

app.Run();

public partial class Program;
