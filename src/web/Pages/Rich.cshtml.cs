using Microsoft.AspNetCore.Mvc.RazorPages;
using Newtonsoft.Json.Linq;

namespace Overlord.Web.Pages;

public class RichModel : PageModel
{
    public static readonly int[] Sizes = { 25, 100, 250, 1000 };
    public static readonly int[] Buckets = { 10, 20, 50, 100, 250, 500, 1000 };

    private readonly Chain chain;

    public RichModel(Chain chain) => this.chain = chain;

    public Answer List;
    public int Shown;
    public int Band = -1;
    public Answer Rest;
    public static readonly (int From, int To, string Label)[] Bands =
    {
        (0, 10, "Top 10"), (10, 50, "11 – 50"), (50, 250, "51 – 250"), (250, 1000, "251 – 1,000"), (1000, 2000, "Everyone else"),
    };

    public async Task OnGetAsync(int n = 100, int band = -1)
    {
        Shown = Sizes.Contains(n) ? n : 100;
        if (band >= 0 && band < Bands.Length) Band = band;
        if (Band == Bands.Length - 1)
            Rest = await chain.Ask(HubQueries.GetRichList, new JObject { ["start"] = 1001, ["count"] = HubHandlers.MaxRichListCount }, 120);
        List = await chain.Ask(HubQueries.GetRichList,
            new JObject { ["start"] = 1, ["count"] = HubHandlers.MaxRichListCount }, 120);
    }
}
