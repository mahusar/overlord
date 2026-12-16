using Microsoft.AspNetCore.Mvc.RazorPages;
using Newtonsoft.Json.Linq;

namespace Overlord.Web.Pages;

public class HealthModel : PageModel
{
    private readonly Chain chain;

    public HealthModel(Chain chain) => this.chain = chain;

    public Answer Health;
    public Answer Pace;
    public Answer Producers;

    public async Task OnGetAsync()
    {
        Health = await chain.Ask(HubQueries.Health, null, 30);
        Pace = await chain.Ask(HubQueries.Series, new JObject { ["points"] = 97, ["spacing"] = 180 }, 120);
        Producers = await chain.Ask(HubQueries.Producers, null, 30);
    }

    /// <summary>gethourlymissed comes back as an array of numbers, or an object holding one; take the first.</summary>
    public static List<double> Hourly(JToken t)
    {
        if (t is JArray a)
            return a.Select(v => v.Type == JTokenType.Object ? (double?)v.Values().FirstOrDefault(x => x.Type is JTokenType.Integer or JTokenType.Float)?.Value<double>() : v.Type is JTokenType.Integer or JTokenType.Float ? v.Value<double>() : null)
                    .Where(v => v != null).Select(v => v.Value).ToList();
        if (t is JObject o)
            foreach (var p in o.Properties())
                if (p.Value is JArray inner) return Hourly(inner);
        return new List<double>();
    }
}
