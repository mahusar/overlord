using System.Collections.Concurrent;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Xst.Rpc;

namespace Overlord.Web;

public sealed class Answer
{
    public bool Ok;
    public JToken R;
    public string Error;

    public JToken this[string key] => R?[key];
}

public sealed class Chain
{
    public const int MaxDaemonCalls = 4;

    private readonly HubDispatcher dispatcher = new HubDispatcher();
    private readonly SemaphoreSlim gate = new SemaphoreSlim(MaxDaemonCalls, MaxDaemonCalls);
    private readonly ConcurrentDictionary<string, (Answer Answer, DateTime Until)> cache = new();

    public HubHandlers Handlers { get; }

    public Chain(XstClient client)
    {
        Handlers = new HubHandlers(client, new PeerSet());
        Handlers.RegisterAll(dispatcher);
    }

    public async Task<Answer> Ask(string query, JObject parameters = null, int cacheSeconds = 0)
    {
        string line = new JObject
        {
            ["id"] = "web",
            ["q"] = query,
            ["p"] = parameters ?? new JObject()
        }.ToString(Formatting.None);

        if (cacheSeconds > 0 && cache.TryGetValue(line, out var hit) && hit.Until > DateTime.UtcNow)
        {
            return hit.Answer;
        }

        if (!await gate.WaitAsync(TimeSpan.FromSeconds(20)))
        {
            return new Answer { Error = "the daemon is busy, try again in a moment" };
        }

        string reply;
        try
        {
            reply = await dispatcher.HandleLineAsync(line);
        }
        finally
        {
            gate.Release();
        }

        JObject root = JObject.Parse(reply);
        var answer = root.Value<bool>("ok")
            ? new Answer { Ok = true, R = root["r"] }
            : new Answer { Error = root.Value<string>("e") };

        if (cacheSeconds > 0 && answer.Ok)
        {
            cache[line] = (answer, DateTime.UtcNow.AddSeconds(cacheSeconds));
        }

        return answer;
    }
}
