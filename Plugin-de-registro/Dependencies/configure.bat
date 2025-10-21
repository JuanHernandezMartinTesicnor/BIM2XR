
@echo off
REM Setup paths
set "EIGEN_DIR=%~dp0eigen"
set "EIGEN_VER=3.4.0"
set "QHULL_SRC=%~dp0qhull"
set "QHULL_BUILD_DIR_X64=%~dp0qhull\build-x64"
set "QHULL_BUILD_DIR_ARM64=%~dp0qhull\build-arm64"
set "RPLY_SRC=%~dp0rply-vs"
set "RPLY_SLN=%~dp0rply-vs\rply-vs.sln"
set "CONFIGURATION=Release"
set "QHULL_URL=https://github.com/qhull/qhull/archive/refs/tags/v8.1-alpha1.zip"
set "RPLY_URL=https://github.com/RaanGi/rply-vs/archive/refs/heads/main.zip"
set "EIGEN_SRC=https://gitlab.com/libeigen/eigen/-/archive/%EIGEN_VER%/eigen-%EIGEN_VER%.zip"

echo %QHULL_SRC%
REM Use 'vswhere' to find VS install directory
for /f "usebackq tokens=*" %%i in (
  `"C:\Program Files (x86)\Microsoft Visual Studio\Installer\vswhere.exe" -latest -products * -property installationPath`
) do (
  set "VS_INSTALL_PATH=%%i"
)
set "MSBUILD_PATH=%VS_INSTALL_PATH%\MSBuild\Current\Bin\MSBuild.exe"

REM ===============================
REM Download dependencies
echo Downloading Qhull...
powershell -Command "Invoke-WebRequest '%QHULL_URL%' -OutFile .\qhull.zip"
echo Downloading rply-vs...
powershell -Command "Invoke-WebRequest '%RPLY_URL%' -OutFile .\rply-vs.zip"
echo Downloading Eigen %EIGEN_VER%
powershell -Command "Invoke-WebRequest '%EIGEN_SRC%' -OutFile .\eigen.zip"

REM Unzip dependencies
echo Unzipping Qhull...
if exist "%QHULL_SRC%" (
    rmdir /S /Q "%QHULL_SRC%"
)
mkdir "%QHULL_SRC%"
powershell -Command "tar -xf .\qhull.zip -C %QHULL_SRC% --strip-components=1"
del .\qhull.zip

echo Unzipping rply-vs...
if exist "%RPLY_SRC%" (
    rmdir /S /Q "%RPLY_SRC%"
)
mkdir "%RPLY_SRC%"
powershell -Command "tar -xf .\rply-vs.zip -C %RPLY_SRC% --strip-components=1"
del .\rply-vs.zip

echo Unzipping Eigen %EIGEN_VER%
if exist "%EIGEN_DIR%" (
  rmdir /S /Q "%EIGEN_DIR%"
)
mkdir "%EIGEN_DIR%"
powershell -Command "tar -xf .\eigen.zip -C '%EIGEN_DIR%'"
powershell -Command "Remove-Item .\eigen.zip"
powershell -Command "Copy-Item -Force -Recurse '%EIGEN_DIR%\eigen-%EIGEN_VER%\Eigen' -Destination '%EIGEN_DIR%'"
powershell -Command "Remove-Item -Force -Recurse -LiteralPath '%EIGEN_DIR%\eigen-%EIGEN_VER%'"

REM ===============================
REM Update CMakeLists.txt to set cmake_minimum_required to 3.5
for /r "%QHULL_SRC%" %%i in (CMakeLists.txt) do (
  powershell -Command "(Get-Content -Path %%i) -replace 'cmake_minimum_required\(VERSION [0-9.]+\)', 'cmake_minimum_required(VERSION 3.5)' | Set-Content -Path %%i"
)

REM ===============================
REM x64 compilation
if not exist "%QHULL_BUILD_DIR_X64%" (
    mkdir "%QHULL_BUILD_DIR_X64%"
)
echo Generating qhull x64 solution...
cmake -S "%QHULL_SRC%" -B "%QHULL_BUILD_DIR_X64%" -G "Visual Studio 17 2022" -A x64

echo Compiling qhull x64 solution...
cmake --build "%QHULL_BUILD_DIR_X64%" --config %CONFIGURATION% --parallel

echo Compiling rply x64 solution...
"%MSBUILD_PATH%" "%RPLY_SLN%" /p:Configuration="%CONFIGURATION%" /p:Platform="x64" /maxcpucount

REM ===============================
REM ARM64 compilation
if not exist "%QHULL_BUILD_DIR_ARM64%" (
    mkdir "%QHULL_BUILD_DIR_ARM64%"
)
echo Generating qhull ARM64 solution...
cmake -S "%QHULL_SRC%" -B "%QHULL_BUILD_DIR_ARM64%" -G "Visual Studio 17 2022" -A ARM64

echo Compiling qhull ARM64 solution...
cmake --build "%QHULL_BUILD_DIR_ARM64%" --config %CONFIGURATION% --parallel

echo Compiling rply ARM64 solution...
"%MSBUILD_PATH%" "%RPLY_SLN%" /p:Configuration="%CONFIGURATION%" /p:Platform="ARM64" /maxcpucount