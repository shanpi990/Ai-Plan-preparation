Unicode true
RequestExecutionLevel user
SetCompressor zlib
CRCCheck force
!include "MUI2.nsh"
!include "x64.nsh"
!define TITLE "施工方案 AI 审查"
!define APP "施工方案AI审查.exe"
!define KEY "Software\Microsoft\Windows\CurrentVersion\Uninstall\AIPlanReview"
!define WV "Software\Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}"
Name "${TITLE} ${VERSION}"
OutFile "${OUTPUT}"
InstallDir "$LOCALAPPDATA\AIPlanReview"
InstallDirRegKey HKCU "${KEY}" "InstallLocation"
VIProductVersion "${VERSION}.0"
VIAddVersionKey "ProductName" "${TITLE}"
VIAddVersionKey "FileDescription" "${TITLE} 安装程序"
VIAddVersionKey "FileVersion" "${VERSION}"
VIAddVersionKey "LegalCopyright" "Ai-Plan-preparation"
!define MUI_ICON "${PAYLOAD}\程序文件\客户端图标_v1.ico"
!define MUI_WELCOMEPAGE_TEXT "将为当前用户安装客户端、读图引擎和文档转换组件。缺少 WebView2 时会自动安装微软离线运行时。$\r$\n$\r$\n请先退出正在运行的客户端。重新安装会修复程序文件，保留本地配置、审查记录和成果。"
!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_INSTFILES
!define MUI_FINISHPAGE_RUN "$INSTDIR\${APP}"
!define MUI_FINISHPAGE_RUN_TEXT "启动施工方案 AI 审查"
!insertmacro MUI_PAGE_FINISH
!define MUI_UNCONFIRMPAGE_TEXT_TOP "将卸载客户端并保留配置、审查记录、成果、参考文件和运行数据。共享的 WebView2 运行时也会保留。"
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "SimpChinese"

Function .onInit
  ${IfNot} ${IsNativeAMD64}
    MessageBox MB_OK|MB_ICONSTOP "此版本仅支持 Windows x64。" /SD IDOK
    Abort
  ${EndIf}
FunctionEnd

Function DetectWebView
  ; 32 位注册表视图，同时检测计算机和当前用户。
  SetRegView 32
  ReadRegStr $0 HKLM "${WV}" "pv"
  ${If} $0 == ""
  ${OrIf} $0 == "0.0.0.0"
    ReadRegStr $0 HKCU "${WV}" "pv"
  ${EndIf}
  ${If} $0 == "0.0.0.0"
    StrCpy $0 ""
  ${EndIf}
FunctionEnd

Section "客户端"
  Call DetectWebView
  ${If} $0 == ""
    DetailPrint "正在安装 Microsoft Edge WebView2 Runtime…"
    InitPluginsDir
    SetOutPath "$PLUGINSDIR"
    SetCompress off
    File /oname=WebView2.exe "${WEB}"
    SetCompress auto
    ExecWait '"$PLUGINSDIR\WebView2.exe" /silent /install' $1
    Call DetectWebView
    ${If} $0 == ""
      MessageBox MB_OK|MB_ICONSTOP "WebView2 安装失败（$1）。请从微软安装 WebView2 Runtime，再运行此安装包。" /SD IDOK
      SetErrorLevel 2
      Abort
    ${EndIf}
  ${EndIf}

  SetOutPath "$INSTDIR"
  SetOverwrite on
  File "${PAYLOAD}\${APP}"
  File /r "${PAYLOAD}\程序文件"
  SetOverwrite off
  File /r "${PAYLOAD}\配置文件"
  File /r "${PAYLOAD}\参考文件"
  File /r "${PAYLOAD}\审查记录"
  File /r "${PAYLOAD}\审查结果"
  SetOverwrite on
  CreateDirectory "$INSTDIR\运行数据"
  DetailPrint "正在逐项校验程序文件…"
  ClearErrors
  ExecWait '"$INSTDIR\${APP}" --verify-silent' $0
  ${If} ${Errors}
  ${OrIf} $0 != 0
    MessageBox MB_OK|MB_ICONSTOP "文件校验未通过。请检查磁盘空间和安全软件隔离记录，关闭客户端后重新安装。" /SD IDOK
    SetErrorLevel 3
    Abort
  ${EndIf}

  WriteUninstaller "$INSTDIR\Uninstall.exe"
  WriteRegStr HKCU "${KEY}" "DisplayName" "${TITLE}"
  WriteRegStr HKCU "${KEY}" "DisplayVersion" "${VERSION}"
  WriteRegStr HKCU "${KEY}" "DisplayIcon" "$INSTDIR\${APP}"
  WriteRegStr HKCU "${KEY}" "InstallLocation" "$INSTDIR"
  WriteRegStr HKCU "${KEY}" "UninstallString" '"$INSTDIR\Uninstall.exe"'
  WriteRegDWORD HKCU "${KEY}" "NoModify" 1
  WriteRegDWORD HKCU "${KEY}" "NoRepair" 1
  CreateShortCut "$DESKTOP\${TITLE}.lnk" "$INSTDIR\${APP}"
  CreateDirectory "$SMPROGRAMS\${TITLE}"
  CreateShortCut "$SMPROGRAMS\${TITLE}\${TITLE}.lnk" "$INSTDIR\${APP}"
  CreateShortCut "$SMPROGRAMS\${TITLE}\校验程序文件.lnk" "$INSTDIR\${APP}" "--verify"
  CreateShortCut "$SMPROGRAMS\${TITLE}\打开数据目录.lnk" "$INSTDIR"
SectionEnd

Section "Uninstall"
  Delete "$INSTDIR\${APP}"
  !include "${PAYLOAD}\remove.nsh"
  Delete "$INSTDIR\Uninstall.exe"
  Delete "$DESKTOP\${TITLE}.lnk"
  Delete "$SMPROGRAMS\${TITLE}\${TITLE}.lnk"
  Delete "$SMPROGRAMS\${TITLE}\校验程序文件.lnk"
  Delete "$SMPROGRAMS\${TITLE}\打开数据目录.lnk"
  RMDir "$SMPROGRAMS\${TITLE}"
  DeleteRegKey HKCU "${KEY}"
SectionEnd
