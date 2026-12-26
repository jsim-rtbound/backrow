using System.Globalization;

namespace Backrow.Core;

/// <summary>What is on the screen: a heading, some lines, and small print at the bottom.</summary>
public sealed record Slide(string Heading, string Body, string Small, double HeadingPoints, double BodyPoints, double SmallPoints, bool Mono = false, bool Lifted = false)
{
    public const double Top = .10, Left = .06, Gap = 1.32;

    public static readonly (string Name, Slide Slide)[] Samples =
    [
        ("The usual slide", new("Why the launch slipped two weeks", "The supplier changed the hinge without telling us\nTesting started before the new part arrived\nSupport heard about it from a customer\nWe now check parts on the day they land\nNext launch date is fixed by the slowest part", "Source: project log, weeks 31 to 36. Dates are working days.", 36, 22, 11)),
        ("Code", new("Where the bug was", "for (var i = 0; i <= rows.Count; i++)\n{\n    total += rows[i].Price;\n    if (rows[i].IsLast) break;\n}\nreturn total;", "The loop runs one time too many.", 32, 18, 14, true)),
        ("A price list", new("Soup and bread", "Tomato and red pepper        4.50\nLeek and potato              4.80\nLentil, lemon, cumin         4.80\nSoup of the day              5.20\nExtra bread                  1.00", "Contains celery, milk, gluten. Ask us about nuts.", 48, 26, 12, true)),
    ];

    /// <summary>Every line with its place on the slide, top to bottom. Y is the middle of the letters.</summary>
    public IReadOnlyList<Line> Lines()
    {
        var list = new List<Line>();
        var y = Top;
        foreach (var t in Split(Heading)) y = Put(list, t, HeadingPoints, y, true, false);
        y += .035;
        foreach (var t in Split(Body)) y = Put(list, t, BodyPoints, y, false, Mono);
        var small = Split(Small).ToArray();
        // At the foot of the slide, or straight after the rest, where fewer heads reach.
        var from = Lifted ? y + .02 : Math.Max(y + .02, .95 - small.Length * SmallPoints * Gap / Reading.SlidePoints);
        foreach (var t in small) from = Put(list, t, SmallPoints, from, false, false);
        return list;
    }

    /// <summary>How far down the slide the words reach; more than one means they fall off the bottom.</summary>
    public double Reach() => Lines() is { Count: > 0 } l ? l[^1].Y + l[^1].Points * .5 / Reading.SlidePoints : 0;

    private static double Put(List<Line> list, string text, double points, double y, bool bold, bool mono)
    {
        var tall = points * Gap / Reading.SlidePoints;
        if (text.Trim().Length > 0) list.Add(new(text, points, Left, y + tall / 2, bold, mono));
        return y + tall;
    }

    private static IEnumerable<string> Split(string s) => s.Length == 0 ? [] : s.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');

    /// <summary>The same words, none of them smaller than this.</summary>
    public Slide AtLeast(double points)
    {
        var p = Math.Ceiling(points);
        return this with { HeadingPoints = Math.Max(HeadingPoints, p), BodyPoints = Math.Max(BodyPoints, p), SmallPoints = Math.Max(SmallPoints, p) };
    }

    /// <summary>How many lines of this size a slide holds, heading included.</summary>
    public int Holds(double points) => (int)Math.Floor((.95 - Top - .035) / (points * Gap / Reading.SlidePoints));
}

/// <summary>A hall, a slide and a seat as one short piece of text, for links.</summary>
public static class Card
{
    private static string N(double v) => Math.Round(v * 100).ToString(CultureInfo.InvariantCulture);

    public static string Write(Hall h, Slide s, int eyes, int row, int seat) =>
        string.Join('.', "BR1", h.Rows, h.Seats, N(h.First), N(h.Rise), h.Stagger ? 1 : 0, N(h.Screen), N(h.Bottom), eyes, row, seat, N(s.HeadingPoints), N(s.BodyPoints), N(s.SmallPoints), (s.Mono ? 1 : 0) + (s.Lifted ? 2 : 0), Pack(s.Heading), Pack(s.Body), Pack(s.Small));

    public static (Hall Hall, Slide Slide, int Eyes, int Row, int Seat)? Read(string? text)
    {
        if (text is null) return null;
        var at = text.IndexOf("BR1.", StringComparison.Ordinal);
        if (at < 0) return null;
        var p = text[at..].Trim().Split('.');
        if (p.Length < 18) return null;
        try
        {
            double D(int i) => double.Parse(p[i], CultureInfo.InvariantCulture) / 100;
            int I(int i) => int.Parse(p[i], CultureInfo.InvariantCulture);
            var hall = new Hall(I(1), I(2), D(3), D(4), p[5] == "1", D(6), D(7)).Fit();
            double Pt(int i) => Math.Clamp(D(i), 6, 120);
            var slide = new Slide(Unpack(p[15]), Unpack(p[16]), Unpack(p[17]), Pt(11), Pt(12), Pt(13), (I(14) & 1) != 0, (I(14) & 2) != 0);
            return (hall, slide, Math.Clamp(I(8), 0, Eyes.All.Length - 1), Math.Clamp(I(9), 0, hall.Rows - 1), Math.Clamp(I(10), 0, hall.Seats - 1));
        }
        catch (Exception e) when (e is FormatException or OverflowException or ArgumentException) { return null; }
    }

    private static string Pack(string s) => Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(s.Length > 900 ? s[..900] : s)).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static string Unpack(string s)
    {
        s = s.Replace('-', '+').Replace('_', '/');
        return System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(s.PadRight((s.Length + 3) / 4 * 4, '=')));
    }
}
