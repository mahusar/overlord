using System.Net;

namespace Overlord.Tor;

public class TorResponse
{
    public int Status;
    public string Body;
    public string Error;

    public bool Ok => Error == null && Status >= 200 && Status < 300;
}

public static class TorHttp
{
    public const int MaxBodyBytes = 1048576;
    public const string UserAgent = "Overlord/0.1 (+https://github.com/mahusar/overlord)";

    public static string Socks =
        Environment.GetEnvironmentVariable("OVERLORD_SOCKS") is { Length: > 0 } socks
            ? socks
            : "socks5://127.0.0.1:9050";

    private static readonly HttpClient client = new HttpClient(new SocketsHttpHandler
    {
        Proxy = new WebProxy(Socks),
        UseProxy = true,
        AllowAutoRedirect = true,
        MaxAutomaticRedirections = 3,
        AutomaticDecompression = DecompressionMethods.All
    })
    {
        MaxResponseContentBufferSize = MaxBodyBytes,
        Timeout = Timeout.InfiniteTimeSpan
    };

    public static async Task<TorResponse> GetAsync(string url, string accept, int timeoutMs)
    {
        var response = new TorResponse();
        using var cancel = new CancellationTokenSource(timeoutMs);

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.TryAddWithoutValidation("User-Agent", UserAgent);
            request.Headers.TryAddWithoutValidation("Accept", accept);

            using HttpResponseMessage reply = await client.SendAsync(request, cancel.Token).ConfigureAwait(false);
            response.Status = (int)reply.StatusCode;
            response.Body = await reply.Content.ReadAsStringAsync(cancel.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            response.Error = "no answer through Tor within " + timeoutMs / 1000 + " s";
        }
        catch (Exception ex)
        {
            response.Error = "could not reach it through Tor: " + ex.Message;
        }

        return response;
    }
}
