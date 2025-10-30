#!/usr/bin/env bash
set -euo pipefail

# ==== Configurable ====
O3D_VERSION="${O3D_VERSION:-0.19.0}"   # Ajusta si necesitas otra tag
ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/.."; pwd)"
PREFIX="${ROOT_DIR}/third_party/install"         # Prefijo de instalación
SRC_DIR="${ROOT_DIR}/third_party/src"
O3D_SRC="${SRC_DIR}/Open3D-${O3D_VERSION}"
BUILD_DIR="${O3D_SRC}/build"

mkdir -p "${SRC_DIR}"
cd "${SRC_DIR}"

# 1) Descargar Open3D
if [ ! -d "${O3D_SRC}" ]; then
  echo "[open3d] Descargando Open3D-${O3D_VERSION}..."
  curl -L -o open3d.tar.gz "https://github.com/isl-org/Open3D/archive/refs/tags/v${O3D_VERSION}.tar.gz"
  tar -xzf open3d.tar.gz
  rm -f open3d.tar.gz
fi

# 2) Instalar dependencias del sistema con el script oficial
echo "[open3d] Instalando dependencias del sistema (script oficial)..."
# Nota: este script asume Ubuntu y puede pedir sudo
pushd "${O3D_SRC}" >/dev/null
# El script original se llama 'util/install_deps_ubuntu.sh' (o 'util/install_deps_ubuntu_*.sh' por versión)
if [ -f "util/install_deps_ubuntu.sh" ]; then
  bash util/install_deps_ubuntu.sh
else
  echo "No se encontró util/install_deps_ubuntu.sh; revisa el árbol de Open3D para esta versión."
  exit 1
fi
popd >/dev/null

# 3) Configurar (GCC/g++, CPU-only, sin GUI, sin Python, Embree AVX2)
mkdir -p "${BUILD_DIR}"
cd "${BUILD_DIR}"

echo "[open3d] Configurando (CPU-only, sin GUI, sin Python)..."
cmake -G Ninja .. \
  -DCMAKE_BUILD_TYPE=Release \
  -DCMAKE_PREFIX_PATH="${PREFIX}" \
  -DCMAKE_INSTALL_PREFIX="${PREFIX}" \
  -DCMAKE_C_COMPILER=gcc \
  -DCMAKE_CXX_COMPILER=g++ \
  -DBUILD_EXAMPLES=OFF \
  -DBUILD_UNIT_TESTS=OFF \
  -DBUILD_GUI=OFF \
  -DBUILD_PYTHON_MODULE=OFF \
  -DENABLE_HEADLESS_RENDERING=OFF \
  -DWITH_OPENMP=ON \
  -DGLFW_BUILD_X11=OFF \
  -DGLFW_BUILD_WAYLAND=OFF \
  -DUSE_SYSTEM_EMBREE=ON \
  -DUSE_SYSTEM_TBB=ON

echo "[open3d] Compilando..."
ninja -j"$(nproc)"

echo "[open3d] Instalando en ${PREFIX} ..."
ninja install

echo "[open3d] Hecho. Prefix: ${PREFIX}"
