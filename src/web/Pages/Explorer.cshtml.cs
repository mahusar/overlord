using Microsoft.AspNetCore.Mvc.RazorPages;
using Newtonsoft.Json.Linq;

namespace Overlord.Web.Pages;

public class ExplorerModel : PageModel
{
    private readonly Chain chain;

    public ExplorerModel(Chain chain) => this.chain = chain;

    public Answer Stats;
    public Answer Recent;

    public async Task OnGetAsync()
    {
        Stats = await chain.Ask(HubQueries.ChainStats, null, 5);
        Recent = await chain.Ask(HubQueries.Series, new JObject { ["points"] = 12, ["spacing"] = 1 }, 5);
    }
}
