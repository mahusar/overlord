using Microsoft.AspNetCore.Mvc.RazorPages;
using Newtonsoft.Json.Linq;

namespace Overlord.Web.Pages;

public class StakerModel : PageModel
{
    private readonly Chain chain;

    public StakerModel(Chain chain) => this.chain = chain;

    public string Alias;
    public Answer Info;
    public Answer Queue;

    public async Task OnGetAsync(string alias)
    {
        Alias = alias ?? "";
        Info = await chain.Ask(HubQueries.Producer, new JObject { ["alias"] = Alias }, 10);
        Queue = await chain.Ask(HubQueries.Queue, null, 5);
    }
}
