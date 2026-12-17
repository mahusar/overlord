using Microsoft.AspNetCore.Mvc.RazorPages;
using Newtonsoft.Json.Linq;

namespace Overlord.Web.Pages;

public class StakersModel : PageModel
{
    public static readonly (string Key, string Label)[] Sorts =
    {
        ("weight", "Weight"), ("productivity", "Productivity"), ("earned", "Earned"), ("produced", "Produced"),
        ("missed", "Missed"), ("price", "Price"), ("id", "Number"),
    };

    public static readonly (string Key, string Label)[] Tabs =
    {
        ("round", "This round"), ("board", "Leaderboard"), ("price", "Price"),
    };

    private readonly Chain chain;

    public StakersModel(Chain chain) => this.chain = chain;

    public Answer Stats;
    public Answer Queue;
    public Answer List;
    public Answer Price;
    public string Tab;
    public string Sort;
    public bool All;

    public async Task OnGetAsync(string tab = null, string sort = null, string show = null)
    {
        Tab = Tabs.Any(t => t.Key == tab) ? tab : "round";
        Sort = Sorts.Any(s => s.Key == sort) ? sort : "weight";
        All = show != "enabled";
        if (Tab == "price") Price = await chain.Ask(HubQueries.SlotPrice, null, 300);
        else if (Tab == "board") List = await chain.Ask(HubQueries.Producers, null, 30);
        else
        {
            Stats = await chain.Ask(HubQueries.ChainStats, null, 5);
            Queue = await chain.Ask(HubQueries.Queue, null, 5);
        }
    }

    public IEnumerable<JToken> Ranked()
    {
        var rows = (List.Ok ? List["stakers"] as JArray : null)?.AsEnumerable() ?? Enumerable.Empty<JToken>();
        if (!All) rows = rows.Where(r => r.Value<bool>("enabled"));
        double P(JToken r) => double.TryParse(r.Value<string>("productivity"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var v) ? v : 0;
        return Sort switch
        {
            "earned" => rows.OrderByDescending(r => r.Value<decimal>("earned")),
            "produced" => rows.OrderByDescending(r => r.Value<long>("produced")),
            "missed" => rows.OrderByDescending(r => r.Value<long>("missed")),
            "weight" => rows.OrderByDescending(r => r.Value<long>("weight")).ThenByDescending(r => r.Value<decimal>("earned")),
            "price" => rows.OrderByDescending(r => r.Value<decimal>("price")),
            "id" => rows.OrderBy(r => r.Value<long>("id")),
            _ => rows.OrderByDescending(P).ThenByDescending(r => r.Value<long>("produced")),
        };
    }
}
