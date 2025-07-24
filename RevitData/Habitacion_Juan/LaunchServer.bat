@echo off
REM Archivo: procesar_glb.bat

REM === RUTAS FIJAS === CAMBIAR PROYECTNAME
set "GLB_FOLDER=GLBFiles"
set "EXE_PATH=..\..\Servidor\ServidorPCJose\bin\Release\ServidorPCJose.exe"
set "REGISTRY_POINTS_PATH=RegistryPoints"
set "ROOM_POINTS_PATH=RoomsData"
set "QR_PATH=QRData"

REM === EJECUTAR EL PROGRAMA C# ===
echo "%EXE_PATH%" "%GLB_FOLDER%" "%REGISTRY_POINTS_PATH%" "%QR_PATH%" "%ROOM_POINTS_PATH%"
"%EXE_PATH%" "%GLB_FOLDER%" "%REGISTRY_POINTS_PATH%" "%QR_PATH%" "%ROOM_POINTS_PATH%"

echo Proceso completado.
pause