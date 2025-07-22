Instrucciones para descargar el complemento de Revit:

1. Descargar Autodesk Revit.

2. Abrir con Visual Studio el archivo "Plug_in_Revit.sln" ubicado en la ruta BIM2XR\ComplementoRevit.

3. Abrir explorador de soluciones. Clic derecho en el proyecto "Plug_in_Revit" y darle a "Agregar", "Referencia". Pulsar "Examinar" (botón al lado de Aceptar) y agregar las referencias RevitAPI.dll y RevitAPIUI.dll que se encuentran en la ruta C:\Program Files\Autodesk\Revit 2025 (versión de Revit descargada). Pulsar aceptar.

4. En caso de no tener descargada la versión Revit 2024, en la barra de herramientas superior de Visual Studio entrar en Depurar/Propiedades de depuración de Plug_in_Revit y en "Eventos de compilación". En línea de comandos del evento posterior a la compilación modificar las siguientes líneas:

copy "$(ProjectDir)*.addin" "$(AppData)\Autodesk\Revit\Addins\2024"
copy "$(ProjectDir)bin\debug\*.dll" "$(AppData)\Autodesk\Revit\Addins\2024"

Lo único que se debe modificar es el año de versión de Revit que se tiene descargado. Ejemplo, si me descargo Revit 2025 la modificación es la siguiente:

copy "$(ProjectDir)*.addin" "$(AppData)\Autodesk\Revit\Addins\2025"
copy "$(ProjectDir)bin\debug\*.dll" "$(AppData)\Autodesk\Revit\Addins\2025"

5. Clic derecho en la solución del proyecto y darle a "Compilar solución".

6. Abrir Revit. Aceptar las modificaciones del complemento en la ventana emergente que sale al iniciar un proyecto en Revit. En la pestaña de complementos deberá salir el botón de "Bim2XR".

Nota: en caso de modificar el código del complemento de Revit se deberá acceder a las rutas del .dll y .addin generados, es decir, "C:\Users\nombre_usuario\AppData (esta carpeta está oculta)\Roaming\Autodesk\Revit\Addins\2024 (año de la versión de Revit descargada)", borrar el .dll y .addin y volver a compilar la solución de Visual Studio. Estos archivos no se sobrescriben por lo que hay que borrarlos de forma manual para introducir cambios.
