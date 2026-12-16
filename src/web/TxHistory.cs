using System.Globalization;
using Newtonsoft.Json;
using Xst.Rpc;
using Xst.Rpc.Models;

namespace Overlord.Web;

// Counts transactions per hour by walking blocks, so week and month totals don't need the daemon's slow gettxvolume.
public sealed class TxHistory : BackgroundService
{
    public const int KeepDays = 31;
    private const int Hour = 3600;
    private const int Batch = 500;
    private const int Behind = 3600;

    private readonly XstClient client;
    private readonly ILogger<TxHistory> log;
    private readonly string file;
    private readonly object gate = new();
    private readonly SortedDictionary<long, long> hours = new();
    private long top;
    private long bottom;
    private long bottomTime;
    private bool complete;
    private volatile bool waiting;

    public TxHistory(XstClient client, ILogger<TxHistory> log)
    {
        this.client = client;
        this.log = log;
        string dir = Environment.GetEnvironmentVariable("STATE_DIRECTORY");
        if (!string.IsNullOrEmpty(dir)) file = Path.Combine(dir.Split(':')[0], "txhistory.json");
    }

    public sealed class View
    {
        public List<long> Starts = new();
        public List<long> Tx = new();
        public bool Ready;
        public double Progress;
        public bool Waiting;
    }

    public View Get(long period, long bucket)
    {
        long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        long from = now - period;
        var view = new View { Waiting = waiting };
        lock (gate)
        {
            view.Ready = complete || (bottomTime > 0 && bottomTime <= from);
            long span = Math.Max(1, now - bottomTime);
            view.Progress = complete ? 1 : bottomTime == 0 ? 0 : Math.Min(1, (double)span / (KeepDays * 86400L));
            long first = from - from % bucket;
            for (long start = first; start <= now; start += bucket)
            {
                long sum = 0;
                foreach (var h in hours)
                {
                    if (h.Key >= start + bucket) break;
                    if (h.Key >= start) sum += h.Value;
                }
                view.Starts.Add(start);
                view.Tx.Add(sum);
            }
        }
        return view;
    }

    protected override async Task ExecuteAsync(CancellationToken stop)
    {
        Load();
        DateTime saved = DateTime.UtcNow;
        while (!stop.IsCancellationRequested)
        {
            bool busy = false;
            try
            {
                int tip = await client.GetBlockCountAsync().ConfigureAwait(false);
                XstBlock head = await client.GetBlockByNumberAsync(tip).ConfigureAwait(false);
                waiting = head == null || DateTimeOffset.UtcNow.ToUnixTimeSeconds() - head.Time > Behind;
                if (waiting)
                {
                    try { await Task.Delay(30000, stop); } catch (OperationCanceledException) { }
                    continue;
                }
                if (top == 0) { top = tip; bottom = tip + 1; }

                long next = top + 1;
                for (int i = 0; i < Batch && next <= tip; i++, next++) await Count(next, true);
                busy |= next <= tip;

                long cutoff = DateTimeOffset.UtcNow.ToUnixTimeSeconds() - KeepDays * 86400L;
                if (!complete)
                {
                    for (int i = 0; i < Batch && bottom > 1 && !complete; i++)
                    {
                        long time = await Count(bottom - 1, false);
                        if (time < cutoff) complete = true;
                    }
                    busy = true;
                }

                lock (gate)
                {
                    long oldest = cutoff - cutoff % Hour - Hour;
                    foreach (long key in hours.Keys.Where(k => k < oldest).ToList()) hours.Remove(key);
                }

                if ((DateTime.UtcNow - saved).TotalMinutes >= 5 || (!busy && (DateTime.UtcNow - saved).TotalMinutes >= 1))
                {
                    Save();
                    saved = DateTime.UtcNow;
                }
            }
            catch (Exception e) when (!stop.IsCancellationRequested)
            {
                log.LogWarning("tx history: {Message}", e.Message);
                busy = false;
            }

            try { await Task.Delay(busy ? 50 : 10000, stop); } catch (OperationCanceledException) { }
        }
        Save();
    }

    private async Task<long> Count(long height, bool forward)
    {
        XstBlock block = await client.GetBlockByNumberAsync(height).ConfigureAwait(false);
        if (block == null) throw new InvalidOperationException("no block " + height);
        long tx = block.Transactions == null ? 0 : block.Transactions.Count;
        lock (gate)
        {
            long key = block.Time - block.Time % Hour;
            hours[key] = hours.TryGetValue(key, out long had) ? had + tx : tx;
            if (forward) top = height;
            else { bottom = height; bottomTime = block.Time; }
        }
        return block.Time;
    }

    private sealed class State
    {
        public long Top, Bottom, BottomTime;
        public bool Complete;
        public Dictionary<string, long> Hours;
    }

    private void Load()
    {
        if (file == null || !File.Exists(file)) return;
        try
        {
            var s = JsonConvert.DeserializeObject<State>(File.ReadAllText(file));
            if (s?.Hours == null) return;
            lock (gate)
            {
                foreach (var h in s.Hours) hours[long.Parse(h.Key, CultureInfo.InvariantCulture)] = h.Value;
                top = s.Top; bottom = s.Bottom; bottomTime = s.BottomTime; complete = s.Complete;
            }
        }
        catch (Exception e)
        {
            log.LogWarning("tx history: could not read {File}: {Message}", file, e.Message);
        }
    }

    private void Save()
    {
        if (file == null) return;
        try
        {
            string json;
            lock (gate)
            {
                json = JsonConvert.SerializeObject(new State
                {
                    Top = top, Bottom = bottom, BottomTime = bottomTime, Complete = complete,
                    Hours = hours.ToDictionary(h => h.Key.ToString(CultureInfo.InvariantCulture), h => h.Value)
                });
            }
            File.WriteAllText(file + ".tmp", json);
            File.Move(file + ".tmp", file, true);
        }
        catch (Exception e)
        {
            log.LogWarning("tx history: could not write {File}: {Message}", file, e.Message);
        }
    }
}
