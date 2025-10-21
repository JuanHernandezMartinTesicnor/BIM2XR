@echo off
REM Setup paths
set "CURRENT_DIR=%~dp0"
set "ROOM_DIV_DIR=%~dp0SeparadorDeSalas"
set "REG_DIR=%~dp0Registrador"
set "PLUGIN_DIR=%~dp0Plugin-de-registro"
set "SERVER_DIR=%~dp0Servidor"
set "CONFIGURATION=Release"

REM Use 'vswhere' to find VS install directory
for /f "usebackq tokens=*" %%i in (
  `"C:\Program Files (x86)\Microsoft Visual Studio\Installer\vswhere.exe" -latest -products * -property installationPath`
) do (
  set "VS_INSTALL_PATH=%%i"
)
set "MSBUILD_PATH=%VS_INSTALL_PATH%\MSBuild\Current\Bin\MSBuild.exe"

REM ===============================
powershell -Command "Write-Host 'Configuring Room Division dependencies...' -ForegroundColor Yellow"
cd "%ROOM_DIV_DIR%\dependencies\"
call configure.bat
cd "%CURRENT_DIR%"

REM ===============================
powershell -Command "Write-Host 'Building Room Division' -ForegroundColor Yellow"
"%MSBUILD_PATH%" "%ROOM_DIV_DIR%\RoomDivision.sln" /p:RestorePackagesConfig=true /t:restore
"%MSBUILD_PATH%" "%ROOM_DIV_DIR%\RoomDivision.sln" /p:Configuration="%CONFIGURATION%" /p:Platform="x64" /maxcpucount

REM ===============================
powershell -Command "Write-Host 'Configuring Registration plugin dependencies...' -ForegroundColor Yellow"
cd "%PLUGIN_DIR%\dependencies\"
call configure.bat
cd "%CURRENT_DIR%"

REM ===============================
powershell -Command "Write-Host 'Building Registration plugin x64' -ForegroundColor Yellow"
"%MSBUILD_PATH%" "%PLUGIN_DIR%\BIM2XRUnityPlugin.sln" /p:RestorePackagesConfig=true /t:restore
"%MSBUILD_PATH%" "%PLUGIN_DIR%\BIM2XRUnityPlugin.sln" /p:Configuration="%CONFIGURATION%" /p:Platform="x64" /maxcpucount

powershell -Command "Write-Host 'Building Registration plugin ARM64' -ForegroundColor Yellow"
"%MSBUILD_PATH%" "%PLUGIN_DIR%\BIM2XRUnityPlugin.sln" /p:RestorePackagesConfig=true /t:restore
"%MSBUILD_PATH%" "%PLUGIN_DIR%\BIM2XRUnityPlugin.sln" /p:Configuration="%CONFIGURATION%" /p:Platform="ARM64" /maxcpucount

REM ===============================
powershell -Command "Write-Host 'Building Server' -ForegroundColor Yellow"
"%MSBUILD_PATH%" "%SERVER_DIR%\ServidorPCJose.sln" /p:RestorePackagesConfig=true /t:restore
"%MSBUILD_PATH%" "%SERVER_DIR%\ServidorPCJose.sln" /p:Configuration="%CONFIGURATION%" /maxcpucount

REM ===============================
powershell -Command "Write-Host 'Configuring Registration dependencies...' -ForegroundColor Yellow"
cd "%REG_DIR%\dependencies\"
call configure.bat
cd "%CURRENT_DIR%"

REM ===============================
powershell -Command "Write-Host 'Building Registration' -ForegroundColor Yellow"
"%MSBUILD_PATH%" "%REG_DIR%\Registrador.sln" /p:RestorePackagesConfig=true /t:restore
"%MSBUILD_PATH%" "%REG_DIR%\Registrador.sln" /p:Configuration="%CONFIGURATION%" /p:Platform="x64" /maxcpucount
