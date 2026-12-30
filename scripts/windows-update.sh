#!/bin/sh
# Writes the signed feed the Windows app reads to find updates: scripts/windows-update.sh <version> <setup.exe> <feed>
# A signature on the first line, and the JSON it signs on the second.
set -eu
key="${JUMPSCARE_KEYS:-$HOME/.config/jumpscare-release}/update.key"
url="${WINDOWS_DOWNLOAD:-https://github.com/frederikfink/jumpscare/releases/download/v$1/Jumpscare-Setup.exe}"
hash=$(shasum -a 256 "$2" | cut -d ' ' -f 1)
json="{\"version\":\"$1\",\"url\":\"$url\",\"sha256\":\"$hash\"}"
signature=$(echo 'import CryptoKit; import Foundation
let key = try Curve25519.Signing.PrivateKey(
    rawRepresentation: Data(base64Encoded: try String(contentsOfFile: CommandLine.arguments[1], encoding: .utf8))!)
print(try key.signature(for: Data(CommandLine.arguments[2].utf8)).base64EncodedString())' | swift - "$key" "$json")
printf '%s\n%s' "$signature" "$json" > "$3"
