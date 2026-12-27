#ifndef MyAppVersion
  #define MyAppVersion "1.2.0"
#endif

#define AppName "ByStemo Scope"
#define AppPublisher "By Stemo"
#define PublishDir "..\src\ByStemo.Scope.UI\bin\publish"
#define OutputDir "Output"

[Setup]
AppId={{B7C2E4A1-6D8F-4F3B-9A2C-5E7D1F8B4C60}
AppName={#AppName}
AppVersion={#MyAppVersion}
AppPublisher={#AppPublisher}
DefaultDirName={localappdata}\Programs\{#AppName}
DefaultGroupName={#AppName}
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir={#OutputDir}
OutputBaseFilename=ByStemo.Scope-Setup-{#MyAppVersion}
SetupIconFile=..\src\ByStemo.Scope.UI\Resources\AppIcon.ico
SetupLogging=yes
WizardStyle=modern
Compression=lzma2/ultra64
SolidCompression=yes
CloseApplications=yes
RestartApplications=no
UninstallDisplayIcon={app}\ByStemo.Scope.UI.exe

[Languages]
Name: "italian"; MessagesFile: "compiler:Languages\Italian.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: checkedonce

[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs; Excludes: *.pdb
Source: "..\LICENSE"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\NOTICE"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\MARCHIO.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\licenze\*"; DestDir: "{app}\licenze"; Flags: ignoreversion recursesubdirs

[Icons]
Name: "{group}\{#AppName}"; Filename: "{app}\ByStemo.Scope.UI.exe"
Name: "{group}\{cm:UninstallProgram,{#AppName}}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\ByStemo.Scope.UI.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\ByStemo.Scope.UI.exe"; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: nowait postinstall skipifsilent



