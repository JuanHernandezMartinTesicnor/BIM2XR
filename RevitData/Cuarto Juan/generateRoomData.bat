@echo off
REM Archivo: procesar_glb.bat

REM === RUTAS FIJAS ===
set "GLB_FOLDER=..\..\..\..\RevitData\CuartoJuan\CloserGLBToReality"
set "EXE_PATH=..\..\SeparadorDeSalas\x64\Release\RoomDivision.exe"

REM === OBTENER EL ARCHIVO .GLB ===
for %%f in ("%GLB_FOLDER%\*.glb") do set "GLB_PATH=%%f"

REM Verificar que se encontró un archivo .glb
if not defined GLB_PATH (
    echo No se encontró archivo .glb en la carpeta: %GLB_FOLDER%
    pause
    exit /b
)

REM === EJECUTAR EL PROGRAMA C# ===
echo Ejecutando el programa C# con el archivo: %GLB_PATH%
"%EXE_PATH%" "%GLB_PATH%"

echo Proceso completado.
pause