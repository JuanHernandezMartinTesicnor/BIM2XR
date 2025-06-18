@echo off
REM Archivo: procesar_glb.bat

REM === RUTAS FIJAS ===
set "OPEN_GLB_FOLDER=CloserGLBToReality"
set "CLOSED_GLB_FOLDER=GlbToCreateRoomData"
set "EXE_PATH=..\..\SeparadorDeSalas\x64\Release\RoomDivision.exe"
set "OPEN_OUTPUT_FOLDER=RegistryPoints\\"
set "CLOSED_OUTPUT_FOLDER=RoomsData\\"




REM === SALAS PARA EL REGISTRO ===
REM === OBTENER EL ARCHIVO .GLB ===
for %%f in ("%OPEN_GLB_FOLDER%\*.glb") do set "GLB_PATH=%%f"

REM Verificar que se encontró un archivo .glb
if not defined GLB_PATH (
    echo No se encontró archivo .glb en la carpeta: %OPEN_GLB_FOLDER%
    pause
    exit /b
)

REM === LIMPIAR CARPETA DE SALIDA (archivos y subcarpetas) ===
echo Limpiando carpeta de salida: %OPEN_OUTPUT_FOLDER%
for /d %%i in ("%OPEN_OUTPUT_FOLDER%\*") do rd /s /q "%%i"
del /q "%OPEN_OUTPUT_FOLDER%\*"

REM === EJECUTAR EL PROGRAMA C# ===
echo Ejecutando el programa C# con el archivo: %GLB_PATH%
echo "%EXE_PATH%" "%GLB_PATH%" "%OPEN_OUTPUT_FOLDER%"
"%EXE_PATH%" "%GLB_PATH%" "%OPEN_OUTPUT_FOLDER%"





REM === SALAS PARA EL MODO MANUAL ===
REM === OBTENER EL ARCHIVO .GLB ===
for %%f in ("%CLOSED_GLB_FOLDER%\*.glb") do set "GLB_PATH=%%f"

REM Verificar que se encontró un archivo .glb
if not defined GLB_PATH (
    echo No se encontró archivo .glb en la carpeta: %CLOSED_GLB_FOLDER%
    pause
    exit /b
)

REM === LIMPIAR CARPETA DE SALIDA (archivos y subcarpetas) ===
echo Limpiando carpeta de salida: %CLOSED_OUTPUT_FOLDER%
for /d %%i in ("%CLOSED_OUTPUT_FOLDER%\*") do rd /s /q "%%i"
del /q "%CLOSED_OUTPUT_FOLDER%\*"

REM === EJECUTAR EL PROGRAMA C# ===
echo Ejecutando el programa C# con el archivo: %GLB_PATH%
echo "%EXE_PATH%" "%GLB_PATH%" "%CLOSED_OUTPUT_FOLDER%"
"%EXE_PATH%" "%GLB_PATH%" "%CLOSED_OUTPUT_FOLDER%"

echo Proceso completado.
pause