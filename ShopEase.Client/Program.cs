using Microsoft.AspNetCore.Components.Authorization;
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
builder.Services.AddAuthorizationCore();
builder.Services.AddScoped<AntiforgeryService>();
builder.Services.AddScoped<AuthApiService>();
builder.Services.AddScoped<CookieAuthenticationStateProvider>();
builder.Services.AddScoped<AuthenticationStateProvider>(provider =>
    provider.GetRequiredService<CookieAuthenticationStateProvider>());
builder.Services.AddScoped<ICartCache, LocalStorageCartCache>();
builder.Services.AddScoped<ProductApiService>();
builder.Services.AddScoped<CartApiService>();
builder.Services.AddScoped<CheckoutApiService>();
builder.Services.AddScoped<CartStateService>();

await builder.Build().RunAsync();
