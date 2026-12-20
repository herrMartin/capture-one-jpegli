<img src="Icon.png" alt="JPEGli" width="92">

# JPEGli for Windows and Apple Silicon

Komprimiere TIFFs und JPEGs mit JPEGli. Ziehe Bilder ins Fenster oder nutze den Export aus Capture One. Die App verarbeitet deine Fotos lokal.

## Downloads

| Plattform | Fertiger Installer | Versionshinweise |
| --- | --- | --- |
| Windows x64 | **[Windows-Installer herunterladen (.exe, 13,8 MB)](https://github.com/herrMartin/capture-one-jpegli/releases/download/windows-v1.1.1-beta.1/JPEGli-Setup-Windows-1.1.1.exe)** | [Windows](https://github.com/herrMartin/capture-one-jpegli/releases/tag/windows-v1.1.1-beta.1) |
| macOS 13+ · Apple Silicon | **[Mac-Installer herunterladen (.zip, 17,1 MB)](https://github.com/herrMartin/capture-one-jpegli/releases/download/v1.1.0-beta.1/JPEGli-Apple-Silicon.zip)** | [macOS](https://github.com/herrMartin/capture-one-jpegli/releases/tag/v1.1.0-beta.1) |

Die Programme sind fertig kompiliert. Wähle dein System und lade direkt die EXE oder das ZIP herunter. [English instructions](#english)

## Installation

Beide Installer bieten **Nur App** und **App + Capture One** an. Für die Standalone-App brauchst du weder Capture One noch XnView. Die Installation gilt nur für dein Benutzerkonto.

- **Windows x64** · JPEGli-Setup-Windows-1.1.1.exe öffnen. Bei der zweiten Option vorher Capture One beenden. Das Plug-in setzt Capture One 16.9 im Standardpfad und den Rezeptordner Recipes165 voraus. Starte Capture One vorher einmal. Die App ist im Startmenü unter „JPEGli für Capture One“ zu finden. Zur Deinstallation denselben Installer erneut öffnen. Die Deinstallation entfernt auch das mitgelieferte JPEGli-Rezept. Geänderte Rezepte vorher unter einem anderen Namen sichern.
- **Mac mit Apple Silicon** · Ab macOS 13, arm64. JPEGli-Apple-Silicon.zip entpacken und JPEGli Setup öffnen. Ziel ist der Programme-Ordner im Benutzerverzeichnis. Die zweite Option installiert zusätzlich „JPEGli Export“ für „Öffnen mit“. Zum Entfernen beide Apps in den Papierkorb legen und das eigene Rezept entfernen. Die Windows-Datei ist unsigniert. Die Mac-Apps sind ad hoc signiert und nicht von Apple notarisiert. Betriebssysteme können den Start blockieren.

## Bilder komprimieren

<img src="Windows.png" alt="JPEGli unter Windows mit Qualitätsregler, Zielauswahl und Drag-and-drop" width="490">


1. Stelle die Qualität von 1 bis 100 ein. Beginne mit 90. Ein kleinerer Wert ergibt meist kleinere Dateien. Speichern übernimmt den Wert auch für künftige Exporte.
2. Wähle Kopien neben den Originalen, einen eigenen Zielordner oder „Original ersetzen“. Der optionale Namenszusatz steht direkt vor der Endung, etwa Foto-Web.jpg.
3. Ziehe ein oder mehrere Bilder hinein oder klicke auf die Ablagefläche. Bei Kopien wird ein bereits belegter Name nummeriert.

**Ersetzen ist verlustbehaftet.** Verwende zunächst Kopien. Nach einer Rückfrage und erfolgreicher Ausgabe werden Originale beziehungsweise Sicherungsdateien in den Papierkorb verschoben. Dessen Verfügbarkeit hängt vom System ab. Ein TIFF wird durch eine JPG-Datei ersetzt. JPEG bewahrt keine Ebenen und keine 16-Bit-Farbtiefe. Erneute JPEG-Kompression kann Details kosten. Ein kleineres Ergebnis ist nicht garantiert.

Verwende einzelne RGB-Bilder ohne Transparenz. EXIF, IPTC, XMP und eingebettete ICC-Profile werden mit ExifTool übernommen, soweit das Format dies erlaubt. Vorhandene Ortsdaten können mitkopiert werden. Für öffentliche Bilder vorher die Metadaten prüfen. Windows protokolliert lokale Ausgabepfade unter %LOCALAPPDATA%\C1JPEGli\Export.log.

## Capture One

**Capture One schreibt zuerst ein temporäres, verlustfreies TIFF.** JPEGli erzeugt daraus ein normales progressives JPG. Das Plug-in ersetzt keinen internen Codec. Plane genug freien Platz ein. Ein unkomprimiertes 24-MP-RGB-TIFF mit 8 Bit braucht etwa 72 MB, bei großen Stapeln können mehrere TIFFs gleichzeitig vorliegen.

**Windows** · Im Exportfenster nur „JPEGli – sRGB“ aktivieren. Der Basisordner ist das Ziel für die JPGs. Unterordner, Format und „Öffnen mit“ unverändert lassen. Stelle die Qualität in der App ein und speichere sie. Das Plug-in verarbeitet die TIFFs automatisch. Der Regler ist zusätzlich über die Plug-in-Einstellungen erreichbar.

**Mac** · Einmal ein Exportrezept mit TIFF, 8 Bit, sRGB, ohne Ebenen und dem festen Unterordner `_C1-JPEGli-TIFF` anlegen. Unter „Öffnen mit“ die installierte **JPEGli Export.app** wählen. Über die normale JPEGli-App die Qualität speichern und den Exporthelfer vor dem nächsten Export ggf. neu starten.

Der Unterordner ist ausschließlich für Zwischenbilder reserviert. Lege dort keine Originale ab. Die Integration speichert JPGs im übergeordneten Ordner und entfernt nach erfolgreicher Prüfung das übergebene temporäre TIFF. Bei Fehlern den Unterordner prüfen. Die Ziel- und Namensoptionen der Standalone-App gelten nur für manuelle Aufträge.

## English

Choose **Nur App** for standalone use or **App + Capture One** for integration. Set quality, choose a destination and drag TIFF or JPEG files into the app. A suffix is optional. Copies get unique names. Replacing originals is lossy and requires confirmation. Work on backups. Embedded metadata may include GPS coordinates.

**Capture One first writes a temporary lossless TIFF.** On Windows select the JPEGli – sRGB recipe. On macOS create a recipe once using flattened 8-bit RGB TIFF, sRGB, subfolder `_C1-JPEGli-TIFF` and **Open With → JPEGli Export.app**. Reserve that folder for temporary exports. The handler saves JPEGs one level above it and removes the processed TIFF after verification. Save quality in the main app. The Windows installer is unsigned and the macOS build uses ad hoc signing without notarization.

## Build and verification

- Windows source in windows/. Run build.ps1 with PowerShell on Windows x64, with .NET Framework 4.8, 7-Zip and the local Capture One plug-in SDK assembly. The script checks SHA-256 hashes of all three upstream archives. If a mirror returns HTML, put the official exiftool-13.69_64.zip in windows/cache. The proprietary SDK assembly is never distributed. The setup program copies it locally only when requested.
- Apple Silicon source in mac/. Run bash mac/build.sh on an arm64 Mac with Xcode tools, CMake and Git. The build checks the pinned source revisions. It requires the system Perl runtime. The optional helper is a separate application. The macOS arm64 build is experimental. No per-chip compatibility certification or end-to-end Capture One test is claimed.
- Start with one test image. Check color, dimensions, metadata, output location and disk space before sending a full batch. No guarantee that output matches XnView byte for byte.

## Windows 1.1.1 beta

The Windows app and Capture One plug-in now reuse ExifTool processes and limit concurrent work based on image dimensions, CPU count and available memory. JPEG input can go straight to the encoder. The Windows app displays throughput and elapsed time.

When making copies, the app checks the JPEG end marker, dimensions and embedded ICC profile. Before replacing originals or removing temporary TIFFs it additionally decodes the complete output. Large outputs use [libjpeg-turbo 3.2.2](https://github.com/libjpeg-turbo/libjpeg-turbo/releases/tag/3.2.2) for this check.

This software is based in part on the work of the Independent JPEG Group. The Windows package includes the libjpeg-turbo notices in the Verify directory.

## Components

Independent community project. [JPEGli from libjxl 0.11.2](https://github.com/libjxl/libjxl/tree/v0.11.2) · [ExifTool 13.69](https://github.com/exiftool/exiftool/tree/13.69) · [Capture One](https://www.captureone.com/). Third-party software retains its own licenses. Capture One is a separate commercial product.



