using Microsoft.AspNetCore.Mvc.RazorPages;
using Newtonsoft.Json.Linq;

namespace Overlord.Web.Pages;

public class StatsModel : PageModel
{
    public static readonly (string Key, string Label, int Spacing)[] Ranges =
    {
        ("5m", "5 min", 1),
        ("1h", "1 hour", 12),
        ("1d", "1 day", 288),
        ("30d", "30 days", 8640),
        ("1y", "1 year", 105120),
        ("5y", "5 years", 525600)
    };

    private readonly Chain chain;

    public StatsModel(Chain chain) => this.chain = chain;

    public (string Key, string Label, int Spacing) Range;
    public Answer Stats;
    public Answer Series;
    public Answer LiveTx;
    public Answer Volume;
    public Answer Holders;
    public long VolumePeriod;

    public async Task OnGetAsync(string range = "1d")
    {
        Range = Ranges.FirstOrDefault(r => r.Key == range);
        if (Range.Key == null) Range = Ranges[2];

        Stats = await chain.Ask(HubQueries.ChainStats, null, 5);

        int cache = Range.Spacing == 1 ? 5 : Range.Spacing <= 12 ? 60 : 600;
        Series = await chain.Ask(HubQueries.Series,
            new JObject { ["points"] = HubHandlers.DefaultSeriesPoints, ["spacing"] = Range.Spacing }, cache);

        LiveTx = await chain.Ask(HubQueries.Series,
            new JObject { ["points"] = HubHandlers.DefaultSeriesPoints, ["spacing"] = 1 }, 5);

        VolumePeriod = (long)Range.Spacing * 300;
        if (VolumePeriod <= HubHandlers.MaxVolumePeriod)
        {
            Volume = await chain.Ask(HubQueries.Volume, new JObject { ["period"] = VolumePeriod }, 60);
        }

        Holders = await chain.Ask(HubQueries.Holders, new JObject { ["bucket"] = 90 });
    }
}
