using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Newtonsoft.Json.Linq;

namespace Overlord.Web.Pages;

public class SearchModel : PageModel
{
    private readonly Chain chain;

    public SearchModel(Chain chain) => this.chain = chain;

    public string Query;

    public async Task<IActionResult> OnGetAsync(string q)
    {
        Query = (q ?? "").Trim();

        if (Query.Length == 0)
        {
            return Redirect("/");
        }

        if (long.TryParse(Query.Replace(",", ""), out long height) && height >= 0)
        {
            return Redirect("/block/" + height);
        }

        if (Fmt.IsHex64(Query))
        {
            Answer block = await chain.Ask(HubQueries.GetBlock, new JObject { ["hash"] = Query });
            return Redirect((block.Ok ? "/block/" : "/tx/") + Query.ToLowerInvariant());
        }

        if (Fmt.IsAddress(Query))
        {
            return Redirect("/address/" + Query);
        }

        return Page();
    }
}
