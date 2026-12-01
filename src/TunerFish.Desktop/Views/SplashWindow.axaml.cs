using TunerFish.Resources;
using TunerFish.ViewModels;
using Avalonia.Controls;
using Avalonia.Threading;

namespace TunerFish.Views;

/// <summary>
/// The splash: "Connecting to Jellyfin…" while the library loads behind it. After a crash it first offers
/// to report it, and waits for Report or Continue (<see cref="AnswerAsync"/>).
/// </summary>
public partial class SplashWindow : Window
{
    private readonly DispatcherTimer _dots = new() { Interval = TimeSpan.FromMilliseconds(400) };
    private readonly TaskCompletionSource<bool> _answer = new();

    // The XAML previewer needs a parameterless constructor.
    public SplashWindow() : this(false) { }

    /// <param name="offerCrashReport">The app crashed last time and the user hasn't said Don't ask again.</param>
    public SplashWindow(bool offerCrashReport)
    {
        InitializeComponent();
        Title = AppInfo.Name;
        NameText.Text = AppInfo.Name;

        var n = 0;
        _dots.Tick += (_, _) => DotsText.Text = new string('.', n = (n + 1) % 4);
        Closed += (_, _) => _dots.Stop();

        if (offerCrashReport)
        {
            CrashText.Text = Words.Format(Strings.Crash_Notice_Text, AppInfo.Name);
            ContinueButton.Content = Words.Format(Strings.Crash_Button_Continue, AppInfo.Name);
            ConnectingPanel.IsVisible = false;
            CrashPanel.IsVisible = true;
            // It waits for an answer, so it mustn't sit on top of everything, and it must be findable.
            ShowInTaskbar = true;
            ReportButton.Click += (_, _) => _answer.TrySetResult(true);
            ContinueButton.Click += (_, _) => _answer.TrySetResult(false);
        }
        else
        {
            ShowInTaskbar = false;
            Topmost = true;
            _dots.Start();
        }
    }

    /// <summary>After a crash: true for Report, false for Continue.</summary>
    public Task<bool> AnswerAsync() => _answer.Task;

    /// <summary>The crash offer's Don't ask again.</summary>
    public bool DontAskAgain => DontAskBox.IsChecked == true;

    /// <summary>Back to the normal start once the crash offer is answered: connecting, while the library loads.</summary>
    public void ShowConnecting()
    {
        CrashPanel.IsVisible = false;
        ConnectingPanel.IsVisible = true;
        _dots.Start();
    }
}
