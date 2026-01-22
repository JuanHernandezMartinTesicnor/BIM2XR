# Servidor BIM2XR
Este repositorio contiene el código del servidor BIM2XR.
Es un proyecto .NET desarrollado en Visual Studio 2022, escrito en C#, y preparado para ejecutarse tanto en Windows como en Linux

## compilacion
Windows:
Mediante visual studio.

Linux:
Ir a la carpeta del proyecto y ejecutar:
    dotnet publish -c Release -r linux-x64

## Uso
windows:
Se usa para la red local mediante un archivo .bat, que prepara las rutas y lanza el ejecutable con los parámetros necesarios.

    ServidorPCJose.exe <GLB_FOLDER> <REGISTRY_POINTS_PATH> <QR_PATH> <ROOM_POINTS_PATH>

- **GLB_FOLDER**: Carpeta que contiene los archivos .glb que se enviarán al cliente.
- **REGISTRY_POINTS_PATH**: Carpeta con los puntos de registro.
- **QR_PATH**: Carpeta con los datos de QR.
- **ROOM_POINTS_PATH**: Carpeta con los puntos centrales de las salas.

Linux:
Se usa como servidor online lanzandolo como una aplicación de consola.

Ejecutar en primer plano:
    dotnet Servidor.dll

Ejecutar en segundo plano, seguira funcionando aunque se cierre la conexion SSH:
    nohup dotnet Servidor.dll > server.log 2>&1 &


Detener el servidor,
1 Buscar el proceso:
    ps aux | grep Servidor.dll

2 Detenerlo
    kill PID

2b Si fuera necesario forzar:
    kill -9 PID