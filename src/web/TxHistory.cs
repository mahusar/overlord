using System.Globalization;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Xst.Rpc;
using Xst.Rpc.Models;

namespace Overlord.Web;

// Counts transactions and XST moved per hour by walking blocks, so week and month totals don't need the daemon's slow gettxvolume.
public sealed class TxHistory : BackgroundService
{
    public const int KeepDays = 31;
    private const int Hour = 3600;
    private const int Batch = 500;
    private const int Behind = 3600;
    private const int Version = 2;

    private readonly XstClient client;
    private readonly ILogger<TxHistory> log;
    private readonly string file;
    private readonly object gate = new();
    private readonly SortedDictionary<long, long> hours = new();
    private readonly SortedDictionary<long, decimal> volume = new();
    private bool seedVolume;
    private long seedTop;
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
        public List<decimal> Xst = new();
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
                decimal moved = 0;
                foreach (var h in volume)
                {
                    if (h.Key >= start + bucket) break;
                    if (h.Key >= start) moved += h.Value;
                }
                view.Starts.Add(start);
                view.Tx.Add(sum);
                view.Xst.Add(moved);
            }
        }
        return view;
    }

    protected override async Task ExecuteAsync(CancellationToken stop)
    {
        Load();
        DateTime saved = DateTime.UtcNow, started = DateTime.UtcNow;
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
                // Wait a few minutes first: the daemon answers nothing else for the ~40 s this takes,
                // and the deploy check wants the page right after a restart.
                if (seedVolume && DateTime.UtcNow - started > TimeSpan.FromMinutes(3)) await SeedVolume(head.Time, stop);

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
                    foreach (long key in volume.Keys.Where(k => k < oldest).ToList()) volume.Remove(key);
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
        decimal moved = 0;
        if (tx > 0)
        {
            XstBlock full = await client.GetBlockByNumberAsync(height, true).ConfigureAwait(false);
            foreach (JToken t in full?.Transactions ?? new JArray())
                foreach (JToken o in t["vout"] as JArray ?? new JArray())
                    moved += o.Value<decimal?>("value") ?? 0;
        }
        lock (gate)
        {
            long key = block.Time - block.Time % Hour;
            hours[key] = hours.TryGetValue(key, out long had) ? had + tx : tx;
            if (moved > 0) volume[key] = volume.TryGetValue(key, out decimal was) ? was + moved : moved;
            if (forward) top = height;
            else { bottom = height; bottomTime = block.Time; }
        }
        return block.Time;
    }

    // State files from before XST volume was counted: fill the past month once from the daemon's getxstvolume
    // (its hourly windows don't start on the hour, so each lands in the nearest hour); new blocks are counted exactly.
    private async Task SeedVolume(long tipTime, CancellationToken stop)
    {
        long period = KeepDays * 86400L;
        long upTo = (await client.GetBlockByNumberAsync(seedTop).ConfigureAwait(false))?.Time ?? tipTime;
        JToken answer = await client.GetXstVolumeAsync(period, Hour, Hour, stop).ConfigureAwait(false);
        var starts = answer?["window_start"] as JArray;
        var moved = answer?["xst_volume"] as JArray;
        lock (gate)
        {
            if (starts != null && moved != null)
                for (int i = 0; i < Math.Min(starts.Count, moved.Count); i++)
                {
                    long start = starts[i].Value<long>();
                    decimal amount = moved[i].Value<decimal>();
                    if (amount <= 0 || start + Hour > upTo) continue; // newer blocks get counted exactly
                    long key = (start + Hour / 2) / Hour * Hour;
                    volume[key] = volume.TryGetValue(key, out decimal had) ? had + amount : amount;
                }
            seedVolume = false;
        }
        Save();
        log.LogInformation("tx history: XST volume filled from the daemon up to {Time}", tipTime);
    }

    private sealed class State
    {
        public int Version;
        public long Top, Bottom, BottomTime;
        public bool Complete;
        public Dictionary<string, long> Hours;
        public Dictionary<string, decimal> Volume;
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
                if (s.Volume != null)
                    foreach (var h in s.Volume) volume[long.Parse(h.Key, CultureInfo.InvariantCulture)] = h.Value;
                seedVolume = s.Version < Version && s.Hours.Count > 0;
                seedTop = s.Top;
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
                    Version = seedVolume ? 1 : Version,
                    Top = top, Bottom = bottom, BottomTime = bottomTime, Complete = complete,
                    Hours = hours.ToDictionary(h => h.Key.ToString(CultureInfo.InvariantCulture), h => h.Value),
                    Volume = volume.ToDictionary(h => h.Key.ToString(CultureInfo.InvariantCulture), h => h.Value)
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
