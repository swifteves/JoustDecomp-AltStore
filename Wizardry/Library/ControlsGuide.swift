import SwiftUI
#if os(iOS)
import UIKit
#endif

struct ControlsGuide: View {
    var ready: Int = 0
    @Environment(\.dismiss) private var dismiss
    @AppStorage("ClassicHarryHP3") private var classicHarry = false
    @AppStorage("LookSpeed") private var sensitivity = 2.0
    @AppStorage("InvertLook") private var inverted = false
    @AppStorage("KeepVisible") private var visible = false
    @AppStorage("ForceLaptopLayout") private var forceLaptop = false

    var body: some View {
        VStack {
            HStack {
                Text("Controls").font(.title).bold()
                Spacer()
                Button("Done") { dismiss() }.keyboardShortcut(.defaultAction)
            }.padding()
            Form {
                Section("Source games") {
                    Text("Choose Add Source Game and select the installed English PC folder or its ZIP. HP2 also accepts the English setup folder or its ZIP. Files are checked and copied locally.")
                }
                if ready != 0 { DifficultySettings(ready: ready) }
                #if os(iOS)
                Section("Touch controls") {
                    Text("Tap with three fingers anywhere in a game for settings, cheats, quick states, level select or a return to the collection. This also works with controls hidden.")
                    Text("Move forward, back or sideways with the left stick. Drag the scene to turn. Hold Cast and drag to aim.")
                    DisclosureGroup("Button symbols") {
                        Label("Menu", systemImage: "line.3.horizontal")
                        Label("Skip", systemImage: "forward.end.fill")
                        Label("Cast", systemImage: "wand.and.stars")
                        Label("Jump", systemImage: "arrow.up")
                        if ready & Volume.stone.bit != 0 {
                            Label("Look", systemImage: "eye.fill")
                            Label("Broom boost", systemImage: "wind")
                        }
                        if ready & (Volume.chamber.bit | Volume.prisoner.bit) != 0 {
                            Label("Map", systemImage: "map.fill")
                        }
                        if ready & Volume.chamber.bit != 0 {
                            Label("Health potion / cycle duel spell", systemImage: UIImage(systemName: "flask.fill") == nil ? "cross.fill" : "flask.fill")
                        }
                        if ready & Volume.prisoner.bit != 0 {
                            Label("Use", systemImage: "hand.tap.fill")
                            Label("Walk", systemImage: "figure.walk")
                        }
                        Label("Super Jump", systemImage: "chevron.up.2")
                        Label("Fast Run", systemImage: "figure.run")
                    }
                    LabeledContent("Look sensitivity") { Slider(value: $sensitivity, in: 0.5...4, step: 0.25) }
                    Toggle("Invert vertical look", isOn: $inverted)
                    Toggle("Keep controls visible", isOn: $visible)
                }
                if ready & Volume.chamber.bit != 0 {
                    Section("Chamber of Secrets") {
                        Text("Tap Map to open the map and Skip to skip a scene. Use Potion to heal or cycle spells in duels. Follow the arrows with the stick in spell lessons.")
                    }
                }
                if ready & Volume.prisoner.bit != 0 {
                    Section("Prisoner of Azkaban") {
                        if SourceGames.classicAvailable {
                            Toggle("Use HP2 Harry", isOn: $classicHarry)
                        }
                        Text("Tap Use to interact, Skip to skip a scene and Map to open the map. Tap menus directly on the game screen.")
                    }
                }
                Section("iPhone Duo") {
                    Toggle("Always put the game on top", isOn: $forceLaptop)
                    Text("Partially fold with the hinge horizontal to put the game above the controls. Drag on either panel to look. Drag Cast to aim. Use the upper panel for menus and spell tracing.")
                }
                #else
                Section("Chamber of Secrets") {
                    LabeledContent("Move and strafe", value: "W A S D")
                    LabeledContent("Cast / Jump", value: "Left / right click")
                    LabeledContent("Map / Skip", value: "Tab / Enter")
                    LabeledContent("Potion / cycle spell", value: "Space")
                }
                Section("Philosopher’s Stone") {
                    LabeledContent("Move", value: "Arrow keys")
                    LabeledContent("Cast", value: "Left click")
                    LabeledContent("Jump", value: "Right click")
                    LabeledContent("Broom boost", value: "A")
                    LabeledContent("Skip", value: "Space")
                    LabeledContent("Menu", value: "Escape")
                }
                Section("Prisoner of Azkaban") {
                    LabeledContent("Move and strafe", value: "W A S D")
                    LabeledContent("Cast", value: "Left click")
                    LabeledContent("Jump", value: "Space or right click")
                    LabeledContent("Use or skip a scene", value: "Enter")
                    LabeledContent("Menu", value: "Escape")
                }
                #endif
                Section("Gamepad") {
                    Text("Move with the left stick and look with the right. Press A to jump, X to cast, B to skip and Start to open the menu.")
                }
            }.formStyle(.grouped)
        }
        #if os(macOS)
        .frame(width: 440, height: 540)
        #endif
    }
}

private struct DifficultySettings: View {
    let ready: Int
    @State private var selection: Volume?
    @State private var levels = [Int: GameDifficulty]()
    @State private var levelSelect: GameDifficulty?
    @State private var error: String?

    private var installed: [Volume] { Volume.allCases.filter { ready & $0.bit != 0 } }
    private var game: Volume { selection ?? installed.first ?? .stone }
    private func flag(_ slot: Int) -> URL { game.saveFolder.appending(path: "Hero-\(slot).on") }

    var body: some View {
        Section("Difficulty by save file") {
            Picker("Game", selection: Binding(get: { game }, set: { selection = $0 })) {
                ForEach(installed) { volume in
                    Text(volume.title.replacingOccurrences(of: "\n", with: " ")).tag(volume)
                }
            }
            if game == .stone {
                VStack(alignment: .leading, spacing: 6) {
                    Text("Level Select")
                    DifficultyPicker(label: "Level Select difficulty", mode: Binding(
                        get: { levelSelect ?? .normal },
                        set: { choice in
                            do {
                                try choice.writeLevelSelect(in: game.saveFolder)
                                levelSelect = choice
                                error = nil
                            } catch let failure { error = failure.localizedDescription }
                        }
                    )).labelsHidden().disabled(levelSelect == nil)
                    Text("Applies to HP1’s Level Select menu. Story files keep their own difficulty.")
                        .font(.footnote).foregroundStyle(.secondary)
                }
            }
            ForEach(1...6, id: \.self) { slot in
                LabeledContent("File \(slot)") {
                    DifficultyPicker(label: "File \(slot) difficulty", mode: Binding(
                        get: { levels[slot] ?? .normal },
                        set: { choice in
                            do {
                                try choice.write(flag(slot))
                                levels[slot] = choice
                                error = nil
                            } catch let failure { error = failure.localizedDescription }
                        }
                    )).labelsHidden()
                }
            }
            if let error { Text(error).foregroundStyle(.red) }
            Text("Hero and Auror make enemies more aggressive and reduce Chocolate Frog healing by 20% and 40%. Difficulty stays with the slot until you change it.")
                .font(.footnote).foregroundStyle(.secondary)
        }
        .task(id: game) {
            levels = [:]
            error = nil
            levelSelect = nil
            if game == .stone {
                do { levelSelect = try GameDifficulty.levelSelect(in: game.saveFolder) }
                catch let failure { error = failure.localizedDescription }
            }
            for slot in 1...6 {
                do { levels[slot] = try GameDifficulty.read(flag(slot)) }
                catch let failure { error = failure.localizedDescription }
            }
        }
    }
}
