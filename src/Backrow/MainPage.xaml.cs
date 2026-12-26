using Windows.ApplicationModel.DataTransfer;
using Windows.Storage;
using Windows.Storage.Pickers;

namespace Backrow;

public sealed partial class MainPage : Page
{
    private const string Last = "card";
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(33) };
    private readonly System.Diagnostics.Stopwatch _clock = System.Diagnostics.Stopwatch.StartNew();
    private double _then;

    public MainPage()
    {
        Vm = new SeatViewModel(Link.Incoming, ApplicationData.Current.LocalSettings.Values[Last] as string);
        InitializeComponent();
        Sees.Attach(Vm);
        Sees.ListenOn(ViewHands);
        Plan.Attach(Vm);
        Plan.ListenOn(SeatsHands);
        ShowEyes();
        Vm.Kept += () => ApplicationData.Current.LocalSettings.Values[Last] = Vm.Code;
        _timer.Tick += (_, _) =>
        {
            var now = _clock.Elapsed.TotalSeconds;
            Sees.Tick(Math.Min(.1, now - _then));
            _then = now;
        };
        Loaded += (_, _) => _timer.Start();
        Unloaded += (_, _) => _timer.Stop();
    }

    public SeatViewModel Vm { get; }

    private Visibility Filled(string t) => t.Length > 0 ? Visibility.Visible : Visibility.Collapsed;

    private void ShowEyes() => new[] { Eyes0, Eyes1, Eyes2 }[Vm.EyesIndex].IsChecked = true;

    private void OnEyes(object sender, RoutedEventArgs e) => Vm.EyesIndex = int.Parse((string)((FrameworkElement)sender).Tag);

    private void OnLeaf(object sender, RoutedEventArgs e)
    {
        if (SharePage is null) return; // the page is still being built
        SlidePage.Visibility = SlideLeaf.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        RoomPage.Visibility = RoomLeaf.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        SharePage.Visibility = ShareLeaf.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
    }

    private void OnSample(object sender, RoutedEventArgs e) => Vm.Show(((MenuFlyoutItem)sender).Text);

    private void OnRoom(object sender, RoutedEventArgs e) => Vm.Enter((string)((Button)sender).Content);

    private async void OnPicture(object sender, RoutedEventArgs e)
    {
        var picker = new FileOpenPicker { SuggestedStartLocation = PickerLocationId.PicturesLibrary };
        foreach (var kind in new[] { ".png", ".jpg", ".jpeg", ".webp" }) picker.FileTypeFilter.Add(kind);
        if (await picker.PickSingleFileAsync() is not { } file) return;
        using var stream = await file.OpenStreamForReadAsync();
        using var bytes = new MemoryStream();
        await stream.CopyToAsync(bytes);
        if (SKImage.FromEncodedData(bytes.ToArray()) is { } image) Vm.Show(image);
    }

    private void OnCopy(object sender, RoutedEventArgs e)
    {
        var data = new DataPackage();
        data.SetText(LinkBox.Text = Link.Around(Vm.Code));
        Clipboard.SetContent(data);
        Vm.Shared = "Copied.";
    }

    private void OnOpen(object sender, RoutedEventArgs e)
    {
        var ok = Vm.Open(LinkBox.Text);
        if (ok) ShowEyes();
        Vm.Shared = ok ? "Opened." : "This is not a Back Row link. Copy the whole address and try again.";
    }
}
