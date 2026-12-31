; Instalador do Jump IT Unplugged (Inno Setup 6.6 ou mais novo). Gerar com: build.ps1
; /DTeste gera uma copia sem administrador, so para conferir as telas (nao serve para instalar).
#ifndef AppVersion
  #define AppVersion "0.0.0"
#endif
#define ExeName "JumpIT-Unplugged.exe"
#define Pasta "Jump IT Unplugged"

[Setup]
#ifdef Teste
AppId=JumpITUnpluggedTeste
PrivilegesRequired=lowest
OutputBaseFilename=teste-telas
OutputDir=..\diagnostico
#else
AppId={{B7E0A5C2-3F6D-4B0B-9E57-51D0C6A2F8E1}
PrivilegesRequired=admin
OutputBaseFilename=JumpIT-Unplugged-Setup
OutputDir=..\dist
#endif
AppName=Jump IT Unplugged
AppVersion={#AppVersion}
AppVerName=Jump IT Unplugged {#AppVersion}
AppPublisher=Jump IT
AppPublisherURL=https://jumpit.com.br
AppSupportURL=https://github.com/kadulessa/jump-it-unplugged/issues
AppUpdatesURL=https://github.com/kadulessa/jump-it-unplugged/releases/latest
VersionInfoVersion={#AppVersion}
DefaultDirName={autopf}\{#Pasta}
; numa atualizacao, mantem a pasta ja usada; para mudar, desinstale antes
DisableDirPage=auto
DirExistsWarning=no
DisableWelcomePage=no
DisableReadyPage=no
DisableProgramGroupPage=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
SetupIconFile=..\assets\icon.ico
WizardStyle=modern dynamic
WizardImageFile=..\assets\instalador_lateral_*.bmp
WizardSmallImageFile=..\assets\instalador_canto_*.png
WizardImageFileDynamicDark=..\assets\instalador_lateral_*.bmp
WizardSmallImageFileDynamicDark=..\assets\instalador_canto_*.png
UninstallDisplayIcon={app}\{#ExeName}
UninstallDisplayName=Jump IT Unplugged
Compression=lzma2
SolidCompression=yes
CloseApplications=no
UsedUserAreasWarning=no

[Languages]
Name: "brazilianportuguese"; MessagesFile: "compiler:Languages\BrazilianPortuguese.isl"

[Messages]
WelcomeLabel1=Bem-vindo ao Jump IT Unplugged
WelcomeLabel2=Mais bateria no Lenovo LOQ 15IAX9E.%n%nEste assistente vai instalar a versão {#AppVersion}, que:%n%n•  desliga a RTX 3050 quando você tira o notebook da tomada;%n•  na bateria, apaga a luz do teclado junto com a tela;%n•  inicia com o Windows e fica perto do relógio.%n%nAplicativo independente e gratuito, sem vínculo com a Lenovo, a NVIDIA ou a Microsoft.
ClickNext=Clique em Avançar para continuar ou em Cancelar para sair.
WizardSelectDir=Pasta de instalação
SelectDirDesc=Onde o Jump IT Unplugged deve ser instalado?
SelectDirLabel3=O Jump IT Unplugged será instalado nesta pasta.
SelectDirBrowseLabel=Para usar outra pasta, clique em Procurar. Depois, clique em Avançar.
DiskSpaceMBLabel=Espaço necessário: [mb] MB.
SelectTasksLabel2=Escolha o que mais você quer e clique em Avançar.
WizardReady=Pronto para instalar
ReadyLabel1=Tudo certo para instalar o Jump IT Unplugged.
ReadyLabel2a=Clique em Instalar para começar ou em Voltar para mudar alguma opção.
ReadyLabel2b=Clique em Instalar para começar.
ClickFinish=Clique em Concluir para sair do instalador.
FinishedHeadingLabel=Tudo pronto!
FinishedLabelNoIcons=O Jump IT Unplugged foi instalado.
FinishedLabel=O Jump IT Unplugged já está funcionando perto do relógio. Clique no ícone para ver a situação da RTX e as opções. Se ele não aparecer, clique na setinha ao lado do relógio.%n%nPara remover, use Configurações > Aplicativos.

[Tasks]
Name: "menuiniciar"; Description: "Mostrar o aplicativo no Menu Iniciar"
Name: "desktopicon"; Description: "Criar um atalho na Área de Trabalho"; Flags: unchecked

; quem reinstala e desmarca um atalho deixa de ve-lo
[InstallDelete]
Type: files; Name: "{autoprograms}\Jump IT Unplugged.lnk"; Tasks: not menuiniciar
Type: files; Name: "{autoprograms}\Desinstalar Jump IT Unplugged.lnk"; Tasks: not menuiniciar
Type: files; Name: "{autodesktop}\Jump IT Unplugged.lnk"; Tasks: not desktopicon

[Files]
Source: "..\dist\{#ExeName}"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\Jump IT Unplugged"; Filename: "{app}\{#ExeName}"; Tasks: menuiniciar
Name: "{autoprograms}\Desinstalar Jump IT Unplugged"; Filename: "{uninstallexe}"; Tasks: menuiniciar
Name: "{autodesktop}\Jump IT Unplugged"; Filename: "{app}\{#ExeName}"; Tasks: desktopicon

[Run]
Filename: "https://github.com/kadulessa/jump-it-unplugged"; Description: "Ver a página do programa"; Flags: postinstall shellexec runasoriginaluser nowait skipifsilent unchecked

[UninstallRun]
Filename: "{app}\{#ExeName}"; Parameters: "--desinstalar"; Flags: runhidden; RunOnceId: "Remover"

[UninstallDelete]
Type: files; Name: "{app}\unplugged.log"
Type: filesandordirs; Name: "{app}\atualizacao"
Type: dirifempty; Name: "{app}"

[Registry]
Root: HKLM; Subkey: "Software\Jump IT\Unplugged"; Flags: uninsdeletekey
Root: HKCU; Subkey: "Software\Jump IT\Unplugged"; Flags: dontcreatekey uninsdeletekey

[Code]
function GetDriveType(Raiz: String): Cardinal; external 'GetDriveTypeW@kernel32.dll stdcall';
function GetVolumeInformation(Raiz: String; Nome, TamNome, Serie, MaxComp, Opcoes: Cardinal; Sistema: String; TamSistema: Cardinal): Boolean;
  external 'GetVolumeInformationW@kernel32.dll stdcall';

// O programa roda como administrador: a pasta precisa ser uma que so administrador consiga mudar.
function ProblemaDaPasta(P: String): String;
var
  Raiz, Sistema: String;
begin
  Result := '';
  Raiz := AddBackslash(ExtractFileDrive(P));
  Sistema := StringOfChar(#0, 32);
  if (GetDriveType(Raiz) <> 3) or not GetVolumeInformation(Raiz, 0, 0, 0, 0, 0, Sistema, 32) or (Pos('NTFS', Sistema) <> 1) then
    Result := 'Escolha um disco interno do notebook. Pen drives, discos externos e pastas de rede não servem.'
  else if (Pos(Lowercase(AddBackslash(ExtractFileDir(GetEnv('PUBLIC')))), Lowercase(AddBackslash(P))) = 1) or
          (Pos(Lowercase(AddBackslash(GetEnv('ProgramData'))), Lowercase(AddBackslash(P))) = 1) then
    Result := 'Downloads, Documentos e outras pastas de usuário não servem, nem a ProgramData: ali outros programas poderiam alterar o aplicativo, que roda como administrador. Use a pasta sugerida ou crie outra, como C:\Aplicativos.';
end;

function NextButtonClick(CurPageID: Integer): Boolean;
var
  P, Erro: String;
begin
  Result := True;
  if CurPageID <> wpSelectDir then Exit;
  P := RemoveBackslashUnlessRoot(ExpandFileName(Trim(WizardDirValue)));
  // sempre numa pasta propria, para nunca mudar as permissoes de uma pasta com outros arquivos
  if CompareText(ExtractFileName(P), '{#Pasta}') <> 0 then
    P := AddBackslash(P) + '{#Pasta}';
  WizardForm.DirEdit.Text := P;
  Erro := ProblemaDaPasta(P);
  if Erro <> '' then
  begin
    SuppressibleMsgBox(Erro, mbError, MB_OK, IDOK);
    Result := False;
  end;
end;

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
  P: String;
begin
  P := ExpandConstant('{app}');
  if CompareText(ExtractFileName(P), '{#Pasta}') <> 0 then
    Result := 'A pasta precisa terminar em "{#Pasta}".'
  else
    Result := ProblemaDaPasta(P);
  if Result <> '' then Exit;
#ifdef Teste
  Result := 'Esta cópia serve só para conferir as telas.';
#else
  if FileExists(P + '\{#ExeName}') then
    Exec(P + '\{#ExeName}', '--parar', '', SW_HIDE, ewWaitUntilTerminated, R);
  // fora de Arquivos de Programas, fecha a pasta: administrador e sistema mudam, os outros so leem
  if Pos(Lowercase(AddBackslash(ExpandConstant('{commonpf64}'))), Lowercase(P)) <> 1 then
    if not ForceDirectories(P) or
       not Exec(ExpandConstant('{sys}\icacls.exe'), '"' + P + '" /setowner *S-1-5-32-544', '', SW_HIDE, ewWaitUntilTerminated, R) or (R <> 0) or
       not Exec(ExpandConstant('{sys}\icacls.exe'), '"' + P + '" /inheritance:r /grant:r *S-1-5-32-544:(OI)(CI)F *S-1-5-18:(OI)(CI)F *S-1-5-32-545:(OI)(CI)RX', '', SW_HIDE, ewWaitUntilTerminated, R) or (R <> 0) then
      Result := 'Não consegui proteger a pasta escolhida. Escolha outra.';
#endif
end;

procedure CurStepChanged(CurStep: TSetupStep);
var
  R: Integer;
begin
  if CurStep = ssPostInstall then
    if not Exec(ExpandConstant('{app}\{#ExeName}'), '--instalar', '', SW_HIDE, ewWaitUntilTerminated, R) or (R <> 0) then
      SuppressibleMsgBox('O programa foi copiado, mas não consegui deixá-lo iniciando com o Windows (código ' + IntToStr(R) + ').', mbError, MB_OK, IDOK);
end;