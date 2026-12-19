#define MyAppName "Vexa"
#ifndef MyAppVersion
  #define MyAppVersion "2.0.0"
#endif
#define MyAppPublisher "Vexa"
#define MyAppExeName "VexaStudio.exe"
#define MyPublishDir "..\src\VexaDeck.Server\bin\Release\net10.0-windows10.0.19041.0\win-x64\publish"
#define MyDeskDir "..\..\VexaDesk\bin\publish"

[Setup]
AppId={{8C1F4E2A-6B7D-4F90-A3C5-2E8D7B1A9F04}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
DefaultDirName={autopf}\{#MyAppName}
DefaultGroupName={#MyAppName}
AllowNoIcons=yes
LicenseFile=..\..\LICENSE
OutputDir=..\..\dist
OutputBaseFilename=VexaStudio-Setup-{#MyAppVersion}
SetupIconFile=app.ico
Compression=lzma2/ultra64
SolidCompression=yes
WizardStyle=modern
PrivilegesRequired=admin
ArchitecturesInstallIn64BitMode=x64compatible
ArchitecturesAllowed=x64compatible
CloseApplications=yes
RestartApplications=no
UsePreviousAppDir=yes
DisableDirPage=auto
DisableProgramGroupPage=auto

[Languages]
Name: "spanish"; MessagesFile: "compiler:Languages\Spanish.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Types]
Name: "full"; Description: "Vexa Studio (recomendado)"
Name: "custom"; Description: "Personalizada"; Flags: iscustom

[Components]
Name: "studio"; Description: "Vexa Studio (obligatorio)"; Types: full custom; Flags: fixed
Name: "vexadesk"; Description: "VexaDesk (opcional)"; Types: custom

; Un portable.flag suelto en la carpeta de instalación hace que el Core guarde
; los datos en {app}\data y muera con UnauthorizedAccessException al arrancar,
; porque Program Files no es escribible para el usuario.
[InstallDelete]
Type: files; Name: "{app}\portable.flag"
Type: dirifempty; Name: "{app}\data"

[Files]
Source: "{#MyPublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "{#MyDeskDir}\*"; DestDir: "{app}"; Components: vexadesk; Flags: ignoreversion recursesubdirs createallsubdirs skipifsourcedoesntexist

[Icons]
Name: "{group}\Vexa Studio"; Filename: "{app}\{#MyAppExeName}"; IconFilename: "{app}\app.ico"
Name: "{group}\{cm:UninstallProgram,Vexa}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\Vexa Studio"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon; IconFilename: "{app}\app.ico"

[Run]
Filename: "netsh.exe"; Parameters: "advfirewall firewall add rule name=""Vexa Studio"" dir=in action=allow protocol=TCP localport=47800,47801 profile=private program=""{app}\{#MyAppExeName}"""; Flags: runhidden
Filename: "netsh.exe"; Parameters: "advfirewall firewall add rule name=""Vexa Studio mDNS"" dir=in action=allow protocol=UDP localport=5353 profile=private program=""{app}\{#MyAppExeName}"""; Flags: runhidden
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchProgram,Vexa Studio}"; Flags: nowait postinstall skipifsilent runasoriginaluser

[Registry]
; Inicio con Windows sin UAC: clave Run del usuario, apuntando al Core en segundo plano.
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "VexaStudio"; ValueData: """{app}\{#MyAppExeName}"" --background"; Flags: uninsdeletevalue

[UninstallRun]
Filename: "taskkill.exe"; Parameters: "/im {#MyAppExeName} /f"; Flags: runhidden; RunOnceId: "KillVexaStudio"
Filename: "netsh.exe"; Parameters: "advfirewall firewall delete rule name=""Vexa Studio"""; Flags: runhidden; RunOnceId: "DeleteVexaStudioFirewall"
Filename: "netsh.exe"; Parameters: "advfirewall firewall delete rule name=""Vexa Studio mDNS"""; Flags: runhidden; RunOnceId: "DeleteVexaStudioMdnsFirewall"

[Code]
var
  DataDirPage: TInputDirWizardPage;

function IsAppInstalled(): Boolean;
begin
  Result := RegKeyExists(HKLM64, 'Software\Microsoft\Windows\CurrentVersion\Uninstall\{#SetupSetting("AppId")}_is1') or
            RegKeyExists(HKLM32, 'Software\Microsoft\Windows\CurrentVersion\Uninstall\{#SetupSetting("AppId")}_is1') or
            RegKeyExists(HKCU64, 'Software\Microsoft\Windows\CurrentVersion\Uninstall\{#SetupSetting("AppId")}_is1') or
            RegKeyExists(HKCU32, 'Software\Microsoft\Windows\CurrentVersion\Uninstall\{#SetupSetting("AppId")}_is1') or
            FileExists(ExpandConstant('{app}\{#MyAppExeName}'));
end;

function FindOldUninstaller(): String;
var
  Candidates: array[0..2] of String;
  I: Integer;
  Base: String;
begin
  Result := '';
  Candidates[0] := 'VexaDeck';
  Candidates[1] := 'NexoDeck';
  Candidates[2] := 'OpenDeck';
  for I := 0 to 2 do
  begin
    Base := ExpandConstant('{autopf}\') + Candidates[I] + '\unins000.exe';
    if FileExists(Base) then begin Result := Base; Exit; end;
    Base := ExpandConstant('{localappdata}\Programs\') + Candidates[I] + '\unins000.exe';
    if FileExists(Base) then begin Result := Base; Exit; end;
  end;
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  ResultCode: Integer;
  OldUninstaller: String;
begin
  // Terminar el Core si está en ejecución antes de actualizar los archivos binarios.
  Exec('taskkill.exe', '/im {#MyAppExeName} /f', '', SW_HIDE, ewWaitUntilTerminated, ResultCode);

  // Detectar instalaciones anteriores (OpenDeck, NexoDeck, VexaDeck) y ofrecer desinstalarlas.
  OldUninstaller := FindOldUninstaller();
  if (OldUninstaller <> '') and not IsAppInstalled() then
  begin
    if MsgBox('Se encontró una versión anterior de VexaDeck/OpenDeck/NexoDeck.'#13#10 +
              '¿Querés desinstalarla antes de instalar Vexa?'#13#10#13#10 +
              'Tu configuración se conserva y se copia a la carpeta nueva.',
              mbConfirmation, MB_YESNO) = IDYES then
    begin
      Exec(OldUninstaller, '/VERYSILENT /SUPPRESSMSGBOXES /NORESTART', '', SW_HIDE, ewWaitUntilTerminated, ResultCode);
    end;
  end;

  Result := '';
end;

function ShouldSkipPage(PageID: Integer): Boolean;
begin
  Result := False;
  // Si la aplicación ya está instalada, saltar la página de selección de carpeta de datos para preservar la configuración existente.
  if (PageID = DataDirPage.ID) and IsAppInstalled() then
    Result := True;
end;

procedure InitializeWizard;
begin
  DataDirPage := CreateInputDirPage(wpSelectDir,
    'Carpeta de datos (DataDir)',
    'Elegí dónde querés guardar tu configuración, certificados y registros.',
    'Se guardarán tu configuración (config.json), certificados de seguridad local, íconos de aplicaciones y scripts autorizados.'#13#10 +
    'Recomendado: mantener la ubicación predeterminada en tu carpeta de usuario (%AppData%\Vexa).',
    False, '');
  DataDirPage.Add('');
  DataDirPage.Values[0] := ExpandConstant('{userappdata}\Vexa');
end;

procedure CurStepChanged(CurStep: TSetupStep);
var
  AppDataDir: String;
  OldAppDataDir: String;
  ChosenDir: String;
  BootstrapPath: String;
  OldBootstrapPath: String;
  JsonContent: String;
begin
  if CurStep = ssPostInstall then
  begin
    AppDataDir := ExpandConstant('{userappdata}\Vexa');
    OldAppDataDir := ExpandConstant('{userappdata}\VexaDeck');
    BootstrapPath := AppDataDir + '\bootstrap.json';
    OldBootstrapPath := OldAppDataDir + '\bootstrap.json';

    // Solo creamos bootstrap.json en instalaciones nuevas; en actualizaciones preservamos la configuración.
    if not FileExists(BootstrapPath) then
    begin
      ForceDirectories(AppDataDir);
      if FileExists(OldBootstrapPath) then
      begin
        // Copia del bootstrap de VexaDeck; el original queda intacto.
        FileCopy(OldBootstrapPath, BootstrapPath, False);
      end
      else
      begin
        ChosenDir := DataDirPage.Values[0];
        if ChosenDir = '' then
          ChosenDir := ExpandConstant('{userappdata}\Vexa');

        ForceDirectories(ChosenDir);

        StringChangeEx(ChosenDir, '\', '\\', True);
        JsonContent := '{"dataDir":"' + ChosenDir + '"}';
        SaveStringToFile(BootstrapPath, JsonContent, False);
      end;
    end;
  end;
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  DataDir: string;
begin
  if CurUninstallStep = usPostUninstall then
  begin
    DataDir := ExpandConstant('{userappdata}\Vexa');
    if DirExists(DataDir) then
    begin
      if MsgBox('¿Deseás eliminar también la carpeta de datos y configuraciones personales?'#13#10#13#10 +
                'Ubicación: ' + DataDir, mbConfirmation, MB_YESNO or MB_DEFBUTTON2) = IDYES then
      begin
        DelTree(DataDir, True, True, True);
      end;
    end;
  end;
end;
