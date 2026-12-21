import AppKit

enum Habitat: String, CaseIterable {
    case aquarium = "Aquarium"
    case jurassic = "Jurassic"
}

enum PetKind: String, CaseIterable {
    case Puffer, Clownfish, Axolotl, Octopus, Jellyfish, Shrimp, OceanSunfish
    case Stegosaurus, Brachiosaurus, Allosaurus, Pachycephalosaurus

    var isDinosaur: Bool {
        switch self {
        case .Stegosaurus, .Brachiosaurus, .Allosaurus, .Pachycephalosaurus: return true
        default: return false
        }
    }
    var displayName: String { self == .OceanSunfish ? "Ocean Sunfish" : rawValue }
    static func choices(for habitat: Habitat) -> [PetKind] {
        allCases.filter { $0.isDinosaur == (habitat == .jurassic) }
    }
}

/// Loads the pixel art exported from the Windows renderer (see tools/export-art.ps1).
final class ArtStore {
    static let shared = ArtStore()
    private var cache: [String: NSImage] = [:]

    func image(_ name: String) -> NSImage? {
        if let cached = cache[name] { return cached }
        guard let url = Bundle.module.url(forResource: name, withExtension: "png", subdirectory: "Art"),
              let image = NSImage(contentsOf: url) else { return nil }
        cache[name] = image
        return image
    }
    func background(_ habitat: Habitat) -> NSImage? { image(habitat == .jurassic ? "jurassic" : "aquarium") }
    func frame(_ kind: PetKind, _ index: Int) -> NSImage? { image("\(kind.rawValue)-\(index % 3)") }
    func raptor(_ index: Int) -> NSImage? { image("raptor-\(index % 3)") }
}

/// Persisted choices (UserDefaults).
enum Settings {
    static var habitat: Habitat {
        get { Habitat(rawValue: UserDefaults.standard.string(forKey: "habitat") ?? "") ?? .aquarium }
        set { UserDefaults.standard.set(newValue.rawValue, forKey: "habitat") }
    }
    static func pet(for habitat: Habitat) -> PetKind {
        let stored = UserDefaults.standard.string(forKey: "pet.\(habitat.rawValue)").flatMap(PetKind.init(rawValue:))
        return stored ?? PetKind.choices(for: habitat)[0]
    }
    static func setPet(_ kind: PetKind, for habitat: Habitat) {
        UserDefaults.standard.set(kind.rawValue, forKey: "pet.\(habitat.rawValue)")
    }
}
