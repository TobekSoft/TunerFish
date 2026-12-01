using System.Globalization;
using TunerFish.Services;
using TunerFish.ViewModels;

namespace TunerFish.Tests;

/// <summary>The app's wording of core's facts (Words), and plurals through ICU MessageFormat.</summary>
public class WordsTests
{
    private const string Tracks = "{n, plural, one {# track} other {# tracks}}";

    [Fact]
    public void Count_PicksTheEnglishForm()
    {
        using var _ = new UiCulture("en");
        Assert.Equal("1 track", Words.Count(Tracks, 1));
        Assert.Equal("12 tracks", Words.Count(Tracks, 12));
    }

    /// <summary>Why a library and not one/other keys: a translation can use its language's own forms (CLDR).</summary>
    [Fact]
    public void Count_UsesTheLanguagesOwnPluralForms()
    {
        using var _ = new UiCulture("pl");
        const string polish = "{n, plural, one {# utwór} few {# utwory} many {# utworów} other {# utworu}}";
        Assert.Equal("1 utwór", Words.Count(polish, 1));
        Assert.Equal("3 utwory", Words.Count(polish, 3));
        Assert.Equal("5 utworów", Words.Count(polish, 5));
    }

    [Fact]
    public void Count_TakesOtherValuesByName()
    {
        using var _ = new UiCulture("en");
        const string some = "{n, plural, one {{view}: {shown} of # album} other {{view}: {shown} of # albums}}";
        Assert.Equal("Favourites: 2 of 14 albums", Words.Count(some, 14, ("view", "Favourites"), ("shown", 2)));
        Assert.Equal("Matching: 1 of 1 album", Words.Count(some, 1, ("view", "Matching"), ("shown", 1)));
    }

    [Fact]
    public void Say_ShowsInTheUsersLanguage_AndLogsInEnglish()
    {
        using var _ = new UiCulture("en");
        var m = Words.Say(nameof(TunerFish.Resources.Strings.SignIn_Error_Failed), "timeout");
        Assert.Equal("Couldn't connect: timeout", m.Shown);
        Assert.Equal(m.Shown, m.Logged); // no translation yet: both are the neutral (English) text
    }

    [Fact]
    public void MatchNote_IsWorded_AlbumOrTrackAndAlbum_WithHowManyMore()
    {
        using var _ = new UiCulture("en");
        Assert.Equal("The Wall", new MatchNote("The Wall").Text());
        Assert.Equal("Breathe (The Dark Side of the Moon) +2", new MatchNote("The Dark Side of the Moon", "Breathe", 2).Text());
    }

    private sealed class UiCulture : IDisposable
    {
        private readonly CultureInfo _old = CultureInfo.CurrentUICulture;
        public UiCulture(string name) => CultureInfo.CurrentUICulture = new CultureInfo(name);
        public void Dispose() => CultureInfo.CurrentUICulture = _old;
    }
}
