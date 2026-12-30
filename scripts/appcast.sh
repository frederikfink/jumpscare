#!/bin/sh
# Writes the signed feed the app reads to find updates: scripts/appcast.sh <dmg> <feed>
set -eu
tool=.build/apple/artifacts/sparkle/Sparkle/bin/sign_update
key="${JUMPSCARE_KEYS:-$HOME/.config/jumpscare-release}/update.key"
repo=https://github.com/frederikfink/jumpscare
version=$(plutil -extract CFBundleShortVersionString raw Info.plist)
build=$(plutil -extract CFBundleVersion raw Info.plist)
system=$(plutil -extract LSMinimumSystemVersion raw Info.plist)
id=$(plutil -extract CFBundleIdentifier raw Info.plist)

cat > "$2" <<XML
<?xml version="1.0" encoding="utf-8"?>
<rss version="2.0" xmlns:sparkle="http://www.andymatuschak.org/xml-namespaces/sparkle">
<channel>
<title>Jumpscare</title>
<sparkle:bundleIdentifier>$id</sparkle:bundleIdentifier>
<item>
<title>$version</title>
<link>$repo/releases/tag/v$version</link>
<sparkle:version>$build</sparkle:version>
<sparkle:shortVersionString>$version</sparkle:shortVersionString>
<sparkle:minimumSystemVersion>$system</sparkle:minimumSystemVersion>
<enclosure url="${DOWNLOAD:-$repo/releases/download/v$version/Jumpscare.dmg}" type="application/octet-stream" $($tool --ed-key-file "$key" "$1") />
</item>
</channel>
</rss>
XML
$tool --ed-key-file "$key" "$2"
