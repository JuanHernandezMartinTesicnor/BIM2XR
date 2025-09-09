@echo off
REM Archivo: procesar_glb.bat

REM === RUTAS FIJAS === CAMBIAR PROYECTNAME
set "GLB_FOLDER=GLBFiles"
set "FBX_FOLDER=FBXFiles"
set "EXE_PATH=..\..\Servidor\ServidorPCJose\bin\Release\ServidorPCJose.exe"
set "REGISTRY_POINTS_PATH=RegistryPoints"
set "ROOM_POINTS_PATH=RoomsData"
set "QR_PATH=QRData"

REM === NECESARIO PARA VARIABLES DENTRO DEL BUCLE ===
setlocal enabledelayedexpansion

REM === BORRAR GLB VACÍOS (<= 1 KB) Y SUS FBX CORRESPONDIENTES ===
for %%F in ("%GLB_FOLDER%\*.glb") do (
    if %%~zF LEQ 1024 (
        echo Borrando archivo glb vacío: %%F
        del "%%F"

        REM Buscar y borrar el FBX correspondiente en FBXFiles
        set "FBX_FILE=%FBX_FOLDER%\%%~nF.fbx"
        if exist "!FBX_FILE!" (
            echo Borrando archivo fbx duplicado: !FBX_FILE!
            del "!FBX_FILE!"
        )
    )
)

REM === EJECUTAR EL PROGRAMA C# ===
echo "%EXE_PATH%" "%GLB_FOLDER%" "%REGISTRY_POINTS_PATH%" "%QR_PATH%" "%ROOM_POINTS_PATH%"
"%EXE_PATH%" "%GLB_FOLDER%" "%REGISTRY_POINTS_PATH%" "%QR_PATH%" "%ROOM_POINTS_PATH%"

endlocal

echo Proceso completado.
pause