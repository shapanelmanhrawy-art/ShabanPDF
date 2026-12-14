[Setup]
AppId={{7C1B6E0A-2F4D-4E55-9C0B-5A7D3E9B1F42}
AppName=Shaban Interactive PDF
AppVersion=0.1.0
DefaultDirName={autopf}\Shaban Interactive PDF
DefaultGroupName=Shaban Interactive PDF
UninstallDisplayIcon={app}\ShabanPDF.exe
SetupIconFile=..\src\App\Assets\app.ico
OutputDir=..\release
OutputBaseFilename=ShabanPDF-Setup-0.1.0
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
Compression=lzma2
SolidCompression=yes
ChangesAssociations=yes

[Languages]
#if FileExists(CompilerPath + "Languages\Arabic.isl")
Name: "arabic"; MessagesFile: "compiler:Languages\Arabic.isl"
#endif
Name: "english"; MessagesFile: "compiler:Default.isl"

[Files]
Source: "..\publish\*"; DestDir: "{app}"; Flags: recursesubdirs ignoreversion

[Icons]
Name: "{group}\Shaban Interactive PDF"; Filename: "{app}\ShabanPDF.exe"
Name: "{autodesktop}\Shaban Interactive PDF"; Filename: "{app}\ShabanPDF.exe"

[Registry]
; adds the app to "Open with" for PDF files without taking over the user's default
Root: HKA; Subkey: "Software\Classes\ShabanPDF.pdf"; ValueType: string; ValueData: "PDF"; Flags: uninsdeletekey
Root: HKA; Subkey: "Software\Classes\ShabanPDF.pdf\shell\open\command"; ValueType: string; ValueData: """{app}\ShabanPDF.exe"" ""%1"""
Root: HKA; Subkey: "Software\Classes\.pdf\OpenWithProgids"; ValueType: string; ValueName: "ShabanPDF.pdf"; ValueData: ""; Flags: uninsdeletevalue

[Run]
Filename: "{app}\ShabanPDF.exe"; Description: "تشغيل البرنامج"; Flags: nowait postinstall skipifsilent
