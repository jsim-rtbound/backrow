namespace Backrow.Core;

/// <summary>
/// Whether a line can be read from a seat. A letter is at the limit of 20/20 sight when it is five minutes of arc tall;
/// reading without effort takes about twice that.
/// </summary>
public static class Reading
{
    public const double SlidePoints = 540;   // a 7.5 inch slide is 540 points tall
    public const double XHeight = .5;        // a small letter is about half the type size
    public const double Ease = 2;            // comfortable, compared with just possible
    private const double Minute = Math.PI / 180 / 60;

    /// <summary>Height on the screen of a small letter, in metres.</summary>
    public static double Letter(Hall h, double points) => points * XHeight / SlidePoints * h.ScreenHeight;

    /// <summary>From a seat to a point on the screen. U runs 0 to 1 across the slide, v runs 0 to 1 down it.</summary>
    public static double Distance(Hall h, int row, int seat, double u, double v, out double slant)
    {
        var (x, z, floor) = h.Seat(row, seat);
        double dx = (u - .5) * h.Screen - x, dy = h.Bottom + (1 - v) * h.ScreenHeight - floor - Hall.Eye;
        var d = Math.Sqrt(dx * dx + dy * dy + z * z);
        slant = z / d; // seen from the side, letters are squeezed by this much
        return d;
    }

    /// <summary>How tall a small letter looks from a seat, in minutes of arc.</summary>
    public static double Looks(Hall h, int row, int seat, Line line)
    {
        var d = Distance(h, row, seat, .5, line.Y, out var slant);
        return Letter(h, line.Points) * slant / d / Minute;
    }

    /// <summary>The smallest type this seat can read, in slide points.</summary>
    public static double Needs(Hall h, int row, int seat, Eyes eyes, bool withEase = true, double v = .5)
    {
        var d = Distance(h, row, seat, .5, v, out var slant);
        return 5 * eyes.Minutes * (withEase ? Ease : 1) * Minute * d / slant / (XHeight / SlidePoints * h.ScreenHeight);
    }

    public static Sight See(Hall h, int row, int seat, Line line, Eyes eyes)
    {
        if (Covered(h, row, seat, line) > .3) return Sight.Hidden;
        var k = Looks(h, row, seat, line) / (5 * eyes.Minutes);
        return k >= Ease ? Sight.Clear : k >= 1 ? Sight.Hard : Sight.Lost;
    }

    /// <summary>The share of a line that is behind other people's heads.</summary>
    public static double Covered(Hall h, int row, int seat, Line line)
    {
        if (row == 0) return 0;
        const int n = 16;
        var wide = Math.Min(1 - line.X, line.Text.Length * line.Points * .5 / (SlidePoints * Hall.Ratio));
        var hit = 0;
        for (var i = 0; i < n; i++) if (Behind(h, row, seat, line.X + wide * (i + .5) / n, line.Y)) hit++;
        return hit / (double)n;
    }

    /// <summary>Is this point of the slide behind somebody's head?</summary>
    public static bool Behind(Hall h, int row, int seat, double u, double v)
    {
        var (x, z, floor) = h.Seat(row, seat);
        double eye = floor + Hall.Eye, px = (u - .5) * h.Screen, py = h.Bottom + (1 - v) * h.ScreenHeight;
        for (var r = row - 1; r >= 0; r--)
        {
            var (_, hz, hf) = h.Seat(r, 0);
            var k = (z - hz) / z;                       // how far along the line of sight that row sits
            double sx = x + (px - x) * k, sy = eye + (py - eye) * k;
            var top = hf + Hall.HeadTop;
            if (sy > top) { if (h.Rise >= 0 && py >= eye) return false; continue; }
            for (var s = 0; s < h.Seats; s++) if (Math.Abs(h.Seat(r, s).X - sx) < Hall.HeadHalf) return true;
        }

        return false;
    }

    /// <summary>The type size that every seat can read without effort.</summary>
    public static double ForEveryone(Hall h, Eyes eyes) => Enumerable.Range(0, h.Seats).Max(s => Needs(h, h.Rows - 1, s, eyes));

    /// <summary>How many of these lines each seat can read without effort.</summary>
    public static int[,] Count(Hall h, IReadOnlyList<Line> lines, Eyes eyes)
    {
        var n = new int[h.Rows, h.Seats];
        for (var r = 0; r < h.Rows; r++) for (var s = 0; s < h.Seats; s++) n[r, s] = lines.Count(l => See(h, r, s, l, eyes) == Sight.Clear);
        return n;
    }
}
