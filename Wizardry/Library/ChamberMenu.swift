import SwiftUI

struct ChamberMenu: View {
    enum Page: Equatable {
        case main, new, load, options, edit(ChamberOptions.Page)

        var title: String {
            switch self {
            case .main: "Main Menu"
            case .new: "New Game"
            case .load: "Loading Game"
            case .options: "Options"
            case .edit(.video): "Video Options"
            case .edit(.sound): "Sound Options"
            case .edit(.joystick): "Joystick Options"
            }
        }

        var instructions: String {
            switch self {
            case .main: "To Play Harry Potter click on New Game or Load Game. Click on Options for Video, Sound and Joystick options."
            case .new: "Start a NEW game by clicking on the slot you wish to use."
            case .load: "Load a game by clicking on a previously used slot."
            case .options: "Choose Video, Sound or Joystick options."
            case .edit(.video):
                #if os(macOS)
                "Choose the desired graphics and resolution for the game to use."
                #else
                "Choose graphics and brightness for the game."
                #endif
            case .edit(.sound): "Choose your desired sound options."
            case .edit(.joystick):
                #if os(iOS)
                "Touch settings apply to all three games. Gamepad settings apply to Chamber of Secrets."
                #else
                "Adjust the gamepad's right stick to change how quickly Harry turns."
                #endif
            }
        }
    }

    let exit: () -> Void
    let play: (ChamberSlot) -> Void
    @State var page: Page = .main
    @State private var options = (try? ChamberOptions(file: ChamberOptions.file)) ?? ChamberOptions()
    @State private var replace: ChamberSlot?
    @State private var error: String?
    private let slots = (1...6).map { ChamberSlot($0) }
    private var volume: Double { options.mute ? 0 : options.effects }

    var body: some View {
        GeometryReader { proxy in
            let size = proxy.size
            // The Duo has 432pt of usable height in landscape. At 420pt
            // the classic 64px buttons still have a 48pt touch target.
            let wide = size.height < 420 && size.width > size.height
            let canvas = wide ? CGSize(width: 720, height: 360) : CGSize(width: 480, height: 556)
            let scale = min(size.width / canvas.width, size.height / canvas.height)
            ZStack {
                if wide {
                    // Split the artwork and buttons on short displays so every
                    // slot stays reachable without scrolling past the logo.
                    artwork.frame(width: 344, height: 295).position(x: 172, y: 161)
                    if page != .main && page != .options {
                        heading.position(x: 172, y: 177)
                    }
                    instructions.frame(width: 290).position(x: 172, y: 238)
                    content(wide: true).frame(width: 366, height: 240).position(x: 528, y: 133)
                    navigation(wide: true).position(x: 528, y: 299)
                } else {
                    // Window.dll dialog 152 and child pages 162, 163 and 165.
                    // 320 × 342 Windows dialog units at the bitmap's 480px width.
                    artwork.frame(width: 480, height: 412).position(x: 240, y: 206)
                    if case .edit = page {
                        heading.frame(width: 408, alignment: .leading).position(x: 240, y: 208)
                    }
                    content(wide: false).frame(width: 410, height: 202).position(x: 240, y: 301)
                    navigation(wide: false).position(x: 240, y: 442)
                    instructions.frame(width: 408, height: 44, alignment: .topLeading).position(x: 240, y: 512)
                }
            }
            .font(dialogFont(size: wide ? 14 : max(10.65, 10.5 / scale)))
            .frame(width: canvas.width, height: canvas.height)
            .scaleEffect(scale)
            .frame(width: size.width, height: size.height)
        }
        .foregroundStyle(.white)
        .background(Color(red: 0.05, green: 0.043, blue: 0.043).ignoresSafeArea())
        .preferredColorScheme(.dark)
        .alert("Replace Game", isPresented: Binding(get: { replace != nil },
            set: { if !$0 { replace = nil } }), presenting: replace) { slot in
            Button("No", role: .cancel) {}
            Button("Yes", role: .destructive) { start(slot, confirmed: true) }
        } message: { slot in
            Text("Are you sure you want to replace the game in slot \(slot.id)? The old slot will be backed up in Replaced Games.")
        }
        .alert("Chamber of Secrets", isPresented: Binding(get: { error != nil },
            set: { if !$0 { error = nil } })) { Button("OK") {} } message: { Text(error ?? "") }
    }

    // The Win32 templates specify 8pt MS Sans Serif / MS Shell Dlg at
    // 96 dpi. Helvetica has nearly identical advances on iOS.
    private func dialogFont(size: CGFloat) -> Font {
        #if os(macOS)
        .custom("MicrosoftSansSerif", fixedSize: size)
        #else
        .custom("Helvetica", fixedSize: size)
        #endif
    }

    private var artwork: some View {
        ChamberArt.bitmap("Background").resizable().accessibilityHidden(true)
    }

    private var heading: some View {
        Text(page.title).accessibilityAddTraits(.isHeader)
    }

    private var instructions: some View {
        Text(page == .load && !slots.contains(where: \.saved) ? "No saved games yet. Choose New Game to start." : page.instructions)
            .multilineTextAlignment(.leading).fixedSize(horizontal: false, vertical: true)
    }

    private func button(_ label: String, action: @escaping () -> Void) -> some View {
        Button {
            ChamberArt.sound(volume: volume)
            action()
        } label: {
            Text(label).frame(width: 128, height: 64)
        }
        .buttonStyle(ChamberButton(volume: volume))
    }

    private func navigation(wide: Bool) -> some View {
        HStack(spacing: 32) {
            if !wide && page == .main { Color.clear.frame(width: 128, height: 64) }
            button(page == .main ? "Quit" : "Back") {
                switch page {
                case .main: exit()
                case .edit: edit(nil)
                default: page = .main
                }
            }.keyboardShortcut(.cancelAction)
            if case .edit(let group) = page {
                button("OK") {
                    do {
                        try options.save(group)
                        page = .options
                    } catch { self.error = error.localizedDescription }
                }.keyboardShortcut(.defaultAction)
            } else if !wide && page != .main {
                Color.clear.frame(width: 128, height: 64)
            }
        }
    }

    private func edit(_ group: ChamberOptions.Page?) {
        do {
            options = try ChamberOptions(file: ChamberOptions.file)
            page = group.map(Page.edit) ?? .options
        } catch {
            self.error = error.localizedDescription
            page = .options
        }
    }

    @ViewBuilder private func content(wide: Bool) -> some View {
        switch page {
        case .main, .options:
            VStack(spacing: wide ? 12 : 4) {
                if page == .main {
                    button("New Game") { page = .new }.keyboardShortcut("n", modifiers: [])
                    button("Load Game") { page = .load }.keyboardShortcut("l", modifiers: [])
                    button("Options") { page = .options }.keyboardShortcut("o", modifiers: [])
                } else {
                    button("Video") { edit(.video) }.keyboardShortcut("v", modifiers: [])
                    button("Sound") { edit(.sound) }.keyboardShortcut("s", modifiers: [])
                    button("Joystick") { edit(.joystick) }.keyboardShortcut("j", modifiers: [])
                }
            }
            .padding(.leading, wide ? 0 : 25)
            .frame(maxWidth: .infinity, alignment: wide ? .center : .leading)
        case .new, .load:
            Grid(horizontalSpacing: wide ? 9 : 19, verticalSpacing: 12) {
                ForEach(0..<2, id: \.self) { row in
                    GridRow {
                        ForEach(slots[row*3..<(row+1)*3]) { slot in
                            slotButton(slot, width: wide ? 114 : 124)
                        }
                    }
                }
            }
        case .edit(let group): settings(group)
        }
    }

    private func slotButton(_ slot: ChamberSlot, width: CGFloat) -> some View {
        let saved = slot.saved
        let label = "\(slot.id) - \(saved ? "Used" : "Empty")"
        return Button {
            ChamberArt.sound(volume: volume)
            if page == .load {
                if slot.saved { play(slot) }
            } else if slot.saved {
                replace = slot
            } else {
                start(slot, confirmed: false)
            }
        } label: {
            ZStack {
                if saved, let image = ChamberArt.image(at: slot.folder.appending(path: "Save0.bmp")) {
                    image.resizable().padding(4)
                    Text(label)
                        .frame(maxWidth: .infinity).padding(.vertical, 2)
                        .background(.black.opacity(0.72))
                        .frame(maxHeight: .infinity, alignment: .bottom).padding(5)
                } else {
                    Text(label)
                }
            }.frame(width: width, height: width * 94 / 124)
        }
        .buttonStyle(ChamberButton(thumbnail: true, volume: volume))
        .disabled(page == .load && !saved)
        .accessibilityLabel("Slot \(label)")
        .keyboardShortcut(KeyEquivalent(Character(String(slot.id))), modifiers: [])
    }

    private func start(_ slot: ChamberSlot, confirmed: Bool) {
        do {
            try slot.startFresh(confirmed: confirmed)
            play(slot)
        } catch { self.error = error.localizedDescription }
    }

    private func check(_ title: String, _ binding: Binding<Bool>, radio: Bool = false) -> some View {
        Button {
            binding.wrappedValue = radio ? true : !binding.wrappedValue
            ChamberArt.sound(volume: volume)
        } label: {
            HStack(spacing: 10) {
                if radio {
                    Circle().fill(.white).frame(width: 12, height: 12)
                        .overlay { if binding.wrappedValue { Circle().fill(.black).frame(width: 6, height: 6) } }
                } else {
                    ChamberArt.bitmap(binding.wrappedValue ? "CheckBoxOn" : "CheckBoxOff")
                        .resizable().frame(width: 14, height: 13)
                }
                Text(title)
            }
            .frame(maxWidth: .infinity, minHeight: radio && !isTouch ? 20 : 40, alignment: .leading).contentShape(Rectangle())
        }
        .buttonStyle(.plain)
        .accessibilityValue(binding.wrappedValue ? "On" : "Off")
    }

    private var isTouch: Bool {
        #if os(iOS)
        true
        #else
        false
        #endif
    }

    #if os(macOS)
    private var resolutions: some View {
        VStack(alignment: .leading, spacing: 4) {
            Text("Desired Resolution")
            VStack(spacing: 0) {
                ForEach([0, 640, 800, 1024], id: \.self) { width in
                    let selected = options.fullscreen ? width == 0 :
                        width == options.windowWidth && options.windowHeight == width * 3 / 4
                    Button {
                        ChamberArt.sound(volume: volume)
                        options.fullscreen = width == 0
                        if !options.fullscreen {
                            options.windowWidth = width
                            options.windowHeight = width * 3 / 4
                        }
                    } label: {
                        Text(verbatim: width == 0 ? "Full screen (native)" : "\(width)x\(width * 3 / 4)")
                            .padding(.horizontal, 3).frame(maxWidth: .infinity, minHeight: 14, alignment: .leading)
                            .foregroundStyle(selected ? Color.white : Color.black)
                            .background(selected ? Color.blue : Color.white)
                            .contentShape(Rectangle())
                    }.buttonStyle(.plain).accessibilityAddTraits(selected ? .isSelected : [])
                }
            }.border(.gray).frame(width: 320)
        }
    }
    #endif

    private func settings(_ group: ChamberOptions.Page) -> some View {
        VStack(alignment: .leading, spacing: 3) {
            switch group {
            case .video:
                let axes = isTouch ? AnyLayout(HStackLayout()) : AnyLayout(VStackLayout(spacing: 0))
                axes {
                    check("Original Graphics", Binding(get: { !options.enhanced }, set: { options.enhanced = !$0 }), radio: true)
                    check("Improved Graphics", $options.enhanced, radio: true)
                }
                #if os(macOS)
                resolutions.padding(.top, 7)
                #endif
                ChamberSlider(title: "Brightness", value: $options.brightness, range: 0.2...1)
            case .sound:
                check("Disable all sound", $options.mute)
                ChamberSlider(title: "Sound Volume", value: $options.effects)
                ChamberSlider(title: "Music Volume", value: $options.music)
            case .joystick:
                #if os(iOS)
                ChamberSlider(title: "Touch speed", value: $options.touchSpeed, range: 0.5...4, step: 0.25)
                HStack {
                    check("Invert look", $options.invertLook)
                    check("Show controls", $options.visible)
                }
                #else
                check("Invert forward and backward", $options.invertMovement)
                #endif
                check("Enable gamepad", $options.usePad)
                ChamberSlider(title: "Stick look speed", value: $options.padSpeed, range: 12...144, step: 1)
            }
        }.frame(width: 348)
        #if os(macOS)
        .offset(x: -6, y: group == .video ? 10 : 0)
        #endif
    }
}
