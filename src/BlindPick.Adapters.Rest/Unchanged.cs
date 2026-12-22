using System.Security.Cryptography;
using System.Text.Json;

namespace BlindPick.Adapters.Rest;

/// <summary>Answers a repeated question with an empty 304; the browser then hands the app its cached copy.</summary>
internal static class Unchanged
{
    public static IResult OrOk<T>(HttpContext http, T body)
    {
        var tag = $"\"{Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(body)))}\"";
        var headers = http.Response.Headers;
        headers.ETag = tag;
        headers.CacheControl = "private, no-cache";
        headers.Vary = "X-Player-Token, Authorization";
        return http.Request.Headers.IfNoneMatch == tag ? Results.StatusCode(StatusCodes.Status304NotModified) : Results.Ok(body);
    }
}
