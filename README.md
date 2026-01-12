# Repositorio BIM2XR

Este repositorio contiene el código y recursos del proyecto BIM2XR.

Este repositorio se compone de los siguientes proyectos:

- [Aplicación de Unity para Hololens 2](BIM2XRHoloLens/).
- [Separador de salas](SeparadorDeSalas).
- [Servidor](Servidor).


Las carpetas y documentos que forman el proyecto son:

**BIM2XRHoloLens: en esta carpeta se encuentra la Build del proyecto de Unity.

ComplementoRevit: se trata del complemento de Revit en c# que genera los archivos GLB de las vistas 3D de los modelos estructurales. Para utilizarlo es necesario instalar Revit2024, Blender 4.1, Visual Studio 2022 y Python 3.12. Versiones más recientes no se han probado pero deberían de funcionar correctamente.

Filtros: contiene las familias de elementos 3D que utiliza el complemento de Revit para filtrar y generar cada uno de los archivos GLB para cada disciplina (arquitectura, estructura, MEP, etc).

**Plugin-de-registro: contiene el código encargado de generar la nube de puntos del entorno real y obtener la matriz de posicionamiento del modelo a partir de la comparación con la nube de puntos del modelo digital.

**RevitData: dentro de esta carpeta cada vez que se ejecuta el complemento de Revit se genera una subcarpeta con el nombre del proyecto en el que se generan todos los archivos necesarios para hacer funcionar la aplicación. *Leer README ubicado en RevitData*.

**SeparadorDeSalas: contiene el código encargado de transformar el modelo constructuvo en volumenes cerrados por salas y de transforma el modelo más cercano a la realidad a nube de putnos.

**Servidor: contiene el código del servidor en c# que pasa los archivos GLB, nubes de puntos y centros de sala a la aplicación de Unity instalada en las gafas.

generateRoomData.bat: contiene el ejecutable que transforma el modelo de la vista 3D más próxima a la realidad a nube de puntos y saca el centro las salas que forman la construcción. No se debe de tocar.

LaunchServer.bat: contiene el ejecutable que abre el servidor. No se debe de tocar.
