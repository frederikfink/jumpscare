#!/bin/sh
# Signs the app from the inside out: scripts/sign.sh <app> [codesign options]
# Uses the release certificate on the Mac that has it. Anywhere else it signs ad hoc, with
# the options given.
set -eu
app=$1
shift
certificate="${JUMPSCARE_KEYS:-$HOME/.config/jumpscare-release}/certificate.p12"
identity=-

if [ -f "$certificate" ]; then
	# A throwaway keychain, listed in a home folder of its own, so the real ones aren't touched.
	temp=$(mktemp -d)
	trap 'rm -rf "$temp"' EXIT
	mkdir -p "$temp/Library/Preferences"
	export HOME="$temp"
	keychain="$temp/signing.keychain"
	security create-keychain -p temporary "$keychain"
	security unlock-keychain -p temporary "$keychain"
	security import "$certificate" -k "$keychain" -P jumpscare -T /usr/bin/codesign > /dev/null
	security set-key-partition-list -S apple-tool:,apple: -s -k temporary "$keychain" > /dev/null
	security list-keychains -d user -s "$keychain"
	identity=$(security find-identity "$keychain" | awk '/Jumpscare/ { print $2; exit }')
	set --
fi

sparkle="$app/Contents/Frameworks/Sparkle.framework"
codesign --force --sign "$identity" "$sparkle/Versions/B/Autoupdate" "$sparkle/Versions/B/Updater.app"
codesign --force --sign "$identity" "$sparkle"
codesign --force --sign "$identity" "$@" "$app"
