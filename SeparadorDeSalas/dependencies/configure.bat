@echo off
REM Setup paths
set "OPEN3D_DIR=%~dp0open3d"
set "EMBREE_DIR=%~dp0embree"
set "EIGEN_DIR=%~dp0eigen"
set "OPEN3D_VER=0.19.0"
set "EMBREE_VER=4.3.3"
set "EIGEN_VER=3.4.0"
set "OPEN3D_SRC=https://github.com/isl-org/Open3D/releases/download/v0.19.0/open3d-devel-windows-amd64-%OPEN3D_VER%.zip"
set "EMBREE_SRC=https://github.com/RenderKit/embree/releases/download/v4.3.3/embree-%EMBREE_VER%.x64.windows.zip"
set "EIGEN_SRC=https://gitlab.com/libeigen/eigen/-/archive/3.4.0/eigen-%EIGEN_VER%.zip"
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

echo "Downloading Open3D %OPEN3D_VER%"
powershell -Command "& Invoke-WebRequest '%OPEN3D_SRC%' -OutFile .\Open3D.zip"
echo "Downloading Embree %EMBREE_VER%"
powershell -Command "& Invoke-WebRequest '%EMBREE_SRC%' -OutFile .\embree.zip"
echo "Downloading Eigen %EIGEN_VER%"
powershell -Command "& Invoke-WebRequest '%EIGEN_SRC%' -OutFile .\eigen.zip"

echo "Unziping Open3D %OPEN3D_VER%"
powershell -Command "& Remove-item -Force -Recurse '%OPEN3D_DIR%\*' -Exclude 'Add Open3D files here.txt'"
powershell -Command "& tar -xf .\Open3D.zip -C '%OPEN3D_DIR%'"
powershell -Command "& Remove-item .\Open3D.zip"
powershell -Command "& Copy-item -Force -Recurse '%OPEN3D_DIR%\open3d-devel-windows-amd64-%OPEN3D_VER%\*' -Destination '%OPEN3D_DIR%'"
powershell -Command "& Remove-item -Force -Recurse -LiteralPath '%OPEN3D_DIR%\open3d-devel-windows-amd64-%OPEN3D_VER%'"
echo "Unziping Embree %EMBREE_VER%"
powershell -Command "& Remove-item -Force -Recurse '%EMBREE_DIR%\*' -Exclude 'Add Embree files here.txt'"
powershell -Command "& tar -xf .\embree.zip -C '%EMBREE_DIR%'"
powershell -Command "& Remove-item .\embree.zip"
echo "Unziping Eigen %EIGEN_VER%"
powershell -Command "& Remove-item -Force -Recurse '%EIGEN_DIR%\*' -Exclude 'Add Eigen files here.txt'"
powershell -Command "& tar -xf .\eigen.zip -C '%EIGEN_DIR%'"
powershell -Command "& Remove-item .\eigen.zip"
powershell -Command "& Copy-item -Force -Recurse '%EIGEN_DIR%\eigen-%EIGEN_VER%\Eigen' -Destination '%EIGEN_DIR%'"
powershell -Command "& Remove-item -Force -Recurse -LiteralPath '%EIGEN_DIR%\eigen-%EIGEN_VER%'"

echo "Compiling Separador de salas"
"%MSBUILD_PATH%" "%SLN%" /t:restore
"%MSBUILD_PATH%" "%SLN%" /p:Configuration="%CONFIGURATION%" /p:Platform="x64" /maxcpucount
