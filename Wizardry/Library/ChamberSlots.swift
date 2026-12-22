import Foundation

struct ChamberSlot: Identifiable {
    let id: Int
    let folder: URL

    static var directory: URL {
        Volume.chamber.saveFolder
    }

    init(_ number: Int, directory: URL = Self.directory) {
        id = number
        folder = directory.appending(path: "Slot\(number)")
    }

    var saved: Bool {
        let save = folder.appending(path: "save0.hp1sav")
        return ((try? save.resourceValues(forKeys: [.fileSizeKey]).fileSize) ?? 0) > 0
    }

    var command: String {
        (saved ? "-LOADGAME=0" : "PrivetDr.unr") + " -SAVESLOT=\(id)"
    }

    // A new game must also leave behind the old map cache. Both launchers
    // detect Continue by looking for the checkpoint in the active directory.
    func startFresh(confirmed: Bool) throws {
        let files = FileManager.default
        guard files.fileExists(atPath: folder.path) else { return }
        if saved && !confirmed { throw CocoaError(.fileWriteFileExists) }
        let archive = folder.deletingLastPathComponent().deletingLastPathComponent()
            .appending(path: "Replaced Games")
        try files.createDirectory(at: archive, withIntermediateDirectories: true)
        try files.moveItem(at: folder, to: archive.appending(path: "Slot\(id)-\(UUID().uuidString)"))
    }
}
