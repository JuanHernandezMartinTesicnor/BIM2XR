# Separador de salas

Este repositorio contiene el código del separador de salas. Es un proyecto de Visual Studio 2022 escrito en C++.

## Uso

```
RoomDivision.exe arg1 arg2
```
- **arg1**: Dirección del archivo de malla de triángulos.
- **arg2**: (*Opcional*) Directorio donde exportar las nubes de puntos. Por defecto las nubes de puntos se exportan en el mismo directorio que el ejecutable, dentro de una carpeta con el mismo nombre que el archivo de malla de triángulos.

Ejemplos de uso:
```
RoomDivision.exe .\archivo3d.glb
RoomDivision.exe .\archivo3d.glb .\carpeta-cualquiera
```

## Preparación para programar

Para poder trabajar en este proyecto es necesario configurar sus dependencias. 

Puedes ejecutar el archivo ```dependencies/configure.bat``` para **descargar las dependencias y compilar la solución de manera automática**.

También puedes configurarlas de manera manual según los siguientes pasos.

- Clonar este repositorio ```git clone https://github.com/JuanHernandezMartinTesicnor/Separador-de-salas.git```
- Descargar [Embree 4.3.3](https://github.com/RenderKit/embree/releases) y añadir el contenido del archivo comprimido dentro de *dependencies/embree*.
- Descargar [Open3D 0.19.0](https://github.com/isl-org/Open3D/releases) y añadir el contenido de la carpeta "*open3d-devel-windows-amd64-XX.YY.ZZ*" (o similar) del archivo comprimido dentro de *dependencies/open3d*.
- Descargar [Eigen 3.4.0](https://gitlab.com/libeigen/eigen/-/releases) y añadir la carpeta "*Eigen*", que se encuentra dentro de la carpeta "*eigen-3.4.0*" en el archivo comprimido, dendro de *dependencies/eigen*.

La estructura del directorio "*dependencies*" tiene que verse de la siguiente manera:
```
dependencies
├───eigen
│   └───Eigen
│       └───...
├───embree
│   ├───bin
│   │   └───...
│   ├───doc
│   ├───include
│   │   └───...
│   ├───lib
│   │   └───...
│   └───src
│       └───...
└───open3d
    ├───bin
    │   └───...
    ├───CMake
    ├───include
    │   └───...
    └───lib
```
  

Es posible que se puedan usar versiones distintas a las requeridas pero no se garantiza que estas funcionen.
