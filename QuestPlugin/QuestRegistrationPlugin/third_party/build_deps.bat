@echo off
setlocal enabledelayedexpansion

REM ===============================
REM Configuración general
set "ROOT_DIR=%~dp0"
set "DEPS_DIR=%ROOT_DIR%"
set "QHULL_VER=v8.1-alpha1"
set "EIGEN_VER=3.4.0"

set "QHULL_URL=https://github.com/qhull/qhull/archive/refs/tags/%QHULL_VER%.zip"
set "RPLY_URL=https://github.com/RaanGi/rply-vs/archive/refs/heads/main.zip"
set "EIGEN_URL=https://gitlab.com/libeigen/eigen/-/archive/%EIGEN_VER%/eigen-%EIGEN_VER%.zip"

REM ===============================
echo === Creando estructura de carpetas...
if not exist "%DEPS_DIR%\build" mkdir "%DEPS_DIR%\build"

cd /d "%DEPS_DIR%"

REM ===============================
REM Descargar QHull
echo === Descargando QHull...
powershell -Command "Invoke-WebRequest '%QHULL_URL%' -OutFile qhull.zip"
powershell -Command "tar -xf qhull.zip"
for /d %%i in (qhull-*) do (
    if not exist "%DEPS_DIR%\qhull" move "%%i" "%DEPS_DIR%\qhull"
)
del qhull.zip

REM ===============================
REM Descargar rply
echo === Descargando rply...
powershell -Command "Invoke-WebRequest '%RPLY_URL%' -OutFile rply.zip"
powershell -Command "tar -xf rply.zip"
for /d %%i in (rply-vs-*) do (
    if not exist "%DEPS_DIR%\rply-vs" move "%%i" "%DEPS_DIR%\rply-vs"
)
del rply.zip

REM ===============================
REM Descargar Eigen
echo === Descargando Eigen...
powershell -Command "Invoke-WebRequest '%EIGEN_URL%' -OutFile eigen.zip"
powershell -Command "tar -xf eigen.zip"
for /d %%i in (eigen-*) do (
    if not exist "%DEPS_DIR%\eigen" move "%%i" "%DEPS_DIR%\eigen"
)
del eigen.zip

REM ===============================
REM Compilar QHull
echo === Compilando QHull para Android (%ANDROID_ABI%)...
if not exist "%DEPS_DIR%\qhull\build" mkdir "%DEPS_DIR%\qhull\build"

cmake -S "%DEPS_DIR%\qhull" -B "%DEPS_DIR%\qhull\build" -G "Ninja" ^
  -DCMAKE_TOOLCHAIN_FILE="%ANDROID_NDK%\build\cmake\android.toolchain.cmake" ^
  -DANDROID_TOOLCHAIN=clang ^
  -DANDROID_ABI=arm64-v8a ^
  -DANDROID_PLATFORM=android-30 ^
  -DCMAKE_BUILD_TYPE=Release ^
  -DCMAKE_TRY_COMPILE_TARGET_TYPE=STATIC_LIBRARY ^
  -DCMAKE_POLICY_VERSION_MINIMUM=3.5

cmake --build "%DEPS_DIR%\qhull\build" --parallel

REM ===============================
REM Compilar rply (si tiene CMakeLists)
if exist "%DEPS_DIR%\rply-vs\CMakeLists.txt" (
    echo === Compilando rply...
    if not exist "%DEPS_DIR%\rply-vs\build" mkdir "%DEPS_DIR%\rply-vs\build"
    cmake -S "%DEPS_DIR%\rply-vs" -B "%DEPS_DIR%\rply-vs\build" -G "Ninja" -DCMAKE_BUILD_TYPE=Release
    cmake --build "%DEPS_DIR%\rply-vs\build" --parallel
) else (
    echo [AVISO] rply-vs no tiene CMakeLists.txt, debes compilarlo manualmente o incluirlo como headers.
)

echo === Dependencias construidas con éxito ===
pause