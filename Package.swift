// swift-tools-version: 6.2
import PackageDescription

let package = Package(
    name: "KeyClick",
    platforms: [.macOS(.v26)],
    targets: [
        .executableTarget(
            name: "KeyClick",
            path: "Sources/KeyClick"
        )
    ]
)
