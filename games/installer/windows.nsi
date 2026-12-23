; Bộ cài Windows của game (games/README.md mục "Bộ cài Windows"). Bước "Đóng gói" của .github/workflows/game.yml gọi:
;   makensis -INPUTCHARSET UTF8 -DVERSION=0.1.N -DSRC=<thư mục build Unity> -DOUT=<file .exe> -DSIZE_KB=<n>
;            -DFILES=<files.nsh> [-DICON=<file .ico>] [-DDEV] games/installer/windows.nsi
; FILES là macro RemoveFiles do CI sinh từ thư mục build: xoá đúng từng file và thư mục cấp đầu của game (không xoá cả
; thư mục cài, phòng người chơi chọn thư mục có đồ khác). Cài cho người dùng hiện tại, không hỏi quyền admin.

Unicode true
ManifestDPIAware true
SetCompressor /SOLID lzma
RequestExecutionLevel user

!define EXE "AnhHungLoanThe"
!ifdef DEV
  !define NAME "Anh Hùng Loạn Thế Dev"
  !define ID "AnhHungLoanThe-Dev"
!else
  !define NAME "Anh Hùng Loạn Thế"
  !define ID "AnhHungLoanThe"
!endif
!define PUBLISHER "Anh Hung Loan The"
!define UNINST "Software\Microsoft\Windows\CurrentVersion\Uninstall\${ID}"

!include "${FILES}"

Name "${NAME}"
OutFile "${OUT}"
; Không có dấu \ ở cuối: chọn thư mục khác thì NSIS tự thêm tên ${ID} vào sau.
InstallDir "$LOCALAPPDATA\Programs\${ID}"
; Cài lại, cài bản mới: vào đúng chỗ đã cài.
InstallDirRegKey HKCU "${UNINST}" "InstallLocation"
BrandingText "${NAME} ${VERSION}"

!include "MUI2.nsh"
!ifdef ICON
  !define MUI_ICON "${ICON}"
  !define MUI_UNICON "${ICON}"
!endif
!define MUI_ABORTWARNING
!define MUI_FINISHPAGE_RUN "$INSTDIR\${EXE}.exe"
!define MUI_FINISHPAGE_RUN_TEXT "Mở ${NAME}"

!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_DIRECTORY
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "Vietnamese"

VIProductVersion "${VERSION}.0"
VIAddVersionKey /LANG=${LANG_VIETNAMESE} "ProductName" "${NAME}"
VIAddVersionKey /LANG=${LANG_VIETNAMESE} "CompanyName" "${PUBLISHER}"
VIAddVersionKey /LANG=${LANG_VIETNAMESE} "FileDescription" "Cài đặt ${NAME}"
VIAddVersionKey /LANG=${LANG_VIETNAMESE} "FileVersion" "${VERSION}"
VIAddVersionKey /LANG=${LANG_VIETNAMESE} "ProductVersion" "${VERSION}"
VIAddVersionKey /LANG=${LANG_VIETNAMESE} "LegalCopyright" "${PUBLISHER}"

Section
  SetShellVarContext current
  SetOutPath "$INSTDIR"
  ; Bản mới đè bản cũ: xoá thư mục dữ liệu Unity cũ trước (giữa các bản file trong đó đổi tên, file thừa có thể làm hỏng).
  ; Dữ liệu người chơi và phần tải sau nằm ở AppData\LocalLow, không bị đụng.
  !insertmacro RemoveFiles
  File /r /x "*_DoNotShip" "${SRC}/*"
  WriteUninstaller "$INSTDIR\Uninstall.exe"

  CreateShortcut "$SMPROGRAMS\${NAME}.lnk" "$INSTDIR\${EXE}.exe"
  CreateShortcut "$DESKTOP\${NAME}.lnk" "$INSTDIR\${EXE}.exe"

  ; Mục trong Settings › Apps (Thêm hoặc gỡ chương trình).
  WriteRegStr HKCU "${UNINST}" "DisplayName" "${NAME}"
  WriteRegStr HKCU "${UNINST}" "DisplayVersion" "${VERSION}"
  WriteRegStr HKCU "${UNINST}" "Publisher" "${PUBLISHER}"
  WriteRegStr HKCU "${UNINST}" "DisplayIcon" "$INSTDIR\${EXE}.exe"
  WriteRegStr HKCU "${UNINST}" "InstallLocation" "$INSTDIR"
  WriteRegStr HKCU "${UNINST}" "UninstallString" '"$INSTDIR\Uninstall.exe"'
  WriteRegStr HKCU "${UNINST}" "QuietUninstallString" '"$INSTDIR\Uninstall.exe" /S'
  WriteRegDWORD HKCU "${UNINST}" "NoModify" 1
  WriteRegDWORD HKCU "${UNINST}" "NoRepair" 1
  WriteRegDWORD HKCU "${UNINST}" "EstimatedSize" ${SIZE_KB}
SectionEnd

Section "Uninstall"
  SetShellVarContext current
  Delete "$SMPROGRAMS\${NAME}.lnk"
  Delete "$DESKTOP\${NAME}.lnk"
  !insertmacro RemoveFiles
  Delete "$INSTDIR\Uninstall.exe"
  ; Chỉ xoá thư mục cài khi đã trống.
  RMDir "$INSTDIR"
  DeleteRegKey HKCU "${UNINST}"
SectionEnd
