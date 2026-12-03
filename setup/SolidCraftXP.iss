; Build with Inno Setup 5.6.1.
#ifndef AppVer
#define AppVer "1.0"
#endif
#ifndef Src
#define Src "..\out"
#endif
#ifndef Out
#define Out "..\out"
#endif
[Setup]
AppId=SolidCraftXP
AppName=SolidCraft XP
AppVersion={#AppVer}
DefaultDirName={pf}\SolidCraft XP
DefaultGroupName=SolidCraft XP
OutputDir={#Out}
OutputBaseFilename=SolidCraftXP-{#AppVer}-Setup
LicenseFile=..\LICENSE
InfoBeforeFile=README.TXT
WizardImageFile=wizard.bmp
WizardSmallImageFile=wizard-small.bmp
ChangesAssociations=yes
PrivilegesRequired=admin
DisableWelcomePage=no
DisableDirPage=no
Compression=lzma2
SolidCompression=yes
[Types]
Name: typical; Description: "Typical"
Name: custom; Description: "Custom"; Flags: iscustom
[Components]
Name: program; Description: "SolidCraft XP"; Types: typical custom; Flags: fixed
Name: calvin; Description: "Calvin the Caliper (returns after restart)"; Types: typical custom
Name: messenger; Description: "SolidCraft Messenger"; Types: typical custom
Name: hill; Description: "Hill Background"; Types: typical custom
Name: samples; Description: "Sample Parts"; Types: typical custom
[Tasks]
Name: legacy; Description: "Also open SolidCraft 2000 and 98 parts"; Check: No2000
Name: legacy; Description: "Also open SolidCraft 2000 and 98 parts"; Flags: unchecked; Check: Has2000
[Files]
Source: "{#Src}\SolidCraftXP.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#Src}\SolidCraft.Core.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#Src}\SolidCraftXP.exe.config"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#Src}\Art\*.png"; DestDir: "{app}\Art"; Flags: ignoreversion
Source: "{#Src}\Sounds\*.wav"; DestDir: "{app}\Sounds"; Flags: ignoreversion
Source: "..\samples\*"; DestDir: "{app}\Samples"; Components: samples; Flags: recursesubdirs
Source: "README.TXT"; DestDir: "{app}"
Source: "..\LICENSE"; DestDir: "{app}"; DestName: "LICENSE.TXT"
Source: "..\NOTICE"; DestDir: "{app}"; DestName: "NOTICE.TXT"
[Icons]
Name: "{group}\SolidCraft XP"; Filename: "{app}\SolidCraftXP.exe"
Name: "{group}\Uninstall"; Filename: "{uninstallexe}"
[Registry]
Root: HKCR; Subkey: ".scxp"; ValueType: string; ValueData: "SolidCraftXP.Part"; Flags: uninsdeletevalue
Root: HKCR; Subkey: ".sc2"; ValueType: string; ValueData: "SolidCraftXP.Part"; Tasks: legacy; Flags: uninsdeletevalue
Root: HKCR; Subkey: ".sc98"; ValueType: string; ValueData: "SolidCraftXP.Part"; Tasks: legacy; Flags: uninsdeletevalue
Root: HKCR; Subkey: "SolidCraftXP.Part"; ValueType: string; ValueData: "SolidCraft XP Part"; Flags: uninsdeletekey
Root: HKCR; Subkey: "SolidCraftXP.Part\shell\open\command"; ValueType: string; ValueData: """{app}\SolidCraftXP.exe"" ""%1"""
[Run]
Filename: "{app}\SolidCraftXP.exe"; Description: "Launch SolidCraft XP"; Flags: postinstall nowait skipifsilent
[Code]
var
  KeyPage: TWizardPage;
  KeyBoxes: array[0..4] of TNewEdit;

function Has2000: Boolean;
begin
  Result := RegKeyExists(HKCR, 'SolidCraft2000.Part');
end;

function No2000: Boolean;
begin
  Result := not Has2000;
end;

function ValidKey(K: String): Boolean;
var I, Count: Integer;
begin
  Count := 0;
  Result := False;
  for I := 1 to Length(K) do
    if K[I] <> '-' then begin
      if Pos(K[I], 'BCDFGHJKMPQRTVWXY2346789') = 0 then exit;
      Count := Count + 1;
    end;
  Result := Count = 25;
end;

function ProductKey: String;
var I: Integer;
begin
  Result := Uppercase(ExpandConstant('{param:KEY|}'));
  if Result <> '' then exit;
  for I := 0 to 4 do begin
    if I > 0 then Result := Result + '-';
    Result := Result + Uppercase(KeyBoxes[I].Text);
  end;
end;

procedure KeyChanged(Sender: TObject);
var I: Integer;
begin
  for I := 0 to 3 do
    if (Sender = KeyBoxes[I]) and (Length(KeyBoxes[I].Text) = 5) then
      WizardForm.ActiveControl := KeyBoxes[I+1];
end;

procedure InitializeWizard;
var I: Integer;
begin
  KeyPage := CreateCustomPage(wpLicense, 'Product Key', 'Type the key from your sticker.');
  for I := 0 to 4 do begin
    KeyBoxes[I] := TNewEdit.Create(KeyPage);
    KeyBoxes[I].Parent := KeyPage.Surface;
    KeyBoxes[I].SetBounds(I*ScaleX(85), ScaleY(30), ScaleX(75), ScaleY(24));
    KeyBoxes[I].MaxLength := 5;
    KeyBoxes[I].OnChange := @KeyChanged;
  end;
end;

function NextButtonClick(CurPageID: Integer): Boolean;
begin
  Result := True;
  if CurPageID = KeyPage.ID then begin
    Result := ValidKey(ProductKey);
    if not Result then MsgBox('The product key you typed is invalid.', mbError, MB_OK);
  end;
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  Result := '';
  if not ValidKey(ProductKey) then Result := 'The product key you typed is invalid.';
end;

procedure CurStepChanged(CurStep: TSetupStep);
var Settings, Edition: String;
begin
  if CurStep = ssPostInstall then begin
    Edition := 'Professional';
    if Copy(ProductKey, 1, 1) = 'H' then Edition := 'Home';
    Settings := ExpandConstant('{userappdata}\SolidCraft XP');
    ForceDirectories(Settings);
    SaveStringToFile(Settings + '\settings.xml',
      '<?xml version="1.0"?><settings><ProductKey>' + ProductKey +
      '</ProductKey><Edition>' + Edition + '</Edition><Calvin>' +
      IntToStr(Ord(IsComponentSelected('calvin'))) + '</Calvin><Messenger>' +
      IntToStr(Ord(IsComponentSelected('messenger'))) + '</Messenger><Hill>' +
      IntToStr(Ord(IsComponentSelected('hill'))) + '</Hill></settings>', False);
  end;
end;
