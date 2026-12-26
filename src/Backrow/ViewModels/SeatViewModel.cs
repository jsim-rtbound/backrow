using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Backrow.ViewModels;

/// <summary>One line of the slide as judged from the chosen seat.</summary>
public sealed record Verdict(string Text, string Size, string Says, Sight Sight)
{
    public Microsoft.UI.Xaml.Media.Brush Ink => (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources[Sight switch { Sight.Clear => "Green", Sight.Hard => "Grey", _ => "Red" }];
}

/// <summary>One hall, one slide, one pair of eyes, one seat. Everything shown is worked out from those four.</summary>
public sealed partial class SeatViewModel : ObservableObject
{
    private Hall _hall = Hall.Rooms[2].Room;
    private Slide _slide = Slide.Samples[0].Slide;
    private int _eyes, _row = 8, _seat = 9;
    private SKImage? _picture;
    private double _markPoints = 14, _markY = .8;
    private Slide? _was;
    private string _note = "", _shared = "";

    public SeatViewModel(string? link, string? kept)
    {
        if ((Card.Read(link) ?? Card.Read(kept)) is { } c) (_hall, _slide, _eyes, _row, _seat) = c;
        Work();
    }

    public event Action? Drawn;
    public event Action? Kept;

    public Hall Hall => _hall;
    public Slide Slide => _slide;
    public Eyes Eyes => Eyes.All[_eyes];
    public int Row => _row;
    public int Seat => _seat;
    public SKImage? Picture => _picture;
    public IReadOnlyList<Line> Lines { get; private set; } = [];
    public int[,] Counts { get; private set; } = new int[0, 0];
    public IReadOnlyList<Verdict> Verdicts { get; private set; } = [];
    public string Code => Card.Write(_hall, _slide, _eyes, _row, _seat);

    private void Work()
    {
        Lines = _picture is null ? _slide.Lines() : [new("the letters you marked", _markPoints, .06, _markY)];
        Counts = Reading.Count(_hall, Lines, Eyes);
        Look();
    }

    private void Look()
    {
        Verdicts = Lines.Select(l =>
        {
            var s = Reading.See(_hall, _row, _seat, l, Eyes);
            var need = Math.Ceiling(Reading.Needs(_hall, _row, _seat, Eyes, true, l.Y));
            return new Verdict(l.Text, $"{l.Points:0} pt", s switch
            {
                Sight.Clear => "clear", Sight.Hidden => "behind a head", Sight.Hard => $"hard work, wants {need:0} pt", _ => $"a blur, wants {need:0} pt",
            }, s);
        }).ToArray();
    }

    private void Changed(bool seatOnly = false)
    {
        if (seatOnly) Look(); else { _note = ""; Work(); }
        _shared = "";
        OnPropertyChanged(string.Empty);
        Kept?.Invoke();
        Drawn?.Invoke();
    }

    // What the seat can read

    public string Where => $"Row {_row + 1}, seat {_seat + 1}";
    public string Reads
    {
        get
        {
            var n = Verdicts.Count(v => v.Sight == Sight.Clear);
            return n == Verdicts.Count ? "reads every line" : n == 0 ? "reads none of it" : n == 1 && Verdicts[0].Sight == Sight.Clear ? "reads the heading" : $"reads {n} of {Verdicts.Count} lines";
        }
    }

    public string Sitting => $"{_hall.Seat(_row, _seat).Z:0.0} m from the screen. The smallest type this seat reads with ease is {Math.Ceiling(Reading.Needs(_hall, _row, _seat, Eyes)):0} pt.";

    public void Sit(int row, int seat)
    {
        if (row == _row && seat == _seat) return;
        (_row, _seat) = (Math.Clamp(row, 0, _hall.Rows - 1), Math.Clamp(seat, 0, _hall.Seats - 1));
        Changed(true);
    }

    // What the room can read

    public string All => $"{Full} of {_hall.Count}";
    public string AllWords => _picture is null ? "seats can read every line" : "seats can read the letters you marked";
    private int Full => Counts.Cast<int>().Count(n => n == Lines.Count);
    public double Everyone => Math.Ceiling(Reading.ForEveryone(_hall, Eyes));
    public string EveryoneWords => $"The last row needs {Everyone:0} pt. Your smallest type is {Smallest:0} pt.";
    private double Smallest => Lines.Count == 0 ? 0 : Lines.Min(l => l.Points);
    public bool CanFit => _picture is null && Smallest < Everyone;
    public string FitWord => $"Set everything to {Everyone:0} pt or more";
    public string Note => _note;
    public bool CanUndo => _was is not null;

    [RelayCommand]
    private void Fit()
    {
        var (before, need) = (_slide, Everyone);
        _slide = _slide.AtLeast(need);
        Changed();
        _was = before;
        Say(need);
    }

    private void Say(double need)
    {
        var over = Lines.Count - Holding(need);
        var heads = _hall.Count - Full;
        _note = _slide.Reach() > 1
            ? $"It no longer fits. At {need:0} pt a slide holds {_slide.Holds(need)} lines and yours has {Lines.Count}. Cut {Math.Max(1, over)}."
            : heads == 0 ? "Every seat can read every line." : $"The type is big enough for every seat. {heads} seats still have a head in front of a line.";
        OnPropertyChanged(string.Empty);
    }

    // Once the type is big enough, what is left is heads, and heads cover the foot of the slide first.
    public bool CanLift => _picture is null && !CanFit && !_slide.Lifted && _slide.Small.Trim().Length > 0 && Full < _hall.Count && Raised.Lines()[^1].Y < Lines[^1].Y - .02;
    private Slide Raised => _slide with { Lifted = true };

    [RelayCommand]
    private void Lift()
    {
        var before = _was ?? _slide;
        _slide = Raised;
        Changed();
        _was = before;
        Say(Everyone);
    }

    private int Holding(double points) => _slide.Holds(points);

    [RelayCommand]
    private void Undo() { if (_was is { } s) { _slide = s; _was = null; Changed(); } }

    // Eyes

    public int EyesIndex { get => _eyes; set { if (value >= 0 && value != _eyes) { _eyes = value; Changed(); } } }
    public string EyesWords => Eyes.Words;

    // Slide

    public string Heading { get => _slide.Heading; set => Set(_slide with { Heading = value }); }
    public string Body { get => _slide.Body.Replace("\n", "\r"); set => Set(_slide with { Body = value.Replace("\r\n", "\n").Replace('\r', '\n') }); }
    public string Small { get => _slide.Small; set => Set(_slide with { Small = value }); }
    public double HeadingPoints { get => _slide.HeadingPoints; set => Set(_slide with { HeadingPoints = value }); }
    public double BodyPoints { get => _slide.BodyPoints; set => Set(_slide with { BodyPoints = value }); }
    public double SmallPoints { get => _slide.SmallPoints; set => Set(_slide with { SmallPoints = value }); }
    public string HeadingWord => $"Heading, {_slide.HeadingPoints:0} pt";
    public string BodyWord => $"Lines, {_slide.BodyPoints:0} pt";
    public string SmallWord => $"Small print, {_slide.SmallPoints:0} pt";
    public bool HasPicture => _picture is not null;
    public bool HasWords => _picture is null;
    public double MarkPoints { get => _markPoints; set { if (Math.Abs(value - _markPoints) > .4) { _markPoints = value; Changed(); } } }
    public double MarkY { get => _markY; set { _markY = Math.Clamp(value, .03, .97); Changed(); } }
    public string MarkWord => $"Drag the bracket onto the smallest letters, then size it to match: {_markPoints:0} pt";

    private void Set(Slide s)
    {
        if (s == _slide) return;
        _slide = s;
        _was = null;
        Changed();
    }

    public void Show(string sample)
    {
        _picture = null;
        _slide = Slide.Samples.First(s => s.Name == sample).Slide;
        _was = null;
        Changed();
    }

    public void Show(SKImage picture) { _picture = picture; _was = null; Changed(); }

    // Room

    private void Set(Hall h)
    {
        h = h.Fit();
        if (h == _hall) return;
        _hall = h;
        (_row, _seat) = (Math.Min(_row, h.Rows - 1), Math.Min(_seat, h.Seats - 1));
        Changed();
    }

    public void Enter(string room)
    {
        var h = Hall.Rooms.First(r => r.Name == room).Room;
        (_row, _seat) = (h.Rows * 3 / 4, h.Seats * 2 / 3);
        _hall = h with { Screen = h.Screen };
        Changed();
    }

    private static bool Moved(double a, double b) => Math.Abs(a - b) > .004;
    public double Rows { get => _hall.Rows; set { if (Moved(value, _hall.Rows)) Set(_hall with { Rows = (int)value }); } }
    public double Seats { get => _hall.Seats; set { if (Moved(value, _hall.Seats)) Set(_hall with { Seats = (int)value }); } }
    public double Screen { get => _hall.Screen; set { if (Moved(value, _hall.Screen)) Set(_hall with { Screen = value }); } }
    public double Bottom { get => _hall.Bottom; set { if (Moved(value, _hall.Bottom)) Set(_hall with { Bottom = value }); } }
    public double Rise { get => _hall.Rise * 100; set { if (Moved(value / 100, _hall.Rise)) Set(_hall with { Rise = value / 100 }); } }
    public double First { get => _hall.First; set { if (Moved(value, _hall.First)) Set(_hall with { First = value }); } }
    public bool Stagger { get => _hall.Stagger; set => Set(_hall with { Stagger = value }); }
    public string RowsWord => $"{_hall.Rows} rows of {_hall.Seats}";
    public string ScreenWord => $"Screen {_hall.Screen:0.0} m wide ({_hall.Screen * 39.37 / .8716:0} inch)";
    public string BottomWord => $"Its lower edge is {_hall.Bottom:0.0} m up";
    public string RiseWord => _hall.Rise < .005 ? "Flat floor" : $"Each row {_hall.Rise * 100:0} cm higher";
    public string FirstWord => $"First row {_hall.First:0.0} m back";

    public string Shared { get => _shared; set => SetProperty(ref _shared, value); }

    public bool Open(string? text)
    {
        if (Card.Read(text) is not { } c) return false;
        _picture = null;
        (_hall, _slide, _eyes, _row, _seat) = c;
        _was = null;
        Changed();
        return true;
    }
}
