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

            // 1. Solicitar nombres de vistas 3D dinámicamente
            List<View3D> selectedViews = new List<View3D>();

            while (true)
            {
                string input = Interaction.InputBox(
                    "Introduce el nombre de una vista 3D (o escribe 'c' para cancelar):",
                    "Seleccionar vistas");

                if (string.IsNullOrWhiteSpace(input))
                    continue;

                if (input.ToLower() == "c")
                    break;

                View3D view = new FilteredElementCollector(doc)
                    .OfClass(typeof(View3D))
                    .Cast<View3D>()
                    .FirstOrDefault(v => v.Name.Equals(input, StringComparison.OrdinalIgnoreCase));

                if (view != null)
                {
                    if (selectedViews.Any(v => v.Name.Equals(view.Name, StringComparison.OrdinalIgnoreCase)))
                    {
                        MessageBox.Show($"Ya has añadido la vista '{view.Name}'.");
                    }
                    else
                    {
                        selectedViews.Add(view);
                        MessageBox.Show($"Vista '{view.Name}' añadida correctamente.");
                    }
                }
                else
                {
                    MessageBox.Show($"No se encontró la vista 3D con el nombre '{input}'. Asegúrate de que el nombre es correcto.");
                }
            }

            if (selectedViews.Count < 1)
            {
                MessageBox.Show("No se seleccionaron vistas. Operación cancelada.");
                return Result.Cancelled;
            }

            // 2. Preguntar cuál es la fase más cercana a la realidad
            string viewNamesList = string.Join(", ", selectedViews.Select(v => v.Name));
            string closestToReality = Interaction.InputBox(
                $"Has seleccionado estas vistas: {viewNamesList}\n\n¿Cuál representa la fase más cercana a la realidad?",
                "Fase más real");

            bool exists = selectedViews.Any(v => v.Name.Equals(closestToReality, StringComparison.OrdinalIgnoreCase));

            if (!exists)
            {
                MessageBox.Show($"La fase '{closestToReality}' no coincide con ninguna de las vistas seleccionadas.");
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


            // 1. Crear carpeta de destino
            string fbxDirectoryPath = Path.Combine(projectFolder, "FBXFiles");

            if (!Directory.Exists(fbxDirectoryPath))
            {
                Directory.CreateDirectory(fbxDirectoryPath);
            }

            // 2. Preparar las rutas de archivos y exportar
            List<string> fbxFilePaths = new List<string>();

            using (Transaction tx = new Transaction(doc, "Exportar Vistas a FBX"))
            {
                tx.Start();

                FBXExportOptions exportOptions = new FBXExportOptions();

                foreach (View3D view in selectedViews)
                {
                    string fbxFilePath = Path.Combine(fbxDirectoryPath, $"{view.Name}.fbx");
                    ViewSet viewSet = new ViewSet();
                    viewSet.Insert(view);

                    doc.Export(fbxDirectoryPath, $"{view.Name}.fbx", viewSet, exportOptions);
                    fbxFilePaths.Add(fbxFilePath);
                }

                tx.Commit();
            }

            // 3. Convertir todos los FBX a GLB
            ConvertFBXListToGLB(fbxFilePaths, projectFolder, closestToReality);

            
            TaskDialog.Show("Exportación", "Fases exportadas y convertidas a GLB.");

            return Result.Succeeded;
        }
        

        private async void ConvertFBXListToGLB(List<string> fbxPaths, string projectFolder, string closestToReality)
        {
            // Ruta del script Python
            string scriptPath = Path.Combine(Class1.bimFolderPath, "ComplementoRevit", "convert_fbx_to_glb.py");

            // Crear carpeta de salida GLB si no existe
            string glbDirectory = Path.Combine(projectFolder, "GLBFiles");
            if (!Directory.Exists(glbDirectory))
            {
                Directory.CreateDirectory(glbDirectory);
            }

            // Crear la lista de argumentos para Blender
            List<string> arguments = new List<string> { "-b", "-P", $"\"{scriptPath}\"", "--" };

            // Diccionario para vincular FBX -> GLB
            Dictionary<string, string> fbxToGlb = new Dictionary<string, string>();

            foreach (string fbxPath in fbxPaths)
            {
                string fbxName = Path.GetFileNameWithoutExtension(fbxPath);
                string glbPath = Path.Combine(glbDirectory, $"{fbxName}.glb");
                fbxToGlb[fbxPath] = glbPath;

                arguments.Add($"\"{fbxPath}\"");
                arguments.Add($"\"{glbPath}\"");
            }

            // Ejecutar Blender
            ProcessStartInfo startInfo = new ProcessStartInfo
            {
                FileName = Class1.blenderExecutablePath,
                Arguments = string.Join(" ", arguments),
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
            string sourceGLBToCopy = null;

            foreach (var kvp in fbxToGlb)
            {
                string name = Path.GetFileNameWithoutExtension(kvp.Key);
                if (name.Equals(closestToReality, StringComparison.OrdinalIgnoreCase))
                {
                    sourceGLBToCopy = kvp.Value;
                    break;
                }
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
    }
}




