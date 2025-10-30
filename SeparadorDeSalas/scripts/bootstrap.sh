#!/usr/bin/env bash
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.."; pwd)"

echo "[bootstrap] Comprobando herramientas..."
NEED=(git cmake pkg-config curl tar xz)
MISSING=()
for c in "${NEED[@]}"; do command -v "$c" >/dev/null 2>&1 || MISSING+=("$c"); done
if ! command -v ninja >/dev/null 2>&1; then
  echo "[bootstrap] Aviso: 'ninja' no está instalado; usaré 'Unix Makefiles'."
  USE_NINJA=0
else
  USE_NINJA=1
fi
if [ ${#MISSING[@]} -gt 0 ]; then
  echo "ERROR: Faltan herramientas: ${MISSING[*]}"
  echo "Instala con: sudo apt-get install -y build-essential cmake ninja-build git pkg-config curl xz-utils tar zip unzip"
  exit 1
fi

# Prefixes (todo lo que construyamos irá a install/)
INSTALL_PREFIX="$ROOT/third_party/install"
EMBREE_PREFIX="$INSTALL_PREFIX"                  # si tienes build_embree.sh, instala aquí
O3D_PREFIX="$INSTALL_PREFIX"                     # Open3D también aquí (no binarios prebuild ahora)

# 0) Limpieza de residuos anteriores Clang/libc++ (opcional pero recomendable)
# Si venías de Clang+libc++, asegúrate de no mezclar STLs:
# rm -rf "$ROOT/third_party/open3d/pkg"  # carpeta de binarios Open3D descargados anteriormente
# rm -rf "$ROOT/build"

# 1) Embree (opcional):
#   - Si vas a dejar que Open3D construya su Embree interno, puedes saltar este paso.
#   - Si prefieres Embree stand-alone (mejor control), descomenta:
if [ ! -d "$EMBREE_PREFIX/lib/cmake/embree" ] && [ ! -d "$EMBREE_PREFIX/lib/cmake/embree-4" ]; then
  echo "[bootstrap] Embree no encontrado en $EMBREE_PREFIX -> construyendo con GCC..."
  bash "$ROOT/scripts/build_embree.sh"
else
  echo "[bootstrap] Embree detectado en $EMBREE_PREFIX"
fi

# 2) Open3D: construir desde fuente con GCC/g++
if [ ! -f "$O3D_PREFIX/lib/cmake/Open3D/Open3DConfig.cmake" ]; then
  echo "[bootstrap] Open3D no encontrado en $O3D_PREFIX -> construyendo desde fuente (GCC/libstdc++)..."
  bash "$ROOT/scripts/build_open3d.sh"
else
  echo "[bootstrap] Open3D detectado en $O3D_PREFIX"
fi

# 3) Configurar y compilar TU proyecto con GCC
echo "[bootstrap] Configurando y compilando proyecto..."
rm -rf "$ROOT/build" || true

GEN_ARGS=()
if [ $USE_NINJA -eq 1 ]; then
  GEN_ARGS=(-G Ninja)
else
  GEN_ARGS=(-G "Unix Makefiles")
fi

cmake -S "$ROOT" -B "$ROOT/build" "${GEN_ARGS[@]}" \
  -DCMAKE_BUILD_TYPE=Release \
  -DCMAKE_C_COMPILER=gcc \
  -DCMAKE_CXX_COMPILER=g++ \
  -DCMAKE_PREFIX_PATH="$EMBREE_PREFIX;$O3D_PREFIX"

cmake --build "$ROOT/build" -j"$(nproc)"

echo "[bootstrap] ¡Listo! Binario en: $ROOT/build"
