import SwiftUI

// Matches Difficulty in HeroMode.cs. The original empty slot marker means Hero.
enum GameDifficulty: Int32, CaseIterable {
    case normal = 0, hero, auror

    var title: String {
        switch self {
        case .normal: "Normal"
        case .hero: "Hero"
        case .auror: "Auror"
        }
    }

    var summary: String {
        switch self {
        case .normal: "Original combat and healing."
        case .hero: "Tougher enemies, up to 5 extra damage per hit and 20% less healing from frogs."
        case .auror: "The hardest fights, up to 10 extra damage per hit and 40% less healing from frogs."
        }
    }

    static func read(_ file: URL) throws -> Self {
        guard FileManager.default.fileExists(atPath: file.path) else { return .normal }
        return try Data(contentsOf: file) == Data("auror".utf8) ? .auror : .hero
    }

    func write(_ file: URL) throws {
        if self == .normal {
            if FileManager.default.fileExists(atPath: file.path) { try FileManager.default.removeItem(at: file) }
        } else {
            try FileManager.default.createDirectory(at: file.deletingLastPathComponent(), withIntermediateDirectories: true)
            try (self == .auror ? Data("auror".utf8) : Data()).write(to: file, options: .atomic)
        }
    }

    // Bits 0–11 are session tools. The save slot is in bits 16 and up.
    static func from(flags: Int32) -> Self {
        Self(rawValue: (flags >> 12) & 3) ?? .normal
    }

    func applying(to flags: Int32) -> Int32 {
        (flags & ~(3 << 12)) | (rawValue << 12)
    }
}

struct DifficultyPicker: View {
    let label: String
    @Binding var mode: GameDifficulty

    var body: some View {
        Picker(label, selection: $mode) {
            ForEach(GameDifficulty.allCases, id: \.self) { level in
                Text(level.title).tag(level)
            }
        }
        .pickerStyle(.segmented)
        .accessibilityLabel(label)
    }
}
