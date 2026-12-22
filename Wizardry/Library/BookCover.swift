import SwiftUI

struct BookCover: View {
    let volume: Volume
    var missing = false
    let width: CGFloat

    var body: some View {
        let height = width * 1.35
        let corner = RoundedRectangle(cornerRadius: max(3, width * 0.022), style: .continuous)
        let name = "HP\(volume.rawValue)"
        #if os(iOS)
        let cover = Image(uiImage: UIImage(named: name) ?? UIImage())
        #else
        let cover = Image(nsImage: NSImage(named: name) ?? NSImage())
        #endif
        cover.resizable()
        .scaledToFit()
        .frame(height: height)
        .saturation(missing ? 0 : 1)
        .overlay { if missing { Color.gray.opacity(0.52) } }
        .clipShape(corner)
        .overlay { corner.strokeBorder(Color.gilt.opacity(0.55), lineWidth: 1) }
        .shadow(color: .black.opacity(0.65), radius: 12, y: 10)
        .frame(width: width)
        .accessibilityHidden(true)
    }
}
