import SwiftUI

enum Volume: Int, CaseIterable, Identifiable {
    case stone = 1, chamber, prisoner
    var id: Int { rawValue }
    var title: String {
        switch self {
        case .stone: "Philosopher’s\nStone"
        case .chamber: "Chamber of\nSecrets"
        case .prisoner: "Prisoner of\nAzkaban"
        }
    }
    var numeral: String { ["I", "II", "III"][rawValue - 1] }
    var color: Color {
        switch self {
        case .stone: Color(red: 0.56, green: 0.135, blue: 0.17)
        case .chamber: Color(red: 0.06, green: 0.335, blue: 0.29)
        case .prisoner: Color(red: 0.195, green: 0.25, blue: 0.46)
        }
    }
    var bit: Int { 1 << (rawValue - 1) }
    var saveFolder: URL {
        let dir = switch self {
        case .stone: "game/Save"
        case .chamber: "HP2Data/Save"
        case .prisoner: "HP3Data/HPEngineData/Save"
        }
        return SourceGames.base.appending(path: dir)
    }
}

extension Color {
    static let gilt = Color(red: 0.94, green: 0.79, blue: 0.51)
    static let paper = Color(red: 1, green: 0.945, blue: 0.815)
    static let night = Color(red: 0.034, green: 0.055, blue: 0.098)
}
