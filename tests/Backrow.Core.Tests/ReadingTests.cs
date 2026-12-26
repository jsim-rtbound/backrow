using Backrow.Core;
using Xunit;
using Xunit.Abstractions;

public class ReadingTests(ITestOutputHelper log)
{
    private static readonly Hall Flat = new(12, 9, 3, 0, false, 3.6, 1.2);

    /// <summary>The 20/20 line of a chart read at 20 feet (6.10 m) has letters 8.87 mm tall: five minutes of arc.</summary>
    [Fact]
    public void Matches_the_eye_chart()
    {
        var h = new Hall(2, 3, 6.096, 0, false, 1.6, Hall.Eye - .45);
        var points = .00887 / (Reading.XHeight / Reading.SlidePoints * h.ScreenHeight);
        Assert.Equal(5, Reading.Looks(h, 0, 1, new("E", points, .5, .5)), 1);
        Assert.Equal(points, Reading.Needs(h, 0, 1, Eyes.All[0], false), 1);
    }

    [Fact]
    public void Twice_as_far_needs_twice_the_size()
    {
        var h = Flat with { First = 4, Bottom = Hall.Eye - Flat.ScreenHeight / 2 };
        double near = Reading.Needs(h, 0, 4, Eyes.All[0]), far = Reading.Needs(h with { First = 8 }, 0, 4, Eyes.All[0]);
        Assert.Equal(2, far / near, 3);
        Assert.Equal(2, Reading.Needs(h, 0, 4, Eyes.All[1]) / near, 6);
        Assert.Equal(2, near / Reading.Needs(h, 0, 4, Eyes.All[0], false), 6);
        Assert.Equal(2, near / Reading.Needs(h with { Screen = h.Screen * 2, Bottom = Hall.Eye - h.ScreenHeight }, 0, 4, Eyes.All[0]), 6);
    }

    [Fact]
    public void Size_and_verdict_agree_in_every_seat()
    {
        foreach (var (name, h) in Hall.Rooms)
            foreach (var eyes in Eyes.All)
                for (var r = 0; r < h.Rows; r++)
                    for (var s = 0; s < h.Seats; s++)
                    {
                        var need = Reading.Needs(h, r, s, eyes, true, .02);
                        var clear = Reading.See(h, r, s, new("x", need * 1.001, .5, .02), eyes);
                        var not = Reading.See(h, r, s, new("x", need * .999, .5, .02), eyes);
                        Assert.True(clear is Sight.Clear or Sight.Hidden, $"{name} {r} {s}");
                        Assert.True(not is Sight.Hard or Sight.Hidden);
                    }
    }

    [Fact]
    public void Heads_hide_the_bottom_of_the_slide_on_a_flat_floor()
    {
        var h = Flat;
        Assert.False(Reading.Behind(h, 0, 4, .5, .99));
        Assert.True(Reading.Behind(h, 8, 4, .5, .9));    // straight behind someone
        Assert.False(Reading.Behind(h, 8, 4, .5, .02));  // the top is above every head
        var steep = h with { Rise = .3 };
        Assert.False(Reading.Behind(steep, 8, 4, .5, .5));
        Assert.True(Reading.Behind(h, 8, 4, .5, .5));
        // Offsetting the rows gives the middle of the slide back.
        double Hidden(Hall x) => Enumerable.Range(0, 200).Count(i => Reading.Behind(x, 8, 4, (i % 20 + .5) / 20, (i / 20 + .5) / 10)) / 200.0;
        log.WriteLine($"row 9 hidden: straight {Hidden(h):P0}, staggered {Hidden(h with { Stagger = true }):P0}, screen 60 cm higher {Hidden(h with { Bottom = 1.8 }):P0}, raked {Hidden(steep):P0}");
        Assert.True(Hidden(h with { Bottom = 1.8 }) < Hidden(h));
    }

    /// <summary>Compares the quick answer with a slow one that walks along the line of sight in small steps.</summary>
    [Fact]
    public void Hidden_points_match_a_slow_walk_along_the_line_of_sight()
    {
        var rnd = new Random(5);
        var hidden = 0;
        for (var n = 0; n < 3000; n++)
        {
            var h = new Hall(rnd.Next(3, 14), rnd.Next(3, 16), 2 + rnd.NextDouble() * 3, rnd.NextDouble() * .3, rnd.Next(2) == 0, 1 + rnd.NextDouble() * 4, .5 + rnd.NextDouble() * 2);
            int row = rnd.Next(1, h.Rows), seat = rnd.Next(h.Seats);
            double u = rnd.NextDouble(), v = rnd.NextDouble();
            var (x, z, f) = h.Seat(row, seat);
            double px = (u - .5) * h.Screen, py = h.Bottom + (1 - v) * h.ScreenHeight;
            var slow = false;
            for (var r = 0; r < row && !slow; r++)
                for (var s = 0; s < h.Seats && !slow; s++)
                {
                    var (hx, hz, hf) = h.Seat(r, s);
                    var k = (z - hz) / z;
                    slow = Math.Abs(x + (px - x) * k - hx) < Hall.HeadHalf && f + Hall.Eye + (py - f - Hall.Eye) * k <= hf + Hall.HeadTop;
                }
            if (slow) hidden++;
            Assert.Equal(slow, Reading.Behind(h, row, seat, u, v));
        }
        Assert.InRange(hidden, 100, 2900);
    }

    [Fact]
    public void Rooms_and_slides()
    {
        foreach (var (room, h) in Hall.Rooms)
        {
            var every = Reading.ForEveryone(h, Eyes.All[0]);
            log.WriteLine($"{room}: {h.Count} seats, last row {h.Seat(h.Rows - 1, 0).Z:0.0} m, everyone needs {every:0} pt, 20/40 {Reading.ForEveryone(h, Eyes.All[1]):0} pt");
            foreach (var (name, s) in Slide.Samples)
            {
                var lines = s.Lines();
                var n = Reading.Count(h, lines, Eyes.All[0]).Cast<int>().ToArray();
                var big = s.AtLeast(every);
                log.WriteLine($"   {name}: {lines.Count} lines reach {s.Reach():0.00}; all lines from {n.Count(k => k == lines.Count)} seats, none from {n.Count(k => k == 0)}; at {every:0} pt reach {big.Reach():0.00}, holds {s.Holds(Math.Ceiling(every))}");
                Assert.InRange(s.Reach(), .5, 1);
            }
        }
    }

    [Fact]
    public void Lifting_the_last_line_helps_seats_behind_heads()
    {
        foreach (var (name, hall) in Hall.Rooms)
        {
            var slide = Slide.Samples[0].Slide.AtLeast(Reading.ForEveryone(hall, Eyes.All[0]));
            int Full(Slide s) => Reading.Count(hall, s.Lines(), Eyes.All[0]).Cast<int>().Count(n => n == s.Lines().Count);
            int before = Full(slide), after = Full(slide with { Lifted = true });
            var up = Reading.Count(hall with { Bottom = hall.Bottom + .6 }, (slide with { Lifted = true }).Lines(), Eyes.All[0]).Cast<int>().Count(n => n == slide.Lines().Count);
            log.WriteLine($"{name}: {before} of {hall.Count}, lifted {after}, screen 60 cm higher as well {up}");
            Assert.True(after >= before);
        }

        Assert.True((Slide.Samples[0].Slide with { Lifted = true }).Reach() < Slide.Samples[0].Slide.Reach());
    }

    [Fact]
    public void Links_come_back_whole()
    {
        foreach (var (_, h) in Hall.Rooms)
            foreach (var (_, s) in Slide.Samples)
            {
                var t = Card.Write(h, s with { Small = "Ünïcode · 20 % ? & = #", Lifted = true }, 1, 2, 3);
                Assert.DoesNotContain(t, c => " ?&=#/+%".Contains(c));
                var back = Card.Read("https://x.test/?seat=" + t)!.Value;
                Assert.Equal(h, back.Hall);
                Assert.Equal(s with { Small = "Ünïcode · 20 % ? & = #", Lifted = true }, back.Slide);
                Assert.Equal((1, 2, 3), (back.Eyes, back.Row, back.Seat));
            }
        Assert.Null(Card.Read("BR1.1.2"));
        Assert.Null(Card.Read("BR1.a.b.c.d.e.f.g.h.i.j.k.l.m.n.o.p.q.r"));
    }
}
