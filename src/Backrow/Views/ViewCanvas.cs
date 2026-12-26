using Microsoft.UI.Xaml.Automation.Peers;
using Uno.WinUI.Graphics2DSK;
using Windows.Foundation;

namespace Backrow.Views;

/// <summary>
/// What the chosen seat sees, brought close enough to look at: the slide with the detail those eyes lose
/// taken out of it, and the heads in front in their true places.
/// </summary>
public sealed partial class ViewCanvas : SKCanvasElement
{
    // At the limit of sight the bars of a letter are one unit of detail wide. A blur of about two thirds of
    // that unit leaves the bars of a letter at the limit just barely there.
    private const double BlurPerDetail = .65, Minute = Math.PI / 180 / 60;
    private const float PageW = 1600, PageH = 900;

    private SeatViewModel? _vm;
    private Panel? _hands;
    private (double X, double Y, double Z) _eye;
    private double _detail = 1;
    private bool _placed, _marking;
    private SKPicture? _page;
    private object? _pageOf;
    private SKMatrix _toScreen = SKMatrix.Identity;

    public ViewCanvas() => SizeChanged += (_, _) => Invalidate();

    public void Attach(SeatViewModel vm)
    {
        _vm = vm;
        vm.Drawn += Invalidate;
    }

    /// <summary>The panel behind takes the pointer; the drawing itself has nothing to hit.</summary>
    public void ListenOn(Panel hands)
    {
        _hands = hands;
        hands.PointerPressed += (_, e) => { if (_vm is { HasPicture: true }) { _marking = true; hands.CapturePointer(e.Pointer); Mark(e); } };
        hands.PointerMoved += (_, e) => { if (_marking) Mark(e); };
        hands.PointerReleased += (_, _) => _marking = false;
        hands.PointerCaptureLost += (_, _) => _marking = false;
    }

    private void Mark(Microsoft.UI.Xaml.Input.PointerRoutedEventArgs e)
    {
        var p = e.GetCurrentPoint(this).Position;
        if (_toScreen.TryInvert(out var back)) _vm!.MarkY = back.MapPoint((float)p.X, (float)p.Y).Y / PageH;
    }

    protected override AutomationPeer OnCreateAutomationPeer() => new FrameworkElementAutomationPeer(this);

    /// <summary>Walks the view towards the chosen seat. Called every frame.</summary>
    public void Tick(double seconds)
    {
        if (_vm is null) return;
        var (x, z, floor) = _vm.Hall.Seat(_vm.Row, _vm.Seat);
        var to = (X: x, Y: floor + Hall.Eye, Z: z);
        if (!_placed) { (_eye, _detail, _placed) = (to, _vm.Eyes.Minutes, true); Invalidate(); return; }
        var far = Math.Abs(to.X - _eye.X) + Math.Abs(to.Y - _eye.Y) + Math.Abs(to.Z - _eye.Z) + Math.Abs(_detail - _vm.Eyes.Minutes);
        if (far < 1e-4) return;
        var k = far < .004 ? 1 : 1 - Math.Exp(-seconds * 9);
        _eye = (_eye.X + (to.X - _eye.X) * k, _eye.Y + (to.Y - _eye.Y) * k, _eye.Z + (to.Z - _eye.Z) * k);
        _detail += (_vm.Eyes.Minutes - _detail) * k;
        Invalidate();
    }

    protected override void RenderOverride(SKCanvas c, Size area)
    {
        if (_vm is not { } vm || !_placed) return;
        float w = (float)area.Width, h = (float)area.Height;
        var hall = vm.Hall;
        c.Save();
        using (var frame = new SKPath()) { frame.AddRoundRect(new(0, 0, w, h), 6, 6); c.ClipPath(frame, antialias: true); }
        using var p = new SKPaint { IsAntialias = true };
        using (var dusk = SKShader.CreateRadialGradient(new(w / 2, h * .42f), w * .72f, [new(0x4A, 0x48, 0x45), new(0x1B, 0x1A, 0x1A)], SKShaderTileMode.Clamp)) { p.Shader = dusk; c.DrawRect(0, 0, w, h, p); p.Shader = null; }

        // A camera at the eye, turned to the middle of the screen.
        double top = hall.Bottom + hall.ScreenHeight, half = hall.Screen / 2;
        var f = Unit(-_eye.X, (hall.Bottom + top) / 2 - _eye.Y, -_eye.Z);
        var r = Unit(-f.Z, 0, f.X);
        var u = (X: r.Y * f.Z - r.Z * f.Y, Y: r.Z * f.X - r.X * f.Z, Z: r.X * f.Y - r.Y * f.X);
        (double X, double Y, double D) Flat(double x, double y, double z)
        {
            double dx = x - _eye.X, dy = y - _eye.Y, dz = z - _eye.Z, d = dx * f.X + dy * f.Y + dz * f.Z;
            return ((dx * r.X + dy * r.Y + dz * r.Z) / d, (dx * u.X + dy * u.Y + dz * u.Z) / d, d);
        }

        var a = new[] { Flat(-half, top, 0), Flat(half, top, 0), Flat(half, hall.Bottom, 0), Flat(-half, hall.Bottom, 0) };
        double x0 = a.Min(q => q.X), x1 = a.Max(q => q.X), y0 = a.Min(q => q.Y), y1 = a.Max(q => q.Y);
        var zoom = Math.Min(w * .88 / (x1 - x0), h * .84 / (y1 - y0));
        double cx = w / 2 - (x0 + x1) / 2 * zoom, cy = h * .47 + (y0 + y1) / 2 * zoom;
        SKPoint At(double x, double y) => new((float)(cx + x * zoom), (float)(cy - y * zoom));
        var q4 = a.Select(q => At(q.X, q.Y)).ToArray();
        _toScreen = Onto(q4);

        // Light from the screen on the wall around it.
        using (var glow = new SKPath())
        {
            glow.AddPoly(q4);
            using var soft = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, w * .035f);
            p.MaskFilter = soft;
            p.Color = new(0xFF, 0xF8, 0xE8, 70);
            c.DrawPath(glow, p);
            p.MaskFilter = null;
        }

        // The eye loses detail smaller than so many minutes of arc; on this picture that is so many pixels.
        var blur = (float)(BlurPerDetail * _detail * Minute * zoom);
        using (var lost = SKImageFilter.CreateBlur(blur, blur))
        using (var layer = new SKPaint { ImageFilter = lost })
        {
            c.SaveLayer(layer);
            c.Concat(in _toScreen);
            if (vm.Picture is { } own)
            {
                p.Color = SKColors.White;
                c.DrawRect(0, 0, PageW, PageH, p);
                var k = Math.Min(PageW / own.Width, PageH / own.Height);
                var box = SKRect.Create((PageW - own.Width * k) / 2, (PageH - own.Height * k) / 2, own.Width * k, own.Height * k);
                c.DrawImage(own, box, new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear), p);
            }
            else c.DrawPicture(Page(vm));
            c.Restore();
        }

        if (vm.HasPicture)
        {
            // The bracket stands beside the page, as tall as a small letter of the marked size.
            c.Save();
            c.Concat(in _toScreen);
            float y = (float)(vm.MarkY * PageH), t = (float)(vm.MarkPoints * Reading.XHeight / Reading.SlidePoints * PageH / 2);
            p.Color = Chart.Red;
            p.Style = SKPaintStyle.Stroke;
            p.StrokeWidth = 4;
            c.DrawLine(20, y - t, PageW - 20, y - t, p);
            c.DrawLine(20, y + t, PageW - 20, y + t, p);
            p.Style = SKPaintStyle.Fill;
            c.DrawCircle(20, y, 12, p);
            c.Restore();
        }

        // Everyone in front, far rows first.
        for (var row = 0; row < hall.Rows; row++)
        {
            var (_, hz, floor) = hall.Seat(row, 0);
            if (hz > _eye.Z - .45) break;
            var shade = (byte)(26 + 26 * (1 - (double)row / hall.Rows));
            for (var s = 0; s < hall.Seats; s++)
            {
                var hx = hall.Seat(row, s).X;
                var (px, py, d) = Flat(hx, floor + Hall.HeadTop - .12, hz);
                var m = At(px, py);
                float k = (float)(zoom / d);
                if (m.X < -k * .3 || m.X > w + k * .3) continue;
                p.Color = new(shade, shade, (byte)(shade + 4));
                float hw = (float)Hall.HeadHalf * k, hh = .12f * k;
                c.DrawOval(m.X, m.Y, hw, hh, p);
                c.DrawRoundRect(new(m.X - .045f * k, m.Y, m.X + .045f * k, m.Y + .25f * k), .02f * k, .02f * k, p);
                c.DrawRoundRect(new(m.X - .22f * k, m.Y + .17f * k, m.X + .22f * k, m.Y + 1.2f * k), .1f * k, .1f * k, p);
            }
        }

        c.Restore();
    }

    private static (double X, double Y, double Z) Unit(double x, double y, double z)
    {
        var l = Math.Sqrt(x * x + y * y + z * z);
        return (x / l, y / l, z / l);
    }

    /// <summary>The slide itself, drawn once and kept until the words change.</summary>
    private SKPicture Page(SeatViewModel vm)
    {
        if (_page is not null && ReferenceEquals(_pageOf, vm.Lines)) return _page;
        _page?.Dispose();
        using var tape = new SKPictureRecorder();
        var c = tape.BeginRecording(new(0, 0, PageW, PageH));
        using var p = new SKPaint { IsAntialias = true, Color = SKColors.White };
        c.DrawRect(0, 0, PageW, PageH, p);
        c.ClipRect(new(0, 0, PageW, PageH));
        p.Color = Chart.Black;
        foreach (var l in vm.Lines)
        {
            var size = (float)(l.Points / Reading.SlidePoints * PageH);
            using var font = new SKFont(l.Mono ? Fonts.Code : l.Bold ? Fonts.Heavy : Fonts.Text, size);
            font.GetFontMetrics(out var m);
            c.DrawText(l.Text, (float)l.X * PageW, (float)l.Y * PageH + (m.XHeight > 0 ? m.XHeight : size * .5f) / 2, font, p);
        }

        _pageOf = vm.Lines;
        return _page = tape.EndRecording();
    }

    /// <summary>The matrix that lays the page onto four corners, in perspective.</summary>
    private static SKMatrix Onto(SKPoint[] q)
    {
        double dx1 = q[1].X - q[2].X, dx2 = q[3].X - q[2].X, sx = q[0].X - q[1].X + q[2].X - q[3].X;
        double dy1 = q[1].Y - q[2].Y, dy2 = q[3].Y - q[2].Y, sy = q[0].Y - q[1].Y + q[2].Y - q[3].Y;
        double det = dx1 * dy2 - dx2 * dy1, g = (sx * dy2 - dx2 * sy) / det, h = (dx1 * sy - sx * dy1) / det;
        return new SKMatrix(
            (float)((q[1].X - q[0].X + g * q[1].X) / PageW), (float)((q[3].X - q[0].X + h * q[3].X) / PageH), q[0].X,
            (float)((q[1].Y - q[0].Y + g * q[1].Y) / PageW), (float)((q[3].Y - q[0].Y + h * q[3].Y) / PageH), q[0].Y,
            (float)(g / PageW), (float)(h / PageH), 1);
    }
}
