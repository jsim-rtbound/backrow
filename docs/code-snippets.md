# Back Row: code snippets

An app that seats you in the audience of your own slide. First commit of a new project: December 27, 2026.

**What "readable" means** (`src/Backrow.Core/Reading.cs`)

```csharp
public static Sight See(Hall h, int row, int seat, Line line, Eyes eyes)
{
    if (Covered(h, row, seat, line) > .3) return Sight.Hidden;
    var k = Looks(h, row, seat, line) / (5 * eyes.Minutes);
    return k >= Ease ? Sight.Clear : k >= 1 ? Sight.Hard : Sight.Lost;
}
```

`Looks` is the height of a small letter in minutes of arc. Five is the limit of 20/20 sight.

**The seat is a camera** (`src/Backrow/Views/ViewCanvas.cs`)

```csharp
protected override void RenderOverride(SKCanvas c, Size area)
{
    // ...
    // A camera at the eye, turned to the middle of the screen.
    double top = hall.Bottom + hall.ScreenHeight, half = hall.Screen / 2;
    var f = Unit(-_eye.X, (hall.Bottom + top) / 2 - _eye.Y, -_eye.Z);
    // ...
    // The eye loses detail smaller than so many minutes of arc; on this picture that is so many pixels.
    var blur = (float)(BlurPerDetail * _detail * Minute * zoom);
    using (var lost = SKImageFilter.CreateBlur(blur, blur))
```

**In the page** (`src/Backrow/MainPage.xaml`)

```xml
<Grid x:Name="ViewHands" Grid.Row="1" Background="Transparent" Margin="10,0">
  <v:ViewCanvas x:Name="Sees" AutomationProperties.AutomationId="Sees"
                AutomationProperties.Name="The slide as this seat sees it, with the heads in front" />
</Grid>
```

**The project** (`src/Backrow/Backrow.csproj`, SDK version in `global.json`: `"Uno.Sdk": "7.0.22"`)

```xml
<Project Sdk="Uno.Sdk">
  <PropertyGroup>
    <TargetFrameworks>net10.0-browserwasm;net10.0-desktop</TargetFrameworks>
    <UnoSingleProject>true</UnoSingleProject>
```

AI tools so far: Claude Code with Claude Opus 5.6, Uno Platform docs MCP.
