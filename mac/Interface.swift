// SPDX-License-Identifier: GPL-3.0-only
import SwiftUI
import AppKit

private let panelColor=Color(red:0.065,green:0.061,blue:0.074)
private let edgeColor=Color.white.opacity(0.52)
private let secondaryText=Color.white.opacity(0.76)

private struct StarField:View {
    var body:some View {
        Canvas {context,size in
            var seed:UInt64=81
            func random()->CGFloat {
                seed=2862933555777941757 &* seed &+ 3037000493
                return CGFloat((seed >> 40) & 0xFFFFFF)/CGFloat(0xFFFFFF)
            }
            for i in 0..<620 {
                let x=random()*size.width,y=random()*size.height
                let bright=i.isMultiple(of:37), point=bright ? 1.8:0.45+random()*0.8
                let dot=CGRect(x:x,y:y,width:point,height:point)
                context.fill(Path(ellipseIn:dot),with:.color((i.isMultiple(of:5) ? Color.white:accent).opacity(bright ? 0.9:0.16+random()*0.47)))
                if bright && i.isMultiple(of:3) {
                    context.fill(Path(CGRect(x:x-2.6,y:y+0.6,width:7,height:0.45)),with:.color(accent.opacity(0.5)))
                    context.fill(Path(CGRect(x:x+0.6,y:y-2.6,width:0.45,height:7)),with:.color(accent.opacity(0.5)))
                }
            }
        }
        .background {
            ZStack {
                Color(red:0.027,green:0.015,blue:0.032)
                RadialGradient(colors:[accent.opacity(0.22),.clear],center:UnitPoint(x:0.68,y:0.02),startRadius:0,endRadius:220)
                RadialGradient(colors:[accent.opacity(0.13),.clear],center:UnitPoint(x:0.15,y:0.86),startRadius:0,endRadius:240)
            }
        }
        .ignoresSafeArea()
        .accessibilityHidden(true)
        .allowsHitTesting(false)
    }
}

private struct ControlStyle:ButtonStyle {
    enum Kind:Equatable {case outline,primary,drop}
    var kind:Kind = .outline
    @Environment(\.isEnabled) private var enabled
    func makeBody(configuration:Configuration)->some View {
        let shape=RoundedRectangle(cornerRadius:kind == .outline ? 8:12)
        configuration.label
            .padding(.horizontal,12)
            .foregroundStyle(kind == .primary ? Color.black:Color.white)
            .background(kind == .primary ? accent:panelColor,in:shape)
            .overlay {
                if kind != .primary {
                    shape.strokeBorder(kind == .drop ? Color.white:edgeColor,
                                       style:StrokeStyle(lineWidth:1,dash:kind == .drop ? [5,4]:[]))
                }
            }
            .contentShape(shape)
            .opacity(enabled ? (configuration.isPressed ? 0.75:1):0.48)
    }
}

private struct PinkToggle:ToggleStyle {
    let scale:CGFloat
    var useSwitch=false
    @Environment(\.isEnabled) private var enabled
    func makeBody(configuration:Configuration)->some View {
        Button {
            configuration.isOn.toggle()
        } label: {
            HStack(spacing:10*scale) {
                if useSwitch {
                    Capsule().fill(configuration.isOn ? accent:Color(white:0.30))
                        .overlay(alignment:configuration.isOn ? .trailing:.leading) {
                            Circle().fill(.white).padding(3*scale)
                        }
                        .frame(width:47*scale,height:25*scale)
                } else {
                    RoundedRectangle(cornerRadius:6*scale)
                        .fill(configuration.isOn ? accent:Color.black.opacity(0.3))
                        .overlay {
                            if configuration.isOn {
                                Image(systemName:"checkmark").font(.system(size:12*scale,weight:.heavy)).foregroundStyle(.white)
                            } else {
                                RoundedRectangle(cornerRadius:6*scale).strokeBorder(edgeColor,lineWidth:1)
                            }
                        }
                        .frame(width:22*scale,height:22*scale)
                }
                configuration.label
            }
            .contentShape(Rectangle())
            .opacity(enabled ? 1:0.5)
        }
        .buttonStyle(.plain)
        .accessibilityAddTraits(configuration.isOn ? [.isSelected]:[])
        .accessibilityValue(configuration.isOn ? tr("Ein","On"):tr("Aus","Off"))
    }
}

private struct NumberEntry:View {
    @Binding var value:Int
    let range:ClosedRange<Int>
    let name:String, hint:String
    let scale:CGFloat, width:CGFloat
    var unit=""
    var validity:Binding<Bool>?=nil
    @State private var draft=""
    @FocusState private var focused:Bool
    private var valid:Bool {Int(draft).map(range.contains) ?? false}
    var body:some View {
        HStack(spacing:4*scale) {
            TextField(name,text:$draft)
                .textFieldStyle(.plain).multilineTextAlignment(unit.isEmpty ? .center:.trailing)
                .monospacedDigit().focused($focused)
                .accessibilityLabel(name)
                .onAppear {draft=String(value)}
                .onChange(of:value) {next in if Int(draft) != next {draft=String(next)}}
                .onChange(of:draft) {next in
                    if let n=Int(next),range.contains(n),n != value {value=n}
                    validity?.wrappedValue=valid
                }
                .onChange(of:focused) {active in
                    if !active {draft=String(value);validity?.wrappedValue=true}
                }
                .onSubmit {focused=false}
            if !unit.isEmpty {Text(unit).accessibilityHidden(true)}
        }
        .font(.system(size:18*scale,weight:.bold))
        .padding(.horizontal,7*scale)
        .frame(width:width*scale,height:32*scale)
        .background(Color.black.opacity(0.2),in:RoundedRectangle(cornerRadius:7))
        .overlay(RoundedRectangle(cornerRadius:7).strokeBorder(!valid && focused ? .red:focused ? accent:edgeColor,lineWidth:1))
        .help(hint)
    }
}

private struct QualitySlider:View {
    @Binding var value:Int
    let minimum:Int, name:String, hint:String
    let scale:CGFloat
    var body:some View {
        GeometryReader {proxy in
            let radius=7.5*scale
            let available=max(1,proxy.size.width-2*radius)
            let fraction=max(0,min(1,Double(value-minimum)/Double(100-minimum)))
            let fill=available*fraction
            ZStack(alignment:.leading) {
                Capsule().fill(Color(white:0.44)).frame(width:available,height:5*scale)
                Capsule().fill(accent).frame(width:fill,height:5*scale)
                Circle().fill(.white).frame(width:2*radius,height:2*radius).offset(x:fill-radius)
            }
            .padding(.leading,radius)
            .frame(width:proxy.size.width,height:proxy.size.height,alignment:.leading)
            .contentShape(Rectangle())
            .gesture(DragGesture(minimumDistance:0).onChanged {
                let position=min(1,max(0,($0.location.x-radius)/available))
                value=minimum+Int((position*Double(100-minimum)).rounded())
            })
        }
        .frame(height:26*scale)
        .focusable()
        .onMoveCommand {direction in
            switch direction {
            case .left,.down: value=max(minimum,value-1)
            case .right,.up: value=min(100,value+1)
            @unknown default: break
            }
        }
        .accessibilityLabel(name)
        .accessibilityValue(String(value))
        .accessibilityAdjustableAction {direction in
            switch direction {
            case .increment:value=min(100,value+1)
            case .decrement:value=max(minimum,value-1)
            @unknown default: break
            }
        }
        .help(hint)
    }
}

private struct PresetSlider:View {
    @Binding var value:Int
    let limit:Int
    let scale:CGFloat
    private var stops:[Int] {ResizeScale.stops(limit)}
    private var position:CGFloat {
        guard let upper=stops.firstIndex(where:{$0>=value}) else {return CGFloat(stops.count-1)}
        guard upper>0 else {return 0}
        let lower=upper-1
        return CGFloat(lower)+CGFloat(value-stops[lower])/CGFloat(stops[upper]-stops[lower])
    }
    private func adjust(_ step:Int) {
        if limit<ResizeScale.presets[0] {
            value=max(1,min(limit,value+step))
            return
        }
        if step>0,let next=stops.first(where:{$0>value}) {value=next}
        if step<0,let previous=stops.last(where:{$0<value}) {value=previous}
    }
    var body:some View {
        GeometryReader {proxy in
            let margin=23*scale
            let width=max(1,proxy.size.width-2*margin)
            let top=12*scale
            let spacing=width/CGFloat(max(1,stops.count-1))
            let fill=position*spacing
            ZStack(alignment:.topLeading) {
                Capsule().fill(Color(white:0.44)).frame(width:width,height:5*scale).position(x:margin+width/2,y:top)
                Capsule().fill(accent).frame(width:fill,height:5*scale).position(x:margin+fill/2,y:top)
                ForEach(Array(stops.enumerated()),id:\.offset){entry in
                    let (i,pixels)=entry
                    Circle().fill(.white).frame(width:5.5*scale,height:5.5*scale)
                        .position(x:margin+CGFloat(i)*spacing,y:top)
                    if spacing>45*scale || i==0 || i==stops.count-1 || (i.isMultiple(of:2) && i<stops.count-2) {
                        Text(String(pixels)).foregroundStyle(pixels==value ? accent:Color.white)
                            .font(.system(size:15*scale,weight:.bold)).monospacedDigit()
                            .position(x:margin+CGFloat(i)*spacing,y:35*scale)
                    }
                }
                Circle().fill(.white).frame(width:16*scale,height:16*scale).position(x:margin+fill,y:top)
            }
            .frame(width:proxy.size.width,height:proxy.size.height)
            .contentShape(Rectangle())
            .gesture(DragGesture(minimumDistance:0).onChanged {
                let progress=max(0,min(1,($0.location.x-margin)/width))
                if limit<ResizeScale.presets[0] {
                    value=1+Int((progress*CGFloat(limit-1)).rounded())
                } else {
                    let index=Int((progress*CGFloat(stops.count-1)).rounded())
                    value=stops[index]
                }
            })
        }
        .frame(height:46*scale)
        .focusable()
        .onMoveCommand {direction in
            switch direction {
            case .left,.down:adjust(-1)
            case .right,.up:adjust(1)
            @unknown default: break
            }
        }
        .accessibilityElement(children:.ignore)
        .accessibilityLabel(tr("Größenvorgaben","Size presets"))
        .accessibilityValue(tr("\(value) Pixel","\(value) pixels"))
        .accessibilityAdjustableAction {direction in
            switch direction {
            case .increment:adjust(1)
            case .decrement:adjust(-1)
            @unknown default: break
            }
        }
        .help(limit<ResizeScale.presets[0]
              ? tr("Wählt einen Wert zwischen 1 und der Schieber-Obergrenze. Freie Werte im Pixelfeld eingeben.","Selects a value from 1 to the slider’s upper limit. Enter any custom value in the pixel field.")
              : tr("Rastet bei den markierten Pixelgrößen ein. Freie Werte im Pixelfeld eingeben.","Snaps to marked pixel sizes. Enter a custom value in the pixel field."))
    }
}

struct MainView:View {
    @ObservedObject var model:Model
    @State private var hovering=false
    @State private var showSettings=false
    @State private var sizeValid=true
    private var scale:CGFloat {bridge ? 1:CGFloat(model.zoom)/100}
    private var exportEnabled:Bool {model.enabled && !model.selection.isEmpty && (!model.options.resize || sizeValid) && (model.mode != 1 || model.folder != nil)}
    private var axes:[String] {[tr("Breite","Width"),tr("Höhe","Height"),tr("Längste Kante","Long edge"),tr("Kürzeste Kante","Short edge")]}
    private var directions:[String] {[tr("Nur verkleinern","Reduce only"),tr("Nur vergrößern","Enlarge only"),tr("In beide Richtungen","In both directions")]}

    private func heading(_ title:String,_ symbol:String)->some View {
        Label {
            Text(title).font(.system(size:25*scale,weight:.bold))
        } icon: {
            Image(systemName:symbol).font(.system(size:25*scale,weight:.medium)).foregroundStyle(accent)
        }
    }
    private func card<Content:View>(minHeight:CGFloat=0,@ViewBuilder content:()->Content)->some View {
        content()
            .padding(16*scale)
            .frame(maxWidth:.infinity,minHeight:minHeight,alignment:.topLeading)
            .background(panelColor,in:RoundedRectangle(cornerRadius:12))
            .overlay(RoundedRectangle(cornerRadius:12).strokeBorder(edgeColor,lineWidth:1))
    }
    private func menu(_ label:String,_ options:[(String,String)],_ selection:Binding<Int>,_ hint:String,symbol:String?=nil)->some View {
        Menu {
            ForEach(options.indices,id:\.self) {index in
                Button {
                    selection.wrappedValue=index
                } label: {
                    if selection.wrappedValue==index {Label(options[index].0,systemImage:"checkmark")}
                    else {Text(options[index].0)}
                }.help(options[index].1)
            }
        } label: {
            HStack(spacing:8*scale) {
                if let symbol {Image(systemName:symbol)}
                Text(label).lineLimit(1)
                Image(systemName:"chevron.down").font(.system(size:10*scale,weight:.semibold))
            }
            .font(.system(size:15*scale,weight:.semibold))
            .padding(.horizontal,9*scale).frame(height:33*scale)
            .background(panelColor,in:RoundedRectangle(cornerRadius:7))
            .overlay(RoundedRectangle(cornerRadius:7).strokeBorder(edgeColor,lineWidth:1))
        }
        .menuStyle(.borderlessButton).menuIndicator(.hidden).fixedSize()
        .help(hint)
    }

    private var selectionBadge:some View {
        let count=model.selection.count
        let label=count==0 ? tr("Keine Bilder ausgewählt","No images selected"):count==1
            ? tr("1 Bild ausgewählt","1 image selected"):tr("\(count) Bilder ausgewählt","\(count) images selected")
        return Label(label,systemImage:"photo.on.rectangle.angled")
            .font(.system(size:16*scale,weight:.semibold)).lineLimit(1)
            .help(count==0 ? tr("Bilder hinzufügen oder auf die Schaltfläche ziehen.","Add images or drop them onto the button."):
                    model.selection.prefix(8).map(\.lastPathComponent).joined(separator:"\n")+(count>8 ? "\n…":""))
    }
    private var header:some View {
        HStack(spacing:11*scale) {
            Image(nsImage:NSApp.applicationIconImage).resizable().interpolation(.high)
                .frame(width:39*scale,height:39*scale).accessibilityHidden(true)
            Text(bridge ? "JPEGli Export":"JPEGli").font(.system(size:29*scale,weight:.heavy)).fixedSize()
                .help("Version "+version)
            if !bridge {
                Rectangle().fill(edgeColor).frame(width:1,height:23*scale)
                selectionBadge
                Spacer(minLength:5)
                menu("Aa  \(model.zoom) %",Model.zoomLevels.map {("\($0) %",tr("Oberfläche auf \($0) Prozent anzeigen.","Display the interface at \($0) percent."))},
                     Binding(get:{Model.zoomLevels.firstIndex(of:model.zoom) ?? 1},set:{model.setZoom(Model.zoomLevels[$0])}),
                     tr("Vergrößert oder verkleinert die gesamte Oberfläche. Der Zoom wird gespeichert.","Enlarges or reduces the whole interface. Zoom is saved."))
                menu(model.english ? "English":"Deutsch",[("Deutsch","Oberfläche und Hilfetexte auf Deutsch"),("English","Interface and tooltips in English")],
                     Binding(get:{model.english ? 1:0},set:{model.setLanguage($0==1)}),
                     tr("Sprache für Oberfläche und Hilfetexte wählen.","Choose the language for the interface and tooltips."))
                    .disabled(model.busy)
                Button {
                    showSettings.toggle()
                } label: {
                    Image(systemName:"gearshape").font(.system(size:24*scale,weight:.medium)).frame(width:32*scale,height:33*scale)
                }
                .buttonStyle(.plain)
                .accessibilityLabel(tr("Einstellungen","Settings"))
                .help(tr("Weitere Exportoptionen, Schiebergrenze, Protokoll und Projektinformationen öffnen.","Open more export options, slider limit, log and project information."))
                .popover(isPresented:$showSettings,arrowEdge:.bottom) {settings}
            } else {
                Spacer()
                Text(version).foregroundStyle(secondaryText)
            }
        }
    }
    private func qualityRow(_ title:String,_ enabled:Binding<Bool>,_ quality:Binding<Int>,_ minimum:Int,_ detail:String,lossless:Bool=false)->some View {
        let name=title+tr("-Qualität"," quality")
        let hint=tr("Qualität von \(minimum) bis 100 einstellen. Höhere Werte erhalten mehr Details und erzeugen größere Dateien.","Set quality from \(minimum) to 100. Higher values retain more detail and create larger files.")
        return HStack(spacing:12*scale) {
            Toggle(title,isOn:enabled)
                .toggleStyle(PinkToggle(scale:scale)).font(.system(size:22*scale,weight:.bold))
                .frame(width:112*scale,alignment:.leading).help(detail)
            if lossless {
                Text(tr("Verlustfrei","Lossless")).fontWeight(.semibold).foregroundStyle(secondaryText).frame(maxWidth:.infinity)
                    .help(tr("WebP speichert ohne Qualitätsverlust. In den Einstellungen umschalten.","WebP saves without quality loss. Toggle it in Settings."))
            } else {
                HStack(spacing:14*scale) {
                    QualitySlider(value:quality,minimum:minimum,name:name,hint:hint,scale:scale)
                    NumberEntry(value:quality,range:minimum...100,name:name,hint:hint,scale:scale,width:59)
                }.disabled(!enabled.wrappedValue).opacity(enabled.wrappedValue ? 1:0.54)
            }
        }
    }
    private var formats:some View {
        card(minHeight:305*scale) {
            VStack(alignment:.leading,spacing:9*scale) {
                heading(tr("Ausgabeformate","Output formats"),"square.3.layers.3d")
                Text(tr("Qualität","Quality")).fontWeight(.semibold).padding(.leading,124*scale)
                qualityRow("JPG",$model.options.jpg,$model.options.jpegQuality,1,
                           tr("Erstellt mit JPEGli ein JPG. Transparenz wird weiß hinterlegt.","Create a JPG using JPEGli. Transparency is flattened onto white."))
                Divider()
                qualityRow("WebP",$model.options.web,$model.options.webQuality,0,
                           tr("Exportiert WebP mit Transparenz. Verlustfreier Export lässt sich in den Einstellungen aktivieren.","Export WebP with transparency. You can enable lossless export in Settings."),lossless:model.options.lossless)
                Divider()
                qualityRow("AVIF",$model.options.avif,$model.options.avifQuality,0,
                           tr("Die CPU kodiert AVIF immer in 4:4:4 mit Transparenz. Bei Quellen über 8 Bit ist die Bittiefe wählbar.","The CPU always encodes AVIF in 4:4:4 with transparency. Choose the output bit depth for sources above 8 bits."))
                Divider()
                HStack(spacing:10*scale) {
                    Text(tr("AVIF-Bittiefe","AVIF bit depth")).font(.system(size:18*scale,weight:.bold)).fixedSize()
                    ForEach([8,10],id:\.self){depth in
                        let description=depth==8
                        ? tr("Auch Quellen mit mehr als 8 Bit als 8-Bit-AVIF exportieren.","Export sources above 8 bits as 8-bit AVIF too.")
                        : tr("Quellen mit mehr als 8 Bit als 10-Bit-AVIF exportieren.","Export sources above 8 bits as 10-bit AVIF.")
                        Button {
                            model.options.avifDepth=depth
                        } label: {
                            Text(tr("\(depth) Bit","\(depth)-bit")).fontWeight(.bold).frame(minWidth:48*scale,minHeight:26*scale)
                        }
                        .buttonStyle(ControlStyle(kind:model.options.avifDepth==depth ? .primary:.outline))
                        .accessibilityAddTraits(model.options.avifDepth==depth ? [.isSelected]:[])
                        .help(description)
                    }
                }.disabled(!model.options.avif)
                Label(tr("8-Bit-Fotos bleiben automatisch bei 8 Bit.","8-bit photos automatically stay at 8 bits."),systemImage:"info.circle")
                    .font(.system(size:13*scale,weight:.medium)).foregroundStyle(secondaryText)
            }
        }
    }

    private var destination:some View {
        card(minHeight:305*scale) {
            VStack(alignment:.leading,spacing:10*scale) {
                heading(tr("Speicherort","Destination"),"folder")
                HStack(spacing:8*scale) {
                    Label(model.destinationTitle,systemImage:"folder")
                        .fontWeight(.semibold).lineLimit(1).truncationMode(.middle)
                        .padding(.horizontal,9*scale).frame(maxWidth:.infinity,minHeight:32*scale,alignment:.leading)
                        .overlay(RoundedRectangle(cornerRadius:7).strokeBorder(edgeColor,lineWidth:1))
                        .help(model.folder?.path ?? tr("Die Ausgaben landen standardmäßig im jeweiligen Quellordner.","By default, outputs go into each source image’s folder."))
                    Button(action:model.choose) {
                        Text(tr("Ändern","Change")).fontWeight(.semibold).frame(height:32*scale)
                    }
                    .buttonStyle(ControlStyle())
                    .help(tr("Ordner für den Export auswählen. Weitere Zielmodi findest du in den Einstellungen.","Choose an export folder. More destination modes are available in Settings."))
                }
                Toggle(tr("Für jedes Format einen Ordner anlegen","Create a folder for each format"),isOn:$model.options.formatFolders)
                    .toggleStyle(PinkToggle(scale:scale)).fontWeight(.semibold)
                    .disabled(model.mode==2)
                    .help(tr("Legt JPG, WebP oder AVIF im Zielordner an, je nachdem, welche Formate aktiv sind.","Creates JPG, WebP, or AVIF inside the destination, depending on which formats are enabled."))
                VStack(alignment:.leading,spacing:6*scale) {
                    ForEach(model.options.formats,id:\.self){ext in
                        HStack(spacing:9*scale) {
                            if model.options.formatFolders {
                                Image(systemName:"folder").foregroundStyle(accent)
                                Text(Settings.formatLabel(ext)).fontWeight(.bold)
                            } else {
                                Image(systemName:"doc").foregroundStyle(accent)
                                Text(Settings.formatLabel(ext)).fontWeight(.bold)
                            }
                            Spacer(minLength:8)
                            Text(model.preview(ext)).lineLimit(1).truncationMode(.middle).foregroundStyle(secondaryText)
                        }.frame(minHeight:22*scale)
                    }
                }
                .padding(.leading,model.options.formatFolders ? 20*scale:10*scale)
                .overlay(alignment:.leading) {
                    if model.options.formatFolders && !model.options.formats.isEmpty {
                        Path {path in
                            for index in model.options.formats.indices {
                                let y=(11+28*CGFloat(index))*scale
                                path.move(to:CGPoint(x:6*scale,y:index==0 ? 0:y-28*scale))
                                path.addLine(to:CGPoint(x:6*scale,y:y))
                                path.addLine(to:CGPoint(x:15*scale,y:y))
                            }
                        }.stroke(secondaryText,lineWidth:1)
                    }
                }
                .frame(height:81*scale,alignment:.topLeading)
                .help(tr("Vorschau der aktiven Formate und Dateinamen. Belegte Namen erhalten eine Nummer.","Preview the enabled formats and file names. Names already in use receive a number."))
                Spacer(minLength:0)
                if model.mode==2 {
                    Label(tr("Ersetzen nach Rückfrage und Prüfung","Replace after confirmation and verification"),systemImage:"exclamationmark.shield")
                        .fontWeight(.semibold).foregroundStyle(.orange)
                } else {
                    Label(tr("Originale bleiben erhalten","Originals are preserved"),systemImage:"checkmark.shield")
                        .fontWeight(.semibold)
                }
            }
        }
    }

    private var resizeControls:some View {
        HStack(spacing:9*scale) {
            menu(axes[model.options.axis],
                 Array(zip(axes,[tr("Die angezeigte Bildbreite vorgeben.","Set the displayed image width."),
                                 tr("Die angezeigte Bildhöhe vorgeben.","Set the displayed image height."),
                                 tr("Pro Bild die längere Kante vorgeben.","Set each image’s longer edge."),
                                 tr("Pro Bild die kürzere Kante vorgeben.","Set each image’s shorter edge.")])),
                 $model.options.axis,tr("Bestimmt, welche Kante die Pixelgröße erhält. Die Bildausrichtung wird pro Datei berücksichtigt.","Selects the edge that gets the pixel size. Each file’s orientation is taken into account."))
            NumberEntry(value:$model.options.size,range:1...ResizeScale.maximum,
                        name:tr("Zielpixel","Target pixels"),hint:tr("Beliebige Pixelgröße von 1 bis 65535 eingeben. Die Grenzen des Ausgabeformats gelten beim Export.","Enter any pixel size from 1 to 65535. Output-format limits apply during export."),
                        scale:scale,width:114,unit:"px",validity:$sizeValid)
            menu(directions[model.options.direction],
                 Array(zip(directions,[tr("Nur Bilder über der Zielgröße verkleinern.","Only reduce images above the target size."),
                                       tr("Nur Bilder unter der Zielgröße vergrößern.","Only enlarge images below the target size."),
                                       tr("Kleinere und größere Bilder auf die Zielgröße skalieren.","Scale smaller and larger images to the target size.")])),
                 $model.options.direction,tr("Legt fest, ob Bilder verkleinert, vergrößert oder in beide Richtungen skaliert werden.","Choose whether to reduce, enlarge, or resize in both directions."))
        }.disabled(!model.options.resize).opacity(model.options.resize ? 1:0.53)
    }
    private var sizeToggle:some View {
        Toggle(tr("Bildgröße ändern","Resize images"),isOn:$model.options.resize)
            .toggleStyle(PinkToggle(scale:scale,useSwitch:true))
            .font(.system(size:25*scale,weight:.bold))
            .fixedSize(horizontal:true,vertical:false)
            .help(tr("Aktiviert die proportionale Skalierung. Ausgeschaltet bleibt die Originalgröße erhalten.","Enables proportional scaling. Switch off to keep the original dimensions."))
    }
    private func sizing(_ width:CGFloat)->some View {
        card {
            VStack(alignment:.leading,spacing:13*scale) {
                if width>=920*scale {
                    HStack {sizeToggle;Spacer();resizeControls}
                } else {
                    VStack(alignment:.leading,spacing:9*scale) {
                        sizeToggle
                        ScrollView(.horizontal,showsIndicators:false) {resizeControls}
                    }
                }
                PresetSlider(value:$model.options.size,limit:model.options.sliderUpper,scale:scale)
                    .disabled(!model.options.resize).opacity(model.options.resize ? 1:0.53)
                Divider()
                ViewThatFits(in:.horizontal) {
                    HStack(spacing:12*scale) {proportions;Spacer();gpuControls;Spacer();gammaControls}
                    VStack(alignment:.leading,spacing:10*scale) {
                        HStack {proportions;Spacer();gammaControls}
                        gpuControls
                    }
                    VStack(alignment:.leading,spacing:10*scale) {proportions;gammaControls;gpuMenu;gpuDevice}
                }
            }
        }
    }
    private var proportions:some View {
        HStack(spacing:7*scale) {
            Image(systemName:"link").foregroundStyle(accent)
            Text(tr("Proportionen beibehalten","Preserve proportions")).fontWeight(.semibold)
        }.fixedSize()
        .help(tr("Die zweite Kante wird automatisch berechnet, damit das Seitenverhältnis erhalten bleibt.","The other edge is calculated automatically to preserve the aspect ratio."))
    }
    private var gammaControls:some View {
        HStack(spacing:12*scale) {
            Toggle(tr("Gammakorrektur","Gamma correction"),isOn:$model.options.gamma)
                .toggleStyle(PinkToggle(scale:scale)).fontWeight(.semibold)
                .disabled(!model.options.resize)
                .help(tr("Skaliert in linearem Licht, um dunkle Säume an harten Kanten zu vermeiden.","Resizes in linear light to avoid dark fringes around high-contrast edges."))
            Divider().frame(height:19*scale)
            Text("Lanczos-3").fontWeight(.semibold)
                .help(tr("Filter für die proportionale Neuberechnung der Bildpixel.","Filter used to resample image pixels proportionally."))
        }.fixedSize()
    }

    private var gpuOptions:[(String,String)] {
        [(tr("Automatisch","Auto"),tr("Nutzt Metal, wenn die GPU bei gleichem Ergebnis schneller ist.","Uses Metal when the GPU is faster with identical results.")),
         (tr("GPU bevorzugen","Prefer GPU"),tr("Nutzt Metal bei identischem Ergebnis auch ohne Zeitvorteil. Sonst übernimmt die CPU.","Uses Metal for identical results even without a speed gain. Otherwise the CPU takes over.")),
         (tr("Nur CPU","CPU only"),tr("Verarbeitet alle Schritte ohne Metal.","Processes every step without Metal."))]
    }
    private var gpuLabel:String {
        let name=gpuOptions[model.options.gpuMode].0
        return model.options.gpuMode==0 ? "GPU · "+name:name
    }
    private var gpuHint:String {
        gpuOptions[model.options.gpuMode].1+tr(" Metal unterstützt die Skalierung von Bildern ohne Transparenz bei 16 Bit oder mit Gammakorrektur. Die CPU kodiert AVIF immer in 4:4:4."," Metal assists resizing opaque images at 16 bits or with gamma correction. The CPU always encodes AVIF in 4:4:4.")
    }
    private var gpuMenu:some View {
        menu(gpuLabel,gpuOptions,$model.options.gpuMode,gpuHint,symbol:"cpu")
            .accessibilityLabel(tr("GPU-Beschleunigung","GPU acceleration"))
            .accessibilityValue(gpuLabel)
    }
    private var gpuDevice:some View {
        let description:String
        if model.options.gpuMode==2 {description=tr("Metal aus","Metal off")}
        else if let device=metalDeviceName() {description="Metal · "+String(cString:device)}
        else {description=tr("Kein Metal · CPU","Metal unavailable · CPU")}
        return Text(description).font(.system(size:13*scale)).foregroundStyle(secondaryText)
            .lineLimit(1).help(gpuHint)
    }
    private var gpuControls:some View {
        HStack(spacing:9*scale) {gpuMenu;gpuDevice}.fixedSize()
    }

    private var settings:some View {
        VStack(alignment:.leading,spacing:12) {
            HStack {
                Text(tr("Einstellungen","Settings")).font(.title2.bold())
                Spacer()
                Button {showSettings=false} label:{Image(systemName:"xmark")}
                    .accessibilityLabel(tr("Einstellungen schließen","Close settings"))
                    .help(tr("Schließt das Einstellungsfenster.","Closes the settings panel."))
            }
            Group {
                Picker(tr("Speicherort","Destination"),selection:$model.mode) {
                    Text(tr("Neben Original","Next to original")).tag(0)
                    Text(tr("Eigener Ordner","Custom folder")).tag(1)
                    Text(tr("Original ersetzen","Replace original")).tag(2)
                }.help(tr("Neben der Quelle speichern, einen gemeinsamen Zielordner wählen oder die Quelle nach Prüfung und Bestätigung ersetzen.","Save beside the source, choose a shared destination, or replace the source after verification and confirmation."))
                HStack {
                    Toggle(tr("Namenszusatz","Filename suffix"),isOn:$model.add)
                        .help(tr("Fügt einen Namenszusatz an die exportierten Dateien an.","Adds a suffix to the exported filenames."))
                    TextField("-JPEGli",text:$model.tail).disabled(!model.add)
                        .accessibilityLabel(tr("Namenszusatz eingeben","Enter filename suffix"))
                        .help(tr("Text zwischen Bildname und Dateiendung, zum Beispiel -JPEGli.","Text between the image name and extension, for example -JPEGli."))
                }
                Picker(tr("Verarbeitung","Processing"),selection:$model.options.bits) {
                    Text(tr("8 Bit/Kanal","8 bits/channel")).tag(8)
                    Text(tr("16 Bit/Kanal","16 bits/channel")).tag(16)
                }.help(tr("Die Arbeitspräzision für JPG und WebP. 10-Bit-AVIF und Capture One behalten bei tieferen Quellen ihre höhere Präzision.","Working precision for JPG and WebP. 10-bit AVIF and Capture One preserve the higher precision of deeper sources."))
                Toggle(tr("WebP verlustfrei","Lossless WebP"),isOn:$model.options.lossless)
                    .disabled(!model.options.web)
                    .help(tr("Speichert WebP ohne Qualitätsverlust. Die WebP-Qualitätseinstellung wird dabei nicht verwendet.","Saves WebP without compression loss. The WebP quality setting is bypassed."))
                Button(tr("JPG-Qualität auf 90 setzen","Reset JPG quality to 90")) {model.options.jpegQuality=90}
                    .disabled(!model.options.jpg)
                    .help(tr("Setzt die JPG-Qualität auf den Standardwert 90 zurück.","Resets JPG quality to the default value of 90."))
                HStack {
                    Text(tr("Schieber-Obergrenze","Slider upper limit"))
                    Spacer()
                    NumberEntry(value:$model.options.sliderLimit,range:1...ResizeScale.maximum,
                                name:tr("Schieber-Obergrenze","Slider upper limit"),
                                hint:tr("Legt den letzten Wert des Größenschiebers fest. Bei einer höheren Eingabe erweitert sich der Schieber. Mit der Vorgabe speichern.","Sets the last value on the size slider. Typing a larger target extends the slider. Save with the preset."),
                                scale:1,width:100,unit:"px")
                }
                Button(tr("Auswahl leeren","Clear selection")) {
                    model.selection=[];model.status=tr("Bereit.","Ready.")
                }
                .disabled(model.selection.isEmpty)
                .help(tr("Entfernt alle Bilder aus der Auswahl.","Removes all images from the selection."))
            }.disabled(model.busy)
            Divider()
            HStack {
                Button(tr("Protokoll","Log")) {Log.open()}
                    .help(tr("Öffnet das Protokoll mit Exportzeiten und Fehlern.","Opens the log containing export times and errors."))
                Link("GitHub",destination:project)
                    .help(tr("Öffnet das JPEGli-Projekt auf GitHub.","Opens the JPEGli project on GitHub."))
                Spacer()
                Text(version).foregroundStyle(secondaryText)
            }
        }.padding(16).frame(width:min(510,360*scale)).environment(\.colorScheme,.dark)
    }
    private var addButton:some View {
        Button(action:model.pick) {
            Label(tr("Bilder hinzufügen","Add images"),systemImage:"square.and.arrow.up")
                .font(.system(size:18*scale,weight:.bold))
                .frame(maxWidth:.infinity,minHeight:54*scale)
        }
        .buttonStyle(ControlStyle(kind:.drop))
        .background(hovering ? accent.opacity(0.50):.clear,in:RoundedRectangle(cornerRadius:12))
        .dropDestination(for:URL.self) {urls,_ in
            guard !model.busy,!urls.isEmpty else {return false}
            model.receive(urls);return true
        } isTargeted: {hovering=$0}
        .disabled(model.busy)
        .help(tr("Bilder auswählen oder TIFF, JPG, PNG und WebP aus dem Finder hier ablegen.","Choose images or drop TIFF, JPG, PNG and WebP files here from Finder."))
    }
    private var saveButton:some View {
        Button(action:model.save) {
            Label(tr("Vorgabe speichern","Save preset"),systemImage:"square.and.arrow.down")
                .font(.system(size:15*scale,weight:.semibold)).frame(maxWidth:.infinity,minHeight:54*scale)
        }
        .buttonStyle(ControlStyle()).keyboardShortcut("s")
        .disabled(model.busy || !model.enabled || (model.options.resize && !sizeValid))
        .help(tr("Speichert Formate, Bildgröße, GPU-Modus und Schiebergrenze für JPEGli und Capture One.","Saves formats, image size, GPU mode and slider limit for JPEGli and Capture One."))
    }
    private var exportButton:some View {
        let count=model.selection.count
        let title=count==0 ? tr("Bilder exportieren","Export images"):count==1
            ? tr("1 Bild exportieren","Export 1 image"):tr("\(count) Bilder exportieren","Export \(count) images")
        return Button {
            model.start(model.selection)
        } label: {
            HStack(spacing:8*scale) {
                Text(title)
                Image(systemName:"arrow.right")
            }.font(.system(size:18*scale,weight:.heavy)).frame(maxWidth:.infinity,minHeight:54*scale)
        }
        .buttonStyle(ControlStyle(kind:.primary))
        .disabled(model.busy || !exportEnabled)
        .help(tr("Exportiert die ausgewählten Bilder mit den aktuellen Einstellungen.","Exports the selected images using the current settings."))
    }
    private var status:some View {
        VStack(alignment:.leading,spacing:6*scale) {
            if model.busy {ProgressView(value:model.progress).progressViewStyle(.linear)}
            HStack {
                Text(model.enabled ? model.status:tr("Bitte JPG, WebP oder AVIF auswählen.","Select JPG, WebP or AVIF."))
                    .lineLimit(2).truncationMode(.middle).frame(maxWidth:.infinity,alignment:.leading)
                if model.busy {
                    Button(tr("Anhalten","Stop"),action:model.stop).disabled(model.stopping)
                        .help(tr("Beendet bereits laufende Bilder und stoppt die verbleibenden Aufträge.","Finishes images in progress and stops the remaining jobs."))
                }
                if model.last != nil {
                    Button(tr("Ziel im Finder zeigen","Show in Finder")) {
                        if let dir=model.last {NSWorkspace.shared.open(dir)}
                    }.help(tr("Öffnet den Zielordner des letzten Exports im Finder.","Opens the last export destination in Finder."))
                }
            }.font(.system(size:13*scale)).foregroundStyle(secondaryText)
        }
    }
    private var bridgePanel:some View {
        VStack(alignment:.leading,spacing:14) {
            header
            card {
                VStack(alignment:.leading,spacing:10) {
                    Text("Capture One   ·   "+model.options.title).font(.headline)
                    Text(tr("Temporäre TIFFs aus ","Temporary TIFFs from ")+stage).foregroundStyle(secondaryText)
                    HStack {Text(gpuLabel).fontWeight(.semibold);gpuDevice}.help(gpuHint)
                    status
                }
            }
            HStack {
                Button(tr("Exportvorgabe bearbeiten","Edit export preset"),action:model.openExportSettings)
                    .help(tr("Öffnet JPEGli. Speichere die Vorgabe dort, damit sie beim nächsten Capture-One-Export verwendet wird.","Opens JPEGli. Save the preset there to use it for the next Capture One export."))
                Button(tr("Protokoll","Log")) {Log.open()}
                    .help(tr("Öffnet das Protokoll mit Exportzeiten und Fehlern.","Opens the log containing export times and errors."))
                Link("GitHub",destination:project)
                    .help(tr("Öffnet das JPEGli-Projekt auf GitHub.","Opens the JPEGli project on GitHub."))
            }
        }.padding(18).frame(maxWidth:.infinity,maxHeight:.infinity,alignment:.topLeading)
    }
    var body:some View {
        ZStack {
            StarField()
            if bridge {bridgePanel}
            else {
                GeometryReader {proxy in
                    let side=16*scale
                    let width=proxy.size.width-2*side
                    ScrollView {
                        VStack(alignment:.leading,spacing:12*scale) {
                            ScrollView(.horizontal,showsIndicators:false) {header.frame(width:max(width,590*scale),alignment:.leading)}
                            Group {
                                if width>=790*scale {
                                    HStack(alignment:.top,spacing:12*scale) {
                                        formats.frame(width:(width-12*scale)*0.55)
                                        destination
                                    }
                                    .fixedSize(horizontal:false,vertical:true)
                                } else {
                                    VStack(spacing:12*scale) {formats;destination}
                                }
                                sizing(width)
                            }.disabled(model.busy)
                            if width>=650*scale {
                                HStack(spacing:12*scale) {addButton;saveButton;exportButton}
                            } else {
                                addButton
                                HStack(spacing:12*scale) {saveButton;exportButton}
                            }
                            status
                        }.frame(width:width,alignment:.leading).padding(side)
                    }
                }
            }
        }
        .environment(\.locale,Locale(identifier:model.english ? "en":"de"))
        .environment(\.colorScheme,.dark)
        .font(.system(size:15*scale,weight:.medium))
        .foregroundStyle(.white)
        .tint(accent)
    }
}
