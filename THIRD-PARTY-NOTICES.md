# Third-party notices

TunerFish is MIT licensed (`LICENSE`). Its Linux packages (the `.deb` and the `.tar.gz`) are self-contained: they
include the .NET runtime and the libraries below, each under its own licence. The full texts are here and in
`licenses/`, and both ship with the packages (the `.deb` in `/usr/share/doc/tunerfish/`, the `.tar.gz` at its top).

TunerFish plays through **libmpv**, which is **not** included on Linux: it comes from your distribution's
`libmpv2` package, under its own licence (GPL or LGPL, depending on how it was built).

## Components

| Component | Version | Licence | Copyright | Source |
|---|---|---|---|---|
| .NET runtime | 10 | MIT | .NET Foundation and Contributors | https://github.com/dotnet/runtime |
| Avalonia (Avalonia, Avalonia.Desktop, Avalonia.Themes.Fluent and the parts they bring: Skia, HarfBuzz, X11, FreeDesktop, FreeDesktop.AtSpi, Native, Win32, Remote.Protocol) | 12.1.1 | MIT | AvaloniaUI OÜ | https://github.com/AvaloniaUI/Avalonia |
| Avalonia.Controls.DataGrid | 12.1.2 | MIT | AvaloniaUI OÜ | https://github.com/AvaloniaUI/Avalonia.Controls.DataGrid |
| SkiaSharp (managed and native `libSkiaSharp.so`) | 3.119.4 | MIT | Xamarin, Inc.; Microsoft Corporation | https://github.com/mono/SkiaSharp |
| HarfBuzzSharp (managed and native `libHarfBuzzSharp.so`) | 8.3.1.3 | MIT | Xamarin, Inc.; Microsoft Corporation | https://github.com/mono/SkiaSharp |
| MicroCom.Runtime | 0.11.6 | MIT | Nikita Tsukanov | https://github.com/kekekeks/MicroCom |
| Tmds.DBus.Protocol | 0.94.1 | MIT | Alp Toker; Other Contributors; Tom Deseyn | https://github.com/tmds/Tmds.DBus |
| MessageFormat (Jeffijoe.MessageFormat) | 8.0.0 | MIT | Jeff Hansen | https://github.com/jeffijoe/messageformat.net |
| Microsoft.Data.Sqlite | 10.0.13 | MIT | .NET Foundation and Contributors | https://github.com/dotnet/efcore |
| SQLitePCLRaw (core, provider, bundle, native `libe_sqlite3.so`) | 2.1.13 | Apache-2.0 | SourceGear, LLC | https://github.com/ericsink/SQLitePCL.raw |
| SQLite (inside `libe_sqlite3.so`) | | Public domain | | https://sqlite.org/copyright.html |
| Serilog | 4.4.0 | Apache-2.0 | Serilog Contributors | https://github.com/serilog/serilog |
| Serilog.Sinks.File | 7.0.0 | Apache-2.0 | Serilog Contributors | https://github.com/serilog/serilog-sinks-file |

The native Skia and HarfBuzz libraries include further third-party code (Skia, HarfBuzz, FreeType, libpng, zlib,
Expat and others). Their notices are in `licenses/SkiaSharp-HarfBuzzSharp-THIRD-PARTY-NOTICES.txt`, as SkiaSharp
publishes them. The .NET runtime's own third-party notices are in `licenses/dotnet-ThirdPartyNotices.txt`.

## MIT licence

Applies to the components marked MIT above, with these copyright notices:

```
Copyright (c) .NET Foundation and Contributors. All rights reserved.
Copyright (c) AvaloniaUI OÜ
Copyright (c) 2015-2016 Xamarin, Inc.
Copyright (c) 2017-2018 Microsoft Corporation.
Copyright (c) 2021 Nikita Tsukanov
Copyright 2006 Alp Toker <alp@atoker.com>
Copyright 2010 Other Contributors
Copyright 2016 Tom Deseyn <tom.deseyn@gmail.com>
Copyright (c) 2014 Jeff Hansen
```

```
Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```

## Apache License 2.0

Applies to SQLitePCLRaw (Copyright 2014-2024 SourceGear, LLC) and Serilog and Serilog.Sinks.File (Copyright ©
Serilog Contributors). None of them has a NOTICE file. The full text is in `licenses/Apache-2.0.txt`, and at
https://www.apache.org/licenses/LICENSE-2.0.

## SQLite

SQLite is in the public domain: https://sqlite.org/copyright.html.

## Keeping this file current

When a package is added, removed or upgraded (`Directory.Packages.props`), update the table, and copy the new
SkiaSharp notices from the NuGet cache if SkiaSharp changed. The list of what ships:
`dotnet list src/TunerFish.Desktop package --include-transitive` (build-only packages, such as
Avalonia.BuildServices, and Windows-only natives, such as Avalonia.Angle.Windows.Natives, don't ship on Linux).
