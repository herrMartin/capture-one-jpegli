<img src="Icon.png" alt="JPEGli" width="82">

# JPEGli · Windows & macOS

[English](#english) · [Deutsch](#deutsch) · [Screenshots](#screenshots) · [Build](#build--kompilieren) · [GPLv3](LICENSE)

Export a batch of photos as JPG (JPEGli), WebP, 10-bit AVIF or a combination. Use the app on its own or with Capture One. All image processing stays on your computer.

Exportiere deine Bilder als JPG (JPEGli), WebP, 10-Bit-AVIF oder in mehreren Formaten gleichzeitig. Die App funktioniert eigenständig und mit Capture One. Deine Bilder bleiben auf deinem Rechner.

## Download · 1.3.0 Beta 1

| System | Download | Release notes · Versionshinweise |
| --- | --- | --- |
| Windows x64 | **[Windows · EXE · 24.5 MiB](https://github.com/herrMartin/capture-one-jpegli/releases/download/windows-v1.3.0-beta.1/JPEGli-Setup-Windows-1.3.0.exe)** | [English · Deutsch](https://github.com/herrMartin/capture-one-jpegli/releases/tag/windows-v1.3.0-beta.1) |
| macOS 13+ · Apple Silicon | **[Mac · ZIP · 31.0 MiB](https://github.com/herrMartin/capture-one-jpegli/releases/download/macos-v1.3.0-beta.1/JPEGli-Apple-Silicon-1.3.0.zip)** | [English · Deutsch](https://github.com/herrMartin/capture-one-jpegli/releases/tag/macos-v1.3.0-beta.1) |

**Deutsch** · Neu sind die Wahl der Bittiefe und der Export als 10-Bit-AVIF.

- **Capture One** · Wähle im TIFF-Exportrezept 8 oder 16 Bit pro Kanal. Unter Windows ergänzt das Setup **JPEGli – sRGB 16 Bit**. Das bisherige Rezept **JPEGli – sRGB** bleibt erhalten und ist ab Werk auf 8 Bit eingestellt. Auf dem Mac wählst du die Bittiefe in deinem eigenen TIFF-Rezept. JPEGli liest die Bittiefe der exportierten Datei automatisch.
- **Ohne Capture One** · Wähle unter **Verarbeitung** 8 oder 16 Bit pro Kanal und klicke auf **Einstellungen speichern**. Diese Auswahl gilt nur für die App. Bei einer 16-Bit-Quelle bleiben im 16-Bit-Modus die feinen Abstufungen bis zur Übergabe an JPEGli erhalten, auch beim Skalieren und beim gleichzeitigen WebP-Export.
- **AVIF mit 10 Bit** · Aktiviere **AVIF · 10 Bit** einzeln oder zusammen mit JPG und WebP. Die AVIF-Qualität hat einen eigenen Regler. Für die beste Ausgangsbasis verwende ein 16-Bit-TIFF und 16-Bit-Verarbeitung. Der separate [libavif-Encoder](https://github.com/AOMediaCodec/libavif) erhält die Bilddaten direkt, ohne JPG-Zwischenschritt. Die App prüft die fertige Datei auf 10 Bit und 4:4:4.

[Googles „10+ Bit“ bei JPEGli](https://opensource.googleblog.com/2024/04/introducing-jpegli-new-jpeg-coding-library.html) beziehen sich auf die Präzision im kompatiblen JPEG-Format. Die JPG-Datei bleibt mit 8-Bit-Viewern lesbar. WebP verwendet 8 Bit. Eine 8-Bit-Quelle gewinnt durch eine höhere Einstellung keine verlorenen Tonwerte zurück.

**English** · Choose your processing depth and export 10-bit AVIF.

- **Capture One** · Choose 8 or 16 bits per channel in the TIFF export recipe. Windows Setup adds **JPEGli – sRGB 16 Bit** and preserves **JPEGli – sRGB**, which defaults to 8 bits. On Mac, set the depth in your own TIFF recipe. JPEGli automatically follows the exported TIFF’s depth.
- **Standalone app** · Choose 8 or 16 bits per channel under **Processing**, then click **Save settings**. This choice applies only to the app. In 16-bit mode, 16-bit sources retain their precision up to the JPEGli encoder, including when resizing or exporting WebP at the same time.
- **10-bit AVIF** · Enable **AVIF · 10 Bit** on its own or alongside JPG and WebP. AVIF has its own quality slider. Start with a 16-bit TIFF and select 16-bit processing for the most precise input. The separate [libavif encoder](https://github.com/AOMediaCodec/libavif) receives the pixels directly without an intermediate JPG. The app verifies 10-bit depth and 4:4:4 sampling after encoding.

[Google’s “10+ bits” for JPEGli](https://opensource.googleblog.com/2024/04/introducing-jpegli-new-jpeg-coding-library.html) describe precision within the compatible JPEG format. JPG files remain readable in 8-bit viewers. WebP uses 8 bits. A higher setting cannot recover information missing from an 8-bit source.

**Languages** · Choose English or German during setup. Switch at any time using the menu next to GitHub. JPEGli remembers your choice.  
**Sprachen** · Wähle bei der Installation Deutsch oder Englisch. Über das Menü neben GitHub kannst du jederzeit wechseln. JPEGli merkt sich deine Wahl.

## Screenshots

### Windows

<img src="Windows.png" alt="JPEGli on Windows with all output formats enabled and width set to 1080 pixels / JPEGli unter Windows mit allen Ausgabeformaten und 1080 Pixel Breite" width="820">

### macOS · 1.2.1

<img src="Mac.png" alt="JPEGli on Apple Silicon with separate JPG and WebP quality controls / JPEGli auf dem Mac mit getrennten Reglern für JPG und WebP" width="820">

## English

### Install

Close JPEGli and Capture One before updating. Run the Windows EXE or extract the Mac ZIP and open **JPEGli Setup**. Choose **App only** or **App + Capture One**. Both install the standalone app for your account. You do not need XnView or Capture One to use it.

The Windows beta is unsigned. The Mac apps are ad hoc signed and have not been notarized by Apple. Your operating system may block the launch.

### Export a batch

1. **Pick the output.** Select any combination of JPG, WebP and 10-bit AVIF. AVIF quality defaults to 80 on a scale of 0 to 100. JPG quality ranges from 1 to 100. WebP quality ranges from 0 to 100. For lossless WebP, select **Lossless**. Quality 100 alone is still lossy.
2. **Resize if needed.** Set width or height in pixels. The other dimension follows the aspect ratio. At 1,080 px wide, a 3,000 × 2,000 photo becomes 1,080 × 720. **Reduce only** leaves smaller images alone. Lanczos-3 runs once for all formats. Optional gamma correction uses the sRGB transfer curve.
3. **Choose a destination.** Save copies next to the original or in a custom folder. Add a filename suffix such as `-web` or switch it off. If a name is taken, JPEGli numbers the copies together.
4. **Select files.** Drop JPG, TIFF, PNG or WebP files into the empty app to start immediately, or use one of the options below to review your selection first.
5. **Save settings** to reuse the formats, quality and resize options in the app and Capture One. Permission to replace originals is never saved.

| Where | Open a selection |
| --- | --- |
| Windows Explorer | Right-click → **Show more options → Export with JPEGli** |
| Mac Finder | **Services → Export with JPEGli** or **Open With → JPEGli**. The service label follows the macOS language. |
| Mac keyboard | **⌘O** opens the file picker. **⌘S** saves settings. |

**Protect your originals.** Start with copies. Replacing an original requires confirmation. JPEGli verifies every requested output for that image before moving the original or its backup to the Trash or Recycle Bin. Recovery depends on the system. Resizing and conversion can discard layers, detail and bit depth. WebP retains transparency. JPEG uses a white background. Lossless WebP applies to the converted 8-bit pixels.

Use individual RGB images. Multi-page TIFFs and animations are unsupported. The limit is 160 MP per image and 16,383 pixels per side for WebP and AVIF output. Metadata including GPS coordinates and ICC profiles can be copied where supported. Check metadata before sharing. Local logs can contain filenames or paths.

### Capture One

**Final output quality** · Open JPEGli, enable the output formats, adjust the sliders and click **Save settings**. JPG supports 1–100, WebP and AVIF support 0–100. Select **Lossless** separately for lossless WebP. The saved settings apply to all JPEGli recipes. Each recipe controls the temporary TIFF depth.

On Windows, you can also open [Edit → Preferences → Plugins](https://support.captureone.com/hc/en-us/articles/360002659898-Changing-plugin-settings) and select **JPEGli Export**. Enter the JPG quality directly or click **Set JPG, WebP, AVIF and size** to open the app.

**Capture One first creates a temporary lossless TIFF.** Reserve the `_C1-JPEGli-TIFF` subfolder for these files only. After verification, the app places the chosen outputs one level above it and removes the temporary TIFF. Check this folder if an export fails. Manual destination and suffix settings do not apply here.

- **Windows** · The plug-in expects Capture One 16.9 in its default location and the Recipes165 directory. Launch Capture One once before installing. Choose **JPEGli – sRGB** or **JPEGli – sRGB 16 Bit** and leave its format, subfolder and Open With settings unchanged.
- **Mac** · Create a flattened 8-bit or 16-bit sRGB TIFF recipe, set the subfolder to `_C1-JPEGli-TIFF` and choose **Open With → JPEGli Export**. Use **JPEGli** for manual batches.

### Remove

On Windows, run the installer again and choose **Uninstall**. Back up any changes to the JPEGli recipes first. Explorer may retain a loaded extension file after removal. On Mac, move both installed apps from your user Applications folder to the Trash and remove your custom recipe.

## Deutsch

### Installieren

Schließe JPEGli und Capture One vor dem Update. Öffne unter Windows die EXE. Entpacke auf dem Mac das ZIP und öffne **JPEGli Setup**. Wähle **Nur App** oder **App + Capture One**. Beide Varianten installieren die eigenständige App für dein Benutzerkonto. Du brauchst dafür weder XnView noch Capture One.

Die Windows-Beta ist unsigniert. Die Mac-Apps sind ad hoc signiert und nicht von Apple notarisiert. Dein Betriebssystem kann den Start blockieren.

### Bilder im Stapel exportieren

1. **Ausgabe wählen.** Kombiniere JPG, WebP und 10-Bit-AVIF nach Bedarf. Die AVIF-Qualität startet bei 80 von 100. Für JPG reicht die Qualität von 1 bis 100, für WebP von 0 bis 100. Für verlustfreies WebP aktiviere **Verlustfrei**. Qualität 100 allein bleibt verlustbehaftet.
2. **Größe bei Bedarf ändern.** Lege die Breite oder Höhe in Pixeln fest. Die andere Seite passt sich proportional an. Aus 3.000 × 2.000 Pixeln werden bei 1.080 Pixel Breite 1.080 × 720 Pixel. **Nur verkleinern** lässt kleinere Bilder unverändert. Lanczos-3 skaliert einmal für alle Formate. Die optionale Gammakorrektur nutzt die sRGB-Kennlinie.
3. **Speicherort auswählen.** Speichere Kopien neben dem Original oder in einem eigenen Ordner. Wähle einen Namenszusatz wie `-web` oder schalte ihn ab. Ist der Name belegt, nummeriert JPEGli alle Ausgaben gemeinsam.
4. **Bilder auswählen.** Ziehe JPG, TIFF, PNG oder WebP in die leere App, um direkt zu starten. Wenn du die Auswahl vorher prüfen möchtest, verwende das Kontextmenü.
5. Klicke auf **Einstellungen speichern**, um Formate, Qualität und Bildgröße für die App und Capture One zu übernehmen. Die Erlaubnis zum Ersetzen von Originalen wird nie gespeichert.

| Wo | Auswahl öffnen |
| --- | --- |
| Windows-Explorer | Rechtsklick → **Weitere Optionen anzeigen → Mit JPEGli exportieren** |
| Mac-Finder | **Dienste → Mit JPEGli exportieren** oder **Öffnen mit → JPEGli**. Der Dienst folgt der macOS-Sprache. |
| Mac-Tastatur | **⌘O** öffnet die Bildauswahl. **⌘S** speichert Einstellungen. |

**Originale schützen.** Teste zuerst mit Kopien. Das Ersetzen erfordert eine Bestätigung. JPEGli prüft alle gewünschten Ausgaben pro Bild, bevor das Original oder seine Sicherung in den Papierkorb wandert. Die Wiederherstellung hängt vom System ab. Skalierung und Konvertierung können Ebenen, Details und Bittiefe kosten. WebP behält Transparenz, JPG hinterlegt sie weiß. Verlustfreies WebP bezieht sich auf das umgewandelte 8-Bit-Bild.

Verwende einzelne RGB-Bilder. Mehrseitige TIFFs und Animationen werden nicht unterstützt. Die Grenze liegt bei 160 MP pro Bild und für WebP und AVIF bei 16.383 Pixeln je Seite. Metadaten einschließlich GPS-Koordinaten und ICC-Profile können übernommen werden, soweit das Format dies erlaubt. Prüfe vor dem Teilen die Metadaten. Lokale Protokolle können Dateinamen oder Pfade enthalten.

### Capture One unter Windows und macOS

**Qualität der fertigen Dateien** · Öffne JPEGli, aktiviere die Ausgabeformate, stelle die Regler ein und klicke auf **Einstellungen speichern**. Bei JPG wählst du 1–100, bei WebP und AVIF 0–100. Für verlustfreies WebP gibt es das separate Häkchen **Verlustfrei**. Die gespeicherten Werte gelten für alle JPEGli-Rezepte. Die Bittiefe des temporären TIFFs bestimmst du pro Rezept.

Unter Windows kannst du auch in Capture One unter [Bearbeiten → Voreinstellungen → Plug-ins](https://support.captureone.com/hc/en-us/articles/360002659898-Changing-plugin-settings) **JPEGli Export** auswählen. Gib die JPG-Qualität dort direkt ein oder öffne die App über **JPG, WebP, AVIF und Größe einstellen**.

**Capture One schreibt zuerst ein temporäres, verlustfreies TIFF.** Reserviere den Unterordner `_C1-JPEGli-TIFF` ausschließlich für diese Dateien. Nach der Prüfung liegen die Ausgaben eine Ebene darüber und die App entfernt das temporäre TIFF. Prüfe bei Fehlern den Unterordner. Die manuellen Ordner- und Namensoptionen gelten hier nicht.

- **Windows** · Das Plug-in erwartet Capture One 16.9 im Standardpfad und den Rezeptordner Recipes165. Starte Capture One vor der Installation einmal. Wähle **JPEGli – sRGB** oder **JPEGli – sRGB 16 Bit**. Lass Format, Unterordner und „Öffnen mit“ unverändert.
- **Mac** · Erstelle ein TIFF-Rezept mit 8 oder 16 Bit, sRGB und ohne Ebenen. Wähle den Unterordner `_C1-JPEGli-TIFF` und **Öffnen mit → JPEGli Export**. Für manuelle Stapel verwendest du **JPEGli**.

### Deinstallieren

Öffne unter Windows den Installer erneut und wähle **Deinstallieren**. Sichere vorher eigene Änderungen an den JPEGli-Rezepten. Eine im Explorer geladene Erweiterungsdatei kann nach der Deinstallation zurückbleiben. Verschiebe auf dem Mac beide installierten Apps aus deinem Programme-Ordner in den Papierkorb und entferne dein eigenes Rezept.

## Build · Kompilieren

| System | English | Deutsch |
| --- | --- | --- |
| [Windows](windows/) | Run `windows/build.ps1` with .NET Framework 4.8, 7-Zip with Zstandard, Zig 0.14.1 and the local Capture One plug-in SDK. The SDK is never distributed. | Starte `windows/build.ps1` mit .NET Framework 4.8, 7-Zip mit Zstandard, Zig 0.14.1 und dem lokalen Capture-One-Plug-in-SDK. Das SDK wird nicht mitgeliefert. |
| [Mac](mac/) | Run `RUN_TESTS=1 bash mac/build.sh` on Apple Silicon with Xcode tools, CMake, Git and system Perl. The build checks the pinned 1.1.0 package for cjpegli and ExifTool and builds libwebp from source. | Starte `RUN_TESTS=1 bash mac/build.sh` auf Apple Silicon mit Xcode-Werkzeugen, CMake, Git und System-Perl. Der Build prüft das festgelegte 1.1.0-Paket für cjpegli und ExifTool und kompiliert libwebp aus dem Quellcode. |

[Apple Silicon tests · Mac-Tests](https://github.com/herrMartin/capture-one-jpegli/actions/runs/51314244291) · Synthetic images and simulated Capture One exports. / Synthetische Bilder und simulierte Capture-One-Exporte.

Windows QA · Run `windows/test.ps1` after the build to check 16-bit precision, 10-bit AVIF and the Capture One action. / Nach dem Build prüft `windows/test.ps1` die 16-Bit-Verarbeitung, die AVIF-Ausgabe und die Plug-in-Aktion mit Testbildern.

## License · Lizenz

**English** · The project's own code, including version 1.3.0 Beta 1, is licensed under the [GNU General Public License, version 3 only](LICENSE) (`GPL-3.0-only`). You may use, modify and share it under these terms. The license does not apply to your photographs. See [NOTICE.txt](NOTICE.txt) for the scope of the license and the source code links.

**Deutsch** · Für den eigenen Code dieses Projekts einschließlich Version 1.3.0 Beta 1 gilt die [GNU General Public License, ausschließlich Version 3](LICENSE) (`GPL-3.0-only`). Du darfst ihn unter diesen Bedingungen nutzen, ändern und weitergeben. Die Lizenz gilt nicht für deine Fotos. [NOTICE.txt](NOTICE.txt) enthält den Geltungsbereich und die Links zum Quellcode.

## Credits · Komponenten

Independent community project. Third-party components retain their own licenses. Capture One is sold separately.  
Unabhängiges Community-Projekt. Für die verwendeten Komponenten gelten die jeweiligen Lizenzen. Capture One ist separat erhältlich.

[libavif 1.4.2](https://github.com/AOMediaCodec/libavif/releases/tag/v1.4.2) · [AVIF licenses / Lizenzen](AVIF-NOTICES.txt) · [JPEGli · libjxl 0.11.2](https://github.com/libjxl/libjxl/tree/v0.11.2) · [ExifTool 13.69](https://github.com/exiftool/exiftool/tree/13.69) · [libwebp 1.6.0](https://github.com/webmproject/libwebp/tree/v1.6.0) · [WebP license / Lizenz](windows/WebP-COPYING.txt) · [WebP patents / Patente](windows/WebP-PATENTS.txt) · [libjpeg-turbo 3.2.2](https://github.com/libjpeg-turbo/libjpeg-turbo/releases/tag/3.2.2) · [Capture One](https://www.captureone.com/)

This software is based in part on the work of the Independent JPEG Group.  
Diese Software basiert teilweise auf der Arbeit der Independent JPEG Group.
