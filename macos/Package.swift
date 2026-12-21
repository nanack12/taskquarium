// swift-tools-version:5.7
import PackageDescription

let package = Package(
    name: "Taskquarium",
    platforms: [.macOS(.v13)],
    targets: [
        .executableTarget(
            name: "Taskquarium",
            resources: [.copy("Resources/Art")]
        )
    ]
)
