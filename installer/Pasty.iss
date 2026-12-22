#ifndef MyAppVersion
  #error 必须通过 /DMyAppVersion=... 传入版本号
#endif
#ifndef SourceDir
  #error 必须通过 /DSourceDir=... 传入构建输出目录
#endif
#ifndef OutputDir
  #define OutputDir "."
#endif

[Setup]
AppId={{A94A72B1-70A6-4BFA-B71B-7C89268D9875}
AppName=Pasty
AppVersion={#MyAppVersion}
AppPublisher=Gongsc
AppPublisherURL=https://github.com/Gongsc/Pasty
AppSupportURL=https://github.com/Gongsc/Pasty/issues
AppUpdatesURL=https://github.com/Gongsc/Pasty/releases
DefaultDirName={localappdata}\Programs\Pasty
DefaultGroupName=Pasty
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
OutputDir={#OutputDir}
OutputBaseFilename=Pasty-v{#MyAppVersion}-win-x64-Setup
SetupIconFile={#SourceDir}\Assets\Pasty.ico
UninstallDisplayIcon={app}\Pasty.exe
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
CloseApplications=yes
RestartApplications=no
; 安装时等用户确认安装后再退出，卸载时仍保留原来的运行检查。
AppMutex={code:UninstallMutex}
UsePreviousTasks=no

[Languages]
; 简体中文不是 Inno Setup 默认附带的语言，CI 会把固定版本下载到脚本目录。
Name: "zhcn"; MessagesFile: ".\ChineseSimplified.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"

[CustomMessages]
zhcn.StartupOptions=启动选项
english.StartupOptions=Startup options
zhcn.AutoStart=开机时自动启动 Pasty
english.AutoStart=Start Pasty automatically when I sign in
zhcn.LaunchPasty=启动 Pasty（驻留系统托盘）
english.LaunchPasty=Start Pasty in the system tray
zhcn.ExitFailed=Pasty 仍在运行，无法继续安装。
english.ExitFailed=Setup cannot continue while Pasty is running.
zhcn.RetryExit=请在系统托盘中右键单击 Pasty 图标，选择“退出”，然后点击“重试”继续安装。无需重新打开安装程序。
english.RetryExit=Right-click the Pasty icon in the system tray, choose Exit, then click Retry to continue. You do not need to restart Setup.

[Tasks]
; 升级时以实际快捷方式和应用设置为准，避免上次安装时的选择覆盖用户后来的更改。
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Check: HasDesktopIcon
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Check: not HasDesktopIcon; Flags: unchecked
Name: "startup"; Description: "{cm:AutoStart}"; GroupDescription: "{cm:StartupOptions}"; Check: HasStartup
Name: "startup"; Description: "{cm:AutoStart}"; GroupDescription: "{cm:StartupOptions}"; Check: not HasStartup; Flags: unchecked

[Files]
Source: "{#SourceDir}\*"; DestDir: "{app}"; Excludes: "*.pdb"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\Pasty"; Filename: "{app}\Pasty.exe"
Name: "{autodesktop}\Pasty"; Filename: "{app}\Pasty.exe"; Tasks: desktopicon

[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "Pasty"; ValueData: """{app}\Pasty.exe"""; Tasks: startup; Flags: uninsdeletevalue
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: none; ValueName: "Pasty"; Tasks: not startup; Flags: dontcreatekey deletevalue

[Run]
Filename: "{app}\Pasty.exe"; Description: "{cm:LaunchPasty}"; Flags: nowait postinstall skipifsilent

[Code]
const
  PastyMutex = 'Pasty_SingleInstance';

function UninstallMutex(Param: String): String;
begin
  if IsUninstaller then Result := PastyMutex else Result := '';
end;

function HasDesktopIcon: Boolean;
begin
  Result := FileExists(ExpandConstant('{autodesktop}\Pasty.lnk'));
end;

function HasStartup: Boolean;
begin
  Result := RegValueExists(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Run', 'Pasty');
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  Wnd: HWND;
  Msg, Attempt: Integer;
begin
  Result := '';
  if not CheckForMutexes(PastyMutex) then Exit;

  { 应用先取得互斥体再创建消息窗口。等待窗口就绪，只投递一次，给索引落盘留出时间。 }
  Msg := RegisterWindowMessage('Pasty_ExitForSetup');
  for Attempt := 1 to 100 do begin
    if Msg <> 0 then begin
      Wnd := FindWindowByClassName('Pasty_MsgWindow');
      if Wnd <> 0 then begin
        if not PostMessage(Wnd, Msg, 0, 0) then Break;
        Msg := 0;
      end;
    end;
    Sleep(100);
    if not CheckForMutexes(PastyMutex) then Exit;
  end;
  { 手动退出后只复查互斥体，保留向导中的选择，不再重复发送退出消息或等待十秒。 }
  while CheckForMutexes(PastyMutex) do begin
    Result := CustomMessage('ExitFailed');
    if WizardSilent then Exit;
    if MsgBox(Result + #13#10#13#10 + CustomMessage('RetryExit'),
              mbError, MB_RETRYCANCEL) <> IDRETRY then Exit;
  end;
  Result := '';
end;
