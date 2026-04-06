using BlazorPracticeApp;
using BlazorPracticeApp.ApiRequest;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

var apiAddress = builder.Configuration["ApiAddress"] ?? "https://localhost:7260";

builder.Services.AddScoped<ApiRequest>();
builder.Services.AddScoped<ChatApiRequest>();
builder.Services.AddScoped<ChatSignalRService>();
builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(apiAddress) });

await builder.Build().RunAsync();