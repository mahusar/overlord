using Microsoft.AspNetCore.Mvc.RazorPages;
using Newtonsoft.Json.Linq;

namespace Overlord.Web.Pages;

public class BlockModel : PageModel
{
    private readonly Chain chain;

    public BlockModel(Chain chain) => this.chain = chain;

    public Answer Block;

    public async Task OnGetAsync(string id)
    {
        JObject p;
        if (long.TryParse(id, out long height) && height >= 0)
        {
            p = new JObject { ["height"] = height };
        }
        else if (Fmt.IsHex64(id))
        {
            p = new JObject { ["hash"] = id };
        }
        else
        {
            Block = new Answer { Error = "a block is a height or a 64 character hash" };
            return;
        }

        Block = await chain.Ask(HubQueries.GetBlock, p);
    }
}
