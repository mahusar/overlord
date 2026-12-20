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

XstClientOptions RpcOptions(TimeSpan timeout) => new()
{
    Host = Env("XST_RPC_HOST", "127.0.0.1"),
    Port = int.Parse(Env("XST_RPC_PORT", "46502"), CultureInfo.InvariantCulture),
    Username = Env("XST_RPC_USER", null),
    Password = Env("XST_RPC_PASSWORD", null),
    Timeout = timeout
};
var client = new XstClient(RpcOptions(TimeSpan.FromSeconds(30)));
// The background tx counter asks once for a month of XST volume, which takes the daemon about a minute.
var slowClient = new XstClient(RpcOptions(TimeSpan.FromMinutes(3)));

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
builder.Services.AddSingleton(client);
builder.Services.AddSingleton(services => new TxHistory(slowClient, services.GetRequiredService<ILogger<TxHistory>>()));
builder.Services.AddHostedService(services => services.GetRequiredService<TxHistory>());
builder.Services.AddSingleton<Feeds>();
builder.Services.AddHostedService(services => services.GetRequiredService<Feeds>());
builder.Services.AddRazorPages();

var app = builder.Build();

app.Use(async (context, next) =>
{
    var headers = context.Response.Headers;
    headers["Content-Security-Policy"] =
        "default-src 'none'; script-src 'self'; connect-src 'self'; style-src 'unsafe-inline'; img-src 'self'; form-action 'self'; base-uri 'none'; frame-ancestors 'none'";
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
const string liveJs = """
(() => {
  const every = (+document.currentScript.dataset.every || 5) * 1000;
  let busy = false;
  async function pull() {
    if (busy || document.hidden) return;
    busy = true;
    const dot = () => document.querySelector("header .live");
    try {
      const r = await fetch(location.href, { cache: "no-store", credentials: "same-origin" });
      if (!r.ok) throw new Error(r.status);
      const next = new DOMParser().parseFromString(await r.text(), "text/html");
      for (const sel of ["main", "header .live"]) {
        const a = document.querySelector(sel), b = next.querySelector(sel);
        if (a && b && a.innerHTML !== b.innerHTML) a.replaceWith(b);
      }
      document.title = next.title;
    } catch {
      dot()?.classList.add("down");
    } finally {
      busy = false;
    }
  }
  setInterval(pull, every);
  document.addEventListener("visibilitychange", () => { if (!document.hidden) pull(); });

  const make = c => { const d = document.createElement("div"); d.className = c; d.hidden = true; document.body.append(d); return d; };
  const line = make("tipline"), dot = make("tipdot"), tip = make("tip");
  const v = document.createElement("b"), t = document.createElement("span");
  tip.append(v, t);
  const hide = () => { line.hidden = dot.hidden = tip.hidden = true; };
  document.addEventListener("pointermove", e => {
    const plot = e.target.closest && e.target.closest(".plot[data-tips]");
    const svg = plot && plot.querySelector("svg");
    if (!svg) return hide();
    if (plot.dataset.tips !== plot.parsedFrom) { plot.parsed = JSON.parse(plot.dataset.tips); plot.parsedFrom = plot.dataset.tips; }
    const pts = plot.parsed, r = svg.getBoundingClientRect();
    if (!pts.length) return hide();
    const fx = (e.clientX - r.left) / r.width;
    let p = pts[0];
    for (const q of pts) if (Math.abs(q.x - fx) < Math.abs(p.x - fx)) p = q;
    const x = r.left + p.x * r.width, y = r.top + p.y * r.height;
    line.style.left = x + "px"; line.style.top = r.top + "px"; line.style.height = r.height + "px";
    dot.style.left = x + "px"; dot.style.top = y + "px";
    v.textContent = p.v; t.textContent = p.t;
    line.hidden = dot.hidden = tip.hidden = false;
    const w = tip.offsetWidth;
    tip.style.left = (x + 12 + w > innerWidth ? x - 12 - w : x + 12) + "px";
    tip.style.top = Math.max(8, y - tip.offsetHeight - 10) + "px";
  });
  addEventListener("scroll", hide, { passive: true });
  document.addEventListener("pointerleave", hide);
})();
""";
app.MapGet("/live.js", (HttpContext context) =>
{
    context.Response.Headers.CacheControl = "public, max-age=3600";
    return Results.Text(liveJs, "text/javascript");
});
app.MapGet("/theme", (HttpContext context, string back) =>
{
    string now = context.Request.Cookies["theme"] == "light" ? "dark" : "light";
    context.Response.Cookies.Append("theme", now, new CookieOptions
    {
        Path = "/", HttpOnly = true, SameSite = SameSiteMode.Lax, MaxAge = TimeSpan.FromDays(365), IsEssential = true
    });
    bool local = !string.IsNullOrEmpty(back) && back[0] == '/' && (back.Length == 1 || (back[1] != '/' && back[1] != '\\'));
    return Results.Redirect(local ? back : "/");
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
