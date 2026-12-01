using System.Globalization;
using Jeffijoe.MessageFormat;
using TunerFish.Resources;
using TunerFish.Services;

namespace TunerFish.ViewModels;

/// <summary>
/// The services give facts (a view, a match, a count); these give the words, from Strings.resx, so they
/// can be translated. One place for each, so the app never words a fact two ways.
/// </summary>
public static class Words
{
    /// <summary>
    /// A string with a count, in ICU MessageFormat ("{n, plural, one {# track} other {# tracks}}"): the language's
    /// own plural forms. Other values go in by name ("{view}: {shown} of # albums").
    /// </summary>
    public static string Count(string pattern, long n, params (string Name, object? Value)[] more)
    {
        var args = new Dictionary<string, object?> { ["n"] = n };
        foreach (var (name, value) in more) args[name] = value;
        return MessageFormatter.Format(pattern, args, CultureInfo.CurrentUICulture);
    }

    /// <summary>A plain string with placeholders, formatted for the user's culture.</summary>
    public static string Format(string pattern, params object?[] args) => string.Format(CultureInfo.CurrentCulture, pattern, args);

    /// <summary>A message shown to the user and also logged: shown in their language, logged in English (the log is for bug reports).</summary>
    public readonly record struct Message(string Shown, string Logged);

    /// <summary>The <see cref="Message"/> for a Strings key (pass <c>nameof(Strings.Key)</c>), with its placeholders filled in.</summary>
    public static Message Say(string key, params object?[] args)
    {
        string Text(CultureInfo c) => Strings.ResourceManager.GetString(key, c) ?? key;
        return new(string.Format(CultureInfo.CurrentCulture, Text(CultureInfo.CurrentUICulture), args),
                   string.Format(CultureInfo.InvariantCulture, Text(CultureInfo.InvariantCulture), args));
    }

    /// <summary>A view's name: "Library", "Favourites", "Recently played", ...</summary>
    public static string Name(this LibraryView view) => view switch
    {
        LibraryView.Library => Strings.View_Name_Library,
        LibraryView.Favourites => Strings.View_Name_Favourites,
        LibraryView.Liked => Strings.View_Name_Liked,
        LibraryView.RecentlyPlayed => Strings.View_Name_RecentlyPlayed,
        LibraryView.MostPlayed => Strings.View_Name_MostPlayed,
        LibraryView.Hidden => Strings.View_Name_Hidden,
        _ => view.ToString(),
    };

    /// <summary>What matched, under an artist: "The Wall", "Breathe (The Dark Side of the Moon) +2".</summary>
    public static string Text(this MatchNote note)
    {
        var first = note.Track is null ? note.Album : Format(Strings.Search_Note_Track, note.Track, note.Album);
        return note.More == 0 ? first : Format(Strings.Search_Note_More, first, note.More);
    }
}
