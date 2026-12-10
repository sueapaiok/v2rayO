; v2rayO – per-user installer (no admin needed; in-app updates keep working)
; Build: ISCC.exe /DAppVersion=8.0.4 /DSourceDir=<folder with v2rayN-windows-64 files> v2rayO.iss

#ifndef AppVersion
  #define AppVersion "8.0.4"
#endif
#ifndef SourceDir
  #define SourceDir "..\dist\v2rayN-windows-64"
#endif

[Setup]
AppId={{6C1F7E52-8B3D-4E7A-9A51-2F0D3C9B7E41}
AppName=v2rayO
AppVersion={#AppVersion}
AppVerName=v2rayO {#AppVersion}
AppPublisher=v2rayO（基于 v2rayN）
AppPublisherURL=https://github.com/sueapaiok/v2rayO
DefaultDirName={localappdata}\Programs\v2rayO
DisableProgramGroupPage=yes
DisableWelcomePage=yes
DisableReadyPage=yes
DisableDirPage=auto
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputBaseFilename=v2rayO-{#AppVersion}-setup
OutputDir=..\dist
SetupIconFile=..\v2rayN\v2rayN.Windows\Resources\v2rayN.ico
UninstallDisplayIcon={app}\v2rayN.exe
UninstallDisplayName=v2rayO
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
CloseApplications=yes
RestartApplications=no

[Messages]
SetupAppTitle=安装 v2rayO
SetupWindowTitle=安装 %1
UninstallAppTitle=卸载 v2rayO
UninstallAppFullTitle=卸载 %1
ButtonBack=< 上一步
ButtonNext=下一步 >
ButtonInstall=安装
ButtonOK=确定
ButtonCancel=取消
ButtonYes=是
ButtonNo=否
ButtonFinish=完成
ButtonBrowse=浏览…
ButtonWizardBrowse=浏览…
ButtonNewFolder=新建文件夹
ExitSetupTitle=退出安装
ExitSetupMessage=安装还没完成，现在退出的话 v2rayO 不会被安装。%n%n确定要退出吗？
WizardSelectDir=选择安装位置
SelectDirDesc=v2rayO 要装在哪里？
SelectDirLabel3=v2rayO 会被安装到下面这个文件夹。
SelectDirBrowseLabel=点「下一步」继续；想换位置就点「浏览」。
WizardSelectTasks=附加选项
SelectTasksDesc=还需要做哪些事？
SelectTasksLabel2=选好后点「下一步」。
WizardInstalling=正在安装
InstallingLabel=正在把 v2rayO 装到你的电脑上，请稍候…
StatusExtractFiles=正在解压文件…
StatusCreateIcons=正在创建快捷方式…
StatusClosingApplications=正在关闭正在运行的 v2rayO…
FinishedHeadingLabel=安装完成
FinishedLabelNoIcons=v2rayO 已经装好了。
FinishedLabel=v2rayO 已经装好了，可以从桌面或开始菜单打开。
ClickFinish=点「完成」退出安装程序。
RunEntryExec=立即打开 v2rayO
ConfirmUninstall=确定要卸载 %1 吗？（节点和设置也会一起删除）
UninstallStatusLabel=正在卸载 %1，请稍候…
UninstalledAll=%1 已经卸载。
WizardPreparing=准备安装
PreparingDesc=正在准备安装 v2rayO…
ApplicationsFound2=下面这些程序正在使用要更新的文件，安装程序会先自动关闭它们。
CloseApplications=自动关闭这些程序(&A)
DontCloseApplications=不关闭(&D)
DiskSpaceMBLabel=需要大约 [mb] MB 空间。
DirExistsTitle=文件夹已存在
DirExists=这个文件夹已经存在：%n%n%1%n%n仍然装到这里吗？

[CustomMessages]
DesktopIcon=在桌面创建快捷方式
AdditionalIcons=快捷方式：

[Tasks]
Name: "desktopicon"; Description: "{cm:DesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
Source: "{#SourceDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\v2rayO"; Filename: "{app}\v2rayN.exe"
Name: "{autodesktop}\v2rayO"; Filename: "{app}\v2rayN.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\v2rayN.exe"; Description: "立即打开 v2rayO"; Flags: nowait postinstall skipifsilent

[UninstallDelete]
Type: filesandordirs; Name: "{app}"
