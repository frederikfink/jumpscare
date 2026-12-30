// swift-tools-version: 6.2
import PackageDescription

let package = Package(
    name: "Jumpscare",
    platforms: [.macOS(.v15)],
    targets: [
        .executableTarget(name: "Jumpscare"),
        .testTarget(name: "JumpscareTests", dependencies: ["Jumpscare"]),
    ]
)
