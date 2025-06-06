@echo off
REM Archivo: procesar_glb.bat

REM === RUTAS FIJAS ===
set "GLB_FOLDER=CloserGLBToReality"
set "EXE_PATH=..\..\SeparadorDeSalas\x64\Release\RoomDivision.exe"
set "OUTPUT_FOLDER=RoomsData\\"

REM === OBTENER EL ARCHIVO .GLB ===
for %%f in ("%GLB_FOLDER%\*.glb") do set "GLB_PATH=%%f"

REM Verificar que se encontró un archivo .glb
if not defined GLB_PATH (
    echo No se encontró archivo .glb en la carpeta: %GLB_FOLDER%
    pause
    exit /b
)

REM === LIMPIAR CARPETA DE SALIDA (archivos y subcarpetas) ===
echo Limpiando carpeta de salida: %OUTPUT_FOLDER%
for /d %%i in ("%OUTPUT_FOLDER%\*") do rd /s /q "%%i"
del /q "%OUTPUT_FOLDER%\*"

REM === EJECUTAR EL PROGRAMA C# ===
echo Ejecutando el programa C# con el archivo: %GLB_PATH%
echo "%EXE_PATH%" "%GLB_PATH%" "%OUTPUT_FOLDER%"
"%EXE_PATH%" "%GLB_PATH%" "%OUTPUT_FOLDER%"

echo Proceso completado.
pause