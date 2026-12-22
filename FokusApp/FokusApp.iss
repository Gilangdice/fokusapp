#define MyAppName "FokusApp"
#define MyAppVersion "1.0.0"
#define MyAppPublisher "FokusApp"
#define MyAppExeName "FokusApp.exe"

[Setup]
AppId={{8F6C2C4A-4B9E-4F2A-9B5A-7A1E6D2B9F01}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppVerName={#MyAppName} {#MyAppVersion}
VersionInfoVersion=1.0.0.0
VersionInfoCompany={#MyAppPublisher}
VersionInfoDescription={#MyAppName} Installer
VersionInfoProductName={#MyAppName}
VersionInfoProductVersion=1.0.0.0
DefaultDirName={autopf}\{#MyAppName}
DefaultGroupName={#MyAppName}
AllowNoIcons=yes
OutputDir=InstallerOutput
OutputBaseFilename=FokusApp-Setup
SetupIconFile=Assets\logo.ico
UninstallDisplayIcon={app}\{#MyAppExeName}
Compression=lzma2/normal
SolidCompression=no
WizardStyle=modern
PrivilegesRequired=admin
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
Source: "bin\Release\net8.0-windows\win-x64\publish\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "Prerequisites\SqlLocalDB.msi"; DestDir: "{tmp}"; Flags: deleteafterinstall; Check: NeedsLocalDB

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Filename: "msiexec.exe"; Parameters: "/i ""{tmp}\SqlLocalDB.msi"" /qn /norestart IACCEPTSQLLOCALDBLICENSETERMS=YES"; StatusMsg: "Memasang SQL Server Express LocalDB..."; Flags: waituntilterminated; Check: NeedsLocalDB
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchProgram,{#StringChange(MyAppName, '&', '&&')}}"; Flags: nowait postinstall skipifsilent runasoriginaluser

[Code]
function HasLocalDBVersion(RootKey: Integer): Boolean;
var
  Versions: TArrayOfString;
begin
  Result := False;
  if RegGetSubkeyNames(RootKey, 'SOFTWARE\Microsoft\Microsoft SQL Server Local DB\Installed Versions', Versions) then
    Result := GetArrayLength(Versions) > 0;
end;

function IsLocalDBInstalled(): Boolean;
begin
  Result := HasLocalDBVersion(HKLM64) or HasLocalDBVersion(HKLM32);
end;

function NeedsLocalDB(): Boolean;
begin
  Result := not IsLocalDBInstalled();
end;

procedure CurStepChanged(CurStep: TSetupStep);
begin
  if (CurStep = ssPostInstall) and (not IsLocalDBInstalled()) then
  begin
    MsgBox(
      'SQL Server Express LocalDB gagal terpasang atau belum terdeteksi di komputer ini.' + #13#10 + #13#10 +
      'FokusApp tetap bisa dibuka, namun fitur Login, Register, Pengaturan, dan Alarm Kustom membutuhkan SQL Server Express LocalDB.' + #13#10 +
      'Silakan restart komputer lalu coba pasang ulang installer sebagai Administrator, atau pasang Microsoft SQL Server Express LocalDB secara manual.',
      mbError, MB_OK);
  end;
end;
