using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Input;
using Uno.WinUI.Graphics2DSK;
using Windows.Foundation;
using Windows.System;

namespace Backrow.Views;

/// <summary>Every seat, with the number of lines it can read. Slide a finger over it to change seats.</summary>
public sealed partial class SeatsCanvas : SKCanvasElement
{
    private SeatViewModel? _vm;
    private Panel? _hands;
    private float _scale, _left, _top;
    private bool _held;

    public SeatsCanvas()
    {
        IsTabStop = true;
        SizeChanged += (_, _) => Invalidate();
        KeyDown += (_, e) =>
        {
            if (_vm is null) return;
            var (r, s) = e.Key switch { VirtualKey.Up => (-1, 0), VirtualKey.Down => (1, 0), VirtualKey.Left => (0, -1), VirtualKey.Right => (0, 1), _ => (0, 0) };
            if ((r, s) == (0, 0)) return;
            _vm.Sit(Math.Clamp(_vm.Row + r, 0, _vm.Hall.Rows - 1), Math.Clamp(_vm.Seat + s, 0, _vm.Hall.Seats - 1));
            e.Handled = true;
        };
    }

    public void Attach(SeatViewModel vm)
    {
        _vm = vm;
        vm.Drawn += Invalidate;
    }

    public void ListenOn(Panel hands)
    {
        _hands = hands;
        hands.ManipulationMode = ManipulationModes.None;
        hands.PointerPressed += (_, e) => { _held = true; hands.CapturePointer(e.Pointer); Focus(FocusState.Pointer); Sit(e); };
        hands.PointerMoved += (_, e) => { if (_held) Sit(e); };
        hands.PointerReleased += (_, _) => _held = false;
        hands.PointerCanceled += (_, _) => _held = false;
        hands.PointerCaptureLost += (_, _) => _held = false;
    }

    protected override AutomationPeer OnCreateAutomationPeer() => new FrameworkElementAutomationPeer(this);

    private void Sit(PointerRoutedEventArgs e)
    {
        if (_vm is null) return;
        var p = e.GetCurrentPoint(this).Position;
        var best = (D: double.MaxValue, R: 0, S: 0);
        for (var r = 0; r < _vm.Hall.Rows; r++)
            for (var s = 0; s < _vm.Hall.Seats; s++)
            {
                var at = At(_vm.Hall, r, s);
                var d = Math.Pow(at.X - p.X, 2) + Math.Pow(at.Y - p.Y, 2);
                if (d < best.D) best = (d, r, s);
            }

        _vm.Sit(best.R, best.S);
        e.Handled = true;
    }

    private SKPoint At(Hall h, int row, int seat)
    {
        var (x, z, _) = h.Seat(row, seat);
        return new(_left + (float)x * _scale, _top + (float)z * _scale);
    }

    protected override void RenderOverride(SKCanvas c, Size area)
    {
        if (_vm is not { } vm) return;
        var h = vm.Hall;
        double wide = Math.Max(h.Screen, h.Seats * Hall.SeatGap + (h.Seats > 11 ? Hall.Aisle : 0) + .3) + .2, deep = h.First + (h.Rows - 1) * Hall.RowGap + .75;
        _scale = (float)Math.Min(area.Width / wide, (area.Height - 10) / deep);
        (_left, _top) = ((float)area.Width / 2, 8);
        using var p = new SKPaint { IsAntialias = true, Color = Chart.Black };
        float half = (float)h.Screen / 2 * _scale;
        c.DrawRoundRect(new(_left - half, _top - 4, _left + half, _top + 2), 2, 2, p);

        // The view from the chosen seat to both edges of the screen.
        var me = At(h, vm.Row, vm.Seat);
        using (var cone = new SKPath())
        {
            cone.AddPoly([me, new(_left - half, _top + 2), new(_left + half, _top + 2)]);
            p.Color = Chart.Black.WithAlpha(16);
            c.DrawPath(cone, p);
        }

        float side = (float)Hall.SeatGap * _scale * .86f, all = Math.Max(1, vm.Lines.Count);
        using var font = new SKFont(Fonts.Strong, side * .58f);
        for (var r = 0; r < h.Rows; r++)
            for (var s = 0; s < h.Seats; s++)
            {
                var at = At(h, r, s);
                var n = vm.Counts[r, s];
                p.Color = Chart.Share(n / all);
                var box = SKRect.Create(at.X - side / 2, at.Y - side / 2, side, side);
                c.DrawRoundRect(box, side * .22f, side * .22f, p);
                if (side > 13)
                {
                    p.Color = SKColors.White;
                    var t = n.ToString();
                    c.DrawText(t, at.X - font.MeasureText(t) / 2, at.Y + side * .2f, font, p);
                }

                if (r != vm.Row || s != vm.Seat) continue;
                p.Style = SKPaintStyle.Stroke;
                p.StrokeWidth = 3;
                p.Color = Chart.Black;
                box.Inflate(3, 3);
                c.DrawRoundRect(box, side * .3f, side * .3f, p);
                p.Style = SKPaintStyle.Fill;
            }
    }
}
