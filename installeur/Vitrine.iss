; Installeur de Vitrine (Inno Setup 6), construit par la CI sur un runner Windows :
;   ISCC /DVersion=0.1.N /DExe=<dossier de Vitrine.exe> installeur\Vitrine.iss
; Repris de Témoin. Installe pour l'utilisateur seul, sans droits administrateur, là où la mise à
; jour de l'app remplace ensuite l'exe : %LOCALAPPDATA%\Programs\Vitrine\Vitrine.exe.
; Le démarrage avec Windows n'est pas ici : Vitrine crée elle-même sa tâche planifiée « Vitrine »
; (ouverture de session, réglage du menu de l'icône) ; la désinstallation la supprime, ainsi que
; l'ancienne valeur de la clé Run.

#ifndef Version
  #define Version "0.0.0"
#endif
#ifndef Exe
  #define Exe "..\publi"
#endif

[Setup]
; Ne jamais changer : Windows reconnaît l'installation (et sa désinstallation) par cet identifiant.
AppId={{B9A4D0C1-CFC0-4639-B588-B5CF8EDD49FA}
AppName=Vitrine
AppVersion={#Version}
AppVerName=Vitrine
AppPublisher=Léo
AppPublisherURL=https://github.com/Epoustouflant/vitrine
DefaultDirName={localappdata}\Programs\Vitrine
DisableDirPage=yes
DisableProgramGroupPage=yes
DisableReadyPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
WizardStyle=modern
; Une Vitrine en marche est fermée avant d'écraser son exe, puis relancée par la dernière page.
CloseApplications=force
RestartApplications=no
UninstallDisplayName=Vitrine
UninstallDisplayIcon={app}\Vitrine.exe
; Images tirées du logo par installeur/images.py ; Inno Setup prend la plus proche de l'échelle de l'écran.
SetupIconFile=..\logo\vitrine.ico
WizardSmallImageFile=assistant-petit-100.bmp,assistant-petit-150.bmp,assistant-petit-200.bmp,assistant-petit-250.bmp
WizardImageFile=assistant-grand-100.bmp,assistant-grand-150.bmp,assistant-grand-200.bmp,assistant-grand-250.bmp
OutputDir={#Exe}
OutputBaseFilename=Vitrine-installation
Compression=lzma2
SolidCompression=yes

[Languages]
Name: "fr"; MessagesFile: "compiler:Languages\French.isl"

[Files]
Source: "{#Exe}\Vitrine.exe"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{userprograms}\Vitrine"; Filename: "{app}\Vitrine.exe"

[Registry]
; Rien n'est écrit à l'installation (ValueType none) : la valeur posée par une ancienne Vitrine part à la désinstallation.
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: none; ValueName: "Vitrine"; Flags: uninsdeletevalue dontcreatekey

[Run]
Filename: "{app}\Vitrine.exe"; Description: "Lancer Vitrine"; Flags: nowait postinstall skipifsilent

[UninstallRun]
; Ferme la Vitrine installée, et elle seule (pas une copie d'essai lancée d'ailleurs).
Filename: "powershell.exe"; Parameters: "-NoProfile -NonInteractive -Command ""Get-CimInstance Win32_Process -Filter \""Name='Vitrine.exe'\"" | Where-Object ExecutablePath -eq '{app}\Vitrine.exe' | ForEach-Object {{ Stop-Process -Id $_.ProcessId -Force }"""; Flags: runhidden waituntilterminated; RunOnceId: "FermerVitrine"
; Retire la tâche d'ouverture de session (absente si le démarrage avec Windows était coupé).
Filename: "schtasks.exe"; Parameters: "/Delete /TN ""Vitrine"" /F"; Flags: runhidden waituntilterminated; RunOnceId: "TacheVitrine"
; Remet les icônes du bureau que les dossiers de Vitrine avaient masquées.
Filename: "{app}\Vitrine.exe"; Parameters: "--remettre-icones"; Flags: runhidden waituntilterminated; RunOnceId: "RemettreIcones"

[UninstallDelete]
; Restes de la mise à jour depuis l'app.
Type: files; Name: "{app}\Vitrine.exe.ancien"
Type: files; Name: "{app}\Vitrine.exe.nouveau"
Type: files; Name: "{app}\Vitrine.exe.nouveau.partiel"

[Code]
function RuntimeDesktop10Present: Boolean;
var
  Trouve: TFindRec;
begin
  Result := FindFirst(ExpandConstant('{commonpf64}\dotnet\shared\Microsoft.WindowsDesktop.App\10.*'), Trouve);
  if Result then
    FindClose(Trouve);
end;

function InitializeSetup: Boolean;
var
  Erreur: Integer;
  Ouverte: Boolean;
begin
  Result := True;
  if not RuntimeDesktop10Present then
    if MsgBox('Vitrine a besoin du .NET Desktop Runtime 10, absent de ce PC.' + #13#10 +
              'Ouvrir sa page de téléchargement ? L''installation de Vitrine continue ensuite.',
              mbConfirmation, MB_YESNO) = IDYES then
      Ouverte := ShellExecAsOriginalUser('open', 'https://dotnet.microsoft.com/download/dotnet/10.0', '', '',
                                         SW_SHOWNORMAL, ewNoWait, Erreur);
end;
