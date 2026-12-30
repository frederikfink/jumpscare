.PHONY: app install test

APP := .build/Jumpscare.app
ID := local.jumpscare

# A fixed requirement instead of the default one, which changes with every build and
# would make macOS ask for calendar access again.
app:
	swift build -c release
	rm -rf "$(APP)"
	mkdir -p "$(APP)/Contents/MacOS"
	cp Info.plist "$(APP)/Contents/Info.plist"
	cp .build/release/Jumpscare "$(APP)/Contents/MacOS/Jumpscare"
	codesign --force --sign - --identifier $(ID) \
		--requirements '=designated => identifier "$(ID)"' "$(APP)"

# Opened with an empty environment, since the app would otherwise inherit this one, and
# a coding agent's cleanup kills whatever carries its session's variables.
install: app
	pkill -x Jumpscare || true
	while pgrep -qx Jumpscare; do sleep 0.1; done
	rm -rf "/Applications/Jumpscare.app"
	cp -R "$(APP)" /Applications/
	env -i open "/Applications/Jumpscare.app"

# Without Xcode, Swift doesn't look for the Testing library where Apple installs it.
DEV := /Library/Developer/CommandLineTools/Library/Developer
TEST_FLAGS := -Xswiftc -F$(DEV)/Frameworks -Xlinker -F$(DEV)/Frameworks \
	-Xlinker -rpath -Xlinker $(DEV)/Frameworks -Xlinker -rpath -Xlinker $(DEV)/usr/lib

test:
	swift test $(TEST_FLAGS)
