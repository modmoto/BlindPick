using Hangfire;
using BlindPick.Adapters.Mongo;
using BlindPick.Application;
using BlindPick.Application.Ports;
using BlindPick.Application.UseCases;

// Separate process: pulls external data into our database with Hangfire. The API only enqueues.
var builder = WebApplication.CreateBuilder(args);

var mongo = builder.Configuration.GetSection("Mongo").Get<MongoOptions>() ?? new MongoOptions();
builder.Services
    .AddApplication()
    .AddSync()
    .AddMongo(mongo)
    .AddMongoSyncQueue(mongo);

builder.Services.AddHangfire((sp, c) => c.UseStorage(sp.GetRequiredService<JobStorage>()));
// one worker: requests to external systems stay sequential
builder.Services.AddHangfireServer(o => o.WorkerCount = 1);

var app = builder.Build();
await app.Services.EnsureMongoIndexesAsync();

// daily at 04:00 UTC
app.Services.GetRequiredService<IRecurringJobManager>()
    .AddOrUpdate<CleanupGames>("cleanup-games", s => s.ExecuteAsync(CancellationToken.None), Cron.Daily(4));

// and once right after a deployment, so an old database is tidied up at once
if (!app.Environment.IsDevelopment())
    app.Services.GetRequiredService<ISyncQueue>().RequestCleanup();

// Dashboard: local requests only (Hangfire default)
app.MapHangfireDashboard("/hangfire");

app.MapGet("/", () => Results.Text("""
    BlindPick Sync
    POST /sync       – sync now
    GET  /hangfire   – jobs
    """));

app.MapPost("/sync", (RequestCleanup request) =>
{
    request.Execute();
    return Results.Accepted();
});

app.Run();
