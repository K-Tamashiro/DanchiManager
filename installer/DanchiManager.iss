; 団地管理マネージャー インストーラー（Inno Setup 6）
; scripts\Build-Installer.ps1 から、発行済みフォルダ(SourceDir)とバージョンを渡してビルドする。
#ifndef MyAppVersion
  #define MyAppVersion "1.1.0"
#endif
#ifndef SourceDir
  #define SourceDir "..\release\publish"
#endif
#define MyAppName "団地管理マネージャー"
#define MyAppPublisher "ZebraSoft"
#define MyAppExeName "DanchiManager.exe"

[Setup]
AppId={{5C2E7B1A-3D84-4F69-9A17-B0E6D2C48F53}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} {#MyAppVersion}
AppPublisher={#MyAppPublisher}
VersionInfoVersion={#MyAppVersion}
DefaultDirName={autopf}\DanchiManager
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
UsePreviousAppDir=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
PrivilegesRequired=admin
CloseApplications=yes
CloseApplicationsFilter={#MyAppExeName}
RestartApplications=no
OutputDir=..\release
OutputBaseFilename=DanchiManager-Setup-{#MyAppVersion}
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
SetupIconFile=..\DanchiManager\danchimanger.ico
UninstallDisplayIcon={app}\{#MyAppExeName}

[Languages]
Name: "japanese"; MessagesFile: "compiler:Languages\Japanese.isl"

[Tasks]
Name: "desktopicon"; Description: "デスクトップにショートカットを作成する"; GroupDescription: "追加タスク:"

; データベースと設定は %AppData%\KINRIN（または利用者が指定した保存先）に置くため、
; インストール先（Program Files）には一切書き込まない。アンインストールでもデータは削除しない。
[Files]
Source: "{#SourceDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{group}\{#MyAppName} をアンインストール"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "{#MyAppName} を今すぐ起動する"; Flags: nowait postinstall skipifsilent

[Code]
function IsDesktopRuntime10Installed: Boolean;
var
  Found: TFindRec;
begin
  Result := FindFirst(ExpandConstant('{commonpf64}\dotnet\shared\Microsoft.WindowsDesktop.App\10.*'), Found);
  if Result then
    FindClose(Found);
end;

function InitializeSetup: Boolean;
begin
  Result := True;
  if not IsDesktopRuntime10Installed then
    Result := MsgBox('.NET 10 Desktop Runtime (x64) が見つかりません。' + #13#10 +
      'このアプリの実行には必要です。インストール後に、Microsoft の配布ページから入手してください。' + #13#10#13#10 +
      'このまま続行しますか？', mbConfirmation, MB_YESNO) = IDYES;
end;