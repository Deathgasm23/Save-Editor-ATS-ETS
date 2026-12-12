; The installing engine. Built by release.ps1 and wrapped in the window of src\TruckSimSaveStudio.Setup,
; which runs it silently; it also uninstalls, and shows the progress of an automatic update.
; Per-user install: no administrator rights, so the application can update itself.
#ifndef Version
  #error Pass /DVersion=x.y.z
#endif
; A test build passes other values, to stay apart from a real installation.
#ifndef AppGuid
  #define AppGuid "7E2B4C1A-9F3D-4B8E-A6C5-2D1F0E9B8A74"
#endif
#ifndef AppName
  #define AppName "TruckSim Save Studio"
#endif
#ifndef DirName
  #define DirName "TruckSimSaveStudio"
#endif

[Setup]
AppId={{{#AppGuid}}
AppName={#AppName}
AppVersion={#Version}
AppPublisherURL=https://github.com/Deathgasm23/Save-Editor-ATS-ETS
DefaultDirName={localappdata}\Programs\{#DirName}
DisableProgramGroupPage=yes
DisableDirPage=auto
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=dist\engine
OutputBaseFilename=engine
SetupIconFile=src\TruckSimSaveStudio.Desktop\app.ico
UninstallDisplayIcon={app}\TruckSimSaveStudio.Desktop.exe
Compression=lzma2
SolidCompression=yes
CloseApplications=yes
RestartApplications=no
WizardStyle=modern dark windows11 hidebevels includetitlebar
WizardBackColor=#0d1015
WizardBackImageFile=installer\back.png
WizardSmallImageFile=src\TruckSimSaveStudio.Desktop\logo.png

[Tasks]
Name: desktopicon; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
Source: "dist\TruckSimSaveStudio\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\TruckSimSaveStudio.Desktop.exe"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\TruckSimSaveStudio.Desktop.exe"; Tasks: desktopicon

[Run]
; Also runs after a silent update, which starts the new version again.
; The installer window passes /LAUNCH=no and offers a button instead.
Filename: "{app}\TruckSimSaveStudio.Desktop.exe"; Flags: nowait postinstall; Check: WantsLaunch

[Code]
function WantsLaunch: Boolean;
begin
  Result := ExpandConstant('{param:LAUNCH|yes}') <> 'no';
end;

// The installer window reads the percentage from this file.
procedure CurInstallProgressChanged(CurProgress, MaxProgress: Integer);
var
  Path: String;
begin
  Path := ExpandConstant('{param:PROGRESS|}');
  if (Path <> '') and (MaxProgress > 0) then
    SaveStringToFile(Path, IntToStr(CurProgress div ((MaxProgress div 100) + 1)), False);
end;
