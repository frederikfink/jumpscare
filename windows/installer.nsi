; The download: installs Jumpscare for one user, without administrator rights.
; make windows builds it.
Unicode true
ManifestDPIAware true
RequestExecutionLevel user
SetCompressor /SOLID lzma
Name "Jumpscare"
OutFile "${OUT}"
VIProductVersion "${FOUR_PART_VERSION}"
VIAddVersionKey ProductName "Jumpscare"
VIAddVersionKey FileDescription "Jumpscare Setup"
VIAddVersionKey FileVersion "${VERSION}"
VIAddVersionKey ProductVersion "${VERSION}"
VIAddVersionKey LegalCopyright "Frederik Fink"

!include LogicLib.nsh
!include MUI2.nsh
!define MUI_ICON "App/Jumpscare.ico"
!define MUI_UNICON "App/Jumpscare.ico"
!define UNINSTALL "Software\Microsoft\Windows\CurrentVersion\Uninstall\Jumpscare"
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "English"

; An update starts while the old copy is quitting, and Windows can't replace a program that runs.
!macro RemoveApp
	SetOutPath "$TEMP"
	${For} $0 1 20
		ClearErrors
		Delete "$INSTDIR\Jumpscare.exe"
		${IfNot} ${Errors}
			${Break}
		${EndIf}
		${If} $0 == 8
			nsExec::Exec 'taskkill /F /IM Jumpscare.exe'
			Pop $1
		${EndIf}
		Sleep 500
	${Next}
	RMDir /r "$INSTDIR"
!macroend

; Set here so /D= can't change it, because everything in this folder is removed.
!macro SetFolder
	StrCpy $INSTDIR "$LOCALAPPDATA\Programs\Jumpscare"
!macroend

Function .onInit
	!insertmacro SetFolder
FunctionEnd

Function un.onInit
	!insertmacro SetFolder
FunctionEnd

Section
	!insertmacro RemoveApp
	SetOutPath "$INSTDIR"
	File /r "${APP}/*"
	WriteUninstaller "$INSTDIR\Uninstall.exe"
	CreateShortcut "$SMPROGRAMS\Jumpscare.lnk" "$INSTDIR\Jumpscare.exe"
	WriteRegStr HKCU "${UNINSTALL}" DisplayName "Jumpscare"
	WriteRegStr HKCU "${UNINSTALL}" DisplayVersion "${VERSION}"
	WriteRegStr HKCU "${UNINSTALL}" DisplayIcon "$INSTDIR\Jumpscare.exe"
	WriteRegStr HKCU "${UNINSTALL}" Publisher "Frederik Fink"
	WriteRegStr HKCU "${UNINSTALL}" UninstallString '"$INSTDIR\Uninstall.exe"'
	WriteRegStr HKCU "${UNINSTALL}" QuietUninstallString '"$INSTDIR\Uninstall.exe" /S'
	WriteRegDWORD HKCU "${UNINSTALL}" NoModify 1
	WriteRegDWORD HKCU "${UNINSTALL}" NoRepair 1
	Exec '"$INSTDIR\Jumpscare.exe"'
	SetAutoClose true
SectionEnd

Section Uninstall
	!insertmacro RemoveApp
	Delete "$SMPROGRAMS\Jumpscare.lnk"
	; The settings hold the private calendar links, so they go too.
	RMDir /r "$APPDATA\Jumpscare"
	RMDir /r "$LOCALAPPDATA\Jumpscare"
	DeleteRegKey HKCU "${UNINSTALL}"
	DeleteRegValue HKCU "Software\Microsoft\Windows\CurrentVersion\Run" "Jumpscare"
	DeleteRegValue HKCU "Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run" "Jumpscare"
SectionEnd
