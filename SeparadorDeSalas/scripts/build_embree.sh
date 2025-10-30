#!/usr/bin/env bash
set -euo pipefail

# === Configurable ===
EMBREE_VERSION="${EMBREE_VERSION:-4.4.0}"
ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.."; pwd)"
PREFIX="${ROOT}/third_party/install"
SRC_DIR="${ROOT}/third_party/src"
SRC_TAR="https://github.com/RenderKit/embree/archive/refs/tags/v${EMBREE_VERSION}.tar.gz"
BUILD_DIR="${SRC_DIR}/embree-${EMBREE_VERSION}/build"

mkdir -p "${SRC_DIR}"
cd "${SRC_DIR}"

if [ ! -d "embree-${EMBREE_VERSION}" ]; then
  echo "[embree] Descargando embree-${EMBREE_VERSION}..."
  curl -L -o embree.tar.gz "${SRC_TAR}"
  tar -xzf embree.tar.gz
  rm -f embree.tar.gz
fi

mkdir -p "${BUILD_DIR}"
cd "${BUILD_DIR}"

echo "[embree] Configurando con GCC/libstdc++..."
cmake -G Ninja .. \
  -DCMAKE_BUILD_TYPE=Release \
  -DCMAKE_C_COMPILER=gcc \
  -DCMAKE_CXX_COMPILER=g++ \
  -DCMAKE_CXX_STANDARD=20 \
  -DCMAKE_CXX_STANDARD_REQUIRED=ON \
  -DCMAKE_INSTALL_PREFIX="${PREFIX}" \
  -DEMBREE_TUTORIALS=OFF \
  -DEMBREE_ISPC_SUPPORT=OFF \
  -DEMBREE_RAY_MASK=ON \
  -DEMBREE_TASKING_SYSTEM=TBB \
  -DEMBREE_MAX_ISA=AVX512 \
  -DEMBREE_ISA_SSE2=ON \
  -DEMBREE_ISA_SSE42=ON \
  -DEMBREE_ISA_AVX=ON \
  -DEMBREE_ISA_AVX2=ON \
  -DEMBREE_ISA_AVX512=ON \
  -DTBB_ROOT=/usr \
  -DBUILD_TESTING=OFF

echo "[embree] Compilando..."
ninja -j"$(nproc)"

echo "[embree] Instalando en ${PREFIX} ..."
ninja install

echo "[embree] Verificando STL..."
ldd "${PREFIX}/lib/libembree"*.so | egrep "libstdc\\+\\+|libc\\+\\+" || true

echo "[embree] Hecho. Prefix: ${PREFIX}"
