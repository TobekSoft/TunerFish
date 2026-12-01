; Inno Setup 6/7 script: a Windows installer for TunerFish (x64), into artifacts\.
; Installs for the current user only (no admin rights), like install.sh on Linux:
;   %LOCALAPPDATA%\Programs\TunerFish\    the published app plus libmpv-2.dll
;   Start menu shortcut, and a desktop one if ticked
; Settings, queue, covers and logs (%APPDATA%\TunerFish, %LOCALAPPDATA%\TunerFish) are left on uninstall.
;
; Build, from the repo root on Windows:
;   dotnet publish src\TunerFish.Desktop -c Release -r win-x64 --self-contained -o artifacts\win-x64
;   iscc installer\tunerfish.iss                 artifacts\tunerfish-<Version>-win-x64-setup.exe
;   iscc /DSuffix=beta.1 installer\tunerfish.iss artifacts\tunerfish-<Version>-beta.1-win-x64-setup.exe
; <Version> is read from the published exe (Version in TunerFish.Desktop.csproj).
; libmpv isn't in the repo: put libmpv-2.dll (from an mpv-dev-x86_64 build) in artifacts\libmpv\.
; From Inno Setup's window, a pre-release suffix comes from the line below: delete its ; to use it,
; compile, then put the ; back (the Windows release checklist).
;#define Suffix "beta.1"

#define AppId "tunerfish"
#define AppExe "TunerFish.exe"
#define PublishDir "..\artifacts\win-x64"
#define LibMpv "..\artifacts\libmpv\libmpv-2.dll"

#if !FileExists(AddBackslash(SourcePath) + PublishDir + "\" + AppExe)
  #error Publish first: dotnet publish src\TunerFish.Desktop -c Release -r win-x64 --self-contained -o artifacts\win-x64
#endif
#if !FileExists(AddBackslash(SourcePath) + LibMpv)
  #error libmpv-2.dll is missing: put it in artifacts\libmpv\
#endif

; Major.Minor.Patch of the exe (its file version is <Version>.0).
#define VerMajor
#define VerMinor
#define VerPatch
#define VerBuild
#expr GetVersionComponents(AddBackslash(SourcePath) + PublishDir + "\" + AppExe, VerMajor, VerMinor, VerPatch, VerBuild)
#define AppVersion Str(VerMajor) + "." + Str(VerMinor) + "." + Str(VerPatch)
#ifdef Suffix
  #define FileVersion AppVersion + "-" + Suffix
#else
  #define FileVersion AppVersion
#endif

[Setup]
; Never change AppId: it's how Windows knows a new version is an upgrade of this app.
AppId={{1588CAC2-D70C-4BBC-B811-7D143695FB59}
AppName=TunerFish
AppVersion={#FileVersion}
AppVerName=TunerFish {#FileVersion}
AppPublisher=Tobeksoft
AppPublisherURL=https://github.com/TobekSoft/TunerFish
AppSupportURL=https://github.com/TobekSoft/TunerFish/issues
VersionInfoVersion={#AppVersion}
PrivilegesRequired=lowest
DefaultDirName={autopf}\TunerFish
DisableDirPage=yes
DisableProgramGroupPage=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
SetupIconFile=..\src\TunerFish.Desktop\tunerfish.ico
UninstallDisplayIcon={app}\{#AppExe}
OutputDir=..\artifacts
OutputBaseFilename={#AppId}-{#FileVersion}-win-x64-setup
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
CloseApplications=yes

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[InstallDelete]
; Each version replaces the last one's files, as install.sh does.
Type: filesandordirs; Name: "{app}\*"

[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Excludes: "*.pdb"; Flags: ignoreversion recursesubdirs
Source: "{#LibMpv}"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\LICENSE"; DestDir: "{app}"; DestName: "LICENSE.txt"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\TunerFish"; Filename: "{app}\{#AppExe}"
Name: "{autodesktop}\TunerFish"; Filename: "{app}\{#AppExe}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#AppExe}"; Description: "{cm:LaunchProgram,TunerFish}"; Flags: nowait postinstall skipifsilent
