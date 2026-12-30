// swift-tools-version: 6.2
import PackageDescription

let package = Package(
    name: "HeadsUp",
    platforms: [.macOS(.v15)],
    targets: [
        .executableTarget(name: "HeadsUp"),
        .testTarget(name: "HeadsUpTests", dependencies: ["HeadsUp"]),
    ]
)
