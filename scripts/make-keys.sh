#!/bin/sh
# Makes the two keys that prove a release is ours, once: scripts/make-keys.sh
# - certificate.p12 signs the app, so macOS sees every version as the same app and keeps
#   its calendar access.
# - update.key signs the download, so the app only installs updates we made.
# Back the folder up. Without it, people have to download the next version by hand.
set -eu
keys="$HOME/.config/jumpscare-release"
[ -e "$keys" ] && { echo "$keys already exists"; exit 1; }
umask 077
mkdir -p "$keys"
cd "$keys"

cat > certificate.cnf <<'CNF'
[req]
distinguished_name = name
x509_extensions = extensions
prompt = no
[name]
CN = Jumpscare
[extensions]
keyUsage = critical, digitalSignature
extendedKeyUsage = critical, codeSigning
basicConstraints = critical, CA:false
CNF
/usr/bin/openssl req -x509 -newkey rsa:2048 -nodes -days 7300 -config certificate.cnf \
	-keyout certificate.key -out certificate.pem 2> /dev/null
# macOS can't import a file without a password. The folder's permissions protect it.
/usr/bin/openssl pkcs12 -export -inkey certificate.key -in certificate.pem \
	-out certificate.p12 -passout pass:jumpscare
rm certificate.key certificate.cnf

echo 'import CryptoKit; import Foundation
let key = Curve25519.Signing.PrivateKey()
try key.rawRepresentation.base64EncodedString().write(toFile: "update.key", atomically: true, encoding: .utf8)
print("SUPublicEDKey for Info.plist:", key.publicKey.rawRepresentation.base64EncodedString())' | swift -
chmod 600 update.key
