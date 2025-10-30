en QuestRegistrationPlugin esta el codigo fuente,
pasos para llevar el plugin a unity:

1 tener instalado CMake

2 abrir consola en terminal y ejecutar:
    cmake -G "Ninja" -B build \
    -DANDROID_ABI=arm64-v8a \
    -DANDROID_PLATFORM=android-30 \
    -DCMAKE_BUILD_TYPE=Release \
    -DCMAKE_TOOLCHAIN_FILE="%ANDROID_NDK%\build\cmake\android.toolchain.cmake"

3 Si %ANDROID_NDK% no está definido como variable de entorno, pon la ruta completa, Por ejemplo:
    -DCMAKE_TOOLCHAIN_FILE="C:/Users/Juan/AppData/Local/Android/Sdk/ndk/26.1.10909125/build/cmake/android.toolchain.cmake"

4 compilar:
    cmake --build build --config Release

5 si compila correctamente se deberia obtener: QuestRegistrationPlugin/build/libQuestRegistrationPlugin.so
ese archivo .so es el que se lleva a unity
