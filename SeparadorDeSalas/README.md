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

Para poder trabajar en este proyecto hay que seguir los siguientes pasos para poder añadir las dependencias necesarias.

- Clonar este repositorio ```git clone https://github.com/JuanHernandezMartinTesicnor/Separador-de-salas.git```
- Descargar [Embree 4.3.1](https://github.com/RenderKit/embree/releases) y añadir el contenido del archivo comprimido dentro de *dependencies/embree*.
- Descargar [Open3D 0.18.0](https://github.com/isl-org/Open3D/releases) y añadir el contenido de la carpeta "*open3d-devel-windows-amd64-0.18.0*" (o similar) del archivo comprimido dentro de *dependencies/open3d*.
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
  
- Editar el archivo *dependencies/open3d/include/Open3D.h* y añadir la definición ```#ifndef OPEN3D_NO_GRAPHICS ... #endif```. Es necesario recoger todos los ```#includes "open3d/visualization/..."```.
  Ejemplo:
  ```
  #ifndef OPEN3D_NO_GRAPHICS
  #include "open3d/visualization/gui/Application.h"
  #include "open3d/visualization/gui/Button.h"
  ...
  #endif // !OPEN3D_NO_GRAPHICS
  ```

Es posible que se puedan usar versiones distintas a las requeridas pero no se garantiza que estas funcionen.
