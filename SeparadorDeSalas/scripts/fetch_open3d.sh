#!/usr/bin/env bash
set -euo pipefail

# ===== Config por defecto =====
O3D_VERSION="${O3D_VERSION:-0.19.0}"        # Versión de Open3D a descargar
O3D_ABI="${O3D_ABI:-cxx11-abi}"             # cxx11-abi | pre-cxx11-abi
O3D_VARIANT="${O3D_VARIANT:-cpu}"           # cpu | cuda

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.."; pwd)"
DST_DIR="$ROOT/third_party/open3d"
PKG_DIR="$DST_DIR/pkg"

mkdir -p "$DST_DIR"
cd "$DST_DIR"

if [ "$O3D_VARIANT" = "cuda" ]; then
  FILENAME="open3d-devel-linux-x86_64-${O3D_ABI}-cuda-${O3D_VERSION}.tar.xz"
else
  FILENAME="open3d-devel-linux-x86_64-${O3D_ABI}-${O3D_VERSION}.tar.xz"
fi

GITHUB_URL="https://github.com/isl-org/Open3D/releases/download/v${O3D_VERSION}/${FILENAME}"
SF_URL="https://sourceforge.net/projects/open3d.mirror/files/v${O3D_VERSION}/${FILENAME}/download"

echo "[open3d] Artefacto: ${FILENAME}"

# Descarga con fallback a SourceForge si GitHub falla
TMP="${FILENAME}.part"
if ! curl -fL --retry 3 -o "$TMP" "$GITHUB_URL"; then
  echo "[open3d] GitHub falló; intentando mirror SourceForge..."
  curl -fL --retry 3 -o "$TMP" "$SF_URL"
fi

# Limpia versión anterior y extrae
rm -rf "$PKG_DIR" ./__tmp_extract
mkdir -p ./__tmp_extract
tar -xJf "$TMP" -C ./__tmp_extract
rm -f "$TMP"

# Normaliza a ./pkg
SUBDIR="$(find ./__tmp_extract -maxdepth 1 -mindepth 1 -type d | head -n1)"
if [ -z "${SUBDIR:-}" ]; then
  echo "[open3d] ERROR: no se pudo detectar el directorio extraído." >&2
  exit 1
fi
mv "$SUBDIR" "$PKG_DIR"
rmdir ./__tmp_extract 2>/dev/null || true

CFG="$PKG_DIR/lib/cmake/Open3D/Open3DConfig.cmake"
if [ ! -f "$CFG" ]; then
  echo "[open3d] ERROR: no se encontró Open3DConfig.cmake en $CFG" >&2
  exit 1
fi

echo "[open3d] OK -> $CFG"
