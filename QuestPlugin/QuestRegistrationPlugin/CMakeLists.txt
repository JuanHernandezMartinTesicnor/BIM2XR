cmake_minimum_required(VERSION 3.20)

# Detectar si se está construyendo para Android
if(DEFINED ANDROID_ABI)
    message(STATUS "Building for Android (${ANDROID_ABI})")
else()
    message(STATUS "Building for host system (${CMAKE_SYSTEM_NAME})")
endif()

project(questRegistrationPlugin LANGUAGES CXX)

set(CMAKE_CXX_STANDARD 17)
set(CMAKE_CXX_STANDARD_REQUIRED ON)

# === Dependencias ===
set(THIRD_PARTY_DIR "${CMAKE_SOURCE_DIR}/third_party")

# Eigen y Tomas Akenine-Möller (solo headers)
set(EIGEN_INCLUDE_DIR "${THIRD_PARTY_DIR}/eigen")
include_directories(${EIGEN_INCLUDE_DIR})
include_directories(${THIRD_PARTY_DIR}/tomasakeninemoeller)
include_directories(${THIRD_PARTY_DIR}/tomasakeninemoeller/include)
include_directories(${THIRD_PARTY_DIR}/cxxopts/include)

# Crear un target Eigen3::Eigen para Open3D
add_library(Eigen3::Eigen INTERFACE IMPORTED)
set_target_properties(Eigen3::Eigen PROPERTIES
    INTERFACE_INCLUDE_DIRECTORIES "${EIGEN_INCLUDE_DIR}"
)

# === Open3D reducido ===
# (Tiene su propio CMakeLists.txt)
add_subdirectory(${THIRD_PARTY_DIR}/open3d_reduced)
# Permitir que open3d_reduced vea los headers locales del proyecto
target_include_directories(open3d_reduced PRIVATE
    ${CMAKE_CURRENT_SOURCE_DIR}/src
    ${CMAKE_CURRENT_SOURCE_DIR}/include
)


# === QHull ===
# Usar las librerías precompiladas (C y C++)
set(QHULL_LIB_C   "${CMAKE_CURRENT_SOURCE_DIR}/third_party/qhull/build/libqhullstatic_r.a")
set(QHULL_LIB_CPP "${CMAKE_CURRENT_SOURCE_DIR}/third_party/qhull/build/libqhullcpp.a")

add_library(qhull STATIC IMPORTED)
set_target_properties(qhull PROPERTIES IMPORTED_LOCATION ${QHULL_LIB_C})

add_library(qhullcpp STATIC IMPORTED)
set_target_properties(qhullcpp PROPERTIES IMPORTED_LOCATION ${QHULL_LIB_CPP})

# Incluir cabeceras de QHull
include_directories(
    ${CMAKE_CURRENT_SOURCE_DIR}/third_party/qhull/src
    ${CMAKE_CURRENT_SOURCE_DIR}/third_party/qhull/src/libqhull_r
    ${CMAKE_CURRENT_SOURCE_DIR}/third_party/qhull/src/libqhullcpp
)

# Añadir rutas de cabeceras de QHull dentro de Open3D reducido
target_include_directories(open3d_reduced PRIVATE
    ${CMAKE_CURRENT_SOURCE_DIR}/third_party/qhull/src
    ${CMAKE_CURRENT_SOURCE_DIR}/third_party/qhull/src/libqhull_r
    ${CMAKE_CURRENT_SOURCE_DIR}/third_party/qhull/src/libqhullcpp
)

# Enlazar las librerías estáticas
target_link_libraries(open3d_reduced PRIVATE
    qhull
    qhullcpp
)

# === RPLY ===
if(EXISTS "${THIRD_PARTY_DIR}/rply-vs/build/CMakeLists.txt")
    add_subdirectory(${THIRD_PARTY_DIR}/rply-vs/build)
    include_directories(${THIRD_PARTY_DIR}/rply-vs/include)
endif()

# === Código del plugin ===
file(GLOB_RECURSE SRC_FILES
    "${CMAKE_CURRENT_SOURCE_DIR}/*.cpp"
    "${CMAKE_CURRENT_SOURCE_DIR}/*.h"
)

# Excluir explícitamente todo lo que esté en third_party
list(FILTER SRC_FILES EXCLUDE REGEX ".*/third_party/.*")

#add_library(${PROJECT_NAME} STATIC ${SRC_FILES})
add_library(${PROJECT_NAME} SHARED ${SRC_FILES})

target_include_directories(${PROJECT_NAME} PRIVATE
    ${CMAKE_CURRENT_SOURCE_DIR}
)

target_link_libraries(${PROJECT_NAME} PRIVATE
    open3d_reduced
    qhull
    qhullcpp
    ${CMAKE_CURRENT_SOURCE_DIR}/third_party/qhull/build/libqhullstatic_r.a
    rply
)