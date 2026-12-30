.PHONY: app dmg install release test windows

APP := .build/Jumpscare.app
ICON := .build/AppIcon.icns
ID := local.jumpscare
DMGBUILD := .build/venv/bin/dmgbuild
# Without the keychain, where it would look for a GitHub login it doesn't need.
SWIFT_BUILD := swift build --disable-keychain -c release

# For a Mac without the release certificate: a fixed requirement instead of the default one,
# which changes with every build and would make macOS ask for calendar access again.
REQUIREMENTS := --requirements '=designated => identifier "$(ID)"'

# Puts the app together from the program and the build folder given.
define bundle
	rm -rf "$(APP)"
	mkdir -p "$(APP)/Contents/MacOS" "$(APP)/Contents/Resources" "$(APP)/Contents/Frameworks"
	cp Info.plist "$(APP)/Contents/Info.plist"
	cp $(ICON) "$(APP)/Contents/Resources/AppIcon.icns"
	cp Resources/meet.png "$(APP)/Contents/Resources/meet.png"
	cp $(1) "$(APP)/Contents/MacOS/Jumpscare"
	cp -R $(2)/artifacts/sparkle/Sparkle/Sparkle.xcframework/macos-arm64_x86_64/Sparkle.framework \
		"$(APP)/Contents/Frameworks/"
	cp $(2)/artifacts/sparkle/Sparkle/LICENSE "$(APP)/Contents/Resources/Sparkle License.txt"
	# Only sandboxed apps need these.
	rm -rf "$(APP)/Contents/Frameworks/Sparkle.framework/XPCServices" \
		"$(APP)/Contents/Frameworks/Sparkle.framework/Versions/B/XPCServices"
	scripts/sign.sh "$(APP)" --identifier $(ID) $(REQUIREMENTS)
endef

app: $(ICON)
	$(SWIFT_BUILD)
	$(call bundle,.build/release/Jumpscare,.build)

# The download, for both Apple and Intel chips. Without the fixed requirement, since on
# someone else's Mac another app could claim it and use their calendar access.
dmg: REQUIREMENTS :=
dmg: $(ICON) $(DMGBUILD)
	$(SWIFT_BUILD) --triple arm64-apple-macosx --scratch-path .build/apple
	$(SWIFT_BUILD) --triple x86_64-apple-macosx --scratch-path .build/intel
	lipo -create -output .build/universal .build/apple/release/Jumpscare .build/intel/release/Jumpscare
	$(call bundle,.build/universal,.build/apple)
	swift scripts/dmg-background.swift .build
	$(DMGBUILD) -s scripts/dmg.py Jumpscare .build/Jumpscare.dmg
	scripts/appcast.sh .build/Jumpscare.dmg .build/appcast.xml

$(DMGBUILD):
	python3 -m venv .build/venv
	.build/venv/bin/pip install --quiet dmgbuild==2.0.0

$(ICON): scripts/icon.swift
	rm -rf .build/AppIcon.iconset
	swift scripts/icon.swift .build/AppIcon.iconset
	iconutil --convert icns --output $(ICON) .build/AppIcon.iconset

# The Windows download, built on a Mac too: brew install dotnet makensis
WINDOWS_VERSION = $(shell plutil -extract CFBundleShortVersionString raw Info.plist)
WINDOWS_SETUP := .build/Jumpscare-Setup.exe
WINDOWS_FLAGS :=

windows:
	rm -rf .build/windows
	dotnet publish windows/App -c Release -o .build/windows -p:Version=$(WINDOWS_VERSION) $(WINDOWS_FLAGS)
	# makensis crashes without a UTF-8 locale.
	LC_ALL=en_US.UTF-8 makensis -V2 -DVERSION=$(WINDOWS_VERSION) \
		-DFOUR_PART_VERSION=$$(echo $(WINDOWS_VERSION).0.0.0 | cut -d . -f 1-4) \
		-DAPP=$(CURDIR)/.build/windows/Jumpscare.exe -DOUT=$(CURDIR)/$(WINDOWS_SETUP) windows/installer.nsi

# Opened with an empty environment, since the app would otherwise inherit this one, and
# a coding agent's cleanup kills whatever carries its session's variables.
# macOS can still refuse for a moment after the old copy has quit, so it tries twice.
install: app
	pkill -x Jumpscare || true
	while pgrep -qx Jumpscare; do sleep 0.1; done
	rm -rf "/Applications/Jumpscare.app"
	cp -R "$(APP)" /Applications/
	env -i open "/Applications/Jumpscare.app" || { sleep 2; env -i open "/Applications/Jumpscare.app"; }

# make release VERSION=1.4 NOTES=notes.md
release:
	@scripts/release.sh "$(VERSION)" "$(NOTES)"

# Without Xcode, Swift doesn't look for the Testing library where Apple installs it.
DEV := /Library/Developer/CommandLineTools/Library/Developer
TEST_FLAGS := -Xswiftc -F$(DEV)/Frameworks -Xlinker -F$(DEV)/Frameworks \
	-Xlinker -rpath -Xlinker $(DEV)/Frameworks -Xlinker -rpath -Xlinker $(DEV)/usr/lib

test:
	swift test --disable-keychain $(TEST_FLAGS)
	dotnet run --project windows/Tests
