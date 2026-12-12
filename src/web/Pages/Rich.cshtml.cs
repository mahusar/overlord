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

    public async Task OnGetAsync(int n = 100)
    {
        Shown = Sizes.Contains(n) ? n : 100;
        List = await chain.Ask(HubQueries.GetRichList,
            new JObject { ["start"] = 1, ["count"] = HubHandlers.MaxRichListCount }, 120);
    }
}
