.PHONY: test

# Without Xcode, Swift doesn't look for the Testing library where Apple installs it.
DEV := /Library/Developer/CommandLineTools/Library/Developer
TEST_FLAGS := -Xswiftc -F$(DEV)/Frameworks -Xlinker -F$(DEV)/Frameworks \
	-Xlinker -rpath -Xlinker $(DEV)/Frameworks -Xlinker -rpath -Xlinker $(DEV)/usr/lib

test:
	swift test $(TEST_FLAGS)
