#!/usr/bin/env bash
# Build an Arch/Manjaro .pkg.tar.zst from a published Kozynax.Sdl linux folder.
# Usage: make-arch.sh <publish-dir> <version> <output-dir>
set -euo pipefail

PUBLISH_DIR="${1:?publish dir}"
VERSION="${2:?version}"
OUT_DIR="${3:?output dir}"
ARCH="${ARCH:-x86_64}"
PKG_NAME="kozynax"
PKGREL="${PKGREL:-1}"
INSTALL_ROOT="/usr/lib/${PKG_NAME}"

ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
STAGE="$(mktemp -d)"
trap 'rm -rf "$STAGE"' EXIT

mkdir -p \
  "${STAGE}${INSTALL_ROOT}" \
  "${STAGE}/usr/bin" \
  "${STAGE}/usr/share/applications" \
  "${STAGE}/usr/share/icons/hicolor" \
  "${STAGE}/usr/share/doc/${PKG_NAME}" \
  "${OUT_DIR}"

cp -a "${PUBLISH_DIR}/." "${STAGE}${INSTALL_ROOT}/"
chmod +x "${STAGE}${INSTALL_ROOT}/Kozynax.Sdl" || true
bash "${ROOT}/packaging/pack-roms.sh" "${STAGE}${INSTALL_ROOT}"
find "${STAGE}${INSTALL_ROOT}" -type f \( -name '*.pdb' -o -name '*.dll.config' -o -name createdump \) -delete

cat > "${STAGE}/usr/bin/${PKG_NAME}" <<EOF
#!/bin/sh
exec "${INSTALL_ROOT}/Kozynax.Sdl" "\$@"
EOF
chmod +x "${STAGE}/usr/bin/${PKG_NAME}"

for size in 16 32 48 64 128 256 512; do
  src="${ROOT}/icons/${size}x${size}.png"
  dest="${STAGE}/usr/share/icons/hicolor/${size}x${size}/apps"
  if [[ -f "${src}" ]]; then
    mkdir -p "${dest}"
    cp "${src}" "${dest}/${PKG_NAME}.png"
  fi
done

cat > "${STAGE}/usr/share/applications/${PKG_NAME}.desktop" <<EOF
[Desktop Entry]
Type=Application
Name=Kozynax
Comment=ZX Spectrum emulator (SDL)
Exec=${PKG_NAME}
Icon=${PKG_NAME}
Terminal=false
Categories=Game;Emulator;
StartupNotify=true
StartupWMClass=${PKG_NAME}
EOF

cp "${ROOT}/LICENSE" "${STAGE}/usr/share/doc/${PKG_NAME}/copyright"
cp "${ROOT}/README.md" "${STAGE}/usr/share/doc/${PKG_NAME}/README.md"

if ! command -v fpm >/dev/null 2>&1; then
  echo "fpm is required (gem install fpm)" >&2
  exit 1
fi
if ! command -v bsdtar >/dev/null 2>&1; then
  echo "bsdtar is required (libarchive-tools)" >&2
  exit 1
fi
if ! command -v zstd >/dev/null 2>&1; then
  echo "zstd is required" >&2
  exit 1
fi

# fpm names pacman packages: name-version-iteration-arch.pkg.tar.zst
PKG_FILE="${OUT_DIR}/${PKG_NAME}-${VERSION}-${PKGREL}-${ARCH}.pkg.tar.zst"

fpm -s dir -t pacman \
  -n "${PKG_NAME}" \
  -v "${VERSION}" \
  --iteration "${PKGREL}" \
  -a "${ARCH}" \
  --license "GPL-2.0-or-later" \
  --description "ZX Spectrum emulator virtual machine (SDL host)" \
  --url "https://github.com/kozynax/kozynax" \
  --maintainer "Kozynax maintainers" \
  --pacman-compression zstd \
  -C "${STAGE}" \
  --package "${PKG_FILE}" \
  .
