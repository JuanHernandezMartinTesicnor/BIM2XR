// Importación de bibliotecas necesarias para interactuar con Revit, archivos, rutas, y realizar operaciones en segundo plano.
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Windows.Media.Imaging;
using Microsoft.VisualBasic;
using System.Linq;
using System.Windows.Forms;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Threading;

namespace Plug_in_Revit
{
    // Clase principal del plugin que implementa IExternalApplication para gestionar el inicio y cierre del plugin en Revit.
    public class Class1 : IExternalApplication
    {   // Ruta del archivo dentro de la carpeta C del PC en la que se almacenan las rutas de la carpeta BIMV.2 y de Blender.exe 
        private static string configFilePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Plug_in_Revit", "config.txt");
        internal static string bimFolderPath;// Almacena la ruta de la carpeta BIMV.2
        internal static string blenderExecutablePath;// Almacena la ruta del ejecutable de Blender

        // Método llamado al cerrar Revit; devuelve Succeeded para indicar que el cierre fue exitoso.
        public Result OnShutdown(UIControlledApplication application)
        {
            return Result.Succeeded;
        }
        // Método llamado al iniciar Revit; crea un panel de Ribbon y carga la configuración inicial
        public Result OnStartup(UIControlledApplication application)
        {
            // Cargar o solicitar la ruta de BIM2XR y el ejecutable de Blender
            LoadConfig();

            // Crear un RibbonPanel en la pestaña Add-Ins de Revit
            RibbonPanel panel = application.CreateRibbonPanel("V.1");

            string assemblyPath = Assembly.GetExecutingAssembly().Location;

            // Crear un botón en el panel con un icono si existe
            PushButtonData buttonData = new PushButtonData("Button2", "BIM2XR", assemblyPath, "Plug_in_Revit.CommandHello");
            string iconPath = Path.Combine(bimFolderPath, "ComplementoRevit", "icon.png");
            if (File.Exists(iconPath))
            {
                Uri uriImage = new Uri(iconPath, UriKind.Absolute);
                BitmapImage icon = new BitmapImage(uriImage);
                buttonData.LargeImage = icon;
            }

            panel.AddItem(buttonData);
            return Result.Succeeded;
        }
        // Método para cargar la configuración del archivo config.txt
        public void LoadConfig()
        {
            // Leer el archivo de configuración si existe y cargar rutas de BIM y Blender
            if (File.Exists(configFilePath))
            {
                var configLines = File.ReadAllLines(configFilePath);
                if (configLines.Length > 0)
                {
                    bimFolderPath = configLines[0].Trim();
                }
                if (configLines.Length > 1)
                {
                    blenderExecutablePath = configLines[1].Trim();
                }
            }

            // Verificar rutas y solicitar al usuario si están vacías o incorrectas
            if (string.IsNullOrEmpty(bimFolderPath) || !Directory.Exists(bimFolderPath))
            {
                bimFolderPath = GetFolderPath("Seleccione la carpeta BIM2XR");
                if (string.IsNullOrEmpty(bimFolderPath))
                {
                    TaskDialog.Show("Error", "No se seleccionó ninguna carpeta.");
                    return;
                }
                SaveConfig();
            }
            //Crea una ventana en Revit para que el usuario seleccione el archivo Blender.exe y obtener la ruta.
            if (string.IsNullOrEmpty(blenderExecutablePath) || !File.Exists(blenderExecutablePath))
            {
                OpenFileDialog openFileDialog = new OpenFileDialog();
                openFileDialog.Title = "Seleccione el ejecutable Blender.exe";
                openFileDialog.Filter = "Archivos EXE|*.exe";
                if (openFileDialog.ShowDialog() == DialogResult.OK)
                {
                    blenderExecutablePath = openFileDialog.FileName;
                    SaveConfig();
                }
                else
                {
                    TaskDialog.Show("Error", "No se seleccionó el ejecutable de Blender.");
                }
            }
        }
        // Método para obtener la ruta de una carpeta con un cuadro de diálogo
        private string GetFolderPath(string description)
        {
            using (FolderBrowserDialog folderBrowserDialog = new FolderBrowserDialog())
            {
                folderBrowserDialog.Description = description;
                DialogResult result = folderBrowserDialog.ShowDialog();
                if (result == DialogResult.OK && !string.IsNullOrWhiteSpace(folderBrowserDialog.SelectedPath))
                {
                    return folderBrowserDialog.SelectedPath;
                }
            }
            return null;
        }
        // Método para guardar la configuración actual en el archivo config.txt
        internal static void SaveConfig()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(configFilePath));
            File.WriteAllLines(configFilePath, new string[] { bimFolderPath, blenderExecutablePath });
        }
    }
    // Clase del comando principal implementada como IExternalCommand.
    [Transaction(TransactionMode.Manual)]
    public class CommandHello : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            // Volver a cargar la configuración para verificar las rutas de BIMV.2 y Blender.exe.
            Class1 class1 = new Class1();
            class1.LoadConfig();

            // Obtener el documento activo
            UIDocument uiDoc = commandData.Application.ActiveUIDocument;
            Document doc = uiDoc.Document;

           // Obtener ruta de BIM2XR desde la variable estática
            string bim2xrPath = Class1.bimFolderPath;

            // Obtener el nombre del proyecto (sin extensión)
            string projectName = Path.GetFileNameWithoutExtension(doc.Title);
            string projectFolder = Path.Combine(bim2xrPath, "RevitData", projectName);

            // Crear la carpeta del proyecto si no existe
            if (!Directory.Exists(projectFolder))
            {
                Directory.CreateDirectory(projectFolder);
            }

            // Crear subcarpetas dentro del proyecto
            string[] subFolders = { "CloserGLBToReality", "GLBFiles", "QRData", "RoomsData" };
            foreach (string folder in subFolders)
            {
                string subFolderPath = Path.Combine(projectFolder, folder);
                if (!Directory.Exists(subFolderPath))
                {
                    Directory.CreateDirectory(subFolderPath);
                }
            }

            // Copiar archivos .bat desde BIM2XR
            string[] batFiles = { "generateRoomData.bat", "LaunchServer.bat" };
            foreach (string batFile in batFiles)
            {
                string sourcePath = Path.Combine(bim2xrPath, batFile);
                string destinationPath = Path.Combine(projectFolder, batFile);

                if (File.Exists(sourcePath))
                {
                    File.Copy(sourcePath, destinationPath, overwrite: true);
                }
                else
                {
                    TaskDialog.Show("Error", $"No se encontró el archivo: {batFile} en la ruta BIM2XR.");
                }
            }

            // Solicitar nombres de las fases
            string phase1Name = Interaction.InputBox("¿Cuál es la primera fase que quieres exportar?", "Primera Fase", "Fase 1");
            string phase2Name = Interaction.InputBox("¿Cuál es la segunda fase que quieres exportar?", "Segunda Fase", "Fase 2");

            // Preguntar cuál de las dos fases es la más cercana a la realidad
            string closestToReality = Interaction.InputBox("¿Cuál es la fase más cercana a la realidad?", "Fase más real", phase1Name);

            // Validar que la vista 3D de la fase más cercana a la realidad existe
            bool phaseExists = false;
            foreach (View3D view in new FilteredElementCollector(doc).OfClass(typeof(View3D)).Cast<View3D>())
            {
                if (view.Name.Equals(closestToReality, StringComparison.OrdinalIgnoreCase))
                {
                    phaseExists = true;
                    break;
                }
            }

            // Validar que el nombre introducido coincide con una de las fases proporcionadas
            bool matchesInputPhases =
                closestToReality.Equals(phase1Name, StringComparison.OrdinalIgnoreCase) ||
                closestToReality.Equals(phase2Name, StringComparison.OrdinalIgnoreCase);

            if (!phaseExists)
            {
                MessageBox.Show($"La vista 3D '{closestToReality}' no existe en el proyecto. Asegúrese de que el nombre es correcto.");
                return Result.Failed;
            }
            else if (!matchesInputPhases)
            {
                MessageBox.Show($"La fase más cercana a la realidad ('{closestToReality}') no coincide con ninguna de las dos fases proporcionadas ('{phase1Name}' o '{phase2Name}').");
                return Result.Failed;
            }


            // Preguntar al usuario si quiere introducir la ubicación del QR
            string respuestaQR = Microsoft.VisualBasic.Interaction.InputBox(
                "¿Quieres introducir la ubicación del QR? (S/N)", "Ubicación QR", "S");

            // Convertir a mayúsculas y eliminar espacios por si acaso
            respuestaQR = respuestaQR.Trim().ToUpper();

            // Declarar rutas al principio para que estén disponibles en ambos bloques
            string qrDataFolder = Path.Combine(projectFolder, "QRData");
            string qrDataFilePath = Path.Combine(qrDataFolder, "QRData.txt");

            if (respuestaQR == "S")
            {
                // Asegurarse de que existe la carpeta QRData
                if (!Directory.Exists(qrDataFolder))
                {
                    Directory.CreateDirectory(qrDataFolder);
                }

                // Pedir los valores al usuario
                string inputX = Microsoft.VisualBasic.Interaction.InputBox("Introduce la posición en X:", "Coordenada X", "0");
                string inputY = Microsoft.VisualBasic.Interaction.InputBox("Introduce la posición en Y:", "Coordenada Y", "0");
                string inputZ = Microsoft.VisualBasic.Interaction.InputBox("Introduce la altura (Z):", "Coordenada Z", "0");

                string inputRotX = Microsoft.VisualBasic.Interaction.InputBox("Introduce la rotación en X (grados):", "Rotación X", "0");
                string inputRotY = Microsoft.VisualBasic.Interaction.InputBox("Introduce la rotación en Y (grados):", "Rotación Y", "0");
                string inputRotZ = Microsoft.VisualBasic.Interaction.InputBox("Introduce la rotación en Z (grados):", "Rotación Z", "0");

                // Crear una lista con los datos
                List<string> qrDataLines = new List<string>
                    {
                        inputX,
                        inputY,
                        inputZ,
                        inputRotX,
                        inputRotY,
                        inputRotZ
                    };

                // Escribir (sobrescribir) el archivo con los datos
                File.WriteAllLines(qrDataFilePath, qrDataLines);
            }
            else
            {
                // Si la carpeta o el archivo no existen, los crea y escribe 6 ceros
                bool folderExists = Directory.Exists(qrDataFolder);
                bool fileExists = File.Exists(qrDataFilePath);

                if (!folderExists)
                {
                    Directory.CreateDirectory(qrDataFolder);
                }

                if (!fileExists)
                {
                    List<string> defaultData = Enumerable.Repeat("0", 6).ToList();
                    File.WriteAllLines(qrDataFilePath, defaultData);
                }
                // Si ambos existen, no hace nada
            }


            // Obtener las vistas 3D de las fases y exportarlas como FBX
            View3D phase1View = FindViewByName(doc, phase1Name);
            View3D phase2View = FindViewByName(doc, phase2Name);

            if (phase1View == null || phase2View == null)
            {
                TaskDialog.Show("Error", "No se encontraron las vistas.");
                return Result.Failed;
            }

            // Definir la ruta para los archivos FBX y asegurarse de que la carpeta exista
            string fbxDirectoryPath = Path.Combine(projectFolder, "FBXFiles");

            // Asegurarse de que la carpeta "FBXFiles" exista
            if (!Directory.Exists(fbxDirectoryPath))
            {
                Directory.CreateDirectory(fbxDirectoryPath);
            }

            string fbxFilePath1 = Path.Combine(fbxDirectoryPath, $"{phase1Name}.fbx");
            string fbxFilePath2 = Path.Combine(fbxDirectoryPath, $"{phase2Name}.fbx");

            // Asegurarse de que se exporten a la ruta correcta
            using (Transaction tx = new Transaction(doc, "Exportar Fases a FBX"))
            {
                tx.Start();

                FBXExportOptions exportOptions = new FBXExportOptions();

                // Exportar las vistas 3D de las fases
                ViewSet viewSet1 = new ViewSet();
                viewSet1.Insert(phase1View);
                doc.Export(fbxDirectoryPath, $"{phase1Name}.fbx", viewSet1, exportOptions);

                ViewSet viewSet2 = new ViewSet();
                viewSet2.Insert(phase2View);
                doc.Export(fbxDirectoryPath, $"{phase2Name}.fbx", viewSet2, exportOptions);

                tx.Commit();
            }

            // Convertir los archivos FBX a GLB
            ConvertFBXToGLB(fbxFilePath1, fbxFilePath2, projectFolder, closestToReality);

            /*
            // Esperar a que aparezca un archivo GLB actualizado en CloserGLBToReality
            string closerGLBFolder = Path.Combine(projectFolder, "CloserGLBToReality");
            
            const int maxWaitTimeMs = 60000; // Máximo 60 segundos de espera
            const int checkIntervalMs = 500; // Cada 0.5 segundos
            int waitedMs = 0;
            bool fileReady = false;

            while (waitedMs < maxWaitTimeMs)
            {
                if (Directory.Exists(closerGLBFolder))
                {
                    var glbFiles = Directory.GetFiles(closerGLBFolder, "*.glb");

                    foreach (var glbFile in glbFiles)
                    {
                        var lastWrite = File.GetLastWriteTime(glbFile);
                        if ((DateTime.Now - lastWrite).TotalSeconds <= 10) // Cambia si necesitas más margen
                        {
                            fileReady = true;
                            break;
                        }
                    }
                }

                if (fileReady)
                    break;

                Thread.Sleep(checkIntervalMs);
                waitedMs += checkIntervalMs;
            }

            if (!fileReady)
            {
                TaskDialog.Show("Error", "No se detectó ningún archivo .glb actualizado en CloserGLBToReality.");
                return Result.Failed;
            }

            string generateRoomDataBat = Path.Combine(projectFolder, "generateRoomData.bat");

            if (File.Exists(generateRoomDataBat))
            {
                var processInfo = new ProcessStartInfo
                {
                    FileName = generateRoomDataBat,
                    UseShellExecute = true,  // Necesario para ejecutar .bat con extensión asociada
                    CreateNoWindow = false    // Mostrar o no la ventana de consola 
                };

                using (var process = Process.Start(processInfo))
                {
                    process.WaitForExit(); // Espera a que termine el .bat
                }

            }
            */

            // Iniciar el servidor TCP
            //StartTCPServer(projectFolder);

            TaskDialog.Show("Exportación", "Fases exportadas y convertidas a GLB.");

            return Result.Succeeded;
        }
        

        private View3D FindViewByName(Document doc, string viewName)
        {
            return new FilteredElementCollector(doc)
                .OfClass(typeof(View3D))
                .Cast<View3D>()
                .FirstOrDefault(v => v.Name.Equals(viewName, StringComparison.OrdinalIgnoreCase));
        }

        private async void ConvertFBXToGLB(string fbx1, string fbx2, string projectFolder, string closestToReality)
        {
            // Ruta del script Python
            string scriptPath = Path.Combine(Class1.bimFolderPath, "ComplementoRevit", "convert_fbx_to_glb.py");

            // Rutas de entrada FBX
            string fbxFilePath1 = Path.Combine(projectFolder, "FBXFiles", Path.GetFileName(fbx1));
            string fbxFilePath2 = Path.Combine(projectFolder, "FBXFiles", Path.GetFileName(fbx2));

            // Asegurar que la carpeta GLBFiles exista
            string glbDirectory = Path.Combine(projectFolder, "GLBFiles");
            if (!Directory.Exists(glbDirectory))
            {
                Directory.CreateDirectory(glbDirectory);
            }

            // Rutas de salida GLB
            string glbFilePath1 = Path.Combine(glbDirectory, $"{Path.GetFileNameWithoutExtension(fbx1)}.glb");
            string glbFilePath2 = Path.Combine(glbDirectory, $"{Path.GetFileNameWithoutExtension(fbx2)}.glb");

            // Ejecutar Blender con el script
            ProcessStartInfo startInfo = new ProcessStartInfo
            {
                FileName = Class1.blenderExecutablePath,
                Arguments = $"-b -P \"{scriptPath}\" -- \"{fbxFilePath1}\" \"{glbFilePath1}\" \"{fbxFilePath2}\" \"{glbFilePath2}\"",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };

            using (Process process = new Process())
            {
                process.StartInfo = startInfo;
                process.Start();

                Task<string> outputTask = process.StandardOutput.ReadToEndAsync();
                Task<string> errorTask = process.StandardError.ReadToEndAsync();

                await Task.Run(() => process.WaitForExit());

                string output = await outputTask;
                string error = await errorTask;

                if (process.ExitCode != 0)
                {
                    TaskDialog.Show("Error", $"Error al convertir FBX a GLB:\n{error}");
                    return;
                }
            }

            // === Copiar el GLB correspondiente a la vista más cercana a la realidad ===
            string sourceGLBToCopy = "";

            string name1 = Path.GetFileNameWithoutExtension(fbx1);
            string name2 = Path.GetFileNameWithoutExtension(fbx2);

            if (name1.Equals(closestToReality, StringComparison.OrdinalIgnoreCase))
            {
                sourceGLBToCopy = glbFilePath1;
            }
            else if (name2.Equals(closestToReality, StringComparison.OrdinalIgnoreCase))
            {
                sourceGLBToCopy = glbFilePath2;
            }

            if (!string.IsNullOrEmpty(sourceGLBToCopy))
            {
                string closerGLBDirectory = Path.Combine(projectFolder, "CloserGLBToReality");
                if (!Directory.Exists(closerGLBDirectory))
                {
                    Directory.CreateDirectory(closerGLBDirectory);
                }

                string destinationGLB = Path.Combine(closerGLBDirectory, $"{closestToReality}.glb");

                try
                {
                    File.Copy(sourceGLBToCopy, destinationGLB, overwrite: true);
                }
                catch (Exception ex)
                {
                    TaskDialog.Show("Error", $"No se pudo copiar el archivo GLB más cercano a la realidad:\n{ex.Message}");
                }
            }
        }

        private void StartTCPServer(string projectFolder)
        {
            string launchBatPath = Path.Combine(projectFolder, "LaunchServer.bat");

            if (File.Exists(launchBatPath))
            {
                var processInfo = new ProcessStartInfo
                {
                    FileName = launchBatPath,
                    UseShellExecute = true,  // Necesario para ejecutar .bat
                    CreateNoWindow = false   // Cambia a true si no quieres ver la ventana de consola
                };

                Process.Start(processInfo);
            }
            else
            {
                TaskDialog.Show("Error", "No se encontró LaunchServer.bat en la carpeta del proyecto.");
            }
        }
    }
}




