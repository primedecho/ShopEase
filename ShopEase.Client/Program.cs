using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using ShopEase.Client;
using ShopEase.Client.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

string? configuredApiBaseUrl = builder.Configuration["ApiBaseUrl"];
Uri apiBaseAddress = string.IsNullOrWhiteSpace(configuredApiBaseUrl)
    ? new Uri(builder.HostEnvironment.BaseAddress)
    : new Uri(configuredApiBaseUrl);

builder.Services.AddScoped(_ => new HttpClient { BaseAddress = apiBaseAddress });
builder.Services.AddScoped<CartKeyService>();
builder.Services.AddScoped<ProductApiService>();
builder.Services.AddScoped<CartApiService>();
builder.Services.AddScoped<CartStateService>();

await builder.Build().RunAsync();
