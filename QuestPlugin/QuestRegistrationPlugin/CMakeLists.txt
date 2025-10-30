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

# Eigen (solo headers)
include_directories(${THIRD_PARTY_DIR}/eigen)

# Tomas Akenine-Möller (solo headers)
include_directories(${THIRD_PARTY_DIR}/tomasakeninemoeller)

# Open3D reducido (como código dentro del proyecto)
add_subdirectory(${THIRD_PARTY_DIR}/open3d_reduced)

# QHull
add_subdirectory(${THIRD_PARTY_DIR}/build/qhull)
include_directories(${THIRD_PARTY_DIR}/qhull/src/libqhull_r)

# RPLY
add_subdirectory(${THIRD_PARTY_DIR}/build/rply)
include_directories(${THIRD_PARTY_DIR}/rply-vs/include)

# === Código del plugin ===
file(GLOB SRC_FILES src/*.cpp src/*.h)

add_library(${PROJECT_NAME} STATIC ${SRC_FILES})

target_include_directories(${PROJECT_NAME} PRIVATE src)

target_link_libraries(${PROJECT_NAME}
    PRIVATE
        open3d_reduced
        qhullstatic_r
        rply
)