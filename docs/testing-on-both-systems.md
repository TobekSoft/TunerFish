# Testing on both systems

A change to code both Linux and Windows run is checked on both (CLAUDE.md, the commit rules). What to check
goes by what the change touches, from the table below, so the choice is a lookup
rather than a guess (decided 2026-11-12).

## Where differences come from

Our own code does the same on both systems, except in three places, and each needs a different kind of check:

1. **Our own per-OS code**: the `OperatingSystem.IsWindows()` (etc.) branches. Today: `AppPaths` (the folders),
   `MpvPlayer` (finding and loading libmpv), `SettingsStore` (the settings file readable by you only, except on
   Windows), and the "libmpv missing" message in `MainViewModel`. A branch runs only on its own system, so the
   other system's tests never reach it (the libmpv search path on Windows was one of these). **Per-OS code needs per-OS unit tests**, either:
   - testable from any system, by passing the OS in (`AppPaths.For(os, ...)`, `AppPathsTests`), or
   - run on its own system and skipped elsewhere with a reason (`Assert.SkipUnless(OperatingSystem.IsWindows(), ...)`
     in `MpvPlayerTests`, `Assert.SkipWhen(OperatingSystem.IsWindows(), ...)` in `SettingsStoreTests`).

   A skipped test only counts once it has run on its own system, so its results come from there.
2. **The frameworks and libraries underneath**: .NET (files, the network, loading native code), libmpv, SQLite
   and Avalonia, behaving differently on one system, or with a bug on one. Most likely right after an
   **upgrade**; otherwise only code that reaches those parts is at risk. We don't test these libraries themselves
   (that's their own tests' job); we test how our code works with them, as we test how our own layers work
   together. Those integration tests (`MpvPlayer` with the real libmpv, `QueueStore` with the real SQLite) and the
   app checks in the table are what catch a library behaving differently on one system.
3. **Appearance.** Avalonia draws the same controls everywhere, but fonts, text rendering and scaling come from
   the system. The likeliest difference of all, and only a person looking can judge it: unit tests can't.

## How to use the table

- Claude names the rows for each commit and adds them to the "Checks on Windows" issue (or the Linux one), one
  line per commit ("ae34892 touches: files and folders, UI").
- A change that touches several rows gets the checks of all of them. Not sure which row? Take the one with more checks.
- The next session on the other system does those checks and comments the results on the issue; anything that fails
  is a fix. A release waits for the lists of the systems it ships for: a Linux-only release doesn't wait for the
  Windows checks, but the next Windows setup does.
- Something got through anyway? Add a row, or a check to one, so it's caught next time.

The full steps are in the release checklists (Windows step 8, Linux step 6).

| The change touches | Source | Check on the other system |
|---|---|---|
| **Per-OS code**: an `OperatingSystem.Is...` branch, new or changed | 1 | Its unit tests run on its own system (above); then the checks of the row for what it does (files, libmpv, ...) |
| **Plain logic** in Core: sorting, search, marks, views, `Words`, reading Jellyfin's replies | none | Nothing extra; the next branch's starting-point run covers it |
| **Tests that build paths or compare text with paths** | 2: path separators (`AppPathsTests` once failed on Windows this way) | `dotnet test` |
| **Files and folders**: `AppPaths`, `SettingsStore`, `QueueStore` (SQLite), `CoverCache`, the log | 1 and 2: folders, separators, permissions, files locked while open | `dotnet test`; run the app: sign in, change a setting, queue something, close and restart: all back, the queue paused where it was; Menu → Open log folder |
| **libmpv and native calls**: `MpvPlayer`, how the DLL is found and loaded, `setlocale` | 1 and 2: library names and loading rules | `dotnet test` (the playback tests need libmpv); run the app: play an album, seek, next track, bass and treble |
| **The network**: `Discovery`, reconnecting, `JellyfinClient` connecting | 2: network adapter types and network-change events; the tests never search the network | Run the app: sign out, and on the sign-in screen with an empty address, is the server found? Add an address in Options |
| **Opening things outside the app** (Avalonia's `Launcher`): Open log folder, the Report links, email | 2: each system hands them to a different program | Run the app and click each one the change touched |
| **UI**: AXAML, windows, the splash, keys | 3, and rarely 2 (an Avalonia bug) | Run the app and look at every screen the change touched: text cut off or spilling over, alignment, font and size, at the system's own scaling; try the keys it touched (Space, media keys, Delete in the queue) |
| **Upgrades and build**: package versions, Avalonia, .NET, libmpv, csproj, `Directory.*.props` | 2: the likeliest time for a framework or library to differ | Build, full `dotnet test`, and the whole of `docs/windows-release.md` §8 (or `linux-release.md` §6) |
| **Packaging**: `install.sh`, `package-*.sh`, `installer/tunerfish.iss` | its own system only | Nothing; checked on its own system by installing what it builds |
| **Docs only** | none | Nothing (no starting-point run either) |
