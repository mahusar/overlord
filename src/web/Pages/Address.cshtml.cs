using Microsoft.AspNetCore.Mvc.RazorPages;
using Newtonsoft.Json.Linq;

namespace Overlord.Web.Pages;

public class AddressModel : PageModel
{
    public const int PerPage = 25;

    private readonly Chain chain;

    public AddressModel(Chain chain) => this.chain = chain;

    public string Address;
    public Answer Info;
    public int PageNumber;

    public async Task OnGetAsync(string address, int page = 1)
    {
        Address = address;
        PageNumber = page < 1 ? 1 : page;

        if (!Fmt.IsAddress(address))
        {
            Info = new Answer { Error = "that does not look like an address" };
            return;
        }

        Info = await chain.Ask(HubQueries.GetAddress,
            new JObject { ["address"] = address, ["page"] = PageNumber, ["perpage"] = PerPage }, 10);
    }
}
