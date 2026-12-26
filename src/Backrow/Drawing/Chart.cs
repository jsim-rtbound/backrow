namespace Backrow.Drawing;

/// <summary>The two bars of an eye chart, its paper, and its black.</summary>
public static class Chart
{
    public static readonly SKColor Paper = new(0xF7, 0xF5, 0xEF), Black = new(0x17, 0x17, 0x17), Grey = new(0x6B, 0x69, 0x63), Rule = new(0xDD, 0xD9, 0xCE),
        Green = new(0x1B, 0x7F, 0x4B), Amber = new(0xE3, 0xA9, 0x2B), Red = new(0xCF, 0x2A, 0x3A);

    public static SKColor Share(double k) => k >= .999 ? Green : k < .001 ? Red : k > .5 ? Mix(Amber, new(0x8F, 0xA8, 0x3C), (k - .5) * 2) : Mix(new(0xDC, 0x6A, 0x33), Amber, k * 2);

    private static SKColor Mix(SKColor a, SKColor b, double k) =>
        new((byte)(a.Red + (b.Red - a.Red) * k), (byte)(a.Green + (b.Green - a.Green) * k), (byte)(a.Blue + (b.Blue - a.Blue) * k));
}
