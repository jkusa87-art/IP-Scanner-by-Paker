; Instalator „IP Scanner by Paker” – NSIS 3, kodowanie UTF-8
Unicode true
ManifestDPIAware true
!define APPNAME "IP Scanner by Paker"
!define EXE "PakerIPScanner.exe"
!ifndef VERSION
  !define VERSION "0.3.16"
!endif
!ifndef SRCDIR
  !define SRCDIR "..\publish"
!endif
!define UNINSTKEY "Software\Microsoft\Windows\CurrentVersion\Uninstall\PakerIPScanner"

Name "${APPNAME}"
!ifdef LEGACY ; 32 bity, Windows 7 i nowsze
OutFile "IPScanner-Windows7.exe"
InstallDir "$PROGRAMFILES32\IP Scanner by Paker"
!else
OutFile "PakerIPScanner-Setup-${VERSION}.exe"
InstallDir "$PROGRAMFILES64\IP Scanner by Paker"
!endif
InstallDirRegKey HKLM "${UNINSTKEY}" "InstallLocation"
RequestExecutionLevel admin
SetCompressor /SOLID lzma
SetCompressorDictSize 64
BrandingText "${APPNAME} ${VERSION}"
VIProductVersion "${VERSION}.0"
VIAddVersionKey "ProductName" "${APPNAME}"
VIAddVersionKey "FileDescription" "Instalator ${APPNAME}"
VIAddVersionKey "FileVersion" "${VERSION}"
VIAddVersionKey "ProductVersion" "${VERSION}"
VIAddVersionKey "LegalCopyright" "Copyright © 2026 PakerSoft (pakersoft.com) – licencja GPL v3"
VIAddVersionKey "CompanyName" "Paker"

!include "MUI2.nsh"
!include "x64.nsh"
!include "FileFunc.nsh"
!include "LogicLib.nsh"
!ifdef LEGACY
  !include "WinVer.nsh"
!endif
!include "nsDialogs.nsh"
!include "skroty.nsh"
!include "StrFunc.nsh"
${StrStr}
${UnStrStr}

!define MUI_ICON "ipscanner.ico"
!define MUI_UNICON "ipscanner.ico"
!define MUI_WELCOMEFINISHPAGE_BITMAP "welcome.bmp"
!define MUI_UNWELCOMEFINISHPAGE_BITMAP "welcome.bmp"
!define MUI_HEADERIMAGE
!define MUI_HEADERIMAGE_RIGHT
!define MUI_HEADERIMAGE_BITMAP "header.bmp"
!define MUI_ABORTWARNING
!define MUI_LANGDLL_REGISTRY_ROOT "HKLM"
!define MUI_LANGDLL_REGISTRY_KEY "Software\Paker\IPScanner"
!define MUI_LANGDLL_REGISTRY_VALUENAME "InstallerLanguage"

!define MUI_WELCOMEPAGE_TITLE "$(T_WELCOME)"
!ifdef LEGACY
  !define MUI_WELCOMEPAGE_TEXT "$(T_WELCOME_TEXT)$\r$\n$\r$\n$(T_WIN7)"
!else
  !define MUI_WELCOMEPAGE_TEXT "$(T_WELCOME_TEXT)"
!endif

!define MUI_PAGE_CUSTOMFUNCTION_SHOW WelcomeAnimShow
!define MUI_PAGE_CUSTOMFUNCTION_LEAVE WelcomeAnimLeave
!insertmacro MUI_PAGE_WELCOME
Page custom LangPageShow LangPageLeave

; ───── animowany ekran powitalny (4 klatki, kolejność tam i z powrotem) ─────
Var AnimIdx
Var AnimImg
Function WelcomeAnimShow
  InitPluginsDir
  File "/oname=$PLUGINSDIR\wa1.bmp" "welcome-1.bmp"
  File "/oname=$PLUGINSDIR\wa2.bmp" "welcome-2.bmp"
  File "/oname=$PLUGINSDIR\wa3.bmp" "welcome-3.bmp"
  File "/oname=$PLUGINSDIR\wa4.bmp" "welcome-4.bmp"
  StrCpy $AnimIdx 0
  StrCpy $AnimImg ""
  ${NSD_CreateTimer} WelcomeAnimTick 200
FunctionEnd
Function WelcomeAnimTick
  Push $0
  IntOp $AnimIdx $AnimIdx + 1
  ${If} $AnimIdx >= 6
    StrCpy $AnimIdx 0
  ${EndIf}
  ${If} $AnimIdx > 3
    IntOp $0 7 - $AnimIdx
  ${Else}
    IntOp $0 $AnimIdx + 1
  ${EndIf}
  ${If} $AnimImg != ""
    ${NSD_FreeImage} $AnimImg
  ${EndIf}
  ${NSD_SetStretchedImage} $mui.WelcomePage.Image "$PLUGINSDIR\wa$0.bmp" $AnimImg
  Pop $0
FunctionEnd
Function WelcomeAnimLeave
  ${NSD_KillTimer} WelcomeAnimTick
FunctionEnd

!insertmacro MUI_PAGE_LICENSE "license.txt"
!insertmacro MUI_PAGE_DIRECTORY
!insertmacro MUI_PAGE_INSTFILES

!define MUI_FINISHPAGE_TITLE "$(T_FINISH)"
!define MUI_FINISHPAGE_TEXT "$(T_FINISH_TEXT)"
!define MUI_FINISHPAGE_RUN ""
!define MUI_FINISHPAGE_RUN_TEXT "$(T_RUN)"
!define MUI_FINISHPAGE_RUN_FUNCTION RunAsUser
!define MUI_PAGE_CUSTOMFUNCTION_SHOW FinishImgShow
!insertmacro MUI_PAGE_FINISH

!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES

!insertmacro MUI_LANGUAGE "English"
!insertmacro MUI_LANGUAGE "Polish"
!insertmacro MUI_LANGUAGE "German"
!insertmacro MUI_LANGUAGE "French"
!insertmacro MUI_LANGUAGE "Spanish"
!insertmacro MUI_LANGUAGE "Italian"
!insertmacro MUI_LANGUAGE "PortugueseBR"
!insertmacro MUI_LANGUAGE "Dutch"
!insertmacro MUI_LANGUAGE "Czech"
!insertmacro MUI_LANGUAGE "Slovak"
!insertmacro MUI_LANGUAGE "Ukrainian"
!insertmacro MUI_LANGUAGE "Russian"
!insertmacro MUI_LANGUAGE "Turkish"
!insertmacro MUI_LANGUAGE "SimpChinese"
!define LP_FULL
!include "langpage.nsh"
!ifdef LEGACY
  !include "win7.nsh"
!endif
!insertmacro MUI_RESERVEFILE_LANGDLL

LangString T_WELCOME ${LANG_POLISH} "Skaner IP by Paker"
LangString T_WELCOME ${LANG_ENGLISH} "IP Scanner by Paker"
LangString T_WELCOME_TEXT ${LANG_POLISH} "Darmowy skaner sieci lokalnej z rodziny programów Paker – bez konta.$\r$\n$\r$\nZnajduje urządzenia w sieci, pokazuje ich nazwy, adresy MAC i otwarte porty, wykrywa nowych intruzów i potrafi obudzić komputer przez sieć.$\r$\n$\r$\nKliknij Dalej, aby kontynuować."
LangString T_WELCOME_TEXT ${LANG_ENGLISH} "A free local network scanner from the Paker family of programs – no account needed.$\r$\n$\r$\nIt finds the devices on your network, shows their names, MAC addresses and open ports, spots new intruders and can wake a computer over the network.$\r$\n$\r$\nClick Next to continue."
LangString T_FINISH ${LANG_POLISH} "Gotowe"
LangString T_FINISH ${LANG_ENGLISH} "Done"
LangString T_FINISH_TEXT ${LANG_POLISH} "Skaner IP by Paker jest zainstalowany.$\r$\n$\r$\nSkanuj tylko własne sieci lub takie, na których skanowanie jest dozwolone."
LangString T_FINISH_TEXT ${LANG_ENGLISH} "IP Scanner by Paker is installed.$\r$\n$\r$\nOnly scan your own networks or networks where scanning is permitted."
LangString T_RUN ${LANG_POLISH} "Uruchom Skaner IP by Paker"
LangString T_RUN ${LANG_ENGLISH} "Run IP Scanner by Paker"
LangString M_X64 ${LANG_POLISH} "Ten program wymaga 64-bitowego Windows 10 lub 11."
LangString M_X64 ${LANG_ENGLISH} "This program requires 64-bit Windows 10 or 11."
LangString M_SHORTCUT ${LANG_POLISH} "Darmowy skaner sieci lokalnej"
LangString M_SHORTCUT ${LANG_ENGLISH} "Free local network scanner"
LangString T_WELCOME ${LANG_GERMAN} "IP-Scanner by Paker"
LangString T_WELCOME_TEXT ${LANG_GERMAN} "Kostenloser Scanner für das lokale Netzwerk aus der Paker-Familie – ohne Konto.$\r$\n$\r$\nFindet Geräte im Netzwerk, zeigt ihre Namen, MAC-Adressen und offenen Ports, erkennt neue Eindringlinge und kann einen Computer über das Netzwerk aufwecken.$\r$\n$\r$\nKlicken Sie auf Weiter."
LangString T_FINISH ${LANG_GERMAN} "Fertig"
LangString T_FINISH_TEXT ${LANG_GERMAN} "IP-Scanner by Paker wurde installiert.$\r$\n$\r$\nScannen Sie nur eigene Netzwerke oder Netzwerke, in denen das Scannen erlaubt ist."
LangString T_RUN ${LANG_GERMAN} "IP-Scanner by Paker starten"
LangString M_X64 ${LANG_GERMAN} "Dieses Programm benötigt Windows 10 oder 11 (64 Bit)."
LangString M_SHORTCUT ${LANG_GERMAN} "Kostenloser Scanner für das lokale Netzwerk"
LangString T_WELCOME ${LANG_FRENCH} "Scanner IP by Paker"
LangString T_WELCOME_TEXT ${LANG_FRENCH} "Scanner de réseau local gratuit de la famille Paker – sans compte.$\r$\n$\r$\nIl trouve les appareils du réseau, affiche leurs noms, adresses MAC et ports ouverts, repère les nouveaux intrus et peut réveiller un ordinateur via le réseau.$\r$\n$\r$\nCliquez sur Suivant pour continuer."
LangString T_FINISH ${LANG_FRENCH} "Terminé"
LangString T_FINISH_TEXT ${LANG_FRENCH} "Scanner IP by Paker est installé.$\r$\n$\r$\nNe scannez que vos propres réseaux ou ceux où la numérisation est autorisée."
LangString T_RUN ${LANG_FRENCH} "Lancer Scanner IP by Paker"
LangString M_X64 ${LANG_FRENCH} "Ce programme nécessite Windows 10 ou 11 en 64 bits."
LangString M_SHORTCUT ${LANG_FRENCH} "Scanner de réseau local gratuit"
LangString T_WELCOME ${LANG_SPANISH} "Escáner IP by Paker"
LangString T_WELCOME_TEXT ${LANG_SPANISH} "Escáner de red local gratuito de la familia Paker, sin cuenta.$\r$\n$\r$\nEncuentra los dispositivos de la red, muestra sus nombres, direcciones MAC y puertos abiertos, detecta nuevos intrusos y puede encender un equipo a través de la red.$\r$\n$\r$\nHaz clic en Siguiente para continuar."
LangString T_FINISH ${LANG_SPANISH} "Listo"
LangString T_FINISH_TEXT ${LANG_SPANISH} "Escáner IP by Paker está instalado.$\r$\n$\r$\nEscanea solo tus propias redes o redes donde esté permitido escanear."
LangString T_RUN ${LANG_SPANISH} "Ejecutar Escáner IP by Paker"
LangString M_X64 ${LANG_SPANISH} "Este programa requiere Windows 10 u 11 de 64 bits."
LangString M_SHORTCUT ${LANG_SPANISH} "Escáner de red local gratuito"
LangString T_WELCOME ${LANG_ITALIAN} "Scanner IP by Paker"
LangString T_WELCOME_TEXT ${LANG_ITALIAN} "Scanner di rete locale gratuito della famiglia Paker, senza account.$\r$\n$\r$\nTrova i dispositivi nella rete, mostra nomi, indirizzi MAC e porte aperte, rileva nuovi intrusi e può riattivare un computer tramite la rete.$\r$\n$\r$\nFai clic su Avanti per continuare."
LangString T_FINISH ${LANG_ITALIAN} "Fine"
LangString T_FINISH_TEXT ${LANG_ITALIAN} "Scanner IP by Paker è installato.$\r$\n$\r$\nScansiona solo le tue reti o reti in cui la scansione è consentita."
LangString T_RUN ${LANG_ITALIAN} "Avvia Scanner IP by Paker"
LangString M_X64 ${LANG_ITALIAN} "Questo programma richiede Windows 10 o 11 a 64 bit."
LangString M_SHORTCUT ${LANG_ITALIAN} "Scanner di rete locale gratuito"
LangString T_WELCOME ${LANG_PORTUGUESEBR} "Scanner de IP by Paker"
LangString T_WELCOME_TEXT ${LANG_PORTUGUESEBR} "Scanner de rede local gratuito da família Paker – sem conta.$\r$\n$\r$\nEncontra os dispositivos na rede, mostra seus nomes, endereços MAC e portas abertas, detecta novos intrusos e pode ligar um computador pela rede.$\r$\n$\r$\nClique em Avançar para continuar."
LangString T_FINISH ${LANG_PORTUGUESEBR} "Concluído"
LangString T_FINISH_TEXT ${LANG_PORTUGUESEBR} "Scanner de IP by Paker foi instalado.$\r$\n$\r$\nFaça varreduras apenas em suas próprias redes ou em redes onde isso seja permitido."
LangString T_RUN ${LANG_PORTUGUESEBR} "Executar Scanner de IP by Paker"
LangString M_X64 ${LANG_PORTUGUESEBR} "Este programa requer Windows 10 ou 11 de 64 bits."
LangString M_SHORTCUT ${LANG_PORTUGUESEBR} "Scanner de rede local gratuito"
LangString T_WELCOME ${LANG_DUTCH} "IP-scanner by Paker"
LangString T_WELCOME_TEXT ${LANG_DUTCH} "Gratis scanner voor het lokale netwerk uit de Paker-familie – zonder account.$\r$\n$\r$\nVindt apparaten in het netwerk, toont hun namen, MAC-adressen en open poorten, ontdekt nieuwe indringers en kan een computer via het netwerk wakker maken.$\r$\n$\r$\nKlik op Volgende om door te gaan."
LangString T_FINISH ${LANG_DUTCH} "Klaar"
LangString T_FINISH_TEXT ${LANG_DUTCH} "IP-scanner by Paker is geïnstalleerd.$\r$\n$\r$\nScan alleen uw eigen netwerken of netwerken waar scannen is toegestaan."
LangString T_RUN ${LANG_DUTCH} "IP-scanner by Paker starten"
LangString M_X64 ${LANG_DUTCH} "Dit programma vereist 64-bits Windows 10 of 11."
LangString M_SHORTCUT ${LANG_DUTCH} "Gratis scanner voor het lokale netwerk"
LangString T_WELCOME ${LANG_CZECH} "Skener IP by Paker"
LangString T_WELCOME_TEXT ${LANG_CZECH} "Bezplatný skener místní sítě z rodiny Paker – bez účtu.$\r$\n$\r$\nNajde zařízení v síti, zobrazí jejich názvy, adresy MAC a otevřené porty, odhalí nové vetřelce a umí probudit počítač přes síť.$\r$\n$\r$\nPokračujte tlačítkem Další."
LangString T_FINISH ${LANG_CZECH} "Hotovo"
LangString T_FINISH_TEXT ${LANG_CZECH} "Skener IP by Paker je nainstalován.$\r$\n$\r$\nSkenujte pouze vlastní sítě nebo sítě, kde je skenování povoleno."
LangString T_RUN ${LANG_CZECH} "Spustit Skener IP by Paker"
LangString M_X64 ${LANG_CZECH} "Tento program vyžaduje 64bitový Windows 10 nebo 11."
LangString M_SHORTCUT ${LANG_CZECH} "Bezplatný skener místní sítě"
LangString T_WELCOME ${LANG_SLOVAK} "Skener IP by Paker"
LangString T_WELCOME_TEXT ${LANG_SLOVAK} "Bezplatný skener lokálnej siete z rodiny Paker – bez účtu.$\r$\n$\r$\nNájde zariadenia v sieti, zobrazí ich názvy, adresy MAC a otvorené porty, odhalí nových votrelcov a vie zobudiť počítač cez sieť.$\r$\n$\r$\nPokračujte tlačidlom Ďalej."
LangString T_FINISH ${LANG_SLOVAK} "Hotovo"
LangString T_FINISH_TEXT ${LANG_SLOVAK} "Skener IP by Paker je nainštalovaný.$\r$\n$\r$\nSkenujte iba vlastné siete alebo siete, kde je skenovanie povolené."
LangString T_RUN ${LANG_SLOVAK} "Spustiť Skener IP by Paker"
LangString M_X64 ${LANG_SLOVAK} "Tento program vyžaduje 64-bitový Windows 10 alebo 11."
LangString M_SHORTCUT ${LANG_SLOVAK} "Bezplatný skener lokálnej siete"
LangString T_WELCOME ${LANG_UKRAINIAN} "Сканер IP by Paker"
LangString T_WELCOME_TEXT ${LANG_UKRAINIAN} "Безкоштовний сканер локальної мережі родини Paker – без облікового запису.$\r$\n$\r$\nЗнаходить пристрої в мережі, показує їхні назви, MAC-адреси та відкриті порти, виявляє нових зловмисників і вміє розбудити комп’ютер через мережу.$\r$\n$\r$\nНатисніть «Далі», щоб продовжити."
LangString T_FINISH ${LANG_UKRAINIAN} "Готово"
LangString T_FINISH_TEXT ${LANG_UKRAINIAN} "Сканер IP by Paker встановлено.$\r$\n$\r$\nСкануйте лише власні мережі або мережі, де сканування дозволено."
LangString T_RUN ${LANG_UKRAINIAN} "Запустити Сканер IP by Paker"
LangString M_X64 ${LANG_UKRAINIAN} "Для програми потрібна 64-бітна Windows 10 або 11."
LangString M_SHORTCUT ${LANG_UKRAINIAN} "Безкоштовний сканер локальної мережі"
LangString T_WELCOME ${LANG_RUSSIAN} "Сканер IP by Paker"
LangString T_WELCOME_TEXT ${LANG_RUSSIAN} "Бесплатный сканер локальной сети семейства Paker – без учётной записи.$\r$\n$\r$\nНаходит устройства в сети, показывает их имена, MAC-адреса и открытые порты, выявляет новых нарушителей и умеет включать компьютер по сети.$\r$\n$\r$\nНажмите «Далее», чтобы продолжить."
LangString T_FINISH ${LANG_RUSSIAN} "Готово"
LangString T_FINISH_TEXT ${LANG_RUSSIAN} "Сканер IP by Paker установлен.$\r$\n$\r$\nСканируйте только собственные сети или сети, где сканирование разрешено."
LangString T_RUN ${LANG_RUSSIAN} "Запустить Сканер IP by Paker"
LangString M_X64 ${LANG_RUSSIAN} "Для программы нужна 64-разрядная Windows 10 или 11."
LangString M_SHORTCUT ${LANG_RUSSIAN} "Бесплатный сканер локальной сети"
LangString T_WELCOME ${LANG_TURKISH} "IP Tarayıcı by Paker"
LangString T_WELCOME_TEXT ${LANG_TURKISH} "Paker ailesinden ücretsiz yerel ağ tarayıcısı – hesap gerekmez.$\r$\n$\r$\nAğdaki cihazları bulur, adlarını, MAC adreslerini ve açık bağlantı noktalarını gösterir, yeni davetsiz misafirleri fark eder ve bir bilgisayarı ağ üzerinden uyandırabilir.$\r$\n$\r$\nDevam etmek için İleri’ye tıklayın."
LangString T_FINISH ${LANG_TURKISH} "Bitti"
LangString T_FINISH_TEXT ${LANG_TURKISH} "IP Tarayıcı by Paker kuruldu.$\r$\n$\r$\nYalnızca kendi ağlarınızı veya taramaya izin verilen ağları tarayın."
LangString T_RUN ${LANG_TURKISH} "IP Tarayıcı by Paker uygulamasını çalıştır"
LangString M_X64 ${LANG_TURKISH} "Bu program 64 bit Windows 10 veya 11 gerektirir."
LangString M_SHORTCUT ${LANG_TURKISH} "Ücretsiz yerel ağ tarayıcısı"
LangString T_WELCOME ${LANG_SIMPCHINESE} "IP 扫描器 by Paker"
LangString T_WELCOME_TEXT ${LANG_SIMPCHINESE} "Paker 系列免费的局域网扫描程序,无需账号。$\r$\n$\r$\n可发现网络中的设备,显示其名称、MAC 地址和开放端口,发现新的入侵者,还能通过网络唤醒电脑。$\r$\n$\r$\n点击“下一步”继续。"
LangString T_FINISH ${LANG_SIMPCHINESE} "完成"
LangString T_FINISH_TEXT ${LANG_SIMPCHINESE} "IP 扫描器 by Paker 已安装。$\r$\n$\r$\n请只扫描您自己的网络,或允许扫描的网络。"
LangString T_RUN ${LANG_SIMPCHINESE} "运行 IP 扫描器 by Paker"
LangString M_X64 ${LANG_SIMPCHINESE} "本程序需要 64 位 Windows 10 或 11。"
LangString M_SHORTCUT ${LANG_SIMPCHINESE} "免费局域网扫描程序"

; Uruchomienie programu na koncie użytkownika (bez uprawnień administratora) – przez Eksploratora.
LangString M_WEBVIEW ${LANG_POLISH} "Instalowanie składnika Microsoft Edge WebView2 (może potrwać kilka minut)…"
LangString M_WEBVIEW ${LANG_ENGLISH} "Installing the Microsoft Edge WebView2 component (this may take a few minutes)…"
LangString M_WEBVIEW ${LANG_GERMAN} "Microsoft Edge WebView2 wird installiert (kann einige Minuten dauern)…"
LangString M_WEBVIEW ${LANG_FRENCH} "Installation du composant Microsoft Edge WebView2 (quelques minutes)…"
LangString M_WEBVIEW ${LANG_SPANISH} "Instalando el componente Microsoft Edge WebView2 (puede tardar unos minutos)…"
LangString M_WEBVIEW ${LANG_ITALIAN} "Installazione del componente Microsoft Edge WebView2 (può richiedere alcuni minuti)…"
LangString M_WEBVIEW ${LANG_PORTUGUESEBR} "Instalando o componente Microsoft Edge WebView2 (pode levar alguns minutos)…"
LangString M_WEBVIEW ${LANG_DUTCH} "Microsoft Edge WebView2 wordt geïnstalleerd (dit kan enkele minuten duren)…"
LangString M_WEBVIEW ${LANG_CZECH} "Instaluje se součást Microsoft Edge WebView2 (může trvat několik minut)…"
LangString M_WEBVIEW ${LANG_SLOVAK} "Inštaluje sa súčasť Microsoft Edge WebView2 (môže trvať niekoľko minút)…"
LangString M_WEBVIEW ${LANG_UKRAINIAN} "Встановлення компонента Microsoft Edge WebView2 (може тривати кілька хвилин)…"
LangString M_WEBVIEW ${LANG_RUSSIAN} "Установка компонента Microsoft Edge WebView2 (может занять несколько минут)…"
LangString M_WEBVIEW ${LANG_TURKISH} "Microsoft Edge WebView2 bileşeni kuruluyor (birkaç dakika sürebilir)…"
LangString M_WEBVIEW ${LANG_SIMPCHINESE} "正在安装 Microsoft Edge WebView2 组件(可能需要几分钟)…"

; ───── składnik WebView2 (okno programu) ─────
; Windows 11 ma go zawsze, Windows 10 nie zawsze. $0 = "1", gdy jest wpis i prawdziwe pliki
; (sam wpis zostaje po programach „odchudzających” Windows, a instalator Microsoftu uznaje wtedy, że nie ma nic do zrobienia).
!define WV2KEY "SOFTWARE\Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}"
Function WebViewCheck
  Push $1
  Push $2
  StrCpy $0 ""
  SetRegView 32
  ReadRegStr $1 HKLM "${WV2KEY}" "pv"
  ReadRegStr $2 HKLM "${WV2KEY}" "location"
  ${If} $1 != ""
  ${AndIf} $1 != "0.0.0.0"
    ${If} $2 == ""
      StrCpy $2 "$PROGRAMFILES32\Microsoft\EdgeWebView\Application"
    ${EndIf}
    ${If} ${FileExists} "$2\$1\msedgewebview2.exe"
      StrCpy $0 "1"
    ${Else}
      DeleteRegValue HKLM "${WV2KEY}" "pv"
    ${EndIf}
  ${EndIf}
  SetRegView 64
  Pop $2
  Pop $1
FunctionEnd

Function WebViewInstall
!ifndef LEGACY ; starsze Windows: okno rysuje dołączony Electron 22
  Call WebViewCheck
  ${If} $0 != "1"
    DetailPrint "$(M_WEBVIEW)"
    InitPluginsDir
    File "/oname=$PLUGINSDIR\MicrosoftEdgeWebview2Setup.exe" "MicrosoftEdgeWebview2Setup.exe"
    ; bez internetu się nie uda – wtedy program sam zaproponuje instalację przy pierwszym uruchomieniu
    ClearErrors
    ExecWait '"$PLUGINSDIR\MicrosoftEdgeWebview2Setup.exe" /silent /install' $0
    DetailPrint "WebView2: $0"
    ClearErrors
  ${EndIf}
!endif
FunctionEnd

Function RunAsUser
  Exec '"$WINDIR\explorer.exe" "$INSTDIR\${EXE}"'
FunctionEnd

; ekran końcowy: obraz skalowany do panelu (domyślnie MUI rozciąga go z niskiej rozdzielczości i jest rozmyty)
Var FinImg
Function FinishImgShow
  InitPluginsDir
  File "/oname=$PLUGINSDIR\fin.bmp" "welcome.bmp"
  ${NSD_SetStretchedImage} $mui.FinishPage.Image "$PLUGINSDIR\fin.bmp" $FinImg
FunctionEnd

Section "Program" SecMain
  SectionIn RO
  SetShellVarContext all
  ; Aktualizator zamyka okno po starcie instalatora. Czekaj maksymalnie 15 s, nigdy nie zabijaj procesu.
  StrCpy $3 0
  wait_app:
  nsExec::ExecToStack '"$SYSDIR\tasklist.exe" /FI "IMAGENAME eq ${EXE}" /FO CSV /NH'
  Pop $0
  Pop $1
  ${StrStr} $2 $1 "${EXE}"
  ${If} $0 != "0"
  ${OrIf} $2 != ""
    IntOp $3 $3 + 1
    ${If} $3 < 15
      Sleep 1000
      Goto wait_app
    ${EndIf}
    IfSilent +2
    MessageBox MB_ICONSTOP "Close IP Scanner / Zamknij IP Scanner."
    SetErrorLevel 2
    Quit
  ${EndIf}
  ; folder instalacji zawsze kończy się na „IP Scanner by Paker” – odinstalowanie nie usunie cudzych plików
  ${GetFileName} "$INSTDIR" $0
  ${If} $0 != "IP Scanner by Paker"
    StrCpy $INSTDIR "$INSTDIR\IP Scanner by Paker"
  ${EndIf}
!ifdef LEGACY
  !insertmacro PakerInnaKopia "${UNINSTKEY}"
!endif
  SetOutPath "$INSTDIR"
  File /r /x "*.pdb" "${SRCDIR}\*.*"
  File "license.txt"
  WriteUninstaller "$INSTDIR\Odinstaluj.exe"

  WriteRegStr HKLM "Software\Microsoft\Windows\CurrentVersion\App Paths\${EXE}" "" "$INSTDIR\${EXE}"
  CreateShortCut "$SMPROGRAMS\IP Scanner by Paker.lnk" "$INSTDIR\${EXE}" "" "$INSTDIR\${EXE}" 0 SW_SHOWNORMAL "" "$(M_SHORTCUT)"

  WriteRegStr HKLM "${UNINSTKEY}" "DisplayName" "${APPNAME}"
  WriteRegStr HKLM "${UNINSTKEY}" "DisplayIcon" "$INSTDIR\${EXE},0"
  WriteRegStr HKLM "${UNINSTKEY}" "DisplayVersion" "${VERSION}"
  WriteRegStr HKLM "${UNINSTKEY}" "Publisher" "pakersoft.com"
  WriteRegStr HKLM "${UNINSTKEY}" "InstallLocation" "$INSTDIR"
  WriteRegStr HKLM "${UNINSTKEY}" "UninstallString" '"$INSTDIR\Odinstaluj.exe"'
  WriteRegStr HKLM "${UNINSTKEY}" "QuietUninstallString" '"$INSTDIR\Odinstaluj.exe" /S'
  WriteRegDWORD HKLM "${UNINSTKEY}" "NoModify" 1
  WriteRegDWORD HKLM "${UNINSTKEY}" "NoRepair" 1
  ${GetSize} "$INSTDIR" "/S=0K" $0 $1 $2
  WriteRegDWORD HKLM "${UNINSTKEY}" "EstimatedSize" "$0"

  System::Call 'shell32::SHChangeNotify(i 0x08000000, i 0, p 0, p 0)'

  Call WebViewInstall
SectionEnd

; po cichej aktualizacji z programu (/S /RUN) – uruchom nową wersję na koncie użytkownika
Function .onInstSuccess
  ${GetParameters} $R0
  ClearErrors
  ${GetOptions} $R0 "/RUN" $R1
  ${IfNot} ${Errors}
    Exec '"$WINDIR\explorer.exe" "$INSTDIR\${EXE}"'
  ${EndIf}
FunctionEnd

Function .onInit
  Call LangParse
!ifdef LEGACY
  ${IfNot} ${AtLeastWin7}
    MessageBox MB_ICONSTOP "$(M_WIN7)"
    Abort
  ${EndIf}
  ${If} ${RunningX64} ; ten sam wpis co wydanie 64-bitowe, żeby widział go Menedżer
    SetRegView 64
  ${EndIf}
!else
  ${IfNot} ${RunningX64}
    MessageBox MB_ICONSTOP "$(M_X64)"
    Abort
  ${EndIf}
  SetRegView 64
!endif
FunctionEnd

Function un.onInit
  !insertmacro MUI_UNGETLANGUAGE
  ${If} ${RunningX64}
    SetRegView 64
  ${EndIf}
FunctionEnd

Section "Uninstall"
  SetShellVarContext all
  nsExec::ExecToStack '"$SYSDIR\tasklist.exe" /FI "IMAGENAME eq ${EXE}" /FO CSV /NH'
  Pop $0
  Pop $1
  ${UnStrStr} $2 $1 "${EXE}"
  ${If} $0 != "0"
  ${OrIf} $2 != ""
    IfSilent +2
    MessageBox MB_ICONSTOP "Close IP Scanner / Zamknij IP Scanner."
    SetErrorLevel 2
    Quit
  ${EndIf}
  DeleteRegKey HKLM "Software\Microsoft\Windows\CurrentVersion\App Paths\${EXE}"
  DeleteRegKey HKLM "Software\Paker\IPScanner"
  !insertmacro PakerUsunSkroty "$INSTDIR\${EXE}" all
  Delete "$SMPROGRAMS\IP Scanner by Paker.lnk"
  !include "uninstall-files.nsh"
  Delete "$INSTDIR\license.txt"
  Delete "$INSTDIR\Odinstaluj.exe"
  RMDir "$INSTDIR"
  DeleteRegKey HKLM "${UNINSTKEY}"
  System::Call 'shell32::SHChangeNotify(i 0x08000000, i 0, p 0, p 0)'
SectionEnd
