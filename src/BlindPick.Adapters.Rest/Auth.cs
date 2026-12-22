using Microsoft.AspNetCore.Authentication.JwtBearer;

namespace BlindPick.Adapters.Rest;

/// <summary>Settings of the identity provider; no secret: the app is a public client with PKCE.</summary>
public sealed class AuthOptions
{
    public string Authority { get; set; } = "";
    public string ClientId { get; set; } = "blindpick";

    /// <summary>The "aud" our access tokens carry.</summary>
    public string Audience { get; set; } = "blindpick-api";
}

internal static class Auth
{
    public static void AddAppAuth(this IServiceCollection services, AuthOptions options, bool development)
    {
        services.AddSingleton(options);
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(jwt =>
            {
                jwt.Authority = options.Authority;
                jwt.Audience = options.Audience;
                jwt.MapInboundClaims = false;
                // a local identity provider while developing runs without https
                jwt.RequireHttpsMetadata = !(development && options.Authority.StartsWith("http://localhost"));
                jwt.TokenValidationParameters.ValidTypes = ["at+jwt"];
            });
        services.AddAuthorization();
    }

    public static void UseAppAuth(this IApplicationBuilder app)
    {
        app.UseAuthentication();
        // a refused token must not count as anonymous: the player would take a second seat
        app.Use(async (ctx, next) =>
        {
            if (ctx.Request.Headers.Authorization.Count > 0 && ctx.User.Identity?.IsAuthenticated != true)
                ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
            else
                await next(ctx);
        });
        app.UseAuthorization();
    }
}
