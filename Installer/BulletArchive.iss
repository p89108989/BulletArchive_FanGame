; Bullet Archive — Inno Setup 安裝檔腳本
; 需求：Inno Setup 6.3 以上 (https://jrsoftware.org/isinfo.php)
;
; 使用方式：
;   1. 在 Unity 把 Windows 版 Build 出來，並把下面 BuildDir 改成 Build 的資料夾
;   2. 確認下面 AppExeName 與 Build 出來的 exe 檔名一致 (= Player Settings 的 Product Name)
;   3. 用 Inno Setup 打開這個檔案，按 Build → Compile (Ctrl+F9)
;   4. 安裝檔會產生在 OutputFolder 指定的資料夾

; ===== 依實際情況修改這幾行 =====
#define AppName       "Bullet Archive"
#define AppVersion    "1.0.0"
#define AppPublisher  "Bullet Archive"
#define AppExeName    "Bullet Archive.exe"
; Unity Build 出來的資料夾 (裡面要有 Bullet Archive.exe)
#define BuildDir      "D:\desktop\Bullet Archive\Bullet Archive_v2_1"
; 安裝檔要輸出到哪裡
#define OutputFolder  "D:\desktop\Bullet Archive"
; ================================

[Setup]
; AppId 是這款遊戲的唯一識別碼，之後出新版本也要沿用同一個，安裝時才會覆蓋舊版而不是裝兩份
AppId={{C2EFAABA-D7ED-4569-AD0D-CA407F31D249}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher={#AppPublisher}
DefaultDirName={autopf}\{#AppName}
DefaultGroupName={#AppName}
DisableProgramGroupPage=yes
; 不需要系統管理員權限；安裝時可選「只為我安裝」或「為所有使用者安裝」
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
; Unity 6 只輸出 64 位元版本
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir={#OutputFolder}
OutputBaseFilename=BulletArchive_Setup_{#AppVersion}
SetupIconFile=BulletArchive.ico
UninstallDisplayIcon={app}\{#AppExeName}
UninstallDisplayName={#AppName}
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"
; 有安裝繁體中文語系檔時才加入 (部分 Inno Setup 版本沒有內建)
#ifexist "compiler:Languages\ChineseTraditional.isl"
Name: "chinesetraditional"; MessagesFile: "compiler:Languages\ChineseTraditional.isl"
#endif

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
; 打包整個 Build 資料夾；排除 Unity 標明「不要隨遊戲發佈」的除錯資料夾
Source: "{#BuildDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs; \
  Excludes: "*_BurstDebugInformation_DoNotShip,*_BackUpThisFolder_ButDontShipItWithYourGame"

[Icons]
Name: "{group}\{#AppName}"; Filename: "{app}\{#AppExeName}"
Name: "{group}\{cm:UninstallProgram,{#AppName}}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#AppExeName}"; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: nowait postinstall skipifsilent
