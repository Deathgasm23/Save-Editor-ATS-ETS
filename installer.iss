; Built by release.ps1. Per-user install: no administrator rights, so the application can update itself.
#ifndef Version
  #error Pass /DVersion=x.y.z
#endif

[Setup]
AppId={{7E2B4C1A-9F3D-4B8E-A6C5-2D1F0E9B8A74}
AppName=TruckSim Save Studio
AppVersion={#Version}
AppPublisherURL=https://github.com/Deathgasm23/Save-Editor-ATS-ETS
DefaultDirName={localappdata}\Programs\TruckSimSaveStudio
DisableProgramGroupPage=yes
DisableDirPage=auto
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=dist
OutputBaseFilename=TruckSimSaveStudio-Setup-{#Version}
SetupIconFile=src\TruckSimSaveStudio.Desktop\app.ico
UninstallDisplayIcon={app}\TruckSimSaveStudio.Desktop.exe
Compression=lzma2
SolidCompression=yes
CloseApplications=yes
RestartApplications=no
WizardStyle=modern

[Tasks]
Name: desktopicon; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
Source: "dist\TruckSimSaveStudio\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\TruckSim Save Studio"; Filename: "{app}\TruckSimSaveStudio.Desktop.exe"
Name: "{autodesktop}\TruckSim Save Studio"; Filename: "{app}\TruckSimSaveStudio.Desktop.exe"; Tasks: desktopicon

[Run]
; Also runs after a silent update, which starts the new version again.
Filename: "{app}\TruckSimSaveStudio.Desktop.exe"; Description: "{cm:LaunchProgram,TruckSim Save Studio}"; Flags: nowait postinstall
