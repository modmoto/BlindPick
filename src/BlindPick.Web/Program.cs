using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using BlindPick.Contracts;
using BlindPick.Web;
using BlindPick.Web.Services;
using BlindPick.Web.Services.Auth;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddScoped(sp => new HttpClient(new BearerWhenSignedIn(sp) { InnerHandler = new HttpClientHandler() })
    {
        BaseAddress = new Uri(builder.HostEnvironment.BaseAddress),
        Timeout = TimeSpan.FromSeconds(8), // a hanging mobile connection counts as offline
    });
builder.Services.AddScoped<Api>();
builder.Services.AddScoped<Preferences>();
builder.Services.AddScoped<Session>();

// the settings come from the server (loaded below); the library reads them on first use
AuthConfigDto? auth = null;
builder.Services.AddOidcAuthentication(options =>
{
    options.ProviderOptions.Authority = auth!.Authority;
    options.ProviderOptions.ClientId = auth.ClientId;
    options.ProviderOptions.ResponseType = "code"; // with PKCE
    options.ProviderOptions.DefaultScopes.Clear();
    foreach (var scope in auth.Scopes) options.ProviderOptions.DefaultScopes.Add(scope);
    options.UserOptions.NameClaim = "given_name"; // "name" holds the e-mail address at our provider
});

var host = builder.Build();
auth = await AuthConfig.LoadAsync(builder.HostEnvironment.BaseAddress, host.Services.GetRequiredService<Preferences>());
await host.RunAsync();
