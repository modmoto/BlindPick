using BlindPick.Contracts;
using BlindPick.Application.Ports;
using BlindPick.Application.UseCases;
using BlindPick.Domain.Common;

namespace BlindPick.Adapters.Rest;

internal static class ErrorHandling
{
    public static IApplicationBuilder UseDomainErrors(this IApplicationBuilder app) =>
        app.Use(async (ctx, next) =>
        {
            try { await next(ctx); }
            catch (GameMissingException) when (!ctx.Response.HasStarted)
            {
                ctx.Response.StatusCode = StatusCodes.Status404NotFound;
            }
            catch (StaleDraftException) when (!ctx.Response.HasStarted)
            {
                ctx.Response.StatusCode = StatusCodes.Status409Conflict;
                await ctx.Response.WriteAsJsonAsync(new ErrorDto("Your pick changed elsewhere. Review your draft."));
            }
            catch (ConcurrentUpdateException) when (!ctx.Response.HasStarted)
            {
                ctx.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            }
            catch (DomainException e) when (!ctx.Response.HasStarted)
            {
                ctx.Response.StatusCode = StatusCodes.Status400BadRequest;
                await ctx.Response.WriteAsJsonAsync(new ErrorDto(e.Message));
            }
        });
}
