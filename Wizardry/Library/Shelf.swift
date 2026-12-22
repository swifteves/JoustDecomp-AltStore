import SwiftUI
import UniformTypeIdentifiers

struct Shelf: View {
    let play: (Volume, ChamberSlot?) -> Void
    @State private var ready = 0
    @State private var busy: String? = "Checking games…"
    @State private var importing: Volume?
    @State private var showPicker = false
    @State private var problem: String?

    private func check(_ volume: Volume? = nil, source: URL? = nil) async {
        busy = source == nil ? "Checking games…" : "Importing HP\(volume?.rawValue ?? 0)…"
        defer { busy = nil }
        do {
            guard let volume else { ready = try await SourceGames.run(); return }
            let result = try await SourceGames.run(source == nil ? -volume.rawValue : volume.rawValue, source: source)
            ready = (ready & ~volume.bit) | result
            guard result & volume.bit != 0 else {
                problem = "Some files are missing or have changed. Add the original PC game again to repair it."
                return
            }
            if source == nil {
                if volume == .chamber { hovered = nil; chamberMenu = true }
                else { play(volume, nil) }
            }
        } catch { problem = error.localizedDescription }
    }

    @State private var chamberMenu = false
    #if os(macOS)
    @AppStorage("ClassicHarryHP3") private var classicHarry = false
    #endif
    var running = false
    @State private var settings = false
    @Environment(\.accessibilityReduceMotion) private var reduceMotion
    @State private var hovered: Volume?

    // The PNG lives in the application bundle, outside the Swift framework.
    private static let logo: Image? = {
        guard let url = Bundle.main.url(forResource: "CollectionLogo", withExtension: "png") else { return nil }
        #if os(iOS)
        guard let image = UIImage(contentsOfFile: url.path) else { return nil }
        return Image(uiImage: image)
        #else
        guard let image = NSImage(contentsOf: url) else { return nil }
        return Image(nsImage: image)
        #endif
    }()

    var body: some View {
        if chamberMenu {
            ChamberMenu(exit: { chamberMenu = false }) { slot in
                chamberMenu = false
                play(.chamber, slot)
            }
        } else {
            library
                .task { await check() }
                .fileImporter(isPresented: $showPicker, allowedContentTypes: [.folder, .zip]) { result in
                    guard let target = importing else { return }
                    do {
                        let source = try result.get()
                        Task { await check(target, source: source) }
                    } catch { problem = error.localizedDescription }
                }
                .alert("Source game", isPresented: Binding(get: { problem != nil }, set: { if !$0 { problem = nil } })) {
                    Button("OK") {}
                } message: { Text(problem ?? "") }
                #if os(macOS)
                .safeAreaInset(edge: .bottom, spacing: 0) {
                    Toggle("Use HP2 Harry in Prisoner of Azkaban", isOn: $classicHarry)
                        .toggleStyle(.switch).tint(.gilt)
                        .foregroundStyle(Color.paper)
                        .disabled(running || ready & Volume.prisoner.bit == 0 || !SourceGames.classicAvailable)
                        .help("Experimental school uniform model. Takes effect the next time you launch HP3.")
                        .frame(maxWidth: .infinity).padding(.vertical, 12)
                        .background(Color.night)
                }
                #endif
        }
    }

    private var library: some View {
        GeometryReader { proxy in
            let height = proxy.size.height
            let compact = height < 520
            let logoHeight = min(148, height * 0.20, proxy.size.width * 0.21)
            let headerGap: CGFloat = compact ? 12 : 24
            let buttonGap: CGFloat = compact ? 9 : 16
            // Reserve the header, caption, margins and 44pt Play buttons before sizing covers.
            let chrome = logoHeight + headerGap + buttonGap + 44 + (compact ? 30 : 54)
            let w = max(72, min(300, proxy.size.width / 3.65, (height - chrome) / 1.35))
            VStack(spacing: headerGap) {
                VStack(spacing: compact ? 3 : 6) {
                    if let logo = Self.logo {
                        logo.resizable().scaledToFit()
                            .frame(height: logoHeight)
                            .accessibilityLabel("Harry Potter")
                    } else {
                        Text("Harry Potter").font(.largeTitle).foregroundStyle(Color.paper)
                    }
                    HStack(spacing: 12) {
                        Capsule().frame(width: w * 0.28, height: 1)
                        Text("THE PC COLLECTION").font(.system(size: compact ? 10 : 13, weight: .semibold)).tracking(3)
                        Capsule().frame(width: w * 0.28, height: 1)
                    }.foregroundStyle(Color.gilt)
                }.accessibilityElement(children: .combine)
                HStack(spacing: w * 0.18) {
                    ForEach(Volume.allCases) { volume in
                        let available = ready & volume.bit != 0
                        Button {
                            if available { Task { await check(volume) } }
                            else { importing = volume; showPicker = true }
                        } label: {
                            VStack(spacing: buttonGap) {
                                BookCover(volume: volume, missing: !available, width: w)
                                if available {
                                    Label(running ? "Playing" : "Play", systemImage: "play.fill")
                                        .font(.headline).frame(width: min(w, 180), height: 44)
                                        .foregroundStyle(Color.night).background(Color.gilt, in: Capsule())
                                } else {
                                    Text(w < 140 ? "Add Source\nGame" : "Add Source Game")
                                        .font(.system(size: compact ? 14 : 16, weight: .semibold))
                                        .foregroundStyle(Color.paper).minimumScaleFactor(0.65)
                                        .multilineTextAlignment(.center).lineLimit(2).padding(.horizontal, 6).frame(width: min(w, 180), height: 44)
                                        .background(.white.opacity(0.12), in: Capsule())
                                        .overlay { Capsule().strokeBorder(Color.gilt.opacity(0.7)) }
                                }
                            }
                        }
                        .buttonStyle(.plain)
                        .disabled(busy != nil || running)
                        .accessibilityLabel(volume.title.replacingOccurrences(of: "\n", with: " "))
                        .accessibilityValue(available ? (running ? "Playing" : "Play") : "Add Source Game")
                        .onHover { hovering in hovered = hovering ? volume : nil }
                        .offset(y: !reduceMotion && hovered == volume && available ? -5 : 0)
                        .animation(reduceMotion ? nil : .easeOut(duration: 0.16), value: hovered)
                    }
                }
            }
            .frame(maxWidth: .infinity, maxHeight: .infinity)
        }
        .background {
            RadialGradient(colors: [Color(red: 0.125, green: 0.195, blue: 0.255), .night, .black],
                           center: .center, startRadius: 25, endRadius: 820)
                .ignoresSafeArea()
            Canvas { context, size in
                for i in 1...300 {
                    let x = (sin(Double(i * 74)) * 203.5).remainder(dividingBy: 1) + 0.5
                    let y = (cos(Double(i * 149)) * 21.2).remainder(dividingBy: 1) + 0.5
                    let r: CGFloat = i.isMultiple(of: 9) ? 2 : 1
                    let dot = CGRect(x: size.width*x, y: size.height*y, width: r, height: r)
                    context.fill(Path(ellipseIn: dot), with: .color(.gilt.opacity(r*0.23)))
                }
            }.ignoresSafeArea()
        }
        .overlay(alignment: .topTrailing) {
            Button { settings = true } label: {
                Label("Controls", systemImage: "gamecontroller").labelStyle(.iconOnly)
                    .font(.title2).frame(width: 48, height: 44)
            }
            .foregroundStyle(Color.gilt).buttonStyle(.plain).padding(8)
        }
        .disabled(busy != nil || running)
        .overlay {
            if let busy {
                ProgressView(busy).padding(22).background(.regularMaterial, in: RoundedRectangle(cornerRadius: 18))
            }
        }
        .sheet(isPresented: $settings) { ControlsGuide(ready: ready) }
        .preferredColorScheme(.dark)
    }
}
