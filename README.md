<img src="Icon.png" alt="JPEGli" width="82">

# JPEGli · Windows & macOS

[English](#english) · [Deutsch](#deutsch) · [Screenshots](#screenshots) · [Build](#build--kompilieren)

Export a batch of photos as JPG (JPEGli), WebP or both. Use the app on its own or with Capture One. All image processing stays on your computer.

Exportiere deine Bilder als JPG (JPEGli), WebP oder in beiden Formaten gleichzeitig. Die App funktioniert eigenständig und mit Capture One. Deine Bilder bleiben auf deinem Rechner.

## Download · 1.2.1 Beta 1

| Platform / System | Installer / Installation | Release notes / Versionshinweise |
| --- | --- | --- |
| Windows x64 | **[Windows · EXE · 14.2 MiB](https://github.com/herrMartin/capture-one-jpegli/releases/download/windows-v1.2.1-beta.1/JPEGli-Setup-Windows-1.2.1.exe)** | [English · Deutsch](https://github.com/herrMartin/capture-one-jpegli/releases/tag/windows-v1.2.1-beta.1) |
| macOS 13+ · Apple Silicon | **[Mac · ZIP · 17.8 MiB](https://github.com/herrMartin/capture-one-jpegli/releases/download/macos-v1.2.1-beta.1/JPEGli-Apple-Silicon-1.2.1.zip)** | [English · Deutsch](https://github.com/herrMartin/capture-one-jpegli/releases/tag/macos-v1.2.1-beta.1) |

**Languages** · Choose English or German during setup. Switch at any time using the menu next to GitHub. JPEGli remembers your choice.  
**Sprachen** · Wähle bei der Installation Deutsch oder Englisch. Über das Menü neben GitHub kannst du jederzeit wechseln. JPEGli merkt sich deine Wahl.

## Screenshots

### Windows

<img src="Windows.png" alt="JPEGli on Windows with both output formats enabled and width set to 1080 pixels / JPEGli unter Windows mit beiden Ausgabeformaten und 1080 Pixel Breite" width="820">

### macOS

<img src="Mac.png" alt="JPEGli on Apple Silicon with separate JPG and WebP quality controls / JPEGli auf dem Mac mit getrennten Reglern für JPG und WebP" width="820">

## English

### Install

Close JPEGli and Capture One before updating. Run the Windows EXE or extract the Mac ZIP and open **JPEGli Setup**. Choose **App only** or **App + Capture One**. Both install the standalone app for your account. You do not need XnView or Capture One to use it.

The Windows beta is unsigned. The Mac apps are ad hoc signed and have not been notarized by Apple. Your operating system may block the launch.

### Export a batch

1. **Pick the output.** Enable JPG, WebP or both. JPG quality ranges from 1 to 100. WebP quality ranges from 0 to 100. For lossless WebP, select **Lossless**. Quality 100 alone is still lossy.
2. **Resize if needed.** Set width or height in pixels. The other dimension follows the aspect ratio. At 1,080 px wide, a 3,000 × 2,000 photo becomes 1,080 × 720. **Reduce only** leaves smaller images alone. Lanczos-3 runs once for both formats. Optional gamma correction uses the sRGB transfer curve.
3. **Choose a destination.** Save copies next to the original or in a custom folder. Add a filename suffix such as `-web` or switch it off. If a name is taken, JPEGli numbers the copies together.
4. **Select files.** Drop JPG, TIFF, PNG or WebP files into the empty app to start immediately, or use one of the options below to review your selection first.
5. **Save settings** to reuse the formats, quality and resize options in the app and Capture One. Permission to replace originals is never saved.

| Where | Open a selection |
| --- | --- |
| Windows Explorer | Right-click → **Show more options → Export with JPEGli** |
| Mac Finder | **Services → Export with JPEGli** or **Open With → JPEGli**. The service label follows the macOS language. |
| Mac keyboard | **⌘O** opens the file picker. **⌘S** saves settings. |

**Protect your originals.** Start with copies. Replacing an original requires confirmation. JPEGli verifies every requested output for that image before moving the original or its backup to the Trash or Recycle Bin. Recovery depends on the system. Resizing and conversion can discard layers, detail and bit depth. WebP retains transparency. JPEG uses a white background. Lossless WebP applies to the converted 8-bit pixels.

Use individual RGB images. Multi-page TIFFs and animations are unsupported. The limit is 160 MP per image and 16,383 pixels per side for WebP output. Metadata including GPS coordinates and ICC profiles can be copied where supported. Check metadata before sharing. Local logs can contain filenames or paths.

### Capture One

**Capture One first creates a temporary lossless TIFF.** Reserve the `_C1-JPEGli-TIFF` subfolder for these files only. After verification, the app places the chosen outputs one level above it and removes the temporary TIFF. Check this folder if an export fails. Manual destination and suffix settings do not apply here.

- **Windows** · The plug-in expects Capture One 16.9 in its default location and the Recipes165 directory. Launch Capture One once before installing. Choose the **JPEGli – sRGB** recipe and leave its format, subfolder and Open With settings unchanged.
- **Mac** · Create a flattened 8-bit sRGB TIFF recipe, set the subfolder to `_C1-JPEGli-TIFF` and choose **Open With → JPEGli Export**. Use **JPEGli** for manual batches.

### Remove

On Windows, run the installer again and choose **Uninstall**. Back up any changes to the JPEGli recipe first. Explorer may retain a loaded extension file after removal. On Mac, move both installed apps from your user Applications folder to the Trash and remove your custom recipe.

## Deutsch

### Installieren

Schließe JPEGli und Capture One vor dem Update. Öffne unter Windows die EXE. Entpacke auf dem Mac das ZIP und öffne **JPEGli Setup**. Wähle **Nur App** oder **App + Capture One**. Beide Varianten installieren die eigenständige App für dein Benutzerkonto. Du brauchst dafür weder XnView noch Capture One.

Die Windows-Beta ist unsigniert. Die Mac-Apps sind ad hoc signiert und nicht von Apple notarisiert. Dein Betriebssystem kann den Start blockieren.

### Bilder im Stapel exportieren

1. **Ausgabe wählen.** Aktiviere JPG, WebP oder beide Formate. Für JPG reicht die Qualität von 1 bis 100, für WebP von 0 bis 100. Für verlustfreies WebP aktiviere **Verlustfrei**. Qualität 100 allein bleibt verlustbehaftet.
2. **Größe bei Bedarf ändern.** Lege die Breite oder Höhe in Pixeln fest. Die andere Seite passt sich proportional an. Aus 3.000 × 2.000 Pixeln werden bei 1.080 Pixel Breite 1.080 × 720 Pixel. **Nur verkleinern** lässt kleinere Bilder unverändert. Lanczos-3 skaliert einmal für beide Formate. Die optionale Gammakorrektur nutzt die sRGB-Kennlinie.
3. **Speicherort auswählen.** Speichere Kopien neben dem Original oder in einem eigenen Ordner. Wähle einen Namenszusatz wie `-web` oder schalte ihn ab. Ist der Name belegt, nummeriert JPEGli beide Ausgaben gemeinsam.
4. **Bilder auswählen.** Ziehe JPG, TIFF, PNG oder WebP in die leere App, um direkt zu starten. Wenn du die Auswahl vorher prüfen möchtest, verwende das Kontextmenü.
5. Klicke auf **Einstellungen speichern**, um Formate, Qualität und Bildgröße für die App und Capture One zu übernehmen. Die Erlaubnis zum Ersetzen von Originalen wird nie gespeichert.

| Wo | Auswahl öffnen |
| --- | --- |
| Windows-Explorer | Rechtsklick → **Weitere Optionen anzeigen → Mit JPEGli exportieren** |
| Mac-Finder | **Dienste → Mit JPEGli exportieren** oder **Öffnen mit → JPEGli**. Der Dienst folgt der macOS-Sprache. |
| Mac-Tastatur | **⌘O** öffnet die Bildauswahl. **⌘S** speichert Einstellungen. |

**Originale schützen.** Teste zuerst mit Kopien. Das Ersetzen erfordert eine Bestätigung. JPEGli prüft alle gewünschten Ausgaben pro Bild, bevor das Original oder seine Sicherung in den Papierkorb wandert. Die Wiederherstellung hängt vom System ab. Skalierung und Konvertierung können Ebenen, Details und Bittiefe kosten. WebP behält Transparenz, JPG hinterlegt sie weiß. Verlustfreies WebP bezieht sich auf das umgewandelte 8-Bit-Bild.

Verwende einzelne RGB-Bilder. Mehrseitige TIFFs und Animationen werden nicht unterstützt. Die Grenze liegt bei 160 MP pro Bild und für WebP bei 16.383 Pixeln je Seite. Metadaten einschließlich GPS-Koordinaten und ICC-Profile können übernommen werden, soweit das Format dies erlaubt. Prüfe vor dem Teilen die Metadaten. Lokale Protokolle können Dateinamen oder Pfade enthalten.

### Capture One unter Windows und macOS

**Capture One schreibt zuerst ein temporäres, verlustfreies TIFF.** Reserviere den Unterordner `_C1-JPEGli-TIFF` ausschließlich für diese Dateien. Nach der Prüfung liegen die Ausgaben eine Ebene darüber und die App entfernt das temporäre TIFF. Prüfe bei Fehlern den Unterordner. Die manuellen Ordner- und Namensoptionen gelten hier nicht.

- **Windows** · Das Plug-in erwartet Capture One 16.9 im Standardpfad und den Rezeptordner Recipes165. Starte Capture One vor der Installation einmal. Wähle das Rezept **JPEGli – sRGB**. Lass Format, Unterordner und „Öffnen mit“ unverändert.
- **Mac** · Erstelle ein TIFF-Rezept mit 8 Bit, sRGB und ohne Ebenen. Wähle den Unterordner `_C1-JPEGli-TIFF` und **Öffnen mit → JPEGli Export**. Für manuelle Stapel verwendest du **JPEGli**.

### Deinstallieren

Öffne unter Windows den Installer erneut und wähle **Deinstallieren**. Sichere vorher eigene Änderungen am JPEGli-Rezept. Eine im Explorer geladene Erweiterungsdatei kann nach der Deinstallation zurückbleiben. Verschiebe auf dem Mac beide installierten Apps aus deinem Programme-Ordner in den Papierkorb und entferne dein eigenes Rezept.

## Build · Kompilieren

| System | English | Deutsch |
| --- | --- | --- |
| [Windows](windows/) | Run `windows/build.ps1` with .NET Framework 4.8, 7-Zip with Zstandard, Zig 0.14.1 and the local Capture One plug-in SDK. The SDK is never distributed. | Starte `windows/build.ps1` mit .NET Framework 4.8, 7-Zip mit Zstandard, Zig 0.14.1 und dem lokalen Capture-One-Plug-in-SDK. Das SDK wird nicht mitgeliefert. |
| [Mac](mac/) | Run `RUN_TESTS=1 bash mac/build.sh` on Apple Silicon with Xcode tools, CMake, Git and system Perl. The build checks the pinned 1.1.0 package for cjpegli and ExifTool and builds libwebp from source. | Starte `RUN_TESTS=1 bash mac/build.sh` auf Apple Silicon mit Xcode-Werkzeugen, CMake, Git und System-Perl. Der Build prüft das festgelegte 1.1.0-Paket für cjpegli und ExifTool und kompiliert libwebp aus dem Quellcode. |

[Apple Silicon tests / Apple-Silicon-Tests](https://github.com/herrMartin/capture-one-jpegli/actions/runs/50947467021) · Synthetic images and service tests, no live Capture One session. / Synthetische Bilder und Diensttests, kein vollständiger Durchlauf in Capture One.

## Credits · Komponenten

Independent community project. Third-party components retain their own licenses. Capture One is sold separately.  
Unabhängiges Community-Projekt. Für die verwendeten Komponenten gelten die jeweiligen Lizenzen. Capture One ist separat erhältlich.

[JPEGli · libjxl 0.11.2](https://github.com/libjxl/libjxl/tree/v0.11.2) · [ExifTool 13.69](https://github.com/exiftool/exiftool/tree/13.69) · [libwebp 1.6.0](https://github.com/webmproject/libwebp/tree/v1.6.0) · [WebP license / Lizenz](windows/WebP-COPYING.txt) · [WebP patents / Patente](windows/WebP-PATENTS.txt) · [libjpeg-turbo 3.2.2](https://github.com/libjpeg-turbo/libjpeg-turbo/releases/tag/3.2.2) · [Capture One](https://www.captureone.com/)

This software is based in part on the work of the Independent JPEG Group.  
Diese Software basiert teilweise auf der Arbeit der Independent JPEG Group.



