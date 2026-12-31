; Instalador do Jump IT Unplugged (Inno Setup 6). Gerar com: build.ps1
#ifndef AppVersion
  #define AppVersion "0.0.0"
#endif
#define ExeName "JumpIT-Unplugged.exe"

[Setup]
AppId={{B7E0A5C2-3F6D-4B0B-9E57-51D0C6A2F8E1}
AppName=Jump IT Unplugged
AppVersion={#AppVersion}
AppPublisher=Jump IT
AppPublisherURL=https://jumpit.com.br
DefaultDirName={autopf}\Jump IT Unplugged
DisableDirPage=yes
DisableProgramGroupPage=yes
PrivilegesRequired=admin
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=..\dist
OutputBaseFilename=JumpIT-Unplugged-Setup
SetupIconFile=..\assets\icon.ico
UninstallDisplayIcon={app}\{#ExeName}
UninstallDisplayName=Jump IT Unplugged
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
CloseApplications=no

[Languages]
Name: "brazilianportuguese"; MessagesFile: "compiler:Languages\BrazilianPortuguese.isl"

[Files]
Source: "..\dist\{#ExeName}"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\Jump IT Unplugged"; Filename: "{app}\{#ExeName}"

[UninstallRun]
Filename: "{app}\{#ExeName}"; Parameters: "--desinstalar"; Flags: runhidden; RunOnceId: "Remover"

[UninstallDelete]
Type: files; Name: "{app}\unplugged.log"

[Registry]
Root: HKLM; Subkey: "Software\Jump IT\Unplugged"; Flags: uninsdeletekey

[Code]
function InitializeSetup(): Boolean;
var
  Modelo: String;
begin
  RegQueryStringValue(HKLM, 'HARDWARE\DESCRIPTION\System\BIOS', 'SystemProductName', Modelo);
  Result := Pos('83ME', Modelo) = 1;
  if not Result then
    SuppressibleMsgBox('Este programa foi feito só para o Lenovo LOQ 15IAX9E (83ME).' + #13#10 + 'Modelo deste computador: ' + Modelo, mbError, MB_OK, IDOK);
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  R: Integer;
begin
  Result := '';
  if FileExists(ExpandConstant('{app}\{#ExeName}')) then
    Exec(ExpandConstant('{app}\{#ExeName}'), '--parar', '', SW_HIDE, ewWaitUntilTerminated, R);
end;

procedure CurStepChanged(CurStep: TSetupStep);
var
  R: Integer;
begin
  if CurStep = ssPostInstall then
    if not Exec(ExpandConstant('{app}\{#ExeName}'), '--instalar', '', SW_HIDE, ewWaitUntilTerminated, R) or (R <> 0) then
      SuppressibleMsgBox('O programa foi copiado, mas não consegui deixá-lo iniciando com o Windows (código ' + IntToStr(R) + ').', mbError, MB_OK, IDOK);
end;