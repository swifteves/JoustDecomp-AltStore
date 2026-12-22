import SwiftUI
import AVFoundation
import ImageIO

// Load the original Help bitmaps in place. The same decoder handles the
// engine's paletted 120×90 checkpoint thumbnails on both Apple platforms.
@MainActor
enum ChamberArt {
    static var folder: URL {
        SourceGames.base.appending(path: "game2/Help")
    }

    private static var cache: [String: Image] = [:]

    static func image(at url: URL) -> Image? {
        guard let source = CGImageSourceCreateWithURL(url as CFURL, nil),
              let bitmap = CGImageSourceCreateImageAtIndex(source, 0, nil) else { return nil }
        return Image(decorative: bitmap, scale: 1)
    }

    static func bitmap(_ name: String) -> Image {
        if let image = cache[name] { return image }
        let image = image(at: folder.appending(path: name + ".bmp")) ?? Image(systemName: "rectangle.fill")
        cache[name] = image
        return image
    }

    private static var click: AVAudioPlayer?
    private static var hover: AVAudioPlayer?
    static func sound(rollover: Bool = false, volume: Double) {
        guard volume > 0 else { return }
        let name = rollover ? "Rollover\(Int.random(in: 0...1))" : "Button\(Int.random(in: 0...2))"
        guard let player = try? AVAudioPlayer(contentsOf: folder.appending(path: name + ".wav")) else { return }
        if rollover { hover = player } else { hover = nil; click = player }
        player.volume = Float(volume)
        player.play()
    }
}

struct ChamberButton: ButtonStyle {
    var thumbnail = false
    var volume: Double
    @Environment(\.isEnabled) private var enabled
    @State private var hovered = false

    func makeBody(configuration: Configuration) -> some View {
        let base = thumbnail ? "buttonThumb" : "button"
        configuration.label
            .foregroundStyle(hovered && enabled ? Color.yellow : Color.white)
            .offset(y: configuration.isPressed ? 1 : 0)
            .background {
                ChamberArt.bitmap(base + (configuration.isPressed ? "Down" : "Up"))
                    .resizable().brightness(hovered && enabled ? 0.08 : 0)
            }
            .contentShape(Rectangle())
            .opacity(enabled ? 1 : 0.55)
            .onHover { over in
                if over && !hovered && enabled { ChamberArt.sound(rollover: true, volume: volume) }
                hovered = over
            }
    }
}

struct ChamberSlider: View {
    let title: String
    @Binding var value: Double
    var range: ClosedRange<Double> = 0...1
    var step: Double = 0.01

    private var fraction: Double { (value - range.lowerBound) / (range.upperBound - range.lowerBound) }
    private var caption: String {
        range.upperBound == 1 ? "\(Int((value * 100).rounded()))%" : value.formatted(.number.precision(.fractionLength(0...2)))
    }

    private func update(_ number: Double) {
        value = min(range.upperBound, max(range.lowerBound, (number / step).rounded() * step))
    }

    var body: some View {
        HStack(spacing: 6) {
            Text(title).frame(width: 112, alignment: .leading)
            GeometryReader { proxy in
                let travel = max(1, proxy.size.width - 16)
                ZStack(alignment: .leading) {
                    ChamberArt.bitmap("HP2Slider").resizable().frame(height: 24)
                    ChamberArt.bitmap("HP2SliderKnob").resizable().frame(width: 11, height: 21)
                        .offset(x: 2.5 + travel * fraction)
                }
                .frame(height: proxy.size.height)
                .contentShape(Rectangle())
                .gesture(DragGesture(minimumDistance: 0).onChanged { drag in
                    update(range.lowerBound + (range.upperBound - range.lowerBound) * (drag.location.x - 8) / travel)
                })
            }
            Text(caption).monospacedDigit().frame(width: 48, alignment: .trailing)
        }
        .frame(height: 43)
        .accessibilityElement(children: .ignore)
        .accessibilityLabel(title)
        .accessibilityValue(caption)
        .accessibilityAdjustableAction { direction in
            update(value + (direction == .increment ? step : -step))
        }
    }
}
