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
        services.AddScoped<SubmitDraft>();
        services.AddScoped<GetGame>();
        return services;
    }
}
