namespace Backrow.Drawing;

/// <summary>Typefaces for the drawn parts. They ship with the app because a browser has none to lend.</summary>
public static class Fonts
{
    public static readonly SKTypeface Heavy = Open("ZillaSlab-Bold.ttf");
    public static readonly SKTypeface Strong = Open("IBMPlexSans-SemiBold.ttf");
    public static readonly SKTypeface Text = Open("IBMPlexSans-Regular.ttf");
    public static readonly SKTypeface Code = Open("IBMPlexMono-Medium.ttf");

    private static SKTypeface Open(string file)
    {
        using var s = typeof(Fonts).Assembly.GetManifestResourceStream(file);
        return s is null ? SKTypeface.Default : SKTypeface.FromStream(s);
    }
}
