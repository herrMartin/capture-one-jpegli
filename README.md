<img src="Icon.png" alt="JPEGli" width="92">

# JPEGli for Windows and Apple Silicon

Ziehe Bilder ins Fenster oder nutze den Export aus Capture One. Wähle JPG, WebP oder beides auf Windows und macOS. Die App verarbeitet deine Fotos lokal.

## Downloads

| Plattform | Fertiger Installer | Versionshinweise |
| --- | --- | --- |
| Windows x64 | **[Windows-Installer herunterladen (.exe, 14,2 MB)](https://github.com/herrMartin/capture-one-jpegli/releases/download/windows-v1.2.0-beta.1/JPEGli-Setup-Windows-1.2.0.exe)** | [Windows](https://github.com/herrMartin/capture-one-jpegli/releases/tag/windows-v1.2.0-beta.1) |
| macOS 13+ · Apple Silicon | **[Mac-Installer herunterladen (.zip, 17,6 MB)](https://github.com/herrMartin/capture-one-jpegli/releases/download/macos-v1.2.0-beta.1/JPEGli-Apple-Silicon-1.2.0.zip)** | [macOS](https://github.com/herrMartin/capture-one-jpegli/releases/tag/macos-v1.2.0-beta.1) |

Die Programme sind fertig kompiliert. Wähle dein System und lade direkt die EXE oder das ZIP herunter. [English instructions](#english)

## Installation

Beide Installer bieten **Nur App** und **App + Capture One** an. Für die Standalone-App brauchst du weder Capture One noch XnView. Die Installation gilt nur für dein Benutzerkonto.

- **Windows x64** · JPEGli und Capture One vor dem Update schließen und JPEGli-Setup-Windows-1.2.0.exe öffnen. Das Plug-in setzt Capture One 16.9 im Standardpfad und den Rezeptordner Recipes165 voraus. Starte Capture One vorher einmal. Die App ist im Startmenü unter „JPEGli für Capture One“ zu finden. Zur Deinstallation denselben Installer erneut öffnen. Die Deinstallation entfernt auch das mitgelieferte JPEGli-Rezept. Geänderte Rezepte vorher unter einem anderen Namen sichern.
- **Mac mit Apple Silicon** · Ab macOS 13, arm64. JPEGli und JPEGli Export vor dem Update schließen. JPEGli-Apple-Silicon-1.2.0.zip entpacken und JPEGli Setup öffnen. Ziel ist der Programme-Ordner im Benutzerverzeichnis. Die zweite Option installiert zusätzlich „JPEGli Export“ für „Öffnen mit“. Zum Entfernen beide Apps in den Papierkorb legen und das eigene Rezept entfernen. Die Windows-Datei ist unsigniert. Die Mac-Apps sind ad hoc signiert und nicht von Apple notarisiert. Betriebssysteme können den Start blockieren.

## Bilder komprimieren

<img src="Windows.png" alt="JPEGli unter Windows mit Qualitätsregler, Zielauswahl und Drag-and-drop" width="780">


### Windows und macOS 1.2.0 Beta 1

1. **Eingabe** per Drag-and-drop, Dateiauswahl oder Rechtsklick. Markiere JPG, JPEG, PNG, TIFF, TIF oder WebP. Wähle im Windows-Explorer **Weitere Optionen anzeigen → Mit JPEGli exportieren** oder im Finder **Dienste → Mit JPEGli exportieren**. Du kannst mehrere Bilder gemeinsam übergeben. Prüfe die Anzahl und starte den Export über die große Schaltfläche. Beim direkten Ablegen in der leeren App beginnt der Auftrag sofort.
2. **Formate** lassen sich einzeln aktivieren. Sind beide Häkchen gesetzt, entstehen pro Bild ein JPG und ein WebP mit gleichem Basisnamen. JPG nutzt JPEGli mit Qualität 1–100. WebP hat einen eigenen Regler von 0 bis 100 und die Option **Verlustfrei**. Auch JPG 100 und WebP 100 sind verlustbehaftet. Die verlustfreie WebP-Kompression bezieht sich auf die fertig skalierten 8-Bit-Pixel.
3. **Größe ändern** mit Lanczos-3. Wähle Breite oder Höhe in Pixeln. Die andere Seite passt sich proportional an. Aus 3.000 × 2.000 Pixeln werden bei 1.080 Pixel Breite 1.080 × 720 Pixel. Wähle nur Verkleinern, nur Vergrößern oder beides. Die optionale Gammakorrektur nutzt die sRGB-Kennlinie. Bei zwei Formaten skaliert die App das Bild nur einmal.
4. **Einstellungen speichern** übernimmt Formate, Qualitätswerte und Skalierung für die App und den nächsten Capture-One-Auftrag. Anfangs ist nur JPG aktiv und die Originalgröße bleibt erhalten. Die App merkt sich keine Erlaubnis zum Überschreiben.
5. Die Ausgabe unterstützt Einzelbilder bis 160 MP, bei WebP maximal 16.383 Pixel je Seite. Nutze RGB-Dateien. WebP bewahrt Transparenz, JPG legt transparente Bereiche auf Weiß. Animierte Dateien und mehrseitige TIFFs werden übersprungen.

Die Explorer-Erweiterung wird für das aktuelle Benutzerkonto mit beiden Installationsvarianten eingerichtet. Die Übertragung der Dateinamen erfolgt über einen gemeinsamen Speicherbereich. Bei einer Deinstallation kann eine noch von Explorer geladene Bibliothek im Programmordner verbleiben. Der Menüeintrag wird entfernt.

### Auf dem Mac

- **Finder** · Markiere eine oder mehrere Bilddateien. Im Kontextmenü unter „Dienste“ findest du **Mit JPEGli exportieren**. Das System kann den Dienst ausblenden. Als zweiter Weg steht **Öffnen mit → JPEGli** bereit. Für den manuellen Export die normale App auswählen.
- **Tastatur** · ⌘O öffnet die Bildauswahl, ⌘S speichert die Einstellungen. Die Fenstergröße bleibt beim nächsten Start erhalten.
- **Verarbeitung** · Apples [vImage](https://developer.apple.com/documentation/accelerate/applying-geometric-transforms-to-images) skaliert mit Lanczos-3. Der WebP-Encoder läuft direkt in der App. Die App begrenzt die gleichzeitigen Aufträge nach Prozessorkernen und Bildgröße. Die Gammakorrektur eignet sich für sRGB-Material und benötigt zusätzlichen Speicher.
- **Protokoll** · Die App schreibt Ergebnisse und Fehler lokal in `~/Library/Logs/JPEGli.log` bzw. `~/Library/Logs/JPEGli-Export.log`. Fehler können Dateinamen enthalten.

### Speicherort und Originale

Wähle Kopien neben den Originalen, einen eigenen Zielordner oder „Original ersetzen“. Der optionale Namenszusatz steht direkt vor der Endung, etwa Foto-Web.jpg. Bei Kopien wird ein bereits belegter Name nummeriert.

**Ersetzen kann zu Datenverlust führen.** Verwende zunächst Kopien. Nach einer Rückfrage und erfolgreicher Prüfung aller gewählten Ausgaben werden Originale beziehungsweise Sicherungsdateien in den Papierkorb verschoben. Dessen Verfügbarkeit hängt vom System ab. Ebenen, 16-Bit-Farbtiefe, Transparenz und Details können verloren gehen. Eine kleinere Datei ist nicht garantiert.

EXIF, IPTC, XMP und eingebettete ICC-Profile werden mit ExifTool übernommen, soweit das Format dies erlaubt. Vorhandene Ortsdaten können mitkopiert werden. Für öffentliche Bilder vorher die Metadaten prüfen. Windows protokolliert lokale Ausgabepfade unter %LOCALAPPDATA%\C1JPEGli\Export.log.

## Capture One

**Capture One schreibt zuerst ein temporäres, verlustfreies TIFF.** Die App erstellt daraus die gewählten Ausgaben. Das Plug-in ersetzt keinen internen Codec. Plane genug freien Platz ein. Ein unkomprimiertes 24-MP-RGB-TIFF mit 8 Bit braucht etwa 72 MB, bei großen Stapeln können mehrere TIFFs gleichzeitig vorliegen.

**Windows** · Im Exportfenster nur „JPEGli – sRGB“ aktivieren. Der Basisordner ist das Ziel für JPG und/oder WebP. Unterordner, Format und „Öffnen mit“ unverändert lassen. Stelle die Qualität in der App ein und speichere sie. Das Plug-in verarbeitet die TIFFs automatisch. Der Regler ist zusätzlich über die Plug-in-Einstellungen erreichbar.

**Mac** · Einmal ein Exportrezept mit TIFF, 8 Bit, sRGB, ohne Ebenen und dem festen Unterordner `_C1-JPEGli-TIFF` anlegen. Unter „Öffnen mit“ die installierte **JPEGli Export.app** wählen. In der normalen JPEGli-App die gewünschten Formate, Qualitätswerte und Bildgröße speichern. Der Helfer liest die Einstellungen vor jedem Stapel ein.

Der Unterordner ist ausschließlich für Zwischenbilder reserviert. Lege dort keine Originale ab. Die Integration speichert die Ergebnisse im übergeordneten Ordner und entfernt nach erfolgreicher Prüfung das übergebene temporäre TIFF. Bei Fehlern den Unterordner prüfen. Die Ziel- und Namensoptionen der Standalone-App gelten nur für manuelle Aufträge.

## English

On Windows, select JPG, TIFF, PNG or WebP files in Explorer, then right-click and choose **Show more options → Mit JPEGli exportieren**. Confirm the selection in the app. Select JPG, WebP or both. Each has a separate quality control. Enable **Verlustfrei** for lossless WebP. **Größe ändern** uses Lanczos-3 to resize proportionally by width or height. Saving also applies these settings to Capture One. On Apple Silicon, choose **Services → Mit JPEGli exportieren** or **Open With → JPEGli** in Finder. Use ⌘O to open images and ⌘S to save settings.

Choose **Nur App** for standalone use or **App + Capture One** for integration. Set quality, choose a destination and drag TIFF, JPEG, PNG or WebP files into the app. A suffix is optional. Copies get unique names. Replacing originals is lossy and requires confirmation. Work on backups. Embedded metadata may include GPS coordinates.

**Capture One first writes a temporary lossless TIFF.** On Windows select the JPEGli – sRGB recipe. On macOS create a recipe once using flattened 8-bit RGB TIFF, sRGB, subfolder `_C1-JPEGli-TIFF` and **Open With → JPEGli Export.app**. Reserve that folder for temporary exports. The handler saves the selected outputs one level above it and removes the processed TIFF after verification. Save quality in the main app. The Windows installer is unsigned and the macOS build uses ad hoc signing without notarization.

## Build and verification

- Windows source in windows/. Run build.ps1 with PowerShell on Windows x64, with .NET Framework 4.8, 7-Zip with Zstandard support, Zig 0.14.1 (on PATH or pass -Zig with the executable path) and the local Capture One plug-in SDK assembly. The script checks SHA-256 hashes of the four upstream codec and metadata archives. If a mirror returns HTML, put the official exiftool-13.69_64.zip in windows/cache. The proprietary SDK assembly is never distributed. The setup program copies it locally only when requested.
- Apple Silicon source in mac/. Run bash mac/build.sh on an arm64 Mac with Xcode tools, CMake and Git. The build pins libwebp 1.6.0 and verifies the SHA-256 of the Mac 1.1.0 release used for cjpegli, ExifTool and the bundled licenses. It requires the system Perl runtime. Use RUN_TESTS=1 bash mac/build.sh to run the same synthetic fixtures and timing checks as CI. The optional helper is a separate application. The macOS arm64 build is experimental. No per-chip compatibility certification or end-to-end Capture One test is claimed.
- Start with one test image. Check color, dimensions, metadata, output location and disk space before sending a full batch. No guarantee that output matches XnView byte for byte.

## Windows components

WebP uses [libwebp 1.6.0 from MSYS2](https://packages.msys2.org/packages/mingw-w64-ucrt-x86_64-libwebp). See [COPYING](windows/WebP-COPYING.txt) and [PATENTS](windows/WebP-PATENTS.txt). The Explorer adapter is built from [Selection.c](windows/Selection.c). The resizing code is in [Lanczos.cs](windows/Lanczos.cs).

## Windows validation

The Windows app and Capture One plug-in now reuse ExifTool processes and limit concurrent work based on image dimensions, CPU count and available memory. JPEG input can go straight to the encoder. The Windows app displays throughput and elapsed time.

When making copies, the app checks the JPEG end marker, dimensions and embedded ICC profile. Before replacing originals or removing temporary TIFFs it additionally decodes the complete output. Large outputs use [libjpeg-turbo 3.2.2](https://github.com/libjpeg-turbo/libjpeg-turbo/releases/tag/3.2.2) for this check.

This software is based in part on the work of the Independent JPEG Group. The Windows package includes the libjpeg-turbo notices in the Verify directory.

## Components

Independent community project. [JPEGli from libjxl 0.11.2](https://github.com/libjxl/libjxl/tree/v0.11.2) · [ExifTool 13.69](https://github.com/exiftool/exiftool/tree/13.69) · [Capture One](https://www.captureone.com/). Third-party software retains its own licenses. Capture One is a separate commercial product.



