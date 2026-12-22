#if os(macOS)
import SwiftUI

@main
struct MacLibrary: App {
    @State private var game: Process?
    @State private var errorMessage: String?
    @AppStorage("ClassicHarryHP3") private var classicHarry = false

    var body: some Scene {
        Window("Wizardry", id: "library") {
            Shelf(play: launch, running: game != nil)
                .frame(minWidth: 680, minHeight: 590)
                .alert("Couldn’t start the game", isPresented: Binding(
                    get: { errorMessage != nil }, set: { if !$0 { errorMessage = nil } }
                )) { Button("OK") {} } message: { Text(errorMessage ?? "") }
        }
        .defaultSize(width: 1000, height: 735)
        .windowStyle(.hiddenTitleBar)
    }

    private func launch(_ volume: Volume, slot: ChamberSlot?) {
        guard game == nil, let resources = Bundle.main.resourceURL else { return }
        let hp3 = volume == .prisoner
        let base = SourceGames.base
        let root = base.appending(path: volume == .stone ? "game" : "game\(volume.rawValue)")
        let map = switch volume {
        case .stone: "Maps/Lev_Tut1.unr"
        case .chamber: "Maps/PrivetDr.unr"
        case .prisoner: "Maps/HP3_Adv1Express.unr"
        }
        guard FileManager.default.fileExists(atPath: root.appending(path: map).path) else {
            errorMessage = "Reopen the collection and add this game again."
            return
        }
        let process = Process()
        process.executableURL = resources.appending(path: "HP3/HPEngine")
        process.currentDirectoryURL = root
        let data = volume == .stone ? root : base.appending(path: "HP\(volume.rawValue)Data")
        var environment = ProcessInfo.processInfo.environment
        environment.removeValue(forKey: "POTTER_HP3_CLASSIC")
        if hp3 && classicHarry {
            let costume = data.appending(path: "Mods/ClassicHarry.bin")
            guard SourceGames.classicAvailable else {
                errorMessage = "The HP2 model is missing. Turn off the switch to play with the original model."
                return
            }
            environment["POTTER_HP3_CLASSIC"] = costume.path
        }
        process.environment = environment
        var arguments = ["--root", root.path]
        if let slot {
            arguments += ["--hp2-savedir", ChamberSlot.directory.path, "--hp2-cmdline", slot.command]
        }
        if hp3 { arguments += ["--hp3-data", data.path] }
        process.arguments = arguments
        process.terminationHandler = { child in
            Task { @MainActor in
                game = nil
                NSApp.unhide(nil)
                NSApp.activate()
                if child.terminationStatus != 0 {
                    errorMessage = "HPEngine exited with code \(child.terminationStatus). See \(data.lastPathComponent)/HPEngineData/logs for details."
                }
            }
        }
        do {
            try process.run()
            game = process
            NSApp.hide(nil)
        } catch {
            errorMessage = error.localizedDescription
        }
    }
}
#endif
