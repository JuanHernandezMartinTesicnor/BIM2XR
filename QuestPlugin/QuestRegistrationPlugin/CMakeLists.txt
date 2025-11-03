cmake_minimum_required(VERSION 3.20)

# Detect Android build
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

# Crear un target Eigen3::Eigen para Open3D
add_library(Eigen3::Eigen INTERFACE IMPORTED)
set_target_properties(Eigen3::Eigen PROPERTIES
    INTERFACE_INCLUDE_DIRECTORIES "${EIGEN_INCLUDE_DIR}"
)

# Open3D reducido (tiene su propio CMakeLists)
add_subdirectory(${THIRD_PARTY_DIR}/open3d_reduced)

# QHull
# QHull: usar la librería precompilada
set(QHULL_LIB "${CMAKE_CURRENT_SOURCE_DIR}/third_party/qhull/build/libqhullstatic_r.a")
add_library(qhull STATIC IMPORTED)
set_target_properties(qhull PROPERTIES IMPORTED_LOCATION ${QHULL_LIB})
include_directories("${CMAKE_CURRENT_SOURCE_DIR}/third_party/qhull/src")
include_directories(${THIRD_PARTY_DIR}/qhull/src/libqhull_r)

# RPLY
if(EXISTS "${THIRD_PARTY_DIR}/rply-vs/build/CMakeLists.txt")
    add_subdirectory(${THIRD_PARTY_DIR}/rply-vs/build)
    include_directories(${THIRD_PARTY_DIR}/rply-vs/include)
endif()

# === Código del plugin ===
file(GLOB_RECURSE SRC_FILES
    "${CMAKE_CURRENT_SOURCE_DIR}/*.cpp"
    "${CMAKE_CURRENT_SOURCE_DIR}/*.h"
)


# Excluye explícitamente Eigen, Qhull, etc.
list(FILTER SRC_FILES EXCLUDE REGEX ".*/third_party/.*")

add_library(${PROJECT_NAME} STATIC ${SRC_FILES})

target_include_directories(${PROJECT_NAME} PRIVATE ${CMAKE_CURRENT_SOURCE_DIR})

target_link_libraries(${PROJECT_NAME}
    PRIVATE
        open3d_reduced
        qhullstatic_r
        rply
)