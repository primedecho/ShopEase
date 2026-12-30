using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using ShopEase.Client;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

string? configuredApiBaseUrl = builder.Configuration["ApiBaseUrl"];
Uri apiBaseAddress = string.IsNullOrWhiteSpace(configuredApiBaseUrl)
    ? new Uri(builder.HostEnvironment.BaseAddress)
    : new Uri(configuredApiBaseUrl);

builder.Services.AddScoped(_ => new HttpClient { BaseAddress = apiBaseAddress });

await builder.Build().RunAsync();
