
Este documento describe los pasos necesarios para **generar el archivo**
libquestRegistrationPlugin.so a partir del código fuente incluido en la carpeta QuestRegistrationPlugin.
El resultado final podrá integrarse directamente en un proyecto **Unity** en Assets/Plugins/Android/.


## ENTORNO ##

1️ Instalar CMake y Ninja
    Descarga e instala:
        CMake → [https://cmake.org/download](https://cmake.org/download)
        Ninja → [https://ninja-build.org/](https://ninja-build.org/)

    Añádelos al PATH y comprueba con:
        cmake --version
        ninja --version

2 Instalar Android NDK 26.1.10909125 o superior
    Debe encontrarse en tu SDK de Android Studio, normalmente en:
        C:\Users\TU_USUARIO\AppData\Local\Android\Sdk\ndk\26.1.10909125

    En PowerShell, añade la variable de entorno:
        $env:ANDROID_NDK_HOME = "C:\Users\TU_USUARIO\AppData\Local\Android\Sdk\ndk\26.1.10909125"
        $ndk = $env:ANDROID_NDK_HOME

3 Añadir el toolchain de Android para CMake
    $toolchain = "$env:ANDROID_NDK_HOME/build/cmake/android.toolchain.cmake"



## DEPENDENCIAS ##

4 Ejecutar el script de third_party
    Ejecuta el .bat incluido en la carpeta third_party/.
    Esto generará las subcarpetas necesarias para cada dependencia externa.

5 Edita el archivo third_party/rply-vs/src/rply.c y añade al principio del archivo:
    #ifdef __ANDROID__
    // Remap MSVC secure functions to portable equivalents
    #define fopen_s(pFile, name, mode) ((*(pFile) = fopen((name), (mode))) == NULL)
    #define _wfopen_s(pFile, name, mode) ((*(pFile) = NULL), 1)  // Android no usa wchar_t file IO
    #define strcpy_s(dest, destsz, src) strcpy((dest), (src))
    #define sscanf_s sscanf
    #define vsprintf_s(buffer, size, fmt, ap) vsnprintf((buffer), (size), (fmt), (ap))
    #endif

6 Crear CMakeLists.txt en third_party/rply-vs/ con el siguiente contenido:
    # --- RPLY build wrapper ---
    cmake_minimum_required(VERSION 3.10)
    project(rply LANGUAGES C)

    # Buscar los archivos fuente (normalmente en src/)
    file(GLOB RPLY_SOURCES
        "${CMAKE_CURRENT_SOURCE_DIR}/src/*.c"
        "${CMAKE_CURRENT_SOURCE_DIR}/src/*.h"
    )
    # Crear librería estática
    add_library(rply STATIC ${RPLY_SOURCES})
    target_include_directories(rply PUBLIC
        ${CMAKE_CURRENT_SOURCE_DIR}/src
    )
    # Silenciar warnings molestos en compilación cruzada
    if(ANDROID)
        target_compile_definitions(rply PRIVATE ANDROID)
    endif()

7 Crear CMakeLists.txt en third_party/open3d_reduced/ con este contenido:
    cmake_minimum_required(VERSION 3.10)
    project(Open3DReduced)
    # Añade todos los .cpp si los hay (ajusta rutas si es necesario)
    file(GLOB_RECURSE OPEN3D_REDUCED_SRC
        "${CMAKE_CURRENT_SOURCE_DIR}/*.cpp"
    )
    add_library(open3d_reduced STATIC ${OPEN3D_REDUCED_SRC})
    target_include_directories(open3d_reduced PUBLIC
        ${CMAKE_CURRENT_SOURCE_DIR}
    )
    # Si necesitas enlazar Eigen o QHull:
    target_link_libraries(open3d_reduced
        PUBLIC
            Eigen3::Eigen
            qhullstatic_r
    )

8 Compilar QHull para Android:
    Desde una terminal PowerShell en third_party/qhull:
        cmake -B build_android ` 
        -G "Ninja" ` 
        -DCMAKE_TOOLCHAIN_FILE="$env:ANDROID_NDK_HOME/build/cmake/android.toolchain.cmake" ` 
        -DANDROID_ABI=arm64-v8a ` 
        -DANDROID_PLATFORM=android-30 ` 
        -DCMAKE_BUILD_TYPE=Release `
        -DCMAKE_EXE_LINKER_FLAGS="-LC:/RUTA_DEL_REPOSITORIO/BIM2XR/QuestPlugin/QuestRegistrationPlugin/third_party/qhull/build_android"

        cmake --build build_android -j


## COMPILACION DEL PLUGIN ##

9 Compilar QuestRegistrationPlugin
    Desde la raíz del proyecto (QuestRegistrationPlugin):
        cmake -B build_android `
        -G "Ninja" `
        -DCMAKE_TOOLCHAIN_FILE="$env:ANDROID_NDK_HOME/build/cmake/android.toolchain.cmake" `
        -DANDROID_ABI=arm64-v8a `
        -DANDROID_PLATFORM=android-30 `
        -DCMAKE_BUILD_TYPE=Release

        cmake --build build_android --target questRegistrationPlugin -j

10 Integrar el plugin en Unity
    El archivo resultante estará en:
        QuestRegistrationPlugin/build_android/libquestRegistrationPlugin.so

    Cópialo dentro del proyecto de Unity en:
        Assets/Plugins/Android/libquestRegistrationPlugin.so

    Unity detectará automáticamente la arquitectura arm64-v8a al compilar para Meta Quest.