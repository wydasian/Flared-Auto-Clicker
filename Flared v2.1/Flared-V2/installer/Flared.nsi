Unicode True
!include "MUI2.nsh"
!include "LogicLib.nsh"
!include "x64.nsh"
!define APP "Flared V2"
!define UNINST "Software\Microsoft\Windows\CurrentVersion\Uninstall\Flared"
!define RUN "Software\Microsoft\Windows\CurrentVersion\Run"
Name "${APP}"
OutFile "..\artifacts\FlaredSetup.exe"
InstallDir "$LOCALAPPDATA\Programs\Flared"
InstallDirRegKey HKCU "${UNINST}" "InstallLocation"
RequestExecutionLevel user
SetCompressor /SOLID lzma
VIProductVersion "2.2.0.0"
VIAddVersionKey "ProductName" "${APP}"
VIAddVersionKey "FileVersion" "2.2.0"
VIAddVersionKey "FileDescription" "Flared Setup"
VIAddVersionKey "LegalCopyright" "Flared contributors"
!define MUI_ICON "..\assets\Flared.ico"
!define MUI_UNICON "..\assets\Flared.ico"
!define MUI_ABORTWARNING
!define MUI_WELCOMEPAGE_TITLE "Welcome to Flared V2"
!define MUI_WELCOMEPAGE_TEXT "Precision. Performance. Control.$\r$\n$\r$\nThis setup installs Flared V2 2.2.0 for your Windows account. Exit Flared before continuing."
!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_DIRECTORY
!insertmacro MUI_PAGE_COMPONENTS
!insertmacro MUI_PAGE_INSTFILES
!define MUI_FINISHPAGE_RUN "$INSTDIR\Flared.exe"
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "English"
Function .onInit
 ${IfNot} ${RunningX64}
   MessageBox MB_OK "Windows x64 is required."
   Abort
 ${EndIf}
FunctionEnd
!macro RequireClosed
CheckRunning:
 System::Call 'kernel32::OpenMutexW(i 0x100000, i 0, w "Local\Flared.Automation.1") p.r0'
 ${If} $0 != 0
   System::Call 'kernel32::CloseHandle(p r0)'
   MessageBox MB_RETRYCANCEL|MB_ICONEXCLAMATION "Exit Flared from its tray menu before continuing." /SD IDCANCEL IDRETRY CheckRunning
   Abort
 ${EndIf}
!macroend
Section "Flared V2" SEC_MAIN
 SectionIn RO
 !insertmacro RequireClosed
 SetOutPath "$INSTDIR"
 File "..\artifacts\portable\Flared.exe"
 File "..\LICENSE"
 File "..\THIRD_PARTY.md"
 WriteUninstaller "$INSTDIR\Uninstall.exe"
 WriteRegStr HKCU "${UNINST}" "DisplayName" "${APP}"
 WriteRegStr HKCU "${UNINST}" "DisplayVersion" "2.2.0"
 WriteRegStr HKCU "${UNINST}" "DisplayIcon" "$INSTDIR\Flared.exe"
 WriteRegStr HKCU "${UNINST}" "InstallLocation" "$INSTDIR"
 WriteRegStr HKCU "${UNINST}" "UninstallString" '"$INSTDIR\Uninstall.exe"'
SectionEnd
Section "Start Menu shortcut"
 CreateShortcut "$SMPROGRAMS\Flared V2.lnk" "$INSTDIR\Flared.exe"
SectionEnd
Section /o "Desktop shortcut"
 CreateShortcut "$DESKTOP\Flared V2.lnk" "$INSTDIR\Flared.exe"
SectionEnd
Section /o "Start with Windows"
 WriteRegStr HKCU "${RUN}" "Flared" '"$INSTDIR\Flared.exe"'
SectionEnd
Section "Uninstall"
 !insertmacro RequireClosed
 Delete "$INSTDIR\Flared.exe"
 Delete "$INSTDIR\LICENSE"
 Delete "$INSTDIR\THIRD_PARTY.md"
 Delete "$INSTDIR\Uninstall.exe"
 Delete "$DESKTOP\Flared V2.lnk"
 Delete "$SMPROGRAMS\Flared V2.lnk"
 ReadRegStr $1 HKCU "${RUN}" "Flared"
 ${If} $1 == '"$INSTDIR\Flared.exe"'
   DeleteRegValue HKCU "${RUN}" "Flared"
 ${EndIf}
 DeleteRegKey HKCU "${UNINST}"
 RMDir "$INSTDIR"
SectionEnd
