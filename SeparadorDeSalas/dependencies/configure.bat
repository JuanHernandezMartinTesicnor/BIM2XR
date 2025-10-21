@echo off
REM Setup paths
set "OPEN3D_DIR=%~dp0open3d"
set "EMBREE_DIR=%~dp0embree"
set "EIGEN_DIR=%~dp0eigen"
set "OPEN3D_VER=0.19.0"
set "EMBREE_VER=4.3.3"
set "EIGEN_VER=3.4.0"
set "OPEN3D_SRC=https://github.com/isl-org/Open3D/releases/download/v%OPEN3D_VER%/open3d-devel-windows-amd64-%OPEN3D_VER%.zip"
set "EMBREE_SRC=https://github.com/RenderKit/embree/releases/download/v%EMBREE_VER%/embree-%EMBREE_VER%.x64.windows.zip"
set "EIGEN_SRC=https://gitlab.com/libeigen/eigen/-/archive/%EIGEN_VER%/eigen-%EIGEN_VER%.zip"
set "SLN=..\RoomDivision.sln"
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

REM Create or clean directories
if exist "%OPEN3D_DIR%" (
  rmdir /S /Q "%OPEN3D_DIR%"
)
mkdir "%OPEN3D_DIR%"

if exist "%EMBREE_DIR%" (
  rmdir /S /Q "%EMBREE_DIR%"
)
mkdir "%EMBREE_DIR%"

if exist "%EIGEN_DIR%" (
  rmdir /S /Q "%EIGEN_DIR%"
)
mkdir "%EIGEN_DIR%"

echo Downloading Open3D %OPEN3D_VER%
powershell -Command "Invoke-WebRequest '%OPEN3D_SRC%' -OutFile .\Open3D.zip"
echo Downloading Embree %EMBREE_VER%
powershell -Command "Invoke-WebRequest '%EMBREE_SRC%' -OutFile .\embree.zip"
echo Downloading Eigen %EIGEN_VER%
powershell -Command "Invoke-WebRequest '%EIGEN_SRC%' -OutFile .\eigen.zip"

echo Unzipping Open3D %OPEN3D_VER%
powershell -Command "tar -xf .\Open3D.zip -C '%OPEN3D_DIR%'"
powershell -Command "Remove-Item .\Open3D.zip"
powershell -Command "Copy-Item -Force -Recurse '%OPEN3D_DIR%\open3d-devel-windows-amd64-%OPEN3D_VER%\*' -Destination '%OPEN3D_DIR%'"
powershell -Command "Remove-Item -Force -Recurse -LiteralPath '%OPEN3D_DIR%\open3d-devel-windows-amd64-%OPEN3D_VER%'"

echo Unzipping Embree %EMBREE_VER%
powershell -Command "tar -xf .\embree.zip -C '%EMBREE_DIR%'"
powershell -Command "Remove-Item .\embree.zip"

echo Unzipping Eigen %EIGEN_VER%
powershell -Command "tar -xf .\eigen.zip -C '%EIGEN_DIR%'"
powershell -Command "Remove-Item .\eigen.zip"
powershell -Command "Copy-Item -Force -Recurse '%EIGEN_DIR%\eigen-%EIGEN_VER%\Eigen' -Destination '%EIGEN_DIR%'"
powershell -Command "Remove-Item -Force -Recurse -LiteralPath '%EIGEN_DIR%\eigen-%EIGEN_VER%'"
