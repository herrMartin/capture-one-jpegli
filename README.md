<img src="JPEGli-Header.png" alt="JPEGli · Windows + macOS · JPG, WebP, AVIF" width="100%">

# JPEGli · Windows & macOS

[English](#english) · [Deutsch](#deutsch) · [Screenshots](#screenshots) · [Build](#build--kompilieren) · [GPLv3](LICENSE)

Batch export photos as JPG (JPEGli), WebP and AVIF, standalone or with Capture One. Image processing stays on your computer.

Exportiere Fotos im Stapel als JPG (JPEGli), WebP und AVIF, eigenständig oder mit Capture One. Die Bildverarbeitung bleibt auf deinem Rechner.

## Download · 1.5.0 Beta 1

| System | Download | Release notes · Versionshinweise |
| --- | --- | --- |
| Windows x64 | [Windows · EXE · 29.1 MiB](https://github.com/herrMartin/capture-one-jpegli/releases/download/windows-v1.5.0-beta.1/JPEGli-Setup-Windows-1.5.0.exe) | [English · Deutsch](https://github.com/herrMartin/capture-one-jpegli/releases/tag/windows-v1.5.0-beta.1) |
| macOS 13+ · Apple Silicon | [Mac · ZIP · 35.9 MiB](https://github.com/herrMartin/capture-one-jpegli/releases/download/macos-v1.5.0-beta.1/JPEGli-Apple-Silicon-1.5.0.zip) | [English · Deutsch](https://github.com/herrMartin/capture-one-jpegli/releases/tag/macos-v1.5.0-beta.1) |

### Automatic GPU acceleration · Automatische GPU-Beschleunigung

**English** · Enable **Resize images** and leave **Auto** selected. The first comparison takes time. Auto uses the GPU for eligible work only after a match against the CPU reference and a measured speed advantage. **Prefer GPU** skips the speed requirement and keeps the quality checks. **CPU only** disables GPU processing. **AVIF compression always runs on the CPU** with libaom, 8 or 10 bits and 4:4:4 chroma. JPG and WebP also keep their existing software encoders.

**Deutsch** · Aktiviere **Bildgröße ändern** und lass **Auto** ausgewählt. Der erste Vergleich kostet Zeit. Die Automatik verwendet die GPU für geeignete Arbeitsschritte, wenn der Vergleich mit der CPU exakt übereinstimmt und die GPU messbar schneller ist. **GPU bevorzugen** behält die Qualitätsprüfung bei und verzichtet auf den Zeitvergleich als Bedingung. **Nur CPU** deaktiviert die GPU für die Bildverarbeitung. **AVIF wird immer auf der CPU komprimiert**, mit libaom, 8 oder 10 Bit und 4:4:4. JPG und WebP nutzen weiter ihre bisherigen Software-Encoder.

| System | Where to change the setting in Capture One · Einstellung in Capture One |
| --- | --- |
| Windows | Edit → Preferences → Plugins → JPEGli Export → Image size → Hardware acceleration<br>Bearbeiten → Voreinstellungen → Plug-ins → JPEGli Export → Bildgröße → Hardwarebeschleunigung |
| macOS | Scripts → JPEGli Export Settings → GPU acceleration<br>Skripte → JPEGli Export Settings → GPU-Beschleunigung |

**Windows** · DirectCompute runs the two Lanczos-3 passes on compatible AMD, NVIDIA or Intel hardware. Auto checks all output pixels on the first resized image for each size, depth and gamma combination and repeats the check periodically.<br>
DirectCompute berechnet beide Lanczos-3-Durchgänge auf kompatiblen AMD-, NVIDIA- oder Intel-Grafikkarten. Die Automatik vergleicht beim ersten Bild je Kombination aus Abmessungen, Bittiefe und Gammakorrektur alle Ausgabepixel und wiederholt den Test regelmäßig.

**macOS** · On Apple Silicon, Metal can prepare opaque 16-bit images and opaque 8-bit images with gamma correction. The self-test covers every possible input value per channel. Accelerate/vImage still performs Lanczos-3 scaling.<br>
Auf Apple Silicon kann Metal Bilder ohne Transparenz für die Skalierung vorbereiten, bei 16 Bit grundsätzlich und bei 8 Bit mit Gammakorrektur. Der Selbsttest prüft alle möglichen Eingabewerte pro Kanal. Accelerate/vImage übernimmt weiterhin die Lanczos-3-Skalierung.

Existing presets default to Auto. Use **Save preset** to share a change with Capture One. Small images, limited resources or a failed check can leave the work on the CPU.<br>
Bestehende Vorgaben starten mit der Automatik. Über **Vorgabe speichern** übernimmst du die Änderung für Capture One. Bei kleinen Bildern, knappen Ressourcen oder fehlgeschlagener Prüfung kann die CPU übernehmen.

<details>
<summary>1.4.0 Beta 1 · Previous release notes / Frühere Versionshinweise</summary>

| System | Download | Release notes · Versionshinweise |
| --- | --- | --- |
| Windows x64 | [Windows · EXE · 29.0 MiB](https://github.com/herrMartin/capture-one-jpegli/releases/download/windows-v1.4.0-beta.1/JPEGli-Setup-Windows-1.4.0.exe) | [English · Deutsch](https://github.com/herrMartin/capture-one-jpegli/releases/tag/windows-v1.4.0-beta.1) |
| macOS 13+ · Apple Silicon | [Mac · ZIP · 35.8 MiB](https://github.com/herrMartin/capture-one-jpegli/releases/download/macos-v1.4.0-beta.1/JPEGli-Apple-Silicon-1.4.0.zip) | [English · Deutsch](https://github.com/herrMartin/capture-one-jpegli/releases/tag/macos-v1.4.0-beta.1) |

**New in this beta** · Edit the export preset from Capture One, resize by the long or short edge, and sort files into format folders. AVIF follows 8-bit sources automatically. For higher bit depths you can choose 8 or 10 bits. The redesigned interface includes zoom and hover help.

**Neu in der Beta** · Bearbeite die Exportvorgabe direkt aus Capture One, skaliere nach der längsten oder kürzesten Kante und sortiere die Ergebnisse nach Format. Aus 8-Bit-Quellen entstehen automatisch 8-Bit-AVIFs. Bei höherer Bittiefe wählst du 8 oder 10 Bit. Die neue Oberfläche bietet Zoom und Hilfetexte beim Zeigen mit der Maus.

</details>

<details>
<summary>1.3.0 Beta 1 · Previous release notes / Frühere Versionshinweise</summary>

| System | Download | Release notes · Versionshinweise |
| --- | --- | --- |
| Windows x64 | [Windows · EXE · 24.5 MiB](https://github.com/herrMartin/capture-one-jpegli/releases/download/windows-v1.3.0-beta.1/JPEGli-Setup-Windows-1.3.0.exe) | [English · Deutsch](https://github.com/herrMartin/capture-one-jpegli/releases/tag/windows-v1.3.0-beta.1) |
| macOS 13+ · Apple Silicon | [Mac · ZIP · 31.0 MiB](https://github.com/herrMartin/capture-one-jpegli/releases/download/macos-v1.3.0-beta.1/JPEGli-Apple-Silicon-1.3.0.zip) | [English · Deutsch](https://github.com/herrMartin/capture-one-jpegli/releases/tag/macos-v1.3.0-beta.1) |

This release introduced processing depth selection and 10-bit AVIF. Capture One uses the TIFF recipe depth. The standalone app offers 8- or 16-bit processing.

Diese Version führte die Wahl der Verarbeitungsbittiefe und 10-Bit-AVIF ein. In Capture One gilt die Bittiefe des TIFF-Rezepts. Die App bietet 8- oder 16-Bit-Verarbeitung.

</details>

## Screenshots

### Windows · 1.5.0 Beta 1

<img src="Windows.png" alt="JPEGli for Windows with JPG, WebP and AVIF selected, a 2880 px long edge, gamma correction and Prefer GPU" width="820">

### macOS · Apple Silicon · 1.5.0 Beta 1

<img src="Mac.png" alt="JPEGli for macOS with 24 photos queued, a target height of 2880 px and automatic CPU fallback on a test host without Metal" width="820">

## English

### Install

Close JPEGli and Capture One before updating. Run the Windows EXE or extract the Mac ZIP and open **JPEGli Setup**. Choose **App only** or **App + Capture One**. The Windows beta is unsigned and the Mac apps are ad hoc signed without Apple notarization. Your system may block launch.

### Export a batch

1. Select JPG, WebP and AVIF as needed. Adjust each quality setting. For lossless WebP, select **Lossless WebP**. AVIF always uses 8 bits for 8-bit sources. For higher-bit-depth sources, choose 8 or 10 bits independently of standalone processing precision.
2. Enable resizing and select width, height, longest or shortest edge. The other dimension follows proportionally. Enter a value or choose 1080, 1440, 1920, 2048, 2560, 2880, 3840, 5120, 6144, 7680 or 8192 px. The adjustable slider maximum grows when needed. With resizing off, dimensions stay unchanged.
3. Choose a destination and optionally group outputs into JPG, WebP and AVIF subfolders. Grouping is unavailable when replacing originals.
4. Add images with the button or drag files into the window. You can add more before starting export. Select **Save preset** to reuse formats, quality, size and folder grouping. Exporting alone leaves the saved preset unchanged.

In Windows Explorer, use **Show more options → Export with JPEGli**. On Mac, use **Services → Export with JPEGli** or **Open With → JPEGli**. The interface offers scalable text, hover help and English or German. The gear menu contains processing depth and more options.

**Slider range.** Set **Slider max** next to the slider on Windows, or **Settings → Slider upper limit** on Mac. With a preferred maximum of 3840 px, entering 12017 px extends the available range. The original maximum returns when you select a smaller value. The export still respects the limits of each format.

[JPEGli’s “10+ bits”](https://opensource.googleblog.com/2024/04/introducing-jpegli-new-jpeg-coding-library.html) refer to precision in a compatible JPEG. AVIF uses a separate encoder. WebP uses 8-bit channels.

**Protect your originals.** Start with copies. Replacing originals requires confirmation and verification of outputs. Recovery from the Recycle Bin or Trash depends on system settings. Conversion and resizing can discard layers, detail and bit depth. JPG uses a white background for transparency. Lossless WebP applies to converted 8-bit pixels.

Use individual RGB images. Multi-page TIFFs and animations are unsupported. The limit is 160 MP per image and 16,383 pixels per side for WebP and AVIF. Supported metadata may include GPS coordinates and ICC profiles. Check metadata before sharing. Local logs may contain filenames or paths.

### Capture One

On Windows, open **Edit → Preferences → Plugins → JPEGli Export**. Set output formats, JPG quality (1–100), WebP and AVIF quality (0–100), lossless WebP, AVIF bit depth, resizing and format folders here. Presets are shared across recipes. On macOS, Setup can install an optional AppleScript. In Capture One choose **Scripts → Update Scripts** or restart Capture One, then open **Scripts → JPEGli Export Settings**. This optional menu edits the shared preset directly, including formats, quality, AVIF depth, output folders and resizing. Choose **Open JPEGli** for the full app.

Capture One first creates a temporary lossless TIFF. Set the TIFF recipe to 8 or 16 bits per channel for the desired input precision. Reserve `_C1-JPEGli-TIFF` for these files. After verification, outputs are placed one level above it and the temporary TIFF is removed. Check the folder if an export fails. Manual destination and suffix settings do not apply.

On Windows, launch Capture One once before installation. The plug-in expects Capture One 16.9 in its default location and the Recipes165 directory. Choose **JPEGli – sRGB** or **JPEGli – sRGB 16 Bit** and leave format, subfolder and Open With unchanged. On Mac, create a flattened sRGB TIFF recipe with the same subfolder and **Open With → JPEGli Export**.

### Remove

On Windows, run Setup and choose **Uninstall**. Back up recipe changes first. Explorer may retain a loaded extension file. On Mac, move both installed apps to the Trash and remove your custom recipe and optional Capture One script.

## Deutsch

### Installieren

Schließe JPEGli und Capture One vor dem Update. Öffne unter Windows die EXE. Entpacke auf dem Mac das ZIP und öffne **JPEGli Setup**. Wähle **Nur App** oder **App + Capture One**. Die Windows-Beta ist unsigniert. Die Mac-Apps sind ad hoc signiert und nicht von Apple notarisiert. Dein System kann den Start blockieren.

### Bilder im Stapel exportieren

Im Windows-Explorer findest du den Einstieg unter **Weitere Optionen anzeigen → Mit JPEGli exportieren**. Im Finder kannst du **Dienste → Mit JPEGli exportieren** oder **Öffnen mit → JPEGli** verwenden.

1. Wähle JPG, WebP und AVIF und stelle die Qualität ein. Für verlustfreies WebP aktiviere **WebP verlustfrei**. 8-Bit-Quellen ergeben immer 8-Bit-AVIF. Für Quellen mit höherer Bittiefe wählst du 8 oder 10 Bit unabhängig von der Verarbeitungspräzision der App.
2. Aktiviere die Skalierung und wähle Breite, Höhe, längste oder kürzeste Kante. Die andere Dimension passt sich proportional an. Gib einen Wert ein oder nutze 1080, 1440, 1920, 2048, 2560, 2880, 3840, 5120, 6144, 7680 oder 8192 px. Das einstellbare Reglermaximum wächst bei Bedarf mit. Ohne Skalierung bleibt die Originalgröße erhalten.
3. Wähle den Speicherort und bei Bedarf getrennte Unterordner für JPG, WebP und AVIF. Beim Ersetzen von Originalen ist die Sortierung deaktiviert.
4. Füge Bilder per Schaltfläche oder Drag-and-drop hinzu. Vor dem Export kannst du weitere Bilder hinzufügen. **Vorgabe speichern** merkt sich Formate, Qualität, Größe und Ordnersortierung. Der Export allein ändert die gespeicherte Vorgabe nicht.

Schrift und Bedienelemente lassen sich gemeinsam vergrößern. Halte den Mauszeiger über eine Option, um ihre Erklärung auf Deutsch oder Englisch zu lesen. Das Zahnrad öffnet die Einstellungen für die Verarbeitung.

**Reglerbereich.** Unter Windows findest du **Regler-Max.** direkt am Regler, auf dem Mac **Schieber-Obergrenze** unter dem Zahnrad. Bei einem bevorzugten Maximum von 3840 px kannst du beispielsweise 12017 px direkt eingeben. Der Regler wächst mit und kehrt bei einem kleineren Zielmaß zum bevorzugten Bereich zurück. Die technischen Formatgrenzen gelten weiterhin.

[Googles Angabe „10+ Bit“ zu JPEGli](https://opensource.googleblog.com/2024/04/introducing-jpegli-new-jpeg-coding-library.html) bezieht sich auf die Präzision im kompatiblen JPG. AVIF wird mit einem eigenen Encoder erzeugt. WebP nutzt 8 Bit pro Kanal.

**Schütze deine Originale.** Teste zuerst mit Kopien. Das Ersetzen erfordert eine Bestätigung und die Prüfung der Ausgaben. Die Wiederherstellung aus dem Papierkorb hängt vom System ab. Konvertierung und Skalierung können Ebenen, Details und Bittiefe kosten. JPG hinterlegt Transparenz weiß. Verlustfreies WebP bezieht sich auf die umgewandelten 8-Bit-Pixel.

Verwende einzelne RGB-Bilder. Mehrseitige TIFFs und Animationen werden nicht unterstützt. Die Grenze liegt bei 160 MP pro Bild und für WebP und AVIF bei 16.383 Pixeln je Seite. Metadaten können GPS-Koordinaten und ICC-Profile enthalten. Prüfe sie vor dem Teilen. Lokale Protokolle können Dateinamen oder Pfade enthalten.

### Capture One

Öffne unter Windows **Bearbeiten → Voreinstellungen → Plug-ins → JPEGli Export**. Dort wählst du die Formate, JPG-Qualität (1–100), WebP- und AVIF-Qualität (0–100), verlustfreies WebP, AVIF-Bittiefe, Bildgröße und Formatordner. Die Vorgabe gilt für alle JPEGli-Rezepte. Auf dem Mac kann Setup ein optionales AppleScript installieren. Wähle in Capture One **Skripte → Skripte aktualisieren** oder starte Capture One neu. Unter **Skripte → JPEGli Export Settings** bearbeitest du die gemeinsame Vorgabe direkt über Dialoge. Dort stellst du unter anderem Formate, Qualität, AVIF-Bittiefe, Formatordner und Bildgröße ein. **JPEGli öffnen** führt zur vollständigen App.

Capture One schreibt zuerst ein temporäres, verlustfreies TIFF. Die Bittiefe des TIFF-Rezepts bestimmt mit 8 oder 16 Bit pro Kanal die Eingabepräzision. Reserviere `_C1-JPEGli-TIFF` für diese Dateien. Nach der Prüfung liegen die Ausgaben eine Ebene darüber und das temporäre TIFF wird entfernt. Prüfe bei Fehlern den Unterordner. Manuelle Ordner- und Namensoptionen gelten hier nicht.

Starte Capture One unter Windows vor der Installation einmal. Das Plug-in erwartet Capture One 16.9 im Standardpfad und den Rezeptordner Recipes165. Wähle **JPEGli – sRGB** oder **JPEGli – sRGB 16 Bit**. Lass Format, Unterordner und „Öffnen mit“ unverändert. Erstelle auf dem Mac ein TIFF-Rezept mit sRGB und ohne Ebenen, demselben Unterordner und **Öffnen mit → JPEGli Export**.

### Deinstallieren

Öffne unter Windows Setup und wähle **Deinstallieren**. Sichere eigene Rezeptänderungen vorher. Eine geladene Explorer-Erweiterungsdatei kann zurückbleiben. Verschiebe auf dem Mac beide Apps in den Papierkorb und entferne dein Rezept sowie das optionale Capture-One-Skript.

## Build · Kompilieren

| System | English | Deutsch |
| --- | --- | --- |
| [Windows](windows/) | Run `windows/build.ps1` with .NET Framework 4.8, 7-Zip with Zstandard, Zig 0.14.1 and the local Capture One plug-in SDK. The SDK is never distributed. | Starte `windows/build.ps1` mit .NET Framework 4.8, 7-Zip mit Zstandard, Zig 0.14.1 und dem lokalen Capture-One-Plug-in-SDK. Das SDK wird nicht mitgeliefert. |
| [Mac](mac/) | Run `RUN_TESTS=1 bash mac/build.sh` on Apple Silicon with Xcode tools, CMake, Git and system Perl. The build checks the pinned 1.1.0 package for cjpegli and ExifTool and builds libwebp from source. | Starte `RUN_TESTS=1 bash mac/build.sh` auf Apple Silicon mit Xcode-Werkzeugen, CMake, Git und System-Perl. Der Build prüft das festgelegte 1.1.0-Paket für cjpegli und ExifTool und kompiliert libwebp aus dem Quellcode. |

**Windows · Capture One 16.9.3.4018** · In a live session on an Intel Arc B580 system, two images × two TIFF recipes × three modes × three output formats produced 36 files. All decoded successfully. For each photo, recipe and format, the three files were byte-identical. Auto used the GPU on both recipes. [Test details](https://github.com/herrMartin/capture-one-jpegli/releases/tag/windows-v1.5.0-beta.1)

**Windows · Capture One 16.9.3.4018** · In einer geöffneten Sitzung auf einem Rechner mit Intel Arc B580 entstanden aus zwei Bildern, zwei TIFF-Rezepten, drei Betriebsarten und drei Ausgabeformaten 36 Dateien. Alle ließen sich fehlerfrei dekodieren. Pro Foto, Rezept und Format waren die drei Dateien bytegleich. Auto nutzte die GPU bei beiden Rezepten. [Testdetails](https://github.com/herrMartin/capture-one-jpegli/releases/tag/windows-v1.5.0-beta.1)

[Apple Silicon · macOS 15](https://github.com/herrMartin/capture-one-jpegli/actions/runs/51654240496) · The native arm64 build passed the export tests, including 8/10-bit AVIF, 16-bit TIFF and a simulated Capture One handoff. The runner had no Metal device. This verifies CPU fallback. Metal performance remains untested.

[Apple Silicon · macOS 15](https://github.com/herrMartin/capture-one-jpegli/actions/runs/51654240496) · Der native arm64-Build bestand die Exporttests mit 8- und 10-Bit-AVIF, 16-Bit-TIFF und simulierter Capture-One-Übergabe. Der Testrechner stellte kein Metal bereit. Der Rückfall auf die CPU ist geprüft. Die Leistung mit Metal bleibt offen.

Windows QA · Run `windows/test.ps1 -WithUI` after the build to check 16-bit precision, 8/10-bit AVIF, the app and the Capture One plug-in. / Nach dem Build prüft `windows/test.ps1 -WithUI` die 16-Bit-Verarbeitung, 8- und 10-Bit-AVIF, die App und das Plug-in mit Testbildern.

GPU QA · Set `$env:JPEGLI_TEST_GPU='1'` in PowerShell before running the Windows tests to require actual GPU execution and check CPU recovery with an intentionally faulty test shader. On Mac, check the `QA Metal` lines for the device name. A run reporting `unavailable` tests the CPU fallback only.

GPU-Tests · Setze in PowerShell vor dem Windows-Test `$env:JPEGLI_TEST_GPU='1'`, um die Ausführung auf der GPU zu verlangen und den Wechsel zur CPU mit einem absichtlich fehlerhaften Testshader zu prüfen. Auf dem Mac nennen die Zeilen mit `QA Metal` das Gerät. Bei `unavailable` wurde nur der Rückfall auf die CPU geprüft.

## License · Lizenz

**English** · The project's own code, including 1.5.0 Beta 1, is licensed under the [GNU General Public License, version 3 only](LICENSE) (`GPL-3.0-only`). You may use, modify and share it under these terms. The license does not apply to your photographs. See [NOTICE.txt](NOTICE.txt) for the scope of the license and the source code links.

**Deutsch** · Für den eigenen Code dieses Projekts einschließlich Version 1.5.0 Beta 1 gilt die [GNU General Public License, ausschließlich Version 3](LICENSE) (`GPL-3.0-only`). Du darfst ihn unter diesen Bedingungen nutzen, ändern und weitergeben. Die Lizenz gilt nicht für deine Fotos. [NOTICE.txt](NOTICE.txt) enthält den Geltungsbereich und die Links zum Quellcode.

## Credits · Komponenten

Independent community project. Third-party components retain their own licenses. Capture One is sold separately.  
Unabhängiges Community-Projekt. Für die verwendeten Komponenten gelten die jeweiligen Lizenzen. Capture One ist separat erhältlich.

[libavif 1.4.2](https://github.com/AOMediaCodec/libavif/releases/tag/v1.4.2) · [AVIF licenses / Lizenzen](AVIF-NOTICES.txt) · [JPEGli · libjxl 0.11.2](https://github.com/libjxl/libjxl/tree/v0.11.2) · [ExifTool 13.69](https://github.com/exiftool/exiftool/tree/13.69) · [libwebp 1.6.0](https://github.com/webmproject/libwebp/tree/v1.6.0) · [WebP license / Lizenz](windows/WebP-COPYING.txt) · [WebP patents / Patente](windows/WebP-PATENTS.txt) · [libjpeg-turbo 3.2.2](https://github.com/libjpeg-turbo/libjpeg-turbo/releases/tag/3.2.2) · [Capture One](https://www.captureone.com/)

This software is based in part on the work of the Independent JPEG Group.  
Diese Software basiert teilweise auf der Arbeit der Independent JPEG Group.
