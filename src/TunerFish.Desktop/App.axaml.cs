using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using TunerFish.Services;
using TunerFish.Views;

namespace TunerFish;

public partial class App : Application
{
    /// <summary>The splash goes once the library has loaded, but no sooner than this (no flash) and no later than the cap.</summary>
    private static readonly TimeSpan SplashAtLeast = TimeSpan.FromSeconds(1), SplashAtMost = TimeSpan.FromSeconds(8);

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            // One store for the app: loading moves an unreadable file aside, and the main window's view model
            // still sees that (LoadFailure) when it loads again.
            var store = new SettingsStore();
            var settings = store.Load();
            MainWindow.ApplyTheme(Enum.TryParse<ThemeMode>(settings.Theme, out var theme) ? theme : ThemeMode.System);
            var offer = settings.CrashToShare && settings.OfferCrashReports;

            var splash = new SplashWindow(offer);
            desktop.MainWindow = splash;
            splash.Show();
            Dispatcher.UIThread.Post(async () => await StartAsync(desktop, splash, store, offer));
        }

        base.OnFrameworkInitializationCompleted();
    }

    private static async Task StartAsync(IClassicDesktopStyleApplicationLifetime desktop, SplashWindow splash, SettingsStore store, bool offer)
    {
        // After a crash the answer comes first, before the main window is even built: a crash while
        // building it can't take the offer with it.
        var report = offer && await splash.AnswerAsync();
        if (offer) splash.ShowConnecting();

        var main = new MainWindow(store);
        if (offer && splash.DontAskAgain) main.ViewModel.OfferCrashReports = false;
        if (report) await new ReportWindow(true, main.ViewModel.PlayerVersion, main.ViewModel.UserName).ShowDialog(splash);

        var start = main.StartAsync();
        await Task.WhenAll(Task.WhenAny(start, Task.Delay(SplashAtMost)), Task.Delay(SplashAtLeast));
        desktop.MainWindow = main;
        main.Show();
        splash.Close();
        await start;
    }
}
