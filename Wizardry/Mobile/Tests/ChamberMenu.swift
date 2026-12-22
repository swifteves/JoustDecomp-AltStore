// From the project root:
// swiftc -parse-as-library Library/{SourceGames,Volume,ChamberSlots,ChamberOptions}.swift Mobile/Tests/ChamberMenu.swift -o build/test-menu && build/test-menu
import Foundation

@main struct ChamberChecks {
    static func main() throws {
        let files = FileManager.default
        let base = files.temporaryDirectory.appending(path: UUID().uuidString)
        try files.createDirectory(at: base, withIntermediateDirectories: true)
        defer { try? files.removeItem(at: base) }

        let save = base.appending(path: "Save")
        let slots = (1...6).map { ChamberSlot($0, directory: save) }
        for slot in slots {
            precondition(!slot.saved && slot.command == "PrivetDr.unr -SAVESLOT=\(slot.id)")
            try files.createDirectory(at: slot.folder, withIntermediateDirectories: true)
            try Data([UInt8(slot.id)]).write(to: slot.folder.appending(path: "save0.hp1sav"))
            precondition(slot.saved && slot.command == "-LOADGAME=0 -SAVESLOT=\(slot.id)")
        }

        let second = slots[1]
        try files.createDirectory(at: second.folder.appending(path: "cache"), withIntermediateDirectories: true)
        try Data([7, 8]).write(to: second.folder.appending(path: "Save0.bmp"))
        do {
            try second.startFresh(confirmed: false)
            preconditionFailure("Unconfirmed replacement")
        } catch CocoaError.fileWriteFileExists {}
        precondition(second.saved)
        try second.startFresh(confirmed: true)
        precondition(!second.saved && second.command == "PrivetDr.unr -SAVESLOT=2")
        let backups = try files.contentsOfDirectory(at: base.appending(path: "Replaced Games"), includingPropertiesForKeys: nil)
        precondition(backups.count == 1)
        let old = try Data(contentsOf: backups[0].appending(path: "save0.hp1sav"))
        let image = try Data(contentsOf: backups[0].appending(path: "Save0.bmp"))
        precondition(old == Data([2]) && image == Data([7, 8]))
        precondition(files.fileExists(atPath: backups[0].appending(path: "cache").path))
        precondition(slots.filter(\.saved).map(\.id) == [1, 3, 4, 5, 6])
        print("Six slots, New, Load, overwrite protection and archive passed")

        let ini = base.appending(path: "HPEngineData/Default.ini")
        var options = try ChamberOptions(file: ini)
        options.effects = 0.42
        options.music = 0.16
        options.mute = true
        try options.save(.sound, file: ini)
        let existing = try String(contentsOf: ini, encoding: .isoLatin1)
        let extra = "[hpengine]\r\n; Café\r\nVISUALMODE=Enhanced\r\nMod=A\r\nMod=B\r\n"
        try (existing + extra).write(to: ini, atomically: true, encoding: .isoLatin1)
        options.enhanced = false
        options.brightness = 0.64
        options.fullscreen = false
        options.windowWidth = 1024
        options.windowHeight = 768
        options.effects = 1 // unrelated changes should be discarded
        try options.save(.video, file: ini)
        options.usePad = false
        options.padSpeed = 87
        try options.save(.joystick, file: ini)
        let saved = try ChamberOptions(file: ini)
        precondition(!saved.enhanced && !saved.fullscreen && saved.brightness == 0.64)
        precondition(saved.windowWidth == 1024 && saved.windowHeight == 768)
        precondition(saved.mute && saved.effects == 0.42 && saved.music == 0.16)
        precondition(!saved.usePad && saved.padSpeed == 87)
        let text = try String(contentsOf: ini, encoding: .isoLatin1)
        precondition(text.contains("; Café") && text.contains("Mod=A\nMod=B") && !text.contains("VISUALMODE=Enhanced"))
        print("Sound, video, joystick, case-insensitive overlay and unrelated entries passed")
    }
}
