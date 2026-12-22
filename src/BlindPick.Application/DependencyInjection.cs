using Microsoft.Extensions.DependencyInjection;
using BlindPick.Application.Ports;
using BlindPick.Application.UseCases;

namespace BlindPick.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddSingleton<IClock, SystemClock>();
        services.AddScoped<CreateGame>();
        services.AddScoped<JoinGame>();
        services.AddScoped<SaveLists>();
        services.AddScoped<GetGame>();
        services.AddScoped<GetMyPicks>();
        services.AddScoped<ClaimSeats>();
        return services;
    }

    /// <summary>Only for the sync process.</summary>
    public static IServiceCollection AddSync(this IServiceCollection services)
    {
        services.AddScoped<CleanupGames>();
        services.AddScoped<RequestCleanup>();
        return services;
    }
}
