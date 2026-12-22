#if os(iOS)
import SwiftUI

// The engine supplies a snapshot between ticks. Only indices into this snapshot
// cross back to Core. No paths, free-form console commands or actor references.
struct PlaySettings: View {
    enum Page: String, CaseIterable {
        case play = "Game", input = "Controls", cheats = "Cheats", saves = "States", levels = "Levels"
    }
    let volume: Volume
    let details: [String] // location, save eligibility, three slot labels, then installed maps
    @State var flags: Int32
    let finish: (Int32, Int32) -> Void
    @State private var page = Page.play
    @State private var prompt: Decision?
    @AppStorage("LookSpeed") private var sensitivity = 2.0
    @AppStorage("InvertLook") private var inverted = false
    @AppStorage("KeepVisible") private var visible = false
    @AppStorage("ForceLaptopLayout") private var forceLaptop = false
    @AppStorage("ClassicHarryHP3") private var classicHarry = false
    private var canSave: Bool { details[1] == "ready" }

    struct Decision: Identifiable {
        let id: Int32
        let title: String
        let warning: String
    }
    private func option(_ bit: Int32) -> Binding<Bool> {
        Binding(get: { flags & bit != 0 }, set: { flags = $0 ? flags | bit : flags & ~bit })
    }
    private func action(_ title: String, _ icon: String, _ code: Int32) -> some View {
        Button { finish(flags, code) } label: { Label(title, systemImage: icon) }
    }
    private func confirm(_ code: Int32, _ title: String, _ warning: String = "Unsaved progress will be lost.") {
        prompt = Decision(id: code, title: title, warning: warning)
    }

    var body: some View {
        VStack(spacing: 0) {
            HStack {
                Button { confirm(1, "Return to collection?") } label: {
                    Label("Collection", systemImage: "books.vertical")
                }
                Spacer()
                Text("Year " + volume.numeral).font(.headline).foregroundStyle(Color.paper)
                Spacer()
                Button("Resume") { finish(flags, 0) }.buttonStyle(.borderedProminent)
                    .foregroundStyle(Color.night).keyboardShortcut(.defaultAction)
            }.padding(.vertical, 6)
            Picker("Settings", selection: $page) {
                ForEach(Page.allCases, id: \.self) { Text($0.rawValue).tag($0) }
            }.pickerStyle(.segmented)
            Form {
                switch page {
                case .play:
                    if flags >> 16 > 0 {
                        Section(volume == .stone && flags >> 16 == 10 ? "Level Select · File 1 difficulty" : "Save file \(flags >> 16)") {
                            DifficultyPicker(label: "Difficulty", mode: Binding(
                                get: { GameDifficulty.from(flags: flags) },
                                set: { flags = $0.applying(to: flags) }
                            ))
                            Text(GameDifficulty.from(flags: flags).summary)
                                .font(.footnote).foregroundStyle(.secondary)
                        }
                    }
                    Section("This session") {
                        Toggle("Hide controls", isOn: option(1))
                        Toggle("Hide gameplay HUD", isOn: option(2))
                        Toggle("Mute game audio", isOn: option(64))
                        Toggle("Debug mode", isOn: option(128))
                        if flags & 128 != 0 {
                            Toggle("Show jump and speed shortcuts", isOn: option(2048))
                            Text("Shortcuts toggle Super Jump and Fast Run separately. Use the regular Jump button to jump.")
                        }
                        Toggle("Show map, position and memory", isOn: option(4))
                        Text(details[0]).font(.caption.monospaced()).textSelection(.enabled)
                    }
                    Section {
                        Button("Reset session settings") { flags &= ~4095 }
                        Text("Tap with three fingers to reopen settings, even with controls hidden. The HUD switch can hide prompts and subtitles.")
                    }
                    if volume == .prisoner && SourceGames.classicAvailable {
                        Toggle("Use HP2 Harry on next launch", isOn: $classicHarry)
                    }
                case .input:
                    Section("Touch and Duo") {
                        LabeledContent("Look sensitivity") {
                            Slider(value: $sensitivity, in: 0.5...4, step: 0.25)
                            Text(sensitivity, format: .number.precision(.fractionLength(2))).monospacedDigit()
                        }
                        Toggle("Invert vertical look", isOn: $inverted)
                        Toggle("Keep controls bright", isOn: $visible)
                        Toggle("Always put the game on top", isOn: $forceLaptop)
                        Text("Fold with the hinge horizontal for laptop controls. Drag on either panel to look.")
                        Button("Restore control defaults") {
                            sensitivity = 2
                            inverted = false
                            visible = false
                            forceLaptop = false
                        }
                    }
                case .cheats:
                    Section("Movement") {
                        Toggle("Super Jump", isOn: option(256))
                        Toggle("Fast Run", isOn: option(512))
                        Toggle("Extra air control", isOn: option(1024))
                        Text("Applies during player control. Turn off boosts before precision jumps or scripted sequences.")
                    }
                    Section("Time") {
                        Picker("Game speed", selection: Binding(get: { flags & 24 }, set: { flags = flags & ~24 | $0 })) {
                            Text("½×").tag(Int32(8))
                            Text("Normal").tag(Int32(0))
                            Text("1½×").tag(Int32(16))
                        }.pickerStyle(.segmented)
                        Text("Timing changes can affect scripted scenes. Audio stays at normal speed.")
                    }
                    Section("Player") {
                        if volume == .prisoner { Toggle("God mode", isOn: option(32)) }
                        action("Restore health", "heart.fill", 2)
                        if volume != .prisoner { action("Add 25 beans", "plus.circle", 3) }
                        if volume == .chamber { action("Add 2 Wiggenweld potions", "flask", 4) }
                    }.disabled(!canSave)
                    Text(canSave ? "Items and health can carry into regular saves. Make a state first." : "Wait for player control before applying player cheats.")
                case .saves:
                    Section("Quick states · Experimental") {
                        Text("Uses the game’s checkpoint system. Some scripts and animations may restart. Regular autosaves still run after loading.")
                        if !canSave { Text("Save once you have control in a level.").foregroundStyle(Color.gilt) }
                    }
                    ForEach(0..<3, id: \.self) { i in
                        let slot = Int32(i)
                        let empty = details[i + 2].isEmpty
                        Section("State \(i + 1)") {
                            HStack {
                                Text(empty ? "Empty" : details[i + 2]).font(.callout)
                                Spacer()
                                Button("Save") {
                                    if empty { finish(flags, 11 + slot) }
                                    else { confirm(11 + slot, "Replace state \(i + 1)?", "The previous checkpoint in this state will be replaced.") }
                                }.disabled(!canSave)
                                Button("Load") { confirm(21 + slot, "Load state \(i + 1)?") }.disabled(empty)
                            }.buttonStyle(.bordered)
                        }
                    }
                case .levels:
                    Section("Level select") {
                        Text("Jump directly to a map. Some levels expect spells or story progress from earlier chapters.")
                        ForEach(5..<details.count, id: \.self) { i in
                            let name = details[i].replacingOccurrences(of: "HP3_", with: "").replacingOccurrences(of: "_", with: " ")
                            Button {
                                confirm(Int32(100 + i - 5), "Open \(name)?", "Unsaved progress will be lost. The game may autosave in your active slot. Make a state first.")
                            } label: {
                                HStack {
                                    Text(name)
                                    Spacer()
                                    Image(systemName: "chevron.right").font(.caption)
                                }
                            }
                        }
                    }
                }
            }.scrollContentBackground(.hidden).id(page)
        }
        .padding(.horizontal, 12).frame(maxWidth: 760).frame(maxWidth: .infinity)
        .background(Color.night.ignoresSafeArea()).tint(Color.gilt).preferredColorScheme(.dark)
        .alert(item: $prompt) { decision in
            Alert(title: Text(decision.title), message: Text(decision.warning),
                  primaryButton: .destructive(Text("Continue")) { finish(flags, decision.id) }, secondaryButton: .cancel())
        }
    }
}

@MainActor @_cdecl("collection_settings")
public func showPlaySettings(_ number: Int32, _ options: UnsafeMutablePointer<Int32>, _ report: UnsafePointer<CChar>) -> Int32 {
    guard let volume = Volume(rawValue: Int(number)),
          let scene = UIApplication.shared.connectedScenes.compactMap({ $0 as? UIWindowScene }).first(where: { $0.activationState == .foregroundActive })
    else { return 0 }
    let lines = String(cString: report).components(separatedBy: "\n")
    guard lines.count >= 5 else { return 0 }
    let game = scene.keyWindow
    let window = UIWindow(windowScene: scene)
    var command: Int32?
    let panel = PlaySettings(volume: volume, details: lines, flags: options.pointee) { flags, action in
        options.pointee = flags
        command = action
    }
    window.rootViewController = UIHostingController(rootView: panel)
    window.makeKeyAndVisible()
    while command == nil {
        autoreleasepool { RunLoop.main.run(until: Date(timeIntervalSinceNow: 0.02)) }
    }
    window.isHidden = true
    window.rootViewController = nil
    game?.makeKeyAndVisible()
    return command ?? 0
}
#endif
