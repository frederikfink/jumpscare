import AppKit
import Testing
@testable import Jumpscare

@Suite struct MenuBarIconTests {
    @Test(arguments: MenuBarIcon.allCases, [false, true])
    func everySymbolExists(icon: MenuBarIcon, isFilled: Bool) {
        guard let symbol = icon.symbol(isFilled: isFilled) else { return }
        #expect(NSImage(systemSymbolName: symbol, accessibilityDescription: nil) != nil, "\(symbol)")
    }
}
