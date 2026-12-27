using Bluent.PuyaStudio;
using Bluent.PuyaStudio.Services;
using Bluent.UI.Extensions;
using Bluent.UI.Utilities.Extensions;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddScoped(_ => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });
builder.Services.AddBluentUI();
builder.Services.AddBluentUtilities();
builder.Services.AddScoped<StudioStateService>();
builder.Services.AddScoped<IUserPreferencesStore, LocalStorageUserPreferencesStore>();
builder.Services.AddScoped<UserPreferencesService>();

var host = builder.Build();

try
{
    var studioState = host.Services.GetRequiredService<StudioStateService>();
    var preferences = host.Services.GetRequiredService<UserPreferencesService>();
    await preferences.EnsureLoadedAsync(studioState.CurrentUserId);
}
catch
{
    // Fall back to default preferences if storage is unavailable during boot.
}

await host.RunAsync();
