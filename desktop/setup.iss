[Setup]
AppId=Novacraft.NovaInvoice.Desktop
AppName=NovaInvoice Desktop
AppVersion=2.1
AppPublisher=Novacraft Technology
DefaultDirName={localappdata}\Programs\NovaInvoiceDesktop
PrivilegesRequired=lowest
DisableProgramGroupPage=yes
WizardStyle=modern
SetupIconFile=Nova.ico
UninstallDisplayIcon={app}\Nova.exe
OutputBaseFilename=NovaInvoice-Desktop-Setup-2.1
Compression=lzma2
[Files]
Source: "Nova.exe"; DestDir: "{app}"; Flags: ignoreversion
[Icons]
Name: "{autoprograms}\NovaInvoice Desktop"; Filename: "{app}\Nova.exe"
Name: "{autodesktop}\NovaInvoice Desktop"; Filename: "{app}\Nova.exe"
[Run]
Filename: "{app}\Nova.exe"; Description: "Launch NovaInvoice Desktop"; Flags: nowait postinstall skipifsilent
