; KomaRoute - Inno Setup Script
; Download Inno Setup: https://jrsoftware.org/isdl.php

#define MyAppName "KomaRoute"
#define MyAppVersion "1.0.0"
#define MyAppPublisher "KomaRoute"
#define MyAppURL "https://github.com/komaroute/komaroute"
#define MyAppExeName "KomaRoute.exe"

[Setup]
AppId={{B2C3D4E5-F6A7-8901-BCDE-F12345678901}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppPublisherURL={#MyAppURL}
AppSupportURL={#MyAppURL}
AppUpdatesURL={#MyAppURL}
DefaultDirName={autopf}\{#MyAppName}
DefaultGroupName={#MyAppName}
AllowNoIcons=yes
OutputDir=..\installer-output
OutputBaseFilename=KomaRoute-{#MyAppVersion}-Setup
Compression=lzma2/ultra64
SolidCompression=yes
WizardStyle=modern
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
DisableProgramGroupPage=yes
LicenseFile=..\LICENSE
SetupIconFile=..\src\MangaReader.Presentation.Avalonia\Assets\app-icon.ico
UninstallDisplayIcon={app}\{#MyAppExeName}

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "..\src\MangaReader.Presentation.Avalonia\bin\Release\net8.0\win-x64\publish\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; IconFilename: "{app}\Assets\app-icon.ico"
Name: "{group}\{cm:UninstallProgram,{#MyAppName}}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; IconFilename: "{app}\Assets\app-icon.ico"; Tasks: desktopicon

[Registry]
; CBZ files
Root: HKCU; Subkey: "Software\Classes\.cbz"; ValueType: string; ValueName: ""; ValueData: "KomaRoute.cbz"; Flags: uninsdeletevalue
Root: HKCU; Subkey: "Software\Classes\KomaRoute.cbz"; ValueType: string; ValueName: ""; ValueData: "KomaRoute Comic Archive"; Flags: uninsdeletekey
Root: HKCU; Subkey: "Software\Classes\KomaRoute.cbz\DefaultIcon"; ValueType: string; ValueName: ""; ValueData: "{app}\Assets\app-icon.ico,0"
Root: HKCU; Subkey: "Software\Classes\KomaRoute.cbz\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\{#MyAppExeName}"" ""%1"""

; CBR files
Root: HKCU; Subkey: "Software\Classes\.cbr"; ValueType: string; ValueName: ""; ValueData: "KomaRoute.cbr"; Flags: uninsdeletevalue
Root: HKCU; Subkey: "Software\Classes\KomaRoute.cbr"; ValueType: string; ValueName: ""; ValueData: "KomaRoute Comic Archive (RAR)"; Flags: uninsdeletekey
Root: HKCU; Subkey: "Software\Classes\KomaRoute.cbr\DefaultIcon"; ValueType: string; ValueName: ""; ValueData: "{app}\Assets\app-icon.ico,0"
Root: HKCU; Subkey: "Software\Classes\KomaRoute.cbr\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\{#MyAppExeName}"" ""%1"""

; ZIP files (generic)
Root: HKCU; Subkey: "Software\Classes\.zip"; ValueType: string; ValueName: ""; ValueData: "KomaRoute.zip"; Flags: uninsdeletevalue
Root: HKCU; Subkey: "Software\Classes\KomaRoute.zip"; ValueType: string; ValueName: ""; ValueData: "KomaRoute ZIP Archive"; Flags: uninsdeletekey
Root: HKCU; Subkey: "Software\Classes\KomaRoute.zip\DefaultIcon"; ValueType: string; ValueName: ""; ValueData: "{app}\Assets\app-icon.ico,0"
Root: HKCU; Subkey: "Software\Classes\KomaRoute.zip\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\{#MyAppExeName}"" ""%1"""

; RAR files
Root: HKCU; Subkey: "Software\Classes\.rar"; ValueType: string; ValueName: ""; ValueData: "KomaRoute.rar"; Flags: uninsdeletevalue
Root: HKCU; Subkey: "Software\Classes\KomaRoute.rar"; ValueType: string; ValueName: ""; ValueData: "KomaRoute RAR Archive"; Flags: uninsdeletekey
Root: HKCU; Subkey: "Software\Classes\KomaRoute.rar\DefaultIcon"; ValueType: string; ValueName: ""; ValueData: "{app}\Assets\app-icon.ico,0"
Root: HKCU; Subkey: "Software\Classes\KomaRoute.rar\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\{#MyAppExeName}"" ""%1"""

; 7z files
Root: HKCU; Subkey: "Software\Classes\.7z"; ValueType: string; ValueName: ""; ValueData: "KomaRoute.7z"; Flags: uninsdeletevalue
Root: HKCU; Subkey: "Software\Classes\KomaRoute.7z"; ValueType: string; ValueName: ""; ValueData: "KomaRoute 7z Archive"; Flags: uninsdeletekey
Root: HKCU; Subkey: "Software\Classes\KomaRoute.7z\DefaultIcon"; ValueType: string; ValueName: ""; ValueData: "{app}\Assets\app-icon.ico,0"
Root: HKCU; Subkey: "Software\Classes\KomaRoute.7z\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\{#MyAppExeName}"" ""%1"""

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchProgram,{#StringChange(MyAppName, '&', '&&')}}"; Flags: nowait postinstall skipifsilent

[Code]
function InitializeSetup(): Boolean;
begin
  Result := True;
end;