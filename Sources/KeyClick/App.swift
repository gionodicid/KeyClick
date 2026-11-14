import AppKit
import Carbon
import ApplicationServices
import ServiceManagement

@main
@MainActor
final class AppDelegate: NSObject, NSApplicationDelegate, NSMenuDelegate {
    static func main() {
        let app = NSApplication.shared
        let delegate = AppDelegate()
        app.delegate = delegate
        app.setActivationPolicy(.accessory)
        app.run()
    }

    private let defaults = UserDefaults.standard
    private let sound = SoundEngine()
    private var statusItem: NSStatusItem!
    private var monitor: Any?
    private var secureTimer: Timer?
    private var lastModifiers: UInt = 0
    private var trustTimer: Timer?

    private var enabled: Bool {
        get { defaults.object(forKey: "enabled") as? Bool ?? true }
        set { defaults.set(newValue, forKey: "enabled"); updateIcon() }
    }
    private var mouseSounds: Bool {
        get { defaults.object(forKey: "mouseSounds") as? Bool ?? true }
        set { defaults.set(newValue, forKey: "mouseSounds") }
    }
    private var profile: SoundProfile {
        get { SoundProfile(rawValue: defaults.string(forKey: "profile") ?? "") ?? .clicky }
        set { defaults.set(newValue.rawValue, forKey: "profile") }
    }

    func applicationDidFinishLaunching(_ notification: Notification) {
        sound.volume = defaults.object(forKey: "volume") as? Float ?? 0.6

        statusItem = NSStatusBar.system.statusItem(withLength: NSStatusItem.squareLength)
        let menu = NSMenu()
        menu.delegate = self
        statusItem.menu = menu
        updateIcon()

        // Open at login by default, once. The menu toggle can turn it off afterwards.
        if !defaults.bool(forKey: "loginItemConfigured") {
            try? SMAppService.mainApp.register()
            defaults.set(true, forKey: "loginItemConfigured")
        }

        startMonitoring(prompt: true)
    }

    // MARK: Keyboard

    /// Listening to keys in other apps needs Accessibility access. Until it's granted, keep checking.
    private func startMonitoring(prompt: Bool) {
        let options = ["AXTrustedCheckOptionPrompt": prompt] as CFDictionary
        guard AXIsProcessTrustedWithOptions(options) else {
            trustTimer?.invalidate()
            trustTimer = Timer.scheduledTimer(withTimeInterval: 2, repeats: true) { [weak self] _ in
                MainActor.assumeIsolated {
                    if AXIsProcessTrusted() {
                        self?.trustTimer?.invalidate()
                        self?.startMonitoring(prompt: false)
                    }
                }
            }
            updateIcon()
            return
        }
        if let monitor { NSEvent.removeMonitor(monitor) }
        let mask: NSEvent.EventTypeMask = [.keyDown, .flagsChanged, .leftMouseDown, .rightMouseDown, .otherMouseDown]
        monitor = NSEvent.addGlobalMonitorForEvents(matching: mask) { [weak self] event in
            let type = event.type
            let code = event.keyCode
            let flags = event.modifierFlags.intersection(.deviceIndependentFlagsMask).rawValue
            MainActor.assumeIsolated { self?.handle(type: type, code: code, flags: flags) }
        }
        // Secure Input (password fields) hides keys from every app; watch it so the icon can say so.
        secureTimer?.invalidate()
        secureTimer = Timer.scheduledTimer(withTimeInterval: 2, repeats: true) { [weak self] _ in
            MainActor.assumeIsolated { self?.updateIcon() }
        }
        updateIcon()
    }

    private func handle(type: NSEvent.EventType, code: UInt16, flags: UInt) {
        guard enabled else { return }
        switch type {
        case .keyDown:
            // space, return, delete, tab, keypad enter get the deeper "big key" sound
            let bigKeys: Set<UInt16> = [49, 36, 51, 48, 76]
            sound.play(profile, bigKey: bigKeys.contains(code))
        case .flagsChanged:
            // shift, ⌘, ⌥, ⌃, fn: sound on press, not on release
            let pressed = flags.nonzeroBitCount > lastModifiers.nonzeroBitCount
            lastModifiers = flags
            if pressed { sound.play(profile, bigKey: false) }
        default:
            if mouseSounds { sound.play(profile, bigKey: false) }
        }
    }

    /// The app holding Secure Input on, read from the window server's session info.
    private func secureInputOwner() -> String? {
        let task = Process()
        task.executableURL = URL(fileURLWithPath: "/usr/sbin/ioreg")
        task.arguments = ["-l", "-w", "0", "-d", "1"]
        let pipe = Pipe()
        task.standardOutput = pipe
        guard (try? task.run()) != nil else { return nil }
        let out = String(decoding: pipe.fileHandleForReading.readDataToEndOfFile(), as: UTF8.self)
        guard let r = out.range(of: #"kCGSSessionSecureInputPID"=(\d+)"#, options: .regularExpression),
              let pid = Int32(out[r].split(separator: "=").last ?? "") else { return nil }
        return NSRunningApplication(processIdentifier: pid)?.localizedName ?? "pid \(pid)"
    }

    // MARK: Menu bar

    private func updateIcon() {
        guard let button = statusItem?.button else { return }
        let symbol = !AXIsProcessTrusted() ? "keyboard.badge.exclamationmark"
            : IsSecureEventInputEnabled() ? "lock.fill"
            : enabled ? "keyboard.fill" : "keyboard"
        button.image = NSImage(systemSymbolName: symbol, accessibilityDescription: "KeyClick")
        button.appearsDisabled = !enabled
    }

    /// Rebuilt every time it opens, so checkmarks and permission state are always current.
    func menuNeedsUpdate(_ menu: NSMenu) {
        sound.restart()   // opening the menu also revives audio if it ever went silent
        menu.removeAllItems()

        if !AXIsProcessTrusted() {
            menu.addItem(item("⚠︎ Allow keyboard access…", #selector(openAccessibility)))
            menu.addItem(.separator())
        }
        if IsSecureEventInputEnabled() {
            let owner = secureInputOwner().map { " by \($0)" } ?? ""
            let info = NSMenuItem(title: "🔒 Typing hidden by Secure Input\(owner)", action: nil, keyEquivalent: "")
            info.isEnabled = false
            menu.addItem(info)
            let hint = NSMenuItem(title: "Leave the password field or quit that app", action: nil, keyEquivalent: "")
            hint.isEnabled = false
            hint.indentationLevel = 1
            menu.addItem(hint)
            menu.addItem(.separator())
        }

        let toggle = item("Key sounds", #selector(toggleEnabled), key: "k")
        toggle.state = enabled ? .on : .off
        menu.addItem(toggle)
        let mouse = item("Mouse & trackpad clicks", #selector(toggleMouse), key: "m")
        mouse.state = mouseSounds ? .on : .off
        menu.addItem(mouse)
        menu.addItem(.separator())

        let header = NSMenuItem(title: "Sound", action: nil, keyEquivalent: "")
        header.isEnabled = false
        menu.addItem(header)
        for (index, p) in SoundProfile.allCases.enumerated() {
            let i = item(p.title, #selector(chooseProfile(_:)), key: "\(index + 1)")
            i.representedObject = p.rawValue
            i.state = p == profile ? .on : .off
            i.indentationLevel = 1
            menu.addItem(i)
        }

        menu.addItem(.separator())
        menu.addItem(volumeItem())
        menu.addItem(.separator())

        let login = item("Open at login", #selector(toggleLogin))
        login.state = SMAppService.mainApp.status == .enabled ? .on : .off
        menu.addItem(login)
        menu.addItem(item("Quit KeyClick", #selector(quit), key: "q"))
    }

    private func item(_ title: String, _ action: Selector, key: String = "") -> NSMenuItem {
        let i = NSMenuItem(title: title, action: action, keyEquivalent: key)
        i.target = self
        return i
    }

    private func volumeItem() -> NSMenuItem {
        let view = NSView(frame: NSRect(x: 0, y: 0, width: 220, height: 30))
        let icon = NSImageView(frame: NSRect(x: 18, y: 7, width: 16, height: 16))
        icon.image = NSImage(systemSymbolName: "speaker.wave.2.fill", accessibilityDescription: "Volume")
        icon.contentTintColor = .secondaryLabelColor
        let slider = NSSlider(value: Double(sound.volume), minValue: 0.25, maxValue: 1,
                              target: self, action: #selector(volumeChanged(_:)))
        slider.frame = NSRect(x: 40, y: 5, width: 165, height: 20)
        view.addSubview(icon)
        view.addSubview(slider)
        let i = NSMenuItem()
        i.view = view
        return i
    }

    // MARK: Actions

    @objc private func toggleEnabled() { enabled.toggle() }
    @objc private func toggleMouse() { mouseSounds.toggle() }

    @objc private func chooseProfile(_ sender: NSMenuItem) {
        guard let raw = sender.representedObject as? String, let p = SoundProfile(rawValue: raw) else { return }
        profile = p
        enabled = true
        sound.play(p, bigKey: false)   // preview
    }

    @objc private func volumeChanged(_ sender: NSSlider) {
        sound.volume = Float(sender.doubleValue)
        defaults.set(sound.volume, forKey: "volume")
        if NSApp.currentEvent?.type == .leftMouseUp { sound.play(profile, bigKey: false) }
    }

    @objc private func toggleLogin() {
        do {
            if SMAppService.mainApp.status == .enabled { try SMAppService.mainApp.unregister() }
            else { try SMAppService.mainApp.register() }
        } catch {
            NSLog("KeyClick: login item change failed: \(error.localizedDescription)")
        }
    }

    @objc private func openAccessibility() {
        startMonitoring(prompt: true)
        NSWorkspace.shared.open(URL(string: "x-apple.systempreferences:com.apple.preference.security?Privacy_Accessibility")!)
    }

    @objc private func quit() { NSApp.terminate(nil) }
}
