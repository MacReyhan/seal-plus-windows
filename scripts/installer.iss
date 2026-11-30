; Inno Setup script for Seal Plus for Windows.
;
; Build with scripts/build-release.ps1, or directly:
;   ISCC.exe /DMyAppVersion=1.0.0 scripts\installer.iss
;
; The installer expects a completed publish in ..\publish\win-x64 (see
; scripts\publish.ps1). It installs per-user by default so no admin rights
; are required; users can still choose "install for all users" in the wizard.

#ifndef MyAppVersion
  #define MyAppVersion "1.0.0"
#endif

#define MyAppName "Seal Plus"
#define MyAppPublisher "MacReyhan"
#define MyAppURL "https://github.com/MacReyhan/seal-plus-windows"
#define MyAppExeName "SealPlus.exe"

[Setup]
AppId={{8E3C2B7A-5D1F-4C6A-9B2E-7F4A1D8C3E60}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} {#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppPublisherURL={#MyAppURL}
AppSupportURL={#MyAppURL}/issues
AppUpdatesURL={#MyAppURL}/releases
AppComments=A native Windows front end for yt-dlp.
DefaultDirName={autopf}\{#MyAppName}
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.17763
OutputDir=..\dist
OutputBaseFilename=SealPlus-{#MyAppVersion}-setup
SetupIconFile=..\src\SealPlus\Assets\app.ico
UninstallDisplayIcon={app}\{#MyAppExeName}
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
LicenseFile=..\LICENSE
CloseApplications=yes
RestartApplications=no
VersionInfoVersion={#MyAppVersion}.0
VersionInfoDescription={#MyAppName} Setup
VersionInfoProductName={#MyAppName}
VersionInfoCompany={#MyAppPublisher}
VersionInfoCopyright=GPL-3.0

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "..\publish\win-x64\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchProgram,{#StringChange(MyAppName, '&', '&&')}}"; Flags: nowait postinstall skipifsilent

; Settings, history and logs live in %LOCALAPPDATA%\SealPlus and are deliberately
; left in place on uninstall so a reinstall keeps the user's data.
