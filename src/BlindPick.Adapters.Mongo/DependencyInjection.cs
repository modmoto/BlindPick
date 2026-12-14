using Microsoft.Extensions.DependencyInjection;
using BlindPick.Application.Ports;

namespace BlindPick.Adapters.Mongo;

public static class DependencyInjection
{
    public static IServiceCollection AddMongo(this IServiceCollection services, MongoOptions options)
    {
        services.AddSingleton(options);
        services.AddSingleton<MongoContext>();
        services.AddScoped<IGameRepository, GameRepository>();
        return services;
    }

    public static Task EnsureMongoIndexesAsync(this IServiceProvider services) =>
        services.GetRequiredService<MongoContext>().EnsureIndexesAsync();
}
