@echo off
REM Setup paths
set "QHULL_SRC=%~dp0\qhull"
set "QHULL_BUILD_DIR_X64=%~dp0\qhull\build-x64"
set "QHULL_BUILD_DIR_ARM64=%~dp0\qhull\build-arm64"
set "QHULL_BUILD_DIR_ARM=%~dp0\qhull\build-arm"
SET "RPLY_SLN=%~dp0\rply-vs\rply-vs.sln"
set "CONFIGURATION=Release"
REM Use 'vswhere' to find VS install directory
for /f "usebackq tokens=*" %%i in (
  `"C:\Program Files (x86)\Microsoft Visual Studio\Installer\vswhere.exe" -latest -products * -property installationPath`
) do (
  set "VS_INSTALL_PATH=%%i"
)
set "MSBUILD_PATH=%VS_INSTALL_PATH%\MSBuild\Current\Bin\MSBuild.exe"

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

REM ===============================
REM ARM compilation
if not exist "%QHULL_BUILD_DIR_ARM%" (
    mkdir "%QHULL_BUILD_DIR_ARM%"
)
echo Generating qhull ARM solution...
cmake -S "%QHULL_SRC%" -B "%QHULL_BUILD_DIR_ARM%" -G "Visual Studio 17 2022" -A ARM

echo Compiling qhull ARM solution...
cmake --build "%QHULL_BUILD_DIR_ARM%" --config %CONFIGURATION% --parallel

echo Compiling rply ARM solution...
"%MSBUILD_PATH%" "%RPLY_SLN%" /p:Configuration="%CONFIGURATION%" /p:Platform="ARM" /maxcpucount

pause