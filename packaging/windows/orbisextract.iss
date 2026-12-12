; OrbisExtract - instalador do Windows (Inno Setup 6).
; Gerado por scripts\build-installer.ps1 a partir da raiz do repositório; os caminhos são relativos a esta pasta.
; Para olhar o assistente sem pedir administrador: ISCC /DUiTest ...

#ifndef AppVersion
  #define AppVersion "1.0.7"
#endif

#define AppName "OrbisExtract"
#define AppExeName "OrbisExtract.App.Desktop.exe"

[Setup]
; GUID fixo: é o que reconhece uma instalação anterior e atualiza por cima.
AppId={{6E1F0B8A-4B34-4C7A-9D21-8A5C2E7F3B91}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher=flugeru
AppPublisherURL=https://github.com/flugeru/OrbisExtract
AppSupportURL=https://github.com/flugeru/OrbisExtract/issues
AppUpdatesURL=https://github.com/flugeru/OrbisExtract/releases
VersionInfoVersion={#AppVersion}
VersionInfoCompany=flugeru
VersionInfoDescription=Instalador do OrbisExtract
VersionInfoProductName={#AppName}
VersionInfoCopyright=GPL-3.0-only, flugeru
DefaultDirName={autopf}\{#AppName}
UsePreviousAppDir=yes
DisableProgramGroupPage=yes
DisableReadyPage=yes
DisableWelcomePage=no
DisableReadyMemo=yes
#ifdef UiTest
PrivilegesRequired=lowest
#else
PrivilegesRequired=admin
#endif
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=..\..\artifacts\installer
OutputBaseFilename=OrbisExtract-Setup-{#AppVersion}-x64
SetupIconFile=orbisextract.ico
UninstallDisplayIcon={app}\{#AppExeName}
UninstallDisplayName={#AppName}
Compression=lzma2/ultra64
SolidCompression=yes
WizardStyle=modern dark
WizardImageFile=wizard-side-100.bmp,wizard-side-125.bmp,wizard-side-150.bmp,wizard-side-200.bmp
WizardSmallImageFile=wizard-small-100.bmp,wizard-small-125.bmp,wizard-small-150.bmp,wizard-small-200.bmp
WizardImageAlphaFormat=none
CloseApplications=yes
RestartApplications=no
ShowLanguageDialog=no
LanguageDetectionMethod=uilanguage

[Languages]
Name: "pt"; MessagesFile: "compiler:Languages\BrazilianPortuguese.isl"
Name: "en"; MessagesFile: "compiler:Default.isl"
Name: "es"; MessagesFile: "compiler:Languages\Spanish.isl"
Name: "fr"; MessagesFile: "compiler:Languages\French.isl"
Name: "de"; MessagesFile: "compiler:Languages\German.isl"
Name: "it"; MessagesFile: "compiler:Languages\Italian.isl"
Name: "ru"; MessagesFile: "compiler:Languages\Russian.isl"
Name: "ja"; MessagesFile: "compiler:Languages\Japanese.isl"
Name: "zh"; MessagesFile: "Languages\ChineseSimplified.isl"
Name: "ko"; MessagesFile: "compiler:Languages\Korean.isl"
Name: "tr"; MessagesFile: "compiler:Languages\Turkish.isl"
Name: "id"; MessagesFile: "Languages\Indonesian.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
Source: "..\..\artifacts\windows\*"; DestDir: "{app}"; Excludes: "*.pdb"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#AppExeName}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#AppExeName}"; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: nowait postinstall skipifsilent
