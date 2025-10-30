cmake_minimum_required(VERSION 3.20)
project(RoomDivision LANGUAGES CXX VERSION 0.1.0)

set(CMAKE_CXX_STANDARD 20)
set(CMAKE_CXX_STANDARD_REQUIRED ON)
set(CMAKE_CXX_EXTENSIONS OFF)
set(CMAKE_POSITION_INDEPENDENT_CODE ON)

# --- Warnings razonables para GCC/Clang
add_compile_options(-Wall -Wextra -Wpedantic)

# --- Dependencias de APT ---
find_package(fmt REQUIRED)
find_package(Eigen3 REQUIRED NO_MODULE)
find_package(glm REQUIRED)

# --- Embree y Open3D desde prefix local ---
# Presuponemos que configurarás con:
# -DCMAKE_PREFIX_PATH=<repo>/third_party/install
# Eso permite a find_package localizar sus *Config.cmake*.
#
# Embree 4 (CONFIG)
#find_package(embree QUIET CONFIG)
#if(TARGET embree)
#  set(EMBREE_TARGET embree)
#else()
#  message(FATAL_ERROR "No se encontró Embree (embree). ¿Ejecutaste scripts/build_embree.sh?")
#endif()

# Open3D (CONFIG): exporta Open3D::Open3D
find_package(Open3D REQUIRED)

# OpenMP
find_package(OpenMP REQUIRED)

# --- Fuentes ---
file(GLOB_RECURSE PROJECT_SOURCES CONFIGURE_DEPENDS
     "${PROJECT_SOURCE_DIR}/src/*.cpp")

add_executable(${CMAKE_PROJECT_NAME} ${PROJECT_SOURCES})

# Incluye headers del propio proyecto (si los necesitas)
target_include_directories(${CMAKE_PROJECT_NAME} PRIVATE
  ${PROJECT_SOURCE_DIR}/src
  ${PROJECT_SOURCE_DIR}/include
)

# Enlace
target_link_libraries(${CMAKE_PROJECT_NAME} PRIVATE
  fmt::fmt
  Eigen3::Eigen
  glm::glm
#  ${EMBREE_TARGET}
  Open3D::Open3D
  OpenMP::OpenMP_CXX
)

# Threads (Linux)
find_package(Threads REQUIRED)
target_link_libraries(${CMAKE_PROJECT_NAME} PRIVATE Threads::Threads)

# Instalación opcional
include(GNUInstallDirs)
install(TARGETS ${CMAKE_PROJECT_NAME} RUNTIME DESTINATION ${CMAKE_INSTALL_BINDIR})
