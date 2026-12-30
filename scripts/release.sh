#!/bin/sh
# Publishes a version, which then installs itself for everyone: scripts/release.sh <version> <notes file>
# Nothing leaves this Mac before the question at the end of the checks.
set -eu
version=${1:-}
notes=${2:-}
keys="${JUMPSCARE_KEYS:-$HOME/.config/jumpscare-release}"
repo=frederikfink/jumpscare
latest="https://github.com/$repo/releases/latest/download"
app=.build/Jumpscare.app
# Installed apps look for updates in the latest release, so each one has the files of both.
files=".build/Jumpscare.dmg .build/appcast.xml .build/Jumpscare-Setup.exe .build/windows-update.txt"
temp=$(mktemp -d)
trap 'rm -rf "$temp"' EXIT

fail() {
	echo "Not released: $1" >&2
	exit 1
}

echo "$version" | grep -qE '^[0-9]+(\.[0-9]+)+$' && [ -s "$notes" ] ||
	fail "use make release VERSION=1.4 NOTES=notes.md, where the file says what's new"
[ -f "$keys/certificate.p12" ] && [ -f "$keys/update.key" ] || fail "the release keys aren't in $keys"
command -v dotnet > /dev/null && command -v makensis > /dev/null || fail "the Windows build needs brew install dotnet makensis"
[ -z "$(git status --porcelain)" ] || fail "commit your changes first"
[ "$(git branch --show-current)" = main ] || fail "switch to main first"
git fetch --quiet --tags origin
[ "$(git rev-parse HEAD)" = "$(git rev-parse origin/main)" ] || fail "main and GitHub differ, so push or pull first"
current=$(plutil -extract CFBundleShortVersionString raw Info.plist)
newest=$(printf '%s\n%s\n' "$current" "$version" | sort -V | tail -1)
[ "$version" != "$current" ] && [ "$newest" = "$version" ] || fail "$version isn't newer than $current"

# Installed apps only accept updates signed with the key they know.
public=$(echo 'import CryptoKit; import Foundation
let key = Data(base64Encoded: try String(contentsOfFile: CommandLine.arguments[1], encoding: .utf8))!
print(try Curve25519.Signing.PrivateKey(rawRepresentation: key).publicKey.rawRepresentation.base64EncodedString())' |
	swift - "$keys/update.key")
[ "$public" = "$(plutil -extract SUPublicEDKey raw Info.plist)" ] || fail "update.key doesn't match the app's SUPublicEDKey"

echo "Testing and building $version…"
make test > "$temp/log" 2>&1 || { tail -20 "$temp/log"; fail "the tests don't pass"; }
trap 'git checkout --quiet Info.plist; rm -rf "$temp"' EXIT
plutil -replace CFBundleShortVersionString -string "$version" Info.plist
plutil -replace CFBundleVersion -string "$(($(plutil -extract CFBundleVersion raw Info.plist) + 1))" Info.plist
make dmg windows > "$temp/log" 2>&1 || { tail -20 "$temp/log"; fail "the build doesn't work"; }

leaf=$(openssl x509 -in "$keys/certificate.pem" -outform DER | shasum | cut -d ' ' -f 1)
codesign --verify --deep --strict -R="certificate leaf = H\"$leaf\"" "$app" || fail "the app isn't signed with the release certificate"
lipo "$app/Contents/MacOS/Jumpscare" -verify_arch arm64 x86_64 || fail "the app doesn't run on both chips"
.build/apple/artifacts/sparkle/Sparkle/bin/sign_update --verify --ed-key-file "$keys/update.key" .build/appcast.xml ||
	fail "the update feed isn't signed correctly"
scripts/windows-update.sh "$version" .build/Jumpscare-Setup.exe .build/windows-update.txt

cp "$notes" "$temp/notes.md"
cat >> "$temp/notes.md" <<'NOTES'

---

From 1.3 on, Jumpscare installs this by itself. **To install it for the first time**, download `Jumpscare.dmg` below, open it and drag Jumpscare to Applications. It needs macOS 15 or later and runs on Apple silicon and Intel.

macOS blocks it the first time you open it, because it isn't registered with Apple. Go to System Settings → Privacy & Security, scroll down and click **Open Anyway**.

**On Windows 10 or 11**, download and open `Jumpscare-Setup.exe`. Windows warns about it, because it isn't signed with a paid certificate. Click **More info**, then **Run anyway**.
NOTES

echo
cat "$notes"
echo
printf 'Everything checks out. Publish %s? It installs itself for everyone. [y/N] ' "$version"
read -r answer || answer=
[ "$answer" = y ] || fail "you didn't answer y"

git commit --quiet -m "chore: release $version" Info.plist
trap 'rm -rf "$temp"' EXIT
git push --quiet origin main || fail "the push didn't work. The release commit is only on this Mac: undo it with git reset --hard HEAD~1"
gh release create "v$version" $files --repo "$repo" \
	--target "$(git rev-parse HEAD)" --title "Jumpscare $version" --notes-file "$temp/notes.md" --latest ||
	fail "GitHub didn't create the release. The version is already pushed: undo it with git revert HEAD, push, and try again"

# GitHub's "latest" link can take a moment to move.
echo "Checking the public download…"
for attempt in 1 2 3 4 5 6 7 8 9 10 11 12; do
	different=
	for file in $files; do
		curl -fsSL -o "$temp/public" "$latest/$(basename "$file")" && cmp -s "$temp/public" "$file" || different=$file
	done
	if [ -z "$different" ]; then
		echo "Released $version: https://github.com/$repo/releases/tag/v$version"
		exit 0
	fi
	sleep 10
done
echo "$version is published, but the public $(basename "$different") isn't the new one after two minutes. Look at https://github.com/$repo/releases" >&2
exit 1
