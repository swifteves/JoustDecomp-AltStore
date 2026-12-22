import Foundation

enum SourceGames {
    static var base: URL {
        #if os(macOS)
        let adjacent = Bundle.main.bundleURL.deletingLastPathComponent()
        if ["game","game2","game3"].contains(where: { FileManager.default.fileExists(atPath: adjacent.appending(path: $0).path) }) {
            return adjacent
        }
        return URL.applicationSupportDirectory.appending(path: "Potter Collection")
        #else
        return URL.documentsDirectory
        #endif
    }

    static var classicAvailable: Bool {
        FileManager.default.fileExists(atPath: base.appending(path: "game2/System/HPModels.u").path)
            || FileManager.default.fileExists(atPath: base.appending(path: "HP3Data/Mods/ClassicHarry.bin").path)
    }

    #if os(iOS)
    typealias Callback = @convention(c) (Int32, UnsafePointer<CChar>, UnsafePointer<CChar>, UnsafeMutablePointer<CChar>) -> Int32
    @MainActor static var importer: Callback?
    #endif

    struct Failure: LocalizedError {
        let errorDescription: String?
        init(_ text: String) { errorDescription = text }
    }

    @MainActor static func run(_ operation: Int = 0, source: URL? = nil) async throws -> Int {
        #if os(iOS)
        let callback = importer
        #endif
        let parent = base.path
        return try await Task.detached(priority: .userInitiated) {
            let scoped = source?.startAccessingSecurityScopedResource() ?? false
            defer { if scoped { source?.stopAccessingSecurityScopedResource() } }
            let path = source?.path ?? ""
            #if os(macOS)
            let task = Process()
            task.executableURL = Bundle.main.resourceURL?.appending(path: "HP3/HPEngine")
            task.arguments = ["--collection-source", String(operation), parent, path]
            let pipe = Pipe()
            task.standardError = pipe
            try task.run()
            let message = String(decoding: pipe.fileHandleForReading.readDataToEndOfFile(), as: UTF8.self)
            task.waitUntilExit()
            guard task.terminationReason == .exit else { throw Failure("The file check stopped unexpectedly.") }
            let status = task.terminationStatus
            #else
            guard let callback else { throw Failure("The source importer is unavailable.") }
            var bytes = [CChar](repeating: 0, count: 1024)
            let status = callback(Int32(operation), parent, path, &bytes)
            let message = bytes.withUnsafeBufferPointer { String(cString: $0.baseAddress!) }
            #endif
            guard (0...7).contains(status) else {
                throw Failure(message.isEmpty ? "Choose an installed PC game folder or a ZIP of that folder." : message)
            }
            return Int(status)
        }.value
    }
}
