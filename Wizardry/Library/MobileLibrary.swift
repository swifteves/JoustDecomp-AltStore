#if os(iOS)
import SwiftUI

// SDL_RunApp already owns UIApplicationMain. Present the library inside its
// scene and return the chosen volume to SDL on the same main thread.
@MainActor @_cdecl("collection_choose")
public func chooseVolume(_ slotNumber: UnsafeMutablePointer<Int32>, _ importer: @escaping @convention(c) (Int32, UnsafePointer<CChar>, UnsafePointer<CChar>, UnsafeMutablePointer<CChar>) -> Int32) -> Int32 {
    SourceGames.importer = importer
    // SDL can call us before the first scene is ready, or while the app
    // is backgrounded after Quit. Only the shelf can select a game.
    func foregroundScene() -> UIWindowScene? {
        UIApplication.shared.connectedScenes.compactMap { $0 as? UIWindowScene }
            .first { $0.activationState == .foregroundActive }
    }
    var ready = foregroundScene()
    while ready == nil {
        autoreleasepool { RunLoop.main.run(until: Date(timeIntervalSinceNow: 0.03)) }
        ready = foregroundScene()
    }
    guard let scene = ready else { return 0 }
    let window = UIWindow(windowScene: scene)
    var chosen: Volume?
    let host = UIHostingController(rootView: Shelf { volume, slot in
        if let slot { slotNumber.pointee = Int32(slot.id) }
        chosen = volume
    })
    window.rootViewController = host
    window.makeKeyAndVisible()
    while chosen == nil {
        autoreleasepool {
            RunLoop.main.run(until: Date(timeIntervalSinceNow: 0.03))
        }
    }
    window.isHidden = true
    window.rootViewController = nil
    return Int32(chosen?.rawValue ?? 0)
}
#endif
