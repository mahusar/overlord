using Overlord.Tor;

namespace Overlord.Web;

public sealed class Feeds : BackgroundService
{
    public static readonly (string Key, string Label, int Days)[] PriceRanges =
    {
        ("1d", "1 day", 0),
        ("3d", "3 days", 3),
        ("1w", "week", 7),
        ("1m", "month", TorFeeds.DefaultHistoryDays),
        ("5mo", "5 months", TorFeeds.MaxHistoryDays)
    };

    public sealed class NewsState
    {
        public List<ActivityNote> Activity = new();
        public string ActivityError;
        public List<ReleaseNote> Releases = new();
        public List<string> Failures = new();
        public DateTime Fetched;
    }

    public MarketQuote Quote { get; private set; }
    public DateTime QuoteFetched { get; private set; }
    public NewsState News { get; private set; }
    public Dictionary<string, PriceHistory> History { get; private set; } = new();

    private readonly ILogger<Feeds> log;

    public Feeds(ILogger<Feeds> log) => this.log = log;

    protected override async Task ExecuteAsync(CancellationToken stopping)
    {
        DateTime nextSlow = DateTime.MinValue;

        while (!stopping.IsCancellationRequested)
        {
            await RefreshQuote();

            if (DateTime.UtcNow >= nextSlow)
            {
                await RefreshHistory();
                await RefreshNews();
                nextSlow = DateTime.UtcNow.AddMinutes(30);
            }

            try
            {
                await Task.Delay(TimeSpan.FromMinutes(5), stopping);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }

    private async Task RefreshQuote()
    {
        MarketQuote quote = await TorFeeds.QuoteAsync();
        if (quote.Error == null || Quote == null || Quote.Error != null)
        {
            Quote = quote;
            QuoteFetched = DateTime.UtcNow;
        }
        if (quote.Error != null) log.LogWarning("price: {Error}", quote.Error);
    }

    private async Task RefreshHistory()
    {
        var fresh = new Dictionary<string, PriceHistory>(History);
        foreach (var range in PriceRanges)
        {
            PriceHistory history = range.Days == 0
                ? await TorFeeds.HourlyHistoryAsync(TorFeeds.MaxHourlyHours)
                : await TorFeeds.PriceHistoryAsync(range.Days);

            if (history.Error == null || !fresh.ContainsKey(range.Key))
            {
                fresh[range.Key] = history;
            }
        }
        History = fresh;
    }

    private async Task RefreshNews()
    {
        var state = new NewsState { Fetched = DateTime.UtcNow };

        try
        {
            state.Activity = await TorFeeds.ActivityAsync(TorFeeds.WatchedOrg, 12);
        }
        catch (Exception ex)
        {
            state.ActivityError = "the feed could not be read";
        }

        foreach (string[] watched in TorFeeds.Watched)
        {
            try
            {
                state.Releases.AddRange(await TorFeeds.ReleasesAsync(watched[0], watched[1], 2));
            }
            catch (Exception ex)
            {
                state.Failures.Add(watched[0] + "/" + watched[1] + ": " + ex.Message);
            }
        }

        state.Releases.Sort((a, b) => b.Published.CompareTo(a.Published));

        if (state.Releases.Count > 0 || News == null)
        {
            News = state;
        }
    }
}
