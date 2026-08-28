; Inno Setup script for the Elendheim Cipher installer.
; Build it with:  ISCC.exe installer\ElendheimCipher.iss
; Expects publish\ElendheimCipher.exe to exist, so run the dotnet publish first.

#define AppName "Elendheim Cipher"
#define AppVersion "1.0"
#define AppPublisher "Henry Elendheim"
#define AppUrl "https://github.com/HenryElendheim/Elendheim-Cipher"
#define AppExe "ElendheimCipher.exe"

[Setup]
; Keep this AppId fixed forever -> it is how Windows recognises an upgrade
; of an existing install rather than a second copy alongside it.
AppId={{B5443F0C-4B15-48E3-B3B4-643D0C92B5F1}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} v{#AppVersion}
AppPublisher={#AppPublisher}
AppPublisherURL={#AppUrl}
AppSupportURL={#AppUrl}/issues
AppUpdatesURL={#AppUrl}/releases
DefaultDirName={autopf}\Elendheim Cipher
DefaultGroupName=Elendheim
DisableProgramGroupPage=yes
LicenseFile=..\LICENSE
OutputDir=..\dist
OutputBaseFilename=ElendheimCipherSetup
UninstallDisplayName={#AppName}
UninstallDisplayIcon={app}\{#AppExe}
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible

; Per-user install, so testers never see a UAC prompt
PrivilegesRequired=lowest

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "..\publish\{#AppExe}"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#AppExe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#AppExe}"; Description: "{cm:LaunchProgram,{#StringChange(AppName, '&', '&&')}}"; Flags: nowait postinstall skipifsilent
