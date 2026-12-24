// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.IO;
using System.Globalization;
using System.Collections.Generic;

internal static class Lang {
    static readonly string PathName=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"C1JPEGli","Language.txt");
    public static bool English=Read();
    public static bool Read(){
        try{
            if(File.Exists(PathName)){
                string id=File.ReadAllText(PathName).Trim();
                if(id=="de"||id=="en")return id=="en";
            }
        }catch(IOException){}catch(UnauthorizedAccessException){}
        return CultureInfo.CurrentUICulture.TwoLetterISOLanguageName!="de";
    }
    public static void Save(){
        Directory.CreateDirectory(Path.GetDirectoryName(PathName));
        File.WriteAllText(PathName,English?"en":"de");
    }
    static readonly Dictionary<string,string> translations=new Dictionary<string,string>{
        {"Verarbeitung","Processing"},
        {"Bittiefe pro Kanal","Bit depth per channel"},
        {"8 Bit/Kanal","8 bits/channel"},
        {"16 Bit/Kanal","16 bits/channel"},
        {"AVIF  ·  10 Bit","AVIF  ·  10-bit"},
        {"AVIF-Qualität","AVIF quality"},
        {"Ungültige PNG-Bittiefe.","Invalid PNG bit depth."},
        {"AVIF-Prüfung fehlgeschlagen.","AVIF verification failed."},
        {"Qualität","Quality"},
        {"TIFF, JPG, PNG und WebP","TIFF, JPG, PNG and WebP"},
        {"Protokoll","Log"},
        {"Noch keine Exporte.","No exports yet."},
        {"Standard 90","Default 90"},
        {"JPG-Qualität","JPG quality"},
        {"Kleinere Datei","Smaller file"},
        {"Mehr Details","More detail"},
        {"Verlustfrei","Lossless"},
        {"WebP-Qualität","WebP quality"},
        {"Größe ändern","Resize"},
        {"Lanczos-3  ·  Proportionen beibehalten","Lanczos-3  ·  Keep aspect ratio"},
        {"Gammakorrektur","Gamma correction"},
        {"Hardwarebeschleunigung","Hardware acceleration"},
        {"GPU bevorzugen","Prefer GPU"},
        {"Nur CPU","CPU only"},
        {"Keine passende GPU · Nur CPU","No compatible GPU · CPU only"},
        {"Vorgabe","Dimension"},
        {"Breite","Width"},
        {"Höhe","Height"},
        {"Pixel","Pixels"},
        {"Skalierung","Scaling"},
        {"Nur verkleinern","Reduce only"},
        {"Nur vergrößern","Enlarge only"},
        {"Vergrößern und verkleinern","Enlarge and reduce"},
        {"Speicherort","Destination"},
        {"Neben Original","Next to original"},
        {"Eigener Ordner","Custom folder"},
        {"Original ersetzen","Replace original"},
        {"Ändern","Change"},
        {"Namenszusatz","Filename suffix"},
        {"↓   Bilder hier ablegen oder auswählen","↓   Drop images here or choose files"},
        {"Einstellungen nicht lesbar. Bitte neu speichern.","Unable to read settings. Please save them again."},
        {"Bereit für einzelne Bilder oder ganze Stapel.","Ready for single images or batches."},
        {"Zielordner öffnen","Open output folder"},
        {"Anhalten","Stop"},
        {"Laufende Bilder werden noch abgeschlossen.","Finishing images already in progress."},
        {"Auswahl leeren","Clear selection"},
        {"Einstellungen speichern","Save settings"},
        {"Gespeichert. In Capture One gilt die Bittiefe des TIFF-Rezepts.","Settings saved. Capture One uses the TIFF recipe depth."},
        {"Bitte kurz warten, bis die laufenden Bilder fertig sind.","Please wait for the current images to finish."},
        {"Originale werden erst nach Rückfrage und Prüfung aller Ausgaben ersetzt.","Originals are replaced only after confirmation and verification of all outputs."},
        {"Kopien im Quellordner. Bei gleichen Namen wird nummeriert.","Copies in the source folder. Duplicate names are numbered."},
        {"Originalgröße beibehalten","Keep original size"},
        {"Höhe wird proportional berechnet","Height adjusts proportionally"},
        {"Breite wird proportional berechnet","Width adjusts proportionally"},
        {"Foto","Photo"},
        {"Mindestens ein Format auswählen","Select at least one format"},
        {" ausgewählt"," selected"},
        {"Bereit für TIFF, JPG, PNG und WebP.","Ready for TIFF, JPG, PNG and WebP."},
        {"Auswahl   ·   ","Selection   ·   "},
        {" und "," and "},
        {" weitere"," more"},
        {"Zielordner für die komprimierten Bilder","Output folder for compressed images"},
        {"Bilder|*.tif;*.tiff;*.jpg;*.jpeg;*.png;*.webp","Images|*.tif;*.tiff;*.jpg;*.jpeg;*.png;*.webp"},
        {"Bilder zur Kompression auswählen","Select images to compress"},
        {"Bitte TIFF, PNG, WebP oder JPG auswählen.","Select TIFF, PNG, WebP or JPG files."},
        {"Der Zusatz enthält ein ungültiges Zeichen.","The filename suffix contains an invalid character."},
        {"Bitte einen erreichbaren Ordner auswählen.","Select an accessible folder."},
        {"Zielname bereits belegt. Bitte den Zusatz ändern oder Kopien erstellen.\n","Output name taken. Change the suffix or create copies.\n"},
        {"Kein Bild verändert","No images changed"},
        {"\n\nDie Originale werden nach Prüfung der Ergebnisse in den Papierkorb verschoben. Je nach Windows-Einstellungen kann dies endgültig sein. Bildgröße, Details, Ebenen und Bittiefe können verloren gehen. JPG ersetzt Transparenz durch Weiß. Nur mit Sicherung fortfahren.","\n\nOriginals will be moved to the Recycle Bin after all outputs are verified. Depending on your Windows settings, deletion can be permanent. Size, detail, layers and bit depth may be lost. JPEG flattens transparency onto white. Continue only if you have a backup."},
        {"Originale ersetzen","Replace originals"},
        {"JPEGli startet …","Starting JPEGli …"},
        {"FEHLER ","ERROR "},
        {" Bilder/s   ·   "," images/s   ·   "},
        {"Gestoppt   ·   ","Stopped   ·   "},
        {" fertig   ·   "," complete   ·   "},
        {" Fehler, siehe Protokoll"," errors, see log"},
        {" ignoriert"," skipped"},
        {"Bitte die JPEGli-Qualität neu einstellen (1 bis 100).","Please reset JPEGli quality (1–100)."},
        {"Bitte ein RGB-Bild ohne Transparenz wählen. Format war ","Choose an RGB image without transparency. Input format was "},
        {"ExifTool wurde vorzeitig beendet.","ExifTool stopped unexpectedly."},
        {"ExifTool konnte die Metadaten nicht übernehmen.","ExifTool could not transfer metadata."},
        {"ExifTool fehlt.","ExifTool is missing."},
        {"Unvollständiges JPEG.","Incomplete JPEG."},
        {"Bildmaße stimmen nicht überein.","Image dimensions do not match."},
        {"ICC-Profil konnte nicht bestätigt werden.","Unable to verify the ICC profile."},
        {"Ungültiges Zeichen im Namenszusatz.","Invalid character in filename suffix."},
        {"Ersetzen ist nur im Originalordner möglich.","Replacement requires the original folder."},
        {"Animiertes PNG übersprungen.","Animated PNG skipped."},
        {"Kein freier Name im Zielordner.","No available name in the destination folder."},
        {"Keine lesbare TIFF-, PNG-, WebP- oder JPEG-Datei.","Cannot read the TIFF, PNG, WebP or JPEG file."},
        {"Nur TIFFs aus dem Rezeptordner ","Only TIFF files from the recipe folder "},
        {" werden verarbeitet."," can be processed."},
        {"Ersetzen ist nur für beschreibbare Dateien auf lokalen Festplatten verfügbar.","Only writable files on local fixed drives can be replaced."},
        {"Ziel existiert bereits. Original bleibt erhalten.","Output already exists. Original preserved."},
        {"Mehrseitiges Bild übersprungen.","Multi-page image skipped."},
        {"Bitte zuerst in sRGB umwandeln.","Please convert the image to sRGB first."},
        {"Quelldatei geändert. Ersetzen abgebrochen.","Source changed. Replacement cancelled."},
        {"Ausgabe fehlt. Original bleibt erhalten.","Output missing. Original preserved."},
        {"Sicherung prüfen: ","Check backup: "},
        {"TIFF bleibt erhalten: ","TIFF retained: "},
        {"Bitte JPG, WebP oder AVIF wählen.","Select JPG, WebP or AVIF."},
        {"Ungültige Einstellungen. Bitte die Werte in der App neu speichern.","Invalid settings. Save the settings again in the app."},
        {"Bild zu groß. Maximal ","Image too large. Maximum "},
        {" px pro Ausgabeseite und 160 MP pro Bild."," px per side and 160 MP per image."},
        {"WebP benötigt einen 64-Bit-Prozess.","WebP requires a 64-bit process."},
        {"WebP konnte nicht erstellt werden.","Could not create WebP."},
        {"Unvollständige WebP-Datei.","Incomplete WebP file."},
        {"Ungültiger WebP-Block.","Invalid WebP chunk."},
        {"Animiertes WebP übersprungen.","Animated WebP skipped."},
        {"ICC-Profil zu groß.","ICC profile too large."},
        {"Ungültige WebP-Datei.","Invalid WebP file."},
        {"WebP-Datei zu groß.","WebP file too large."},
        {"Fehler beim Dekodieren der WebP-Datei.","Could not decode WebP."},
        {"Unerwartete WebP-Bildmaße.","Unexpected WebP dimensions."},
        {"WebP-ICC-Profil fehlt oder ist verändert.","Missing or modified WebP ICC profile."},
        {"JPEGli installieren","Install JPEGli"},
        {"Nur App","App only"},
        {"JPG, WebP und AVIF per Drag-and-drop oder Rechtsklick.","Export JPG, WebP and AVIF via drag and drop or right-click."},
        {"Zusätzlich das Plug-in und die TIFF-Rezepte für 8 und 16 Bit einrichten. Capture One vorher schließen.","Also install the plug-in and the 8-bit and 16-bit TIFF recipes. Close Capture One first."},
        {"Installieren","Install"},
        {"Deinstallieren","Uninstall"},
        {"Windows x64 erforderlich.","Windows x64 is required."},
        {"Bitte JPEGli und Capture One schließen.","Close JPEGli and Capture One first."},
        {"Bitte JPEGli schließen.","Close JPEGli first."},
        {"JPEGli mit zugehöriger Integration und beiden JPEGli-Rezepten entfernen? Bilder, Einstellungen und Protokolle bleiben erhalten.","Remove JPEGli, its integration and both JPEGli recipes? Images, settings and logs will be kept."},
        {"JPEGli wurde entfernt.","JPEGli has been removed."},
        {"JPEGli ist im Startmenü. In Capture One „JPEGli – sRGB“ oder „JPEGli – sRGB 16 Bit“ auswählen. Den Unterordner _C1-JPEGli-TIFF unverändert lassen.","JPEGli is in the Start menu. Select “JPEGli – sRGB” or “JPEGli – sRGB 16 Bit” in Capture One. Keep the _C1-JPEGli-TIFF subfolder unchanged."},
        {"JPEGli ist im Startmenü. Bilder auf die App ziehen oder dort auswählen.","JPEGli is in the Start menu. Drop images onto the app or select them there."},
        {"Ungültiges Ziel","Invalid destination"},
        {"Verknüpftes Installationsziel.","Linked installation destination."},
        {"Verknüpfte Datei.","Linked file."},
        {"Capture One 16.9 mit Standardpfad erforderlich. Bitte einmal starten und schließen oder „Nur App“ wählen.","Capture One 16.9 in the default folder is required. Launch and close it once, or select “App only”."},
        {"Gleichnamiges fremdes Rezept vorhanden.","A different recipe with the same name already exists."},
        {"Keine verwaltete Installation gefunden.","No managed installation found."},
        {"Mit JPEGli exportieren","Export with JPEGli"},
        {"Die Dateiauswahl ist ungültig.","Invalid file selection."},
        {"Die Dateiauswahl konnte nicht geladen werden.","Unable to load selection."},
        {"Unvollständige Auswahl.","Incomplete selection."},
        {"Bitte einen echten Formatordner ohne Verknüpfung verwenden.","Use a real folder for each format, not a symbolic link."},
        {"Ersetzen ist mit Formatordnern nicht möglich.","Replacement is unavailable with format folders."},
        {"JPEGli: unbekannte Aktion.","JPEGli: unknown action."},
        {" Fehler. "," errors. "},
        {"  Details im JPEGli-Exportprotokoll.","  See the JPEGli export log for details."},
        {"JPG-Qualität (1 bis 100)","JPG quality (1 to 100)"},
        {"8 oder 16 Bit pro Kanal im TIFF-Rezept wählen. JPEGli übernimmt die Bittiefe automatisch.","Choose 8 or 16 bits per channel in the TIFF recipe. JPEGli follows the TIFF depth automatically."},
        {"JPG, WebP, AVIF und Größe einstellen","Set JPG, WebP, AVIF and size"},
    };
    public static string T(string de){
        string en;
        return English && de!=null && translations.TryGetValue(de,out en)?en:de;
    }
    public const string GpuAuto="Auto (GPU/CPU)";
    public static string GpuHelp {
        get{return English
            ?"Auto uses the GPU for resizing when it’s faster. Even with “Prefer GPU”, the CPU takes over if the GPU can’t produce identical results. The CPU always encodes AVIF in 4:4:4."
            :"Auto nutzt die GPU zum Skalieren, wenn sie schneller ist. Auch bei „GPU bevorzugen“ übernimmt die CPU, falls die GPU kein identisches Ergebnis liefern kann. Die CPU kodiert AVIF immer in 4:4:4.";}
    }
    public static string GpuDevice(int mode,string device){
        if(mode==2)return T("Nur CPU");
        return String.IsNullOrWhiteSpace(device)?T("Keine passende GPU · Nur CPU"):"GPU · "+device;
    }
    public static string Refresh(string label){
        if(String.IsNullOrEmpty(label))return label;
        if(English)return T(label);
        foreach(var pair in translations)if(pair.Value==label)return pair.Key;
        return label;
    }
}
