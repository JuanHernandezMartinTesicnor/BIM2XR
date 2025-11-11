cmake_minimum_required(VERSION 3.20)

# --- Detección de entorno ---
if(DEFINED ANDROID_ABI)
    message(STATUS "Building for Android (${ANDROID_ABI})")
else()
    message(STATUS "Building for host system (${CMAKE_SYSTEM_NAME})")
endif()

project(questRegistrationPlugin LANGUAGES CXX)

set(CMAKE_CXX_STANDARD 17)
set(CMAKE_CXX_STANDARD_REQUIRED ON)

# --- Rutas base ---
set(THIRD_PARTY_DIR "${CMAKE_SOURCE_DIR}/third_party")

# --- Include paths comunes ---
include_directories(
    ${THIRD_PARTY_DIR}/eigen
    ${THIRD_PARTY_DIR}/tomasakeninemoeller
    ${THIRD_PARTY_DIR}/tomasakeninemoeller/include
    ${THIRD_PARTY_DIR}/cxxopts/include
)

# --- Eigen3 como target ---
add_library(Eigen3::Eigen INTERFACE IMPORTED)
set_target_properties(Eigen3::Eigen PROPERTIES
    INTERFACE_INCLUDE_DIRECTORIES "${THIRD_PARTY_DIR}/eigen"
)

# --- Open3D reducido ---
add_subdirectory(${THIRD_PARTY_DIR}/open3d_reduced)

target_include_directories(open3d_reduced PRIVATE
    ${CMAKE_CURRENT_SOURCE_DIR}/src
    ${CMAKE_CURRENT_SOURCE_DIR}/include
)

# === QHull ===
set(QHULL_DIR "${THIRD_PARTY_DIR}/qhull")

# Detectar carpeta de build de Qhull (Android o PC)
if(DEFINED ANDROID_ABI)
    set(QHULL_BUILD_DIR "${QHULL_DIR}/build_android")
else()
    set(QHULL_BUILD_DIR "${QHULL_DIR}/build")
endif()

set(QHULL_LIB_C   "${QHULL_BUILD_DIR}/libqhullstatic_r.a")
set(QHULL_LIB_CPP "${QHULL_BUILD_DIR}/libqhullcpp.a")

# Solo añadir si existen (evita errores de linking en Android)
if(EXISTS "${QHULL_LIB_C}" AND EXISTS "${QHULL_LIB_CPP}")
    add_library(qhull STATIC IMPORTED)
    set_target_properties(qhull PROPERTIES IMPORTED_LOCATION ${QHULL_LIB_C})

    add_library(qhullcpp STATIC IMPORTED)
    set_target_properties(qhullcpp PROPERTIES IMPORTED_LOCATION ${QHULL_LIB_CPP})

    target_link_libraries(open3d_reduced PRIVATE qhull qhullcpp)

    target_include_directories(open3d_reduced PRIVATE
        ${QHULL_DIR}/src
        ${QHULL_DIR}/src/libqhull_r
        ${QHULL_DIR}/src/libqhullcpp
        ${QHULL_BUILD_DIR}
    )

    message(STATUS "🔗 QHull libraries found and linked from ${QHULL_BUILD_DIR}")
else()
    message(WARNING "⚠️ QHull libraries not found — skipping linkage")
endif()

# === RPLY ===
set(RPLY_DIR "${THIRD_PARTY_DIR}/rply-vs")
if(EXISTS "${RPLY_DIR}/src")
    add_subdirectory(${RPLY_DIR})
    include_directories(${RPLY_DIR}/src)
    set(HAS_RPLY TRUE)
else()
    message(WARNING "⚠️ RPLY not found — skipping")
    set(HAS_RPLY FALSE)
endif()

# --- Fuentes del plugin ---
file(GLOB_RECURSE SRC_FILES
    "${CMAKE_CURRENT_SOURCE_DIR}/src/*.cpp"
    "${CMAKE_CURRENT_SOURCE_DIR}/include/*.h"
)

list(FILTER SRC_FILES EXCLUDE REGEX ".*/third_party/.*")

# --- Librería compartida ---
add_library(${PROJECT_NAME} SHARED ${SRC_FILES})

target_include_directories(${PROJECT_NAME} PRIVATE
    ${CMAKE_CURRENT_SOURCE_DIR}
    ${CMAKE_CURRENT_SOURCE_DIR}/include
)

target_link_libraries(${PROJECT_NAME} PRIVATE
    open3d_reduced
)

# Enlazar QHull solo si existen las libs
if(TARGET qhull AND TARGET qhullcpp)
    target_link_libraries(${PROJECT_NAME} PRIVATE qhull qhullcpp)
endif()

# Enlazar RPLY si está disponible
if(HAS_RPLY)
    target_link_libraries(${PROJECT_NAME} PRIVATE rply)
endif()

# --- Android specifics ---
if(DEFINED ANDROID_ABI)
    message(STATUS "📱 Configurando flags específicos para Android")

    # Asegurar compatibilidad con STL del NDK
    set(CMAKE_SHARED_LINKER_FLAGS "${CMAKE_SHARED_LINKER_FLAGS} -static-libstdc++")

    # Incluir sysroot
    include_directories(${CMAKE_SYSROOT}/usr/include)
endif()
