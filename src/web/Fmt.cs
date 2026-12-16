using System.Globalization;
using System.Net;
using System.Text;

namespace Overlord.Web;

public static class Fmt
{
    private static readonly CultureInfo C = CultureInfo.InvariantCulture;

    public static string N(long value) => value.ToString("N0", C);

    public static string Xst(decimal value, int places = 2) => value.ToString("N" + places, C);

    public static string Exact(decimal value) => value.ToString("#,0.########", C);

    public static string Signed(decimal value) => (value > 0 ? "+" : "") + Exact(value);

    public static string Percent(double value) => value.ToString("0.0", C) + " %";

    public static string Time(long unix) => unix <= 0
        ? "-"
        : DateTimeOffset.FromUnixTimeSeconds(unix).UtcDateTime.ToString("yyyy-MM-dd HH:mm:ss", C) + " UTC";

    public static string Day(long unix) =>
        DateTimeOffset.FromUnixTimeSeconds(unix).UtcDateTime.ToString("yyyy-MM-dd", C);

    public static string Clock(long unix) =>
        DateTimeOffset.FromUnixTimeSeconds(unix).UtcDateTime.ToString("MMM d HH:mm", C);

    public static string Wait(long seconds) =>
        seconds < 0 ? "now" : seconds < 90 ? "in " + seconds + " s" : seconds < 5400 ? "in " + seconds / 60 + " min " + seconds % 60 + " s" : "in " + seconds / 3600 + " h " + seconds % 3600 / 60 + " min";

    public static string Ago(long unix)
    {
        long seconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds() - unix;
        if (seconds < 0) seconds = 0;
        if (seconds < 90) return seconds + " s ago";
        if (seconds < 5400) return seconds / 60 + " min ago";
        if (seconds < 172800) return seconds / 3600 + " h ago";
        return seconds / 86400 + " days ago";
    }

    public static string Short(string hash) =>
        hash == null || hash.Length < 24 ? hash : hash[..10] + "…" + hash[^8..];

    public static bool IsHex64(string value)
    {
        if (value == null || value.Length != 64) return false;
        foreach (char c in value)
        {
            if (!Uri.IsHexDigit(c)) return false;
        }
        return true;
    }

    public static bool IsAddress(string value)
    {
        if (value == null || value.Length < 26 || value.Length > 128) return false;
        foreach (char c in value)
        {
            if (!char.IsAsciiLetterOrDigit(c)) return false;
        }
        return true;
    }
}
