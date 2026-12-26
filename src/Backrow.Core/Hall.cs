using System.Globalization;

namespace Backrow.Core;

/// <summary>A room with a screen at the front. All lengths are in metres.</summary>
public sealed record Hall(int Rows, int Seats, double First, double Rise, bool Stagger, double Screen, double Bottom)
{
    public const double RowGap = .95, SeatGap = .56, Aisle = 1.1, Eye = 1.17, HeadTop = 1.30, HeadHalf = .085, Ratio = 16.0 / 9;

    public double ScreenHeight => Screen / Ratio;
    public int Count => Rows * Seats;

    /// <summary>Where a seat is: X to the side of the middle, Z back from the screen, Floor above the front of the room.</summary>
    public (double X, double Z, double Floor) Seat(int row, int seat)
    {
        var x = (seat - (Seats - 1) / 2.0) * SeatGap;
        if (Seats > 11) x += seat < Seats / 2 ? -Aisle / 2 : Aisle / 2; // a wide room gets an aisle
        if (Stagger && row % 2 == 1) x += SeatGap / 2;
        return (x, First + row * RowGap, row * Rise);
    }

    public Hall Fit() => new(Math.Clamp(Rows, 2, 30), Math.Clamp(Seats, 3, 26), Math.Clamp(First, 1.5, 8), Math.Clamp(Rise, 0, .4), Stagger, Math.Clamp(Screen, .8, 9), Math.Clamp(Bottom, .4, 3));

    public static readonly (string Name, Hall Room)[] Rooms =
    [
        ("Meeting room", new(4, 6, 2.2, 0, false, 1.6, .9)),
        ("Classroom", new(7, 8, 2.6, 0, false, 2.2, 1.0)),
        ("Conference room", new(12, 14, 3.2, 0, false, 3.6, 1.1)),
        ("Lecture theatre", new(14, 18, 3.6, .22, true, 5.0, 1.3)),
    ];
}

/// <summary>How sharp a pair of eyes is, as the smallest detail it can tell apart, in minutes of arc.</summary>
public sealed record Eyes(string Name, string Words, double Minutes)
{
    public static readonly Eyes[] All =
    [
        new("20/20", "Reads the 20/20 line on the chart", 1),
        new("20/40", "Needs letters twice as big", 2),
        new("20/100", "Left the glasses at home", 5),
    ];
}

/// <summary>One line of a slide. Points are measured on a standard 13.33 by 7.5 inch slide, the way slide software shows them.</summary>
public sealed record Line(string Text, double Points, double X, double Y, bool Bold = false, bool Mono = false);

public enum Sight { Clear, Hard, Lost, Hidden }
