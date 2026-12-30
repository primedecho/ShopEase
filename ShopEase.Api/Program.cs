using Microsoft.EntityFrameworkCore;
using Microting.EntityFrameworkCore.MySql.Infrastructure;
using ShopEase.Api.Data;

var builder = WebApplication.CreateBuilder(args);

string[] clientOrigins = builder.Configuration
    .GetSection("Cors:ClientOrigins")
    .Get<string[]>() ?? [];

string? connectionString = DatabaseConnection.Resolve(builder.Configuration);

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

if (!string.IsNullOrWhiteSpace(connectionString))
{
    var serverVersion = new MySqlServerVersion(new Version(8, 4, 0));
    builder.Services.AddDbContext<ShopEaseDbContext>(options =>
        options.UseMySql(connectionString, serverVersion));
}

var app = builder.Build();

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
app.MapFallbackToFile("index.html");

app.Run();

public partial class Program;
