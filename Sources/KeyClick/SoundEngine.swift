import AVFoundation
import AppKit

/// The sound profiles. Every sound is synthesized at launch, so the app ships no audio files.
enum SoundProfile: String, CaseIterable, Identifiable {
    case clicky, thock, typewriter, soft, bubble

    var id: String { rawValue }

    var title: String {
        switch self {
        case .clicky: "Clicky (blue switch)"
        case .thock: "Thock (deep)"
        case .typewriter: "Typewriter"
        case .soft: "Soft (laptop)"
        case .bubble: "Bubble pop"
        }
    }
}

/// Plays short key sounds with low latency through a pool of player nodes.
@MainActor
final class SoundEngine {
    private let engine = AVAudioEngine()
    private let format = AVAudioFormat(standardFormatWithSampleRate: 44_100, channels: 1)!
    private var players: [AVAudioPlayerNode] = []
    private var next = 0
    private var lastPlay = Date()
    /// profile -> (normal key variants, big key variants)
    private var buffers: [SoundProfile: (normal: [AVAudioPCMBuffer], big: [AVAudioPCMBuffer])] = [:]

    var volume: Float {
        get { engine.mainMixerNode.outputVolume }
        set { engine.mainMixerNode.outputVolume = newValue }
    }

    init() {
        for _ in 0..<10 {
            let node = AVAudioPlayerNode()
            engine.attach(node)
            engine.connect(node, to: engine.mainMixerNode, format: format)
            players.append(node)
        }
        for profile in SoundProfile.allCases {
            let normal = (0..<4).map { Synth.render(profile, variant: $0, big: false, format: format) }
            let big = (0..<2).map { Synth.render(profile, variant: $0, big: true, format: format) }
            buffers[profile] = (normal, big)
        }
        NotificationCenter.default.addObserver(
            forName: .AVAudioEngineConfigurationChange, object: engine, queue: .main
        ) { [weak self] _ in
            MainActor.assumeIsolated { self?.restart() }
        }
        // Display sleep, screen lock and system wake can all silence the output.
        for name in [NSWorkspace.screensDidWakeNotification, NSWorkspace.sessionDidBecomeActiveNotification] {
            NSWorkspace.shared.notificationCenter.addObserver(forName: name, object: nil, queue: .main) { [weak self] _ in
                MainActor.assumeIsolated { self?.restart() }
            }
        }
        DistributedNotificationCenter.default().addObserver(
            forName: .init("com.apple.screenIsUnlocked"), object: nil, queue: .main
        ) { [weak self] _ in
            MainActor.assumeIsolated { self?.restart() }
        }
        // Sleep/wake can leave the engine "running" but silent, so rebuild it on wake too.
        NSWorkspace.shared.notificationCenter.addObserver(
            forName: NSWorkspace.didWakeNotification, object: nil, queue: .main
        ) { [weak self] _ in
            MainActor.assumeIsolated { self?.restart() }
        }
        start()
    }

    /// Fully resets the graph after the output device changes (headphones, AirPods, display, wake).
    func restart() {
        players.forEach { $0.stop() }
        engine.stop()
        engine.reset()
        for node in players {
            engine.connect(node, to: engine.mainMixerNode, format: format)
        }
        start()
    }

    private func start() {
        guard !engine.isRunning else { return }
        do { try engine.start() } catch { NSLog("KeyClick: audio engine failed: \(error)") }
    }

    func play(_ profile: SoundProfile, bigKey: Bool) {
        // After a pause macOS can idle the audio output and leave the engine "running" but silent.
        // Rebuilding takes a few ms, so do it on the first key after 20s of quiet.
        if Date().timeIntervalSince(lastPlay) > 20 { restart() } else { start() }
        lastPlay = Date()
        guard let set = buffers[profile] else { return }
        let pool = bigKey ? set.big : set.normal
        guard let buffer = pool.randomElement() else { return }
        let node = players[next]
        next = (next + 1) % players.count
        node.scheduleBuffer(buffer, at: nil, options: .interrupts)
        if !node.isPlaying { node.play() }
    }
}

/// Procedural key sounds: filtered noise transients plus decaying tones.
private enum Synth {
    static func render(_ profile: SoundProfile, variant: Int, big: Bool, format: AVAudioFormat) -> AVAudioPCMBuffer {
        let sr = Float(format.sampleRate)
        var rng = SystemRandomNumberGenerator()
        // Small per-variant detune so repeated keys don't sound identical.
        let detune = 1 + Float(variant) * 0.035 - 0.05
        let pitch = (big ? 0.78 : 1.0) * detune
        let length = big ? 0.12 : 0.09
        let frames = AVAudioFrameCount(Double(sr) * length)
        let buffer = AVAudioPCMBuffer(pcmFormat: format, frameCapacity: frames)!
        buffer.frameLength = frames
        let out = buffer.floatChannelData![0]

        var lp: Float = 0   // one-pole low-pass state
        var hpPrev: Float = 0, hpOut: Float = 0
        var phase: Float = 0

        for i in 0..<Int(frames) {
            let t = Float(i) / sr
            let noise = Float.random(in: -1...1, using: &rng)
            func tone(_ f: Float, _ decay: Float) -> Float { sin(2 * .pi * f * pitch * t) * exp(-t / decay) }
            var s: Float = 0

            switch profile {
            case .clicky:
                // high-passed click + crisp ping + a little body, then a second "click" (switch bottom-out)
                hpOut = 0.85 * (hpOut + noise - hpPrev); hpPrev = noise
                s += hpOut * exp(-t / 0.0025) * 0.9
                s += tone(3800, 0.006) * 0.35
                s += tone(190, 0.02) * 0.5
                let t2 = t - 0.018
                if t2 > 0 { s += hpOut * exp(-t2 / 0.003) * 0.5 + sin(2 * .pi * 2600 * pitch * t2) * exp(-t2 / 0.008) * 0.2 }
            case .thock:
                lp += 0.12 * (noise - lp)
                s += lp * exp(-t / 0.012) * 2.2
                s += tone(115 - 40 * t, 0.035) * 0.9
                s += tone(420, 0.01) * 0.25
            case .typewriter:
                hpOut = 0.9 * (hpOut + noise - hpPrev); hpPrev = noise
                s += hpOut * exp(-t / 0.0015) * 1.0
                s += tone(2350, 0.03) * 0.22 + tone(3700, 0.02) * 0.15
                s += tone(160, 0.03) * 0.6
            case .soft:
                lp += 0.25 * (noise - lp)
                s += lp * exp(-t / 0.008) * 1.4
                s += tone(260, 0.012) * 0.25
            case .bubble:
                let f = 1100 * exp(-t / 0.02) + 350
                phase += 2 * .pi * f * pitch / sr
                s += sin(phase) * exp(-t / 0.025) * 0.8
            }
            // 1ms fade-in to avoid a DC pop
            out[i] = s * min(1, t / 0.001) * 0.6
        }
        return buffer
    }
}
