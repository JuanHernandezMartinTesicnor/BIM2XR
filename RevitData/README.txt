Información sobre los archivos presentas en cada una de las subcarpetas de RevitData:

Cada vez que se ejecuta el complemento de Revit se genera una subcarpeta con el nombre del proyecto que contiene las siguientes subcarpetas:

CoserGLBToReality: contiene el archivo GLB de la vista 3D que más se aproxima al estado real de la edificación que se haya indicado sin puertas (ya que así el algoritmo de reconocimiento posiciona mejor el holograma).
 
FBXFiles: contiene todos los FBX de los modelos que se exportan.

GLBFiles:contiene todos los GLB de los modelos que se exportan.

QRData: contiene las coordenadas para posicionar el modelo digital al utilizar la función QR.

RegistryPoints: contiene la nube de puntos generada a partir del GLB situado en CoserGLBToReality.

RoomsData: contiene el centro de los volúmenes cerrados (habitaciones) que forman el modelo digital.

generateRoomData.bat: se trata del ejecutable que genera los archivos que se ubican en RegistryPoints y RoomsData.

LaunchServer.bat: se trata del ejecutable que inicia el servidor que se conecta con las HoloLens 2.


Pasos que tendrá que hacer el usuario para utilizar la aplicación:

1. Ejecutar el complemento de Revit y ubicarse dentro de la subcarpeta con el nombre del proyecto de Revit situada en RevitData.

2. En GLBFiles borrar los GLB vacíos que no contienen elementos 3D.

3. Ejecutar (doble click) elgenerateRoomData.bat.

4. Ejecutar (doble click) LaunchServer.bat.

5. Abrir aplicación en HoloLens 2.
