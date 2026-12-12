using Microsoft.AspNetCore.Mvc.RazorPages;
using Newtonsoft.Json.Linq;

namespace Overlord.Web.Pages;

public class TxModel : PageModel
{
    private readonly Chain chain;

    public TxModel(Chain chain) => this.chain = chain;

    public Answer Tx;
    public long Height = -1;

    public async Task OnGetAsync(string txid)
    {
        if (!Fmt.IsHex64(txid))
        {
            Tx = new Answer { Error = "a transaction id is 64 hex characters" };
            return;
        }

        Tx = await chain.Ask(HubQueries.GetTransaction, new JObject { ["txid"] = txid });

        if (Tx.Ok && Tx.Value<string>("blockhash") is string hash)
        {
            Answer block = await chain.Ask(HubQueries.GetBlock, new JObject { ["hash"] = hash }, 300);
            if (block.Ok)
            {
                Height = block["height"].Value<long>();
            }
        }
    }
}

internal static class AnswerExtensions
{
    public static T Value<T>(this Answer answer, string key) => answer.R == null ? default : answer.R.Value<T>(key);
}
