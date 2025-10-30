@echo off
setlocal enabledelayedexpansion

REM ===============================
REM Configuración general
set "THIRD_PARTY_DIR=%~dp0"
set "BUILD_DIR=%THIRD_PARTY_DIR%build"
set "EIGEN_VER=3.4.0"
set "QHULL_VER=v8.1-alpha1"

set "QHULL_URL=https://github.com/qhull/qhull/archive/refs/tags/%QHULL_VER%.zip"
set "RPLY_URL=https://github.com/RaanGi/rply-vs/archive/refs/heads/main.zip"
set "EIGEN_URL=https://gitlab.com/libeigen/eigen/-/archive/%EIGEN_VER%/eigen-%EIGEN_VER%.zip"

echo === Creando estructura de carpetas ===
if not exist "%BUILD_DIR%" mkdir "%BUILD_DIR%"
cd /d "%THIRD_PARTY_DIR%"

REM ===============================
REM Descargar y extraer dependencias

echo === Descargando QHull...
powershell -Command "Invoke-WebRequest '%QHULL_URL%' -OutFile qhull.zip"
powershell -Command "tar -xf qhull.zip"
for /d %%i in (qhull-*) do (
    echo Moviendo %%i a qhull...
    if exist qhull rmdir /s /q qhull
    move "%%i" "qhull"
)
del qhull.zip

echo === Descargando rply...
powershell -Command "Invoke-WebRequest '%RPLY_URL%' -OutFile rply.zip"
powershell -Command "tar -xf rply.zip"
for /d %%i in (rply-vs-*) do (
    echo Moviendo %%i a rply-vs...
    if exist rply-vs rmdir /s /q rply-vs
    move "%%i" "rply-vs"
)
del rply.zip

echo === Descargando Eigen...
powershell -Command "Invoke-WebRequest '%EIGEN_URL%' -OutFile eigen.zip"
powershell -Command "tar -xf eigen.zip"
for /d %%i in (eigen-*) do (
    echo Moviendo %%i a eigen...
    if exist eigen rmdir /s /q eigen
    move "%%i" "eigen"
)
del eigen.zip

REM ===============================
REM Compilar QHull y rply con CMake + Ninja

echo === Compilando QHull...
cmake -S "%THIRD_PARTY_DIR%/qhull" -B "%BUILD_DIR%/qhull" -G "Ninja" -DCMAKE_BUILD_TYPE=Release
cmake --build "%BUILD_DIR%/qhull" --parallel

echo === Compilando rply...
cmake -S "%THIRD_PARTY_DIR%/rply-vs" -B "%BUILD_DIR%/rply" -G "Ninja" -DCMAKE_BUILD_TYPE=Release
cmake --build "%BUILD_DIR%/rply" --parallel

echo === Dependencias construidas con éxito ===
echo.
echo Eigen: %THIRD_PARTY_DIR%eigen
echo QHull: %BUILD_DIR%\qhull
echo rply : %BUILD_DIR%\rply
echo.
pause
