using TunerFish.Resources;
using TunerFish.ViewModels;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;

namespace TunerFish.Views;

public partial class AboutWindow : Window
{
    // The XAML previewer needs a parameterless constructor.
    public AboutWindow() : this(null, null) { }

    /// <param name="mpvVersion">libmpv's version string (e.g. "mpv 0.37.0"), or null if it isn't available.</param>
    /// <param name="userName">The Jellyfin user name, replaced in the log for Report a problem.</param>
    public AboutWindow(string? mpvVersion, string? userName)
    {
        InitializeComponent();

        Title = Words.Format(Strings.About_Title, AppInfo.Name);
        NameText.Text = AppInfo.Name;
        VersionText.Text = Words.Format(Strings.About_Text_Version, AppInfo.Version);
        DescriptionText.Text = Strings.About_Text_Description;
        CreditText.Text = Strings.About_Text_Credit;
        CopyrightText.Text = Strings.About_Text_Copyright;
        var avalonia = AppInfo.VersionOf(typeof(AvaloniaObject).Assembly);
        var mpv = mpvVersion is null ? Strings.About_Text_MpvMissing : Words.Format(Strings.About_Text_Mpv, mpvVersion);
        CreditsText.Text = Words.Format(Strings.About_Text_BuiltWith, avalonia, mpv);

        ReportButton.Click += async (_, _) => await new ReportWindow(true, mpvVersion, userName).ShowDialog(this);
        SuggestButton.Click += async (_, _) => await new ReportWindow(false, mpvVersion, userName).ShowDialog(this);
        CloseButton.Click += (_, _) => Close();
        KeyDown += (_, e) =>
        {
            if (e.Key != Key.Escape) return;
            Close();
            e.Handled = true;
        };
    }
}
