using System.Globalization;
using System.Net;
using System.Text;

namespace Overlord.Web;

public static class Chart
{
    private static readonly CultureInfo C = CultureInfo.InvariantCulture;
    private static int next;

    public static string Wave(IReadOnlyList<double> xs, IReadOnlyList<double> ys,
        Func<double, string> yLabel, Func<double, string> xLabel, bool zeroBased, string tone,
        double width = 1100, double height = 150)
    {
        if (xs.Count < 2 || ys.Count != xs.Count)
        {
            return "<p class=\"muted\">not enough data to draw</p>";
        }

        const double left = 6, top = 14, bottom = 22;
        double right = 70;

        double x0 = xs.Min(), x1 = xs.Max();
        double y0 = zeroBased ? Math.Min(0, ys.Min()) : ys.Min(), y1 = ys.Max();
        if (x1 <= x0) x1 = x0 + 1;
        if (y1 - y0 < 1e-12)
        {
            double pad = Math.Abs(y1) * 0.01 + 1e-9;
            y0 -= pad;
            y1 += pad;
        }

        double Px(double x) => left + (x - x0) / (x1 - x0) * (width - left - right);
        double Py(double y) => top + (1 - (y - y0) / (y1 - y0)) * (height - top - bottom);

        var points = new List<(double X, double Y)>();
        for (int i = 0; i < xs.Count; i++)
        {
            points.Add((Px(xs[i]), Py(ys[i])));
        }

        string curve = Smooth(points, top, height - bottom);
        double floor = height - bottom;
        string id = "g" + Interlocked.Increment(ref next);

        var svg = new StringBuilder();
        svg.Append("<svg class=\"wave ").Append(tone).Append("\" viewBox=\"0 0 ").Append(F(width)).Append(' ')
            .Append(F(height)).Append("\" preserveAspectRatio=\"none\" role=\"img\">");
        svg.Append("<defs><linearGradient id=\"").Append(id).Append("\" x1=\"0\" y1=\"0\" x2=\"0\" y2=\"1\">")
            .Append("<stop offset=\"0\" class=\"top\"/><stop offset=\"1\" class=\"bottom\"/></linearGradient></defs>");

        for (int g = 0; g <= 2; g++)
        {
            double y = top + (height - top - bottom) * g / 2.0;
            svg.Append("<line class=\"grid\" x1=\"").Append(F(left)).Append("\" x2=\"").Append(F(width - right))
                .Append("\" y1=\"").Append(F(y)).Append("\" y2=\"").Append(F(y)).Append("\"/>");
        }

        svg.Append("<path class=\"fill\" fill=\"url(#").Append(id).Append(")\" d=\"M").Append(F(points[0].X)).Append(',')
            .Append(F(floor)).Append(" L").Append(F(points[0].X)).Append(',').Append(F(points[0].Y))
            .Append(curve).Append(" L").Append(F(points[^1].X)).Append(',').Append(F(floor)).Append(" Z\"/>");
        svg.Append("<path class=\"stroke\" vector-effect=\"non-scaling-stroke\" d=\"M").Append(F(points[0].X)).Append(',')
            .Append(F(points[0].Y)).Append(curve).Append("\"/>");
        svg.Append("<rect class=\"dot\" width=\"8\" height=\"8\" x=\"").Append(F(points[^1].X - 4)).Append("\" y=\"")
            .Append(F(points[^1].Y - 4)).Append("\"/>");
        svg.Append("</svg>");

        var tips = new StringBuilder("[");
        for (int i = 0; i < points.Count; i++)
        {
            if (i > 0) tips.Append(',');
            tips.Append("{\"x\":").Append((points[i].X / width).ToString("0.####", C))
                .Append(",\"y\":").Append((points[i].Y / height).ToString("0.####", C))
                .Append(",\"v\":").Append(Json(yLabel(ys[i])))
                .Append(",\"t\":").Append(Json(xLabel(xs[i]))).Append('}');
        }
        tips.Append(']');

        var html = new StringBuilder();
        html.Append("<div class=\"plot\" data-tips=\"").Append(Encode(tips.ToString())).Append("\">").Append(svg)
            .Append("<span class=\"ymax\">").Append(Encode(yLabel(y1))).Append("</span>")
            .Append("<span class=\"ymin\">").Append(Encode(yLabel(y0))).Append("</span>")
            .Append("<span class=\"xmin\">").Append(Encode(xLabel(x0))).Append("</span>")
            .Append("<span class=\"xmax\">").Append(Encode(xLabel(x1))).Append("</span>")
            .Append("</div>");
        return html.ToString();
    }

    public static string Spark(IReadOnlyList<double> ys, double width = 300, double height = 40)
    {
        if (ys.Count < 2) return "";
        double lo = ys.Min(), hi = ys.Max();
        if (hi - lo < 1e-12) { lo -= 1; hi += 1; }
        var points = new List<(double X, double Y)>();
        for (int i = 0; i < ys.Count; i++)
        {
            points.Add((i * width / (ys.Count - 1), 3 + (1 - (ys[i] - lo) / (hi - lo)) * (height - 6)));
        }
        return "<svg class=\"spark\" viewBox=\"0 0 " + F(width) + " " + F(height) + "\" preserveAspectRatio=\"none\" aria-hidden=\"true\"><path d=\"M"
            + F(points[0].X) + "," + F(points[0].Y) + Smooth(points, 0, height) + "\"/></svg>";
    }

    public static string Donut(IReadOnlyList<(string Label, double Value)> parts, double size = 220, double thickness = 34, Func<int, string> link = null, int selected = -1)
    {
        double total = parts.Sum(p => Math.Max(p.Value, 0));
        if (total <= 0) return "";
        double c = size / 2, r = c - 2, ri = r - thickness;
        var svg = new StringBuilder("<svg class=\"donut\" viewBox=\"0 0 " + F(size) + " " + F(size) + "\" role=\"img\">");
        double angle = -Math.PI / 2;
        for (int i = 0; i < parts.Count; i++)
        {
            double share = Math.Max(parts[i].Value, 0) / total;
            if (share <= 0) continue;
            double sweep = Math.Min(share, 0.99999) * 2 * Math.PI;
            double a0 = angle, a1 = angle + sweep;
            angle = a1;
            int large = sweep > Math.PI ? 1 : 0;
            string P(double rad, double a) => F(c + rad * Math.Cos(a)) + "," + F(c + rad * Math.Sin(a));
            if (link != null) svg.Append("<a href=\"").Append(System.Net.WebUtility.HtmlEncode(link(i))).Append("\">");
            svg.Append("<path class=\"d").Append(i).Append(i == selected ? " sel" : "").Append("\" d=\"M").Append(P(r, a0))
               .Append(" A").Append(F(r)).Append(',').Append(F(r)).Append(" 0 ").Append(large).Append(" 1 ").Append(P(r, a1))
               .Append(" L").Append(P(ri, a1))
               .Append(" A").Append(F(ri)).Append(',').Append(F(ri)).Append(" 0 ").Append(large).Append(" 0 ").Append(P(ri, a0))
               .Append(" Z\"><title>").Append(System.Net.WebUtility.HtmlEncode(parts[i].Label)).Append(": ")
               .Append((share * 100).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)).Append(" %</title></path>");
            if (link != null) svg.Append("</a>");
        }
        return svg.Append("</svg>").ToString();
    }

    private static string Smooth(List<(double X, double Y)> p, double ceiling, double floor)
    {
        var path = new StringBuilder();
        for (int i = 0; i < p.Count - 1; i++)
        {
            var a = p[Math.Max(i - 1, 0)];
            var b = p[i];
            var c = p[i + 1];
            var d = p[Math.Min(i + 2, p.Count - 1)];

            double c1x = b.X + (c.X - a.X) / 6, c1y = Clamp(b.Y + (c.Y - a.Y) / 6, ceiling, floor);
            double c2x = c.X - (d.X - b.X) / 6, c2y = Clamp(c.Y - (d.Y - b.Y) / 6, ceiling, floor);

            path.Append(" C").Append(F(c1x)).Append(',').Append(F(c1y)).Append(' ')
                .Append(F(c2x)).Append(',').Append(F(c2y)).Append(' ')
                .Append(F(c.X)).Append(',').Append(F(c.Y));
        }
        return path.ToString();
    }

    private static double Clamp(double v, double lo, double hi) => v < lo ? lo : v > hi ? hi : v;

    private static string F(double value) => value.ToString("0.##", C);

    private static string Encode(string text) => WebUtility.HtmlEncode(text ?? "");

    private static string Json(string text) => System.Text.Json.JsonSerializer.Serialize(text ?? "");
}
