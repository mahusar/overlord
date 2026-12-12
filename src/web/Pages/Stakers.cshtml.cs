using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Overlord.Web.Pages;

public class StakersModel : PageModel
{
    private readonly Chain chain;

    public StakersModel(Chain chain) => this.chain = chain;

    public Answer Stats;

    public async Task OnGetAsync()
    {
        Stats = await chain.Ask(HubQueries.ChainStats, null, 5);
    }
}
