using System.Globalization;
using System.Net;
using Overlord;
using Overlord.Web;
using Xst.Rpc;

string bind = Env("OVERLORD_BIND", "127.0.0.1");
int port = int.Parse(Env("OVERLORD_PORT", "8080"), CultureInfo.InvariantCulture);

if (!IPAddress.TryParse(bind, out IPAddress address))
{
    Console.Error.WriteLine("could not read OVERLORD_BIND " + bind);
    return 2;
}

var client = new XstClient(new XstClientOptions
{
    Host = Env("XST_RPC_HOST", "127.0.0.1"),
    Port = int.Parse(Env("XST_RPC_PORT", "46502"), CultureInfo.InvariantCulture),
    Username = Env("XST_RPC_USER", null),
    Password = Env("XST_RPC_PASSWORD", null)
});

var chain = new Chain(client);

string trouble = await chain.Handlers.SelfCheckAsync();
if (trouble != null)
{
    Console.Error.WriteLine("refusing to serve: " + trouble);
    return 1;
}

HubDispatcher.OnInternalError = (query, problem) =>
    Console.Error.WriteLine(DateTime.UtcNow.ToString("HH:mm:ss", CultureInfo.InvariantCulture) +
        "  " + query + " threw " + problem);

var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    Args = args,
    ContentRootPath = AppContext.BaseDirectory
});

builder.Logging.AddFilter("Microsoft", LogLevel.Warning);

builder.WebHost.ConfigureKestrel(kestrel =>
{
    kestrel.Listen(address, port);
    kestrel.AddServerHeader = false;
    kestrel.Limits.MaxRequestBodySize = 4096;
    kestrel.Limits.MaxRequestLineSize = 4096;
    kestrel.Limits.MaxRequestHeadersTotalSize = 16384;
    kestrel.Limits.MaxConcurrentConnections = 512;
    kestrel.Limits.KeepAliveTimeout = TimeSpan.FromSeconds(30);
    kestrel.Limits.RequestHeadersTimeout = TimeSpan.FromSeconds(15);
});

builder.Services.AddSingleton(chain);
builder.Services.AddSingleton<Feeds>();
builder.Services.AddHostedService(services => services.GetRequiredService<Feeds>());
builder.Services.AddRazorPages();

var app = builder.Build();

app.Use(async (context, next) =>
{
    var headers = context.Response.Headers;
    headers["Content-Security-Policy"] =
        "default-src 'none'; style-src 'unsafe-inline'; img-src 'self'; form-action 'self'; base-uri 'none'; frame-ancestors 'none'";
    headers["Referrer-Policy"] = "no-referrer";
    headers["X-Content-Type-Options"] = "nosniff";
    headers["X-Frame-Options"] = "DENY";
    await next();
});

app.UseExceptionHandler("/oops");
app.UseStatusCodePagesWithReExecute("/notfound");
byte[] logo;
using (Stream stream = typeof(Chain).Assembly.GetManifestResourceStream("logo.png"))
using (var copy = new MemoryStream())
{
    stream.CopyTo(copy);
    logo = copy.ToArray();
}
app.MapGet("/logo.png", (HttpContext context) =>
{
    context.Response.Headers.CacheControl = "public, max-age=86400";
    return Results.Bytes(logo, "image/png");
});
app.MapRazorPages();

Console.WriteLine("overlord is serving on http://" + bind + ":" + port);
if (!IPAddress.IsLoopback(address))
{
    Console.WriteLine("WARNING  " + bind + " is not loopback, so the site is reachable without Tor.");
}
Console.WriteLine();
Console.WriteLine("torrc:");
Console.WriteLine("  HiddenServiceDir /var/lib/tor/overlord/");
Console.WriteLine("  HiddenServicePort 80 127.0.0.1:" + port);
Console.WriteLine("  HiddenServicePoWDefensesEnabled 1     only on Tor 0.4.8 or newer");
Console.WriteLine("then the address is in /var/lib/tor/overlord/hostname");
Console.WriteLine();
Console.WriteLine("price and news go out through " + Overlord.Tor.TorHttp.Socks + ", set OVERLORD_SOCKS to change it");

await app.RunAsync();
return 0;

static string Env(string name, string fallback)
{
    string value = Environment.GetEnvironmentVariable(name);
    return string.IsNullOrEmpty(value) ? fallback : value;
}
