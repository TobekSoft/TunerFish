using System.Runtime.InteropServices;
using TunerFish.Resources;
using TunerFish.Services;
using TunerFish.ViewModels;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;

namespace TunerFish.Views;

/// <summary>
/// About → Report a problem (with the anonymised log to copy) or Suggest a feature: opens a GitHub issue
/// or an email, filled in with a few questions and what the app runs on. The user writes and sends it.
/// </summary>
public partial class ReportWindow : Window
{
    // The XAML previewer needs a parameterless constructor.
    public ReportWindow() : this(true, null, null) { }

    /// <param name="problem">Report a problem (with the log), or Suggest a feature.</param>
    /// <param name="mpvVersion">libmpv's version string, or null if it isn't available.</param>
    /// <param name="userName">The Jellyfin user name, replaced in the log.</param>
    public ReportWindow(bool problem, string? mpvVersion, string? userName)
    {
        InitializeComponent();

        Title = problem ? Strings.Report_Title_Problem : Strings.Report_Title_Suggestion;
        IntroText.Text = problem ? Strings.Report_Text_Problem : Strings.Report_Text_Suggestion;
        LogPanel.IsVisible = problem;
        if (problem)
        {
            var log = AppLog.Anonymise(AppLogFile.NewestText(), userName,
                                       Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));
            LogBox.Text = log.Length == 0 ? Strings.Report_Text_NoLog : log;
            LogBox.CaretIndex = LogBox.Text.Length; // the newest lines in view
            CopyButton.IsEnabled = log.Length > 0;
            CopyButton.Click += async (_, _) =>
            {
                if (Clipboard is null) return;
                await Clipboard.SetTextAsync(log);
                CopyButton.Content = Strings.Report_Button_Copied;
            };
        }

        // Technical details, so not translated: what the app runs on.
        var system = $"{AppInfo.Name} {AppInfo.Version} · {RuntimeInformation.OSDescription} · .NET {Environment.Version} · {mpvVersion ?? "no libmpv"}";
        GitHubButton.Click += async (_, _) => await OpenAsync(Report.GitHubIssue(problem, AppInfo.Name, AppInfo.Version, system));
        EmailButton.Click += async (_, _) => await OpenAsync(Report.MailTo(problem, AppInfo.Name, AppInfo.Version, system));

        CloseButton.Click += (_, _) => Close();
        KeyDown += (_, e) =>
        {
            if (e.Key != Key.Escape) return;
            Close();
            e.Handled = true;
        };
    }

    /// <summary>Opens the link in the browser or mail app; says where to write if nothing opens it.</summary>
    private async Task OpenAsync(Uri uri)
    {
        var opened = false;
        try { opened = await Launcher.LaunchUriAsync(uri); }
        catch (Exception ex) { AppLogFile.Write(LogArea.App, $"Couldn't open {uri.Scheme} link: {ex.Message}"); }
        ErrorText.Text = Words.Format(Strings.Report_Error_NotOpened, Report.Email);
        ErrorText.IsVisible = !opened;
    }
}
