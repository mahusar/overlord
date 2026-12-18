using Microsoft.AspNetCore.Mvc.RazorPages;
using Newtonsoft.Json.Linq;

namespace Overlord.Web.Pages;

public class IndexModel : PageModel
{
    public static readonly (string Key, string Label, int Period, int Bucket)[] Ranges =
    {
        ("1h", "1h", 3600, 0),
        ("6h", "6h", 21600, 0),
        ("24h", "24h", 86400, 0),
        ("7d", "7d", 604800, 21600),
        ("30d", "30d", 2592000, 43200)
    };

    private readonly Chain chain;

    private readonly TxHistory history;

    public IndexModel(Chain chain, TxHistory history)
    {
        this.chain = chain;
        this.history = history;
    }

    public TxHistory.View Long;

    public (string Key, string Label, int Period, int Bucket) Range;
    public Answer Stats;
    public Answer Queue;
    public Answer Recent;
    public Answer Pace;
    public Answer Volume;
    public bool Xst;

    public async Task OnGetAsync(string range = "24h", string show = null)
    {
        Xst = show == "volume";
        Range = Ranges.FirstOrDefault(r => r.Key == range);
        if (Range.Key == null) Range = Ranges[2];

        Stats = await chain.Ask(HubQueries.ChainStats, null, 5);
        Queue = await chain.Ask(HubQueries.Queue, null, 5);
        Recent = await chain.Ask(HubQueries.Series, new JObject { ["points"] = 60, ["spacing"] = 1 }, 5);
        Pace = await chain.Ask(HubQueries.Series, new JObject { ["points"] = 49, ["spacing"] = 360 }, 120);
        if (Range.Bucket > 0)
        {
            Long = history.Get(Range.Period, Range.Bucket);
        }
        else
        {
            Volume = await chain.Ask(HubQueries.Volume, new JObject { ["period"] = Range.Period }, 60);
        }
    }
}
