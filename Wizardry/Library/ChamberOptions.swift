import Foundation

// HPEngine merges this Latin-1 overlay with the install. Only edit the keys
// on the accepted page. Other settings, comments and repeated keys survive.
struct ChamberOptions {
    enum Page { case video, sound, joystick }
    private static let audio = "ALAudio.ALAudioSubsystem"
    private static let client = "WinDrv.WindowsClient"
    private static let engine = "Engine.GameEngine"
    static var file: URL {
        ChamberSlot.directory.deletingLastPathComponent().appending(path: "HPEngineData/Default.ini")
    }

    var enhanced = true
    var brightness = 0.4
    var fullscreen = true
    var windowWidth = 640
    var windowHeight = 480
    var mute = false
    var effects = 0.9
    var music = 0.53
    var usePad = true
    var padSpeed = 72.0
    var invertMovement = false
    #if os(iOS)
    var touchSpeed = UserDefaults.standard.object(forKey: "LookSpeed") as? Double ?? 2.0
    var invertLook = UserDefaults.standard.bool(forKey: "InvertLook")
    var visible = UserDefaults.standard.bool(forKey: "KeepVisible")
    #endif

    init() {}

    init(file: URL) throws {
        let ini = try Overlay(file)
        enhanced = ini.value("HPEngine", "VisualMode")?.lowercased() != "original"
        brightness = ini.number(Self.client, "Brightness", brightness, 0.2...1)
        fullscreen = ini.enabled(Self.client, "StartupFullscreen")
        windowWidth = Int(ini.number(Self.client, "WindowedViewportX", 640, 1...16384))
        windowHeight = Int(ini.number(Self.client, "WindowedViewportY", 480, 1...16384))
        mute = !ini.enabled(Self.engine, "UseSound")
        effects = ini.number(Self.audio, "SoundVolume", effects, 0...1)
        music = ini.number(Self.audio, "MusicVolume", music, 0...1)
        usePad = ini.enabled(Self.client, "UseJoystick")
        padSpeed = ini.number("HPEngine", "GamepadLookSpeed", padSpeed, 12...144)
        invertMovement = ini.enabled(Self.client, "InvertVertical", fallback: false)
    }

    func save(_ page: Page, file: URL = Self.file) throws {
        var ini = try Overlay(file)
        func flag(_ on: Bool) -> String { on ? "True" : "False" }
        func decimal(_ number: Double) -> String {
            String(format: "%.6f", locale: Locale(identifier: "en_US_POSIX"), number)
        }
        switch page {
        case .video:
            ini.set("HPEngine", "VisualMode", enhanced ? "Enhanced" : "Original")
            ini.set(Self.client, "Brightness", decimal(brightness))
            #if os(macOS)
            ini.set(Self.client, "StartupFullscreen", flag(fullscreen))
            if !fullscreen {
                ini.set(Self.client, "WindowedViewportX", String(windowWidth))
                ini.set(Self.client, "WindowedViewportY", String(windowHeight))
            }
            #endif
        case .sound:
            ini.set(Self.engine, "UseSound", flag(!mute))
            ini.set(Self.audio, "SoundVolume", decimal(effects))
            ini.set(Self.audio, "MusicVolume", decimal(music))
        case .joystick:
            ini.set(Self.client, "UseJoystick", flag(usePad))
            ini.set("HPEngine", "GamepadLookSpeed", decimal(padSpeed))
            #if os(macOS)
            ini.set(Self.client, "InvertVertical", flag(invertMovement))
            #endif
        }
        try FileManager.default.createDirectory(at: file.deletingLastPathComponent(), withIntermediateDirectories: true)
        try ini.lines.joined(separator: "\n").write(to: file, atomically: true, encoding: .isoLatin1)
        #if os(iOS)
        if page == .joystick {
            UserDefaults.standard.set(touchSpeed, forKey: "LookSpeed")
            UserDefaults.standard.set(invertLook, forKey: "InvertLook")
            UserDefaults.standard.set(visible, forKey: "KeepVisible")
        }
        #endif
    }

    private struct Overlay {
        var lines: [String] = []
        init(_ url: URL) throws {
            if FileManager.default.fileExists(atPath: url.path) {
                let text = try String(contentsOf: url, encoding: .isoLatin1)
                lines = text.replacingOccurrences(of: "\r\n", with: "\n").components(separatedBy: "\n")
            }
        }

        func section(_ name: String) -> Range<Int>? {
            guard let start = lines.firstIndex(where: {
                $0.trimmingCharacters(in: .whitespaces).lowercased() == "[\(name.lowercased())]"
            }) else { return nil }
            let rest = lines.index(after: start)..<lines.endIndex
            let end = lines[rest].firstIndex { $0.trimmingCharacters(in: .whitespaces).hasPrefix("[") }
            return rest.lowerBound..<(end ?? lines.endIndex)
        }

        func matches(_ sectionName: String, _ key: String) -> [Int] {
            guard let range = section(sectionName) else { return [] }
            return range.filter { index in
                lines[index].prefix { $0 != "=" }.trimmingCharacters(in: .whitespaces).lowercased() == key.lowercased()
            }
        }

        func value(_ name: String, _ key: String) -> String? {
            guard let index = matches(name, key).first, let split = lines[index].firstIndex(of: "=") else { return nil }
            return lines[index][split...].dropFirst().trimmingCharacters(in: .whitespaces)
        }

        func number(_ section: String, _ key: String, _ fallback: Double, _ range: ClosedRange<Double>) -> Double {
            guard let number = Double(value(section, key) ?? ""), number.isFinite else { return fallback }
            return min(range.upperBound, max(range.lowerBound, number))
        }

        func enabled(_ section: String, _ key: String, fallback: Bool = true) -> Bool {
            guard let word = value(section, key) else { return fallback }
            return ["true", "1", "yes"].contains(word.lowercased())
        }

        mutating func set(_ name: String, _ key: String, _ value: String) {
            let indexes = matches(name, key)
            let pair = "\(key)=\(value)"
            if !indexes.isEmpty {
                for index in indexes { lines[index] = pair }
            } else if let range = section(name) {
                lines.insert(pair, at: range.lowerBound)
            } else {
                lines += ["[\(name)]", pair, ""]
            }
        }
    }
}
