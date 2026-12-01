# TunerFish

Album-first desktop music player for a Jellyfin server. Browse album artist (A–Z) → albums
(by title or year) → click to play the whole album. Jellyfin owns the library (scanning, tags,
artwork, streaming); this app never reads or writes the music files (see
the read-only rule below).

Developed on Linux Mint with .NET 10, Avalonia 12 and JetBrains Rider.

## Commands

```bash
dotnet build TunerFish.sln                          # build everything
dotnet run --project src/TunerFish.Desktop          # run the app
dotnet test TunerFish.sln                           # all tests (playback tests skip if libmpv2 is missing)
dotnet test TunerFish.sln --filter "Category!=Integration"   # skip the real-libmpv tests
dotnet list package --outdated                       # check for NuGet updates
```

Runtime dependency: `libmpv2` (system package). Without it the app runs but can't play. On Windows,
`artifacts/libmpv/libmpv-2.dll` (not in Git) is copied beside builds and test runs, but not into publish (the installer adds it).

## Layout

```
src/TunerFish.Core/       All behaviour. NO Avalonia or other UI packages, ever.
  Models/                  Jellyfin API response shapes
  Services/                JellyfinClient, MpvPlayer (libmpv P/Invoke), CoverCache, SettingsStore,
                           PlayReporter (play history: start/progress/stop reports to Jellyfin),
                           SortOrder (sort key = Jellyfin's SortName, plain-letter comparer, jump-bar groups),
                           Marks (heart / like / hide on artists and albums), LibraryViews (the views + PlayHistory),
                           Discovery (finding the server on the home network at sign-in),
                           Tone (bass and treble: levels, labels, mpv's af string),
                           Search (the search box: SearchScope, hits, narrowing the artist list),
                           QueueStore (the queue kept across restarts, SQLite),
                           AppPaths (every file's folder, per OS), AppLog (LogArea, keeping secrets out of the log,
                           anonymising it for reports), Report (the GitHub and email links)
  ViewModels/              MainViewModel (all app logic), row VMs, TrackColumns, tiny MVVM base,
                           Words (the services' facts in words, from Strings.resx; plurals)
  Resources/Strings.resx   Every user-facing string; the build generates TunerFish.Resources.Strings
src/TunerFish.Desktop/    Avalonia UI only: App (start, splash), Program (crash handler), AppInfo, AppLogFile (Serilog),
                           Views/MainWindow, Views/SplashWindow, Views/AboutWindow, Views/ReportWindow
  AppInfo.cs               The ONE place for the display name, version (csproj <Version>), WM_CLASS (About's texts: Strings.resx)
  Assets/                  PNGs only, embedded as avares://TunerFish/Assets/...
    icon/                  tunerfish-{16..512}.png: window icon (256) and, via install.sh, the icon theme
    logo/                  tunerfish-logo-512.png: sign-in screen (160 px) and About window (192 px)
  tunerfish.ico            Windows exe icon (ApplicationIcon), packed from Assets/icon by branding/make-ico.py
branding/                 SVG masters (tunerfish.svg, tunerfish-logo.svg) + spare logo PNG exports + make-ico.py. Not built.
  tunerfish.desktop         Launcher: Icon=tunerfish, StartupWMClass=tunerfish. install.sh rewrites Exec=.
install.sh / uninstall.sh Per-user install to ~/.local/opt/tunerfish + hicolor icons + launcher (no sudo); from source or the tarball
package-deb.sh            .deb into artifacts/: self-contained in /usr/lib/tunerfish, Depends: libmpv2 (never bundled)
package-tar.sh            .tar.gz into artifacts/ for other distros: self-contained app/ + icons + install.sh (installs app/ as is)
THIRD-PARTY-NOTICES.md    Licences of what the packages bundle (.NET runtime, NuGet packages); full texts in licenses/. Both ship
installer/tunerfish.iss   Inno Setup (built on Windows): per-user setup into artifacts/, bundles artifacts/libmpv/libmpv-2.dll
docs/testing-on-both-systems.md   What to check on the other system, by what a change touches
tests/TunerFish.Tests/    xUnit v3: fake Jellyfin HTTP server fixture + real silent libmpv
  Support/                 FakeJellyfinServer, TestMedia (WAV tones + PNG made in code), TempDir,
                           VmHarness, Wait.UntilAsync, the "Audio engine" collection
```

The split is deliberate: anything testable goes in Core, and the Desktop project stays a thin
skin. Core gets UI-specific things through injection (e.g. the image decoder is a
`Func<string,int,object?>` passed to `MainViewModel`). Keep it that way.

## Rules

- **Linux first; Windows possibly; macOS left possible for others.** The owner runs Linux only, might add Windows
  for a public release, and has no Mac, but a macOS port mustn't need a fork. So per-OS choices live in one place:
  folders in `AppPaths` (Linux: XDG, as tested; Windows and macOS untested), libmpv's file names in `MpvPlayer`,
  and opening files or folders through Avalonia's `Launcher`, never `xdg-open`. Packaging (`install.sh` etc.) is per OS.
- **Built for use at home, where the server is always reachable** (decided 2026-11-08). Features are
  built or not on that basis: no offline listening (downloads, an offline source, plays or marks kept to
  send later) and no new work for being away from home. Offline and away is the phone's job (the Android
  app has downloads), so these count as platform-specific, not parity gaps. What's built stays: several
  server addresses (`ServerUrls`) and reconnecting on a network change, which cost nothing at home.
  Replaces the open question "offline on the laptop" (2026-10-25: online-only for now, since NetBird
  covers being away). Revisit if users ask for it.
- **Every user-facing string lives in `Resources/Strings.resx` (Core), never in code or AXAML** (i18n from day one,
  a Tobeksoft policy; translations left to the community, e.g. Weblate, when someone offers). Keys are
  `Area_Kind_Name`. C# uses `Strings.Key`, AXAML `{x:Static res:Strings.Key}` (the build generates
  the public class; no service or markup extension, since there are no plugins).
  Strings with a count are ICU MessageFormat (`{n, plural, one {# track} other {# tracks}}`) through `Words.Count`
  (MessageFormat.NET, CLDR rules, so a language's own forms need no code); the rest are `string.Format` through
  `Words.Format`. Sizes and dates go through the culture. Core's services return facts (titles, numbers, states),
  never sentences; the ViewModels, also in Core, do the wording, one place per fact (`Words`). The app log stays
  English (it's for bug reports): a message both shown and logged goes through `Words.Say(nameof(Strings.Key), ...)`
  and `Fail`, shown in the user's language and logged from the neutral (English) `.resx`. Technical reasons passed
  through into a message (an exception's text) stay as they come. Same rule as the
  Android app's (`strings.xml`, `ui/Words.kt`).
- **The library is read-only; your own user data isn't.** TunerFish never changes the music files,
  their tags (ID3 etc.), artwork or any library metadata, and keeps sort data out of it too. It may
  write the signed-in user's own Jellyfin user data: favourites, played/unplayed, play counts and
  playback reports. That data is per user and kept apart from the library. Agreed 2026-10-24. Written
  so far: playback reports (`PlayReporter`) and marks.
- **Plays are reported to Jellyfin** (`PlayReporter`, fed by `Tick`: start when a track actually
  plays, progress on pause/resume/seek and every 10 s, stop where it was when playback moves on,
  the queue ends, you sign out or the app closes), so the server keeps the user's play counts and
  last played; it decides what counts as played. Reports go one at a time, in order; a failed one is
  dropped (the desktop only plays while it can reach the server; the phone keeps offline plays).
- **Marks, on artists and albums only, never tracks** (`Marks`, a port of the Android app's `Marks.kt`, tests
  mirrored in `MarksTests`): heart = Jellyfin's `IsFavorite` (a perennial favourite); thumbs up = `Likes` true
  (into it now); thumbs down = `Likes` false (hidden: out of the way, never a delete). `Likes` is one field, so
  liked and hidden exclude each other. Right-click an artist or album for the menu; the album's heart and thumbs
  are also beside Add to queue. `MainViewModel.SetMarksAsync` shows a change at once and sends it (one at a time,
  in order); if the server refuses or can't be reached, the change is undone and the status bar says so. No
  offline store, unlike Android: the desktop works only while it can reach the server. Hidden things are left
  out unless **Show hidden** (`ShowHidden`, the Android key) is on.
- **Views** (`LibraryView`, the chooser above the artist filter; not saved, the app opens on Library): Favourites,
  Liked and Hidden filter the artist list (`LibraryViews.Filter`): a marked artist is listed with all its albums
  (even ones added later), an artist with marked albums with only those, and a hidden artist hides all its albums
  (unless Show hidden). The album pane lists the shown marked albums from across the library, filed by artist then
  title; picking an artist shows the view's albums of it, under "Favourites: 2 of 14 albums" with **Show all**
  (`ShowAllAlbums`, off again for the next artist), and "‹ view" goes back. The search box narrows a view too.
  Recently played and Most played list albums only (top 100), from the user's played tracks (`filters=IsPlayed`,
  up to 2000): an album's latest play, or its plays through as a whole (`PlayHistory.Most`). Jellyfin's
  `filters=Dislikes` matches everything not liked, so Hidden reads every album and picks out `Likes` false.
  Same rules as the Android app's `Views.kt` (`LibraryViewsTests` mirrors its tests); change both or neither.
- **Search** (`Search`, the box above the artist list, `MainViewModel.ArtistFilter`): scope buttons Artists · Albums ·
  Tracks, any combination, at least one on (`FilterScope`, words, default `Artists Albums`: the Android key). Album-first:
  the results are the artist list (`Search.Narrow`). A name match keeps what the list shows of the artist; an album or
  track match keeps only those albums, with a note under the name ("Breathe (The Dark Side of the Moon) +2") and
  "Matching: 1 of 6 albums" with **Show all** on its albums. Matching (`Search.Matches`) ignores case and accents, and symbols count left out or read as letters
  (`!` i, `$` s, `@` a: "pink" finds P!nk), never digits. Artist names filter as you type; titles from 2 letters,
  300 ms after typing stops, through Jellyfin's `searchTerm` (one request per type, `limit=300`). Inside a view by
  marks it searches only that view; from a played view it goes to the Library. Hidden albums stay out unless Show
  hidden. An artist filtered out while picked keeps its albums showing. Same rules as the Android app's `Search.kt`
  (`SearchTests` mirrors its tests); change both or neither.
- **Bass and treble** (`Tone`, settings `Bass`/`Treble`, the Android keys): whole dB, ±12, 0 = flat; a low
  shelf at 100 Hz and a high shelf at 10 kHz (RBJ, slope 1), the same as the Android app's `Tone.kt`. The
  phone computes the filters itself; the desktop asks mpv for ffmpeg's `bass`/`treble` through `af`
  (`MpvPlayer.SetTone`), never the system equaliser. Flat means no filter at all. Change both or neither.
- **Versions: the same MAJOR.MINOR on both apps means the same shared features** (decided 2026-11-12; from
  1.0.0, while 0.9.x counts on as before). The two apps' features overlap like a Venn diagram: what both have, and
  what only one has because of its platform. **Major**, in both apps: a breaking change (needs a newer Jellyfin,
  drops a platform or OS version, settings or the saved queue can't go back, a feature removed). **Minor**, in both
  apps with the same number: a shared feature added or changed. **Patch**, in that app only: a fix, or a
  platform-only feature released on its own (its release notes list it under "New on the desktop"; a big one waits
  for the next minor, and one released with a planned version rides that version's minor). So desktop 1.3.2 beside
  Android 1.3.0 is normal: the patch number is each app's own.
  - **A patch is built from its release, not `main`, when `main` already holds work for the next minor:** a
    `1.3-patches` branch from the tag `v1.3.0`, the fixes committed on it, the patch released from there, and each
    change merged into `main` too.
  - Each release is tagged (`v1.3.0`) on the branch it's built from.
  - Same rule as the Android app's; change both or neither.
- **The queue is kept across restarts** (Android 0.9.0): the entries in `QueueStore` (`~/.local/share/TunerFish/tunerfish.db`,
  table `queue_item`), the place in settings (`QueueIndex`, `QueuePositionMs`: the Android keys). Saved in `Tick` after a
  change and in `Dispose`; put back on start (and on signing in again to the same server), paused at the same track and
  time; signing out empties it. Never store stream or cover URLs: they hold one server address. **Clear queue on exit**
  (`ClearQueueOnExit`) throws the saved queue away on the next start. Schema migrations go through `PRAGMA user_version`
  (1 was the retired sort-name table, left in place unused; 2 added `queue_item`).
- **App log** (Android 0.9.11): what helps with a bug report goes in daily files, a month kept (`AppLogFile`,
  Serilog, `~/.local/state/TunerFish/logs`): starts (version, OS, .NET, libmpv), sign-in and sign-out, address
  changes (`JellyfinClient.OnConnect`), everything the status bar reports as a problem (`MainViewModel.Fail`),
  tracks mpv couldn't play (`MpvPlayer.PlaybackFailed`), play reports the server didn't take, and crashes with
  their stack trace (`Program.OnCrash` → `MainViewModel.NoteCrash`; `CrashToShare`, the Android key: the next start
  offers to report it on the splash, see Splash below). Every message goes through
  `AppLog.Clean` (a port of Android's `AppLog.kt`, `AppLogTests` mirrors its tests), which strips the token and
  passwords. Menu → Open log folder. Unlike the phone (a table with Share), files on purpose: a desktop user can
  read, grep and attach them, and a crash can't take the log with it.
- **Report a problem / Suggest a feature** (About; `Services/Report.cs`, `Views/ReportWindow`; decided 2026-11-08):
  two links, **Open on GitHub** (public, needs an account) and **Write email** (`tunerfish@tobeksoft.com`, private),
  each filled in with the subject ("TunerFish 0.9.11 (Desktop): problem"), Android's three questions (one for a
  suggestion) and what it runs on (version, OS, .NET, libmpv). Report a problem also shows the newest 1000 log lines,
  anonymised (`AppLog.Anonymise`: server addresses → `<address 1>`… numbered by first appearance, the user name →
  `<user>`, the home folder → `~`; titles stay, they're often the clue), with **Copy log**; the user pastes it in.
  The log is never in the link and never attached: GitHub's links are short, `mailto:` can't carry a file, and
  `xdg-email` or the desktop portal attach one only for Thunderbird (most mail apps now ignore `attach=` for
  security), so pasting is the one way that works with every mail app and webmail, and the user sees exactly what
  goes. The app never sends anything itself. The Android app does the same (it used to attach the log).
- **Dialogs come in three tiers** (shared by all Tobeksoft apps): 1, the app handles it quietly
  (a default, a setting, a status line); 2, dismissable with Don't ask again (a setting); 3, not dismissable, when
  going ahead destroys data, spends money or can't be undone. Dialogs the user opens (About, Report a problem,
  Suggest a feature) aren't in the tiers. Every tier 2 and 3 dialog is listed here; adding one means adding it to
  this list:
  - The crash offer on the splash (start after a crash): 2. Some users always report and some never will; a line
    in the window was too easy to miss. Don't ask again = Options → **Offer to report crashes**
    (`OfferCrashReports`, on by default).
- **Splash** (`Views/SplashWindow`, `App.StartAsync`; decided 2026-11-08): a borderless window,
  centred, logo and "Connecting to Jellyfin…" while the main window is built and the library loads behind it. It
  goes as soon as `StartAsync` is done (signed in and the artists loaded, or the sign-in screen ready), at least 1 s
  so it doesn't flash, at most 8 s; no fixed hold. After a crash it shows a warning banner first, "TunerFish closed
  unexpectedly last time. Reporting it helps fix it.", with **Report** (Report a problem, over the splash),
  **Continue to TunerFish** and **Don't ask again**, and waits for an answer before the main window is even built,
  so a crash while building it can't take the offer with it. Android keeps its snackbar: on a phone it's noticed.
  App loads the settings once (`SettingsStore`) and hands the same store to the main window, so an unreadable file
  moved aside is still reported.
- **Run `dotnet test TunerFish.sln` after any change to Core.** Everything must pass. Add a test
  for new behaviour, in the test class for the thing it exercises. Bug fixes are test-first where the
  bug can be tested: a test that fails because of it, then the fix.
- **Test conventions.** Anything that writes files uses its own `TempDir` (or `VmHarness`, which
  owns one); nothing may touch the real `~/.config`, `~/.cache` or `~/.local/share` TunerFish
  folders, so always pass explicit paths to `SettingsStore`, `CoverCache` and `QueueStore` (`VmHarness` does).
  Anything that creates an `MpvPlayer`, including every `MainViewModel`, goes in
  `[Collection(AudioEngineCollection.Name)]` (not parallel). Tests that need real playback call
  `LibMpv.SkipIfUnavailable()` first and carry `[Trait("Category", "Integration")]`. Poll with
  `Wait.UntilAsync`, never a bare `Task.Delay`. Test media is generated in code; don't add files.
  Per-OS code (an `OperatingSystem.Is...` branch) gets its own tests: testable from any system by passing the OS in
  (`AppPaths.For`), or run on its system and skipped elsewhere with a reason (`Assert.SkipUnless`/`SkipWhen`,
  as in `MpvPlayerTests`, `SettingsStoreTests`); see `docs/testing-on-both-systems.md`.
  `FakeJellyfinServer` keeps the user's marks and plays (`SetMarks`, `SetPlays`, `MarksOf`); `VmHarness` clears
  them at the start of each test, so tests in the shared collection don't see each other's.
  **No tests against a real Jellyfin** (decided 2026-11-08): the app uses a small, stable part of its API and each
  release is tried on the real server. When real Jellyfin turns out to behave differently,
  make `FakeJellyfinServer` behave the same and add a test. Revisit if Jellyfin updates start breaking things.
- **xUnit runs through VSTest.** The test project uses `xunit.v3.mtp-off` + `xunit.runner.visualstudio`
  + `Microsoft.NET.Test.Sdk`. Plain `xunit.v3` 4.x switches to Microsoft.Testing.Platform, which the
  .NET 10 SDK rejects under classic `dotnet test`. Don't swap it back without also opting the repo
  into the new `dotnet test` in `global.json`.
- **UI changes can't be unit tested.** Build, run the app, and describe what you checked.
- **Settings are stored as words, never numbers.** Enums are persisted with `.ToString()` and
  read back with `Enum.TryParse` plus a default. An unrecognised value must reset only that one
  setting. Never let one bad value wipe the whole settings file. Add new settings to
  `AppSettings` with a sensible default; never rename or reuse existing keys.
- **Filing follows Jellyfin's SortName** for album artists and album titles (it already drops leading
  articles; exceptions are set in Jellyfin's metadata editor). TunerFish never writes sort data to the
  server and keeps no sort data of its own. The key is `SortOrder.KeyFor` (SortName, else the name),
  and the list is ordered client-side with `SortOrder.Comparer`, not in the order the server returns.
  The comparer applies the plain-letter rule: accents ignored (É → E, plus a table for ß, Æ, Ø, ...),
  then symbols < digits < letters, position by position, so each A–Z jump-bar group (`SortOrder.GroupOf`:
  "#" or A–Z) is one unbroken block. The Android app ([TunerFishAndroid](https://github.com/TobekSoft/TunerFishAndroid), `core/.../SortOrder.kt`, with
  the filing tests ported case for case) must reproduce it exactly; change both or neither.
  Non-Latin scripts count as symbols (not supported). Display names are never altered. The old article settings (`IgnoreArticles`, `SortArticles`,
  `IgnoreArticlesInAlbumTitles`) are retired keys: never reuse them.
- **Track column keys in `TrackColumns.All` are persisted.** Never rename a key. To add a column:
  property on `TrackVm`, fill it in `TrackVm.From`, one line in `TrackColumns.All`.
- **Package versions live only in `Directory.Packages.props`** (central package management). A package added, removed or
  upgraded is also updated in `THIRD-PARTY-NOTICES.md` (its last section says how).
  Projects reference packages without versions. Bump all core Avalonia packages via the
  `AvaloniaVersion` property. NuGet source is nuget.org only (`nuget.config`).
- **The mpv playlist mirrors `MainViewModel.Queue` entry for entry.** Every queue change goes through
  a `MainViewModel` method that makes the same change in `MpvPlayer` (append, remove, move, clear), and
  `Tick` maps mpv's `playlist-pos` straight to `Queue[pos]`. Never touch one without the other.
- **Bindings are reflection bindings** (`AvaloniaUseCompiledBindingsByDefault=false`), because
  some VM properties are `object` (cover bitmaps). Binding typos fail silently at runtime, so
  check names against the view model.
- **The display name lives only in `AppInfo.Name`** (Desktop). Core receives it as `MainViewModel`'s
  `appName` (window title, mpv's audio-client-name, Jellyfin's Client=). Don't hard-code "TunerFish" in
  anything user-visible. Exceptions on purpose: data folder names (`~/.config/TunerFish` etc.), namespaces,
  the executable name, and `Name=` in `tunerfish.desktop` (change that one by hand on a rename).
- **Artwork:** edit the SVGs in `branding/`, then re-export PNGs into `Assets/icon` and `Assets/logo`.
  Avalonia can't draw SVG; don't add an SVG package. Images use `RenderOptions.BitmapInterpolationMode="HighQuality"`.
- **WM_CLASS is fixed** to `AppInfo.WmClass` ("tunerfish") via `X11PlatformOptions` in `Program.cs`; it must
  equal `StartupWMClass` in `tunerfish.desktop` or Cinnamon's panel shows a generic icon. `xprop WM_CLASS`
  on the window reports `"TunerFish", "tunerfish"` (instance from the process name, class from us).
- **One server, several addresses** (`ServerUrls`, most preferred first, e.g. home LAN then NetBird for the
  laptop away from home; `ServerUrl` is kept equal to the first, for older files). Same token and user on all.
  An http address typed without a port (sign-in, Options → add an address) is also tried on 8096
  (`JellyfinClient.AddressesToTry`, as typed first, for web proxies on port 80); whichever answers as Jellyfin is
  saved, as on Android. The fields have a hint line under them that stays while typing.
  `JellyfinClient.ConnectAsync` probes `/System/Info/Public` on every address at once and uses the first in
  order that answers with the saved `ServerId`; the token is never sent to an address with a different id.
  A request that can't reach the server reconnects and retries once. A network change (NetworkChange event,
  acted on in `Tick`) reconnects too, and if the address changed the mpv playlist is reloaded entry for entry
  with the new URLs (`RepointPlaylistIfServerMoved`), same track, time and pause state.
- **Finding the server at sign-in** (`Discovery`, a port of Android's; the tests are mirrored): only on the
  sign-in screen with no address yet, once a run. Jellyfin's discovery broadcast (UDP 7359) first; if nothing
  answers in 1.5 s, `/System/Info/Public` on port 8096 at every address of the computer's network (at most its
  /24). The network is the first Ethernet or Wi-Fi interface that's up and has a gateway, so VPNs (NetBird,
  Tailscale) and Docker's bridges are skipped. One server found fills in the address unless something was
  typed; several are listed under the field to click. Typing always wins. Tests never search the network:
  the finder is passed to `MainViewModel` (`findServers`), and only the window passes the real one.
- **Commit messages: "Fix: what was wrong" for bug fixes, otherwise "Area: what changed"** (e.g. "Search box:
  chips show only while searching"). A light take on Conventional Commits: no other types, scopes, `!` or footers.
  Releases go out as squashed snapshots of the development history.
- **Never commit licences or tokens.** See Licences below.

## Paradigms

How the app behaves wherever the same kind of thing happens. These are one of the mental models users bring
("Don't thwart the user's expectations"; the others: what the app is, the platform, other players,
the words, the world), and the one the owner cares about most: a feature that works but behaves unlike its
neighbours is a defect. New UI follows these; say which one it
follows. If none fits, or the right answer breaks one, ask before building. A new pattern, once agreed, is
added here. The Android app keeps the same paradigms in its platform's form (long-press for right-click).

- **Click picks, double-click plays.** A single click selects (an artist shows its albums, an album its
  tracks); a double-click plays: an album from the start (replacing the queue), a track from there to the end
  of its album, a queue entry jumps to it. The one switch is Options → single click plays an album
  (`SingleClickPlaysAlbum`).
- **Right-click is the item's menu**, on every row: artists, albums, tracks and queue entries. Play comes
  first, then Add to queue (or Remove in the queue), then, after a separator, the marks (heart, thumbs up,
  hide). A menu only offers what that item can do: no marks on tracks, and no Play or Add to queue on artists
  (decided 2026-11-08): the app plays albums, listeners seldom go through an artist's catalogue album by album,
  and those who do tend to pick the order themselves, by adding albums one at a time.
- **Adding never plays.** Add to queue appends and never starts playback; into an empty queue the first
  track waits, paused. Only Play (or a double-click) replaces the queue and starts.
- **A narrowed list says so.** Whenever a list shows less than it could (a view, a search match), a line says
  "<why>: n of m albums" with **Show all** beside it, and Show all is off again for the next artist. Rows kept
  by a match carry a note saying what matched.
- **Marks show where the item is.** A set mark is a small icon on the row; the full controls are the
  right-click menu, plus the selected album's buttons beside Add to queue. A change shows at once and is
  undone if the server refuses it.
- **Removing is a ✕.** Anything the user can remove from a list has a ✕ on its row, with a tooltip (queue
  entries, server addresses); clearing a field is a ✕ in it. In the queue, Delete/Backspace also removes the
  selected entry and keeps a row selected, so several go in a row.
- **Problems go to the status bar** (`MainViewModel.Fail`, and so into the log), not a dialog. Dialogs follow
  the three tiers (above).
- **One menu, top right** (the ☰ button): Options, Columns, Open log folder, About, Sign out. Settings live in
  Options, never scattered through the window; small per-pane controls (album art size, tone) sit by their pane.
- **Every icon has a tooltip** saying what it does; a text that may be cut off has its full text as the tooltip.
- **Space and the media keys** play/pause, next and previous anywhere outside a text box.
- **Same words for the same thing**: one string per action wherever it appears (`Common_Item_Play`,
  `Common_Item_AddToQueue`, `Common_Tip_Remove`), never re-worded per pane.

## Licences

Kept outside the repo, in a `.licenses/` folder above it (can be shared by several solutions):

```
<parent folder>/.licenses/Licenses.props   Avalonia key (+ wiring)
<parent folder>/.licenses/sixlabors.lic    ImageSharp licence file
```

`Directory.Build.props` finds `.licenses/Licenses.props` by searching upward from the repo
(override with `DEV_LICENSES_DIR`). Template: `Licenses.props.example`. The build works without
it: core Avalonia (MIT) needs no key; the key is for Avalonia's licensed tooling. ImageSharp is not
currently used; if it's added (e.g. thumbnail generation), reference it from Core and the licence
file is picked up automatically.

## Jellyfin API notes

- Auth header: `Authorization: MediaBrowser Client="TunerFish", Device=..., DeviceId=..., Version=..., Token="..."`
- Use `/Items?userId=...` (not the older `/Users/{id}/Items`).
- Album artists: `/Artists/AlbumArtists`. Albums of an artist: `/Items?includeItemTypes=MusicAlbum&albumArtistIds=...`.
- Streams: `/Audio/{id}/stream?static=true&api_key=...` (original file; mpv decodes it).
- User data: `enableUserData=true` on artists, albums and tracks (`UserData`: `IsFavorite`, `Likes`, `PlayCount`,
  `LastPlayedDate`). Marks: `POST`/`DELETE /UserFavoriteItems/{id}?userId=`, `POST /UserItems/{id}/Rating?userId=&likes=`
  (`DELETE` clears).
- Covers: `/Items/{id}/Images/Primary?maxHeight=...&tag=...` (server resizes; cache key includes the tag).
- The owner tags compilations with the album name as Album Artist, so a compilation appears as
  its own "artist". Don't add special "Various Artists" handling that would break this.

## Avalonia 12 notes

- `TextBox.PlaceholderText` (not `Watermark`).
- The track grid uses the community `Avalonia.Controls.DataGrid`, whose development has stopped
  upstream. Its columns are built in code (`MainWindow.BuildTrackColumns`). If it ever breaks on
  an Avalonia update, replace it with a custom list rather than the paid TreeDataGrid.
