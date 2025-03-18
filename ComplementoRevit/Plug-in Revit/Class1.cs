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

            if (!phaseExists)
            {
                MessageBox.Show($"La vista 3D '{closestToReality}' no existe en el proyecto. Asegúrese de que el nombre es correcto.");
                return Result.Failed;
            }

            // Preguntar al usuario por las coordenadas X, Y, Z
            string coordX = Interaction.InputBox("¿Cuáles son las coordenadas en X?", "Coordenada X", "-1.76");
            string coordY = Interaction.InputBox("¿Cuáles son las coordenadas en Y?", "Coordenada Y", "-1.65");
            string coordZ = Interaction.InputBox("¿Cuáles son las coordenadas en Z?", "Coordenada Z", "-0.35");

            // Definir la ruta del archivo
            string qrCoordinatesFolder = Path.Combine(Class1.bimFolderPath, "QRdata");
            string estudioFilePath = Path.Combine(qrCoordinatesFolder, "BIM2XR_Datos.txt");

            if (!Directory.Exists(qrCoordinatesFolder))
            {
                Directory.CreateDirectory(qrCoordinatesFolder);
            }

            // Leer el contenido actual del archivo
            List<string> lines = new List<string>();
            if (File.Exists(estudioFilePath))
            {
                lines = File.ReadAllLines(estudioFilePath).ToList();
            }

            if (lines.Count == 0)
            {
                lines.Add("Texto fijo en la primera línea");
            }

            while (lines.Count < 7) lines.Add("");

            lines[6] = closestToReality;
            lines[0] = coordX;
            lines[1] = coordY;
            lines[2] = coordZ;

            File.WriteAllLines(estudioFilePath, lines);

            // Obtener las vistas 3D de las fases y exportarlas como FBX
            View3D phase1View = FindViewByName(doc, phase1Name);
            View3D phase2View = FindViewByName(doc, phase2Name);

            if (phase1View == null || phase2View == null)
            {
                TaskDialog.Show("Error", "No se encontraron las vistas.");
                return Result.Failed;
            }

            // Definir la ruta para los archivos FBX y asegurarse de que la carpeta exista
            string fbxDirectoryPath = Path.Combine(Class1.bimFolderPath, "FBXFiles");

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
            ConvertFBXToGLB(fbxFilePath1, fbxFilePath2);

            // Iniciar el servidor TCP
            StartTCPServer();

            TaskDialog.Show("Exportación", "Fases exportadas, convertidas a GLB y servidor TCP iniciado.");

            return Result.Succeeded;
        }

        private View3D FindViewByName(Document doc, string viewName)
        {
            return new FilteredElementCollector(doc)
                .OfClass(typeof(View3D))
                .Cast<View3D>()
                .FirstOrDefault(v => v.Name.Equals(viewName, StringComparison.OrdinalIgnoreCase));
        }

        private async void ConvertFBXToGLB(string fbx1, string fbx2)
        {
            // Ruta del script Python: ahora está en la subcarpeta "BIM2XR\ComplementoRevit"
            string scriptPath = Path.Combine(Class1.bimFolderPath, "ComplementoRevit", "convert_fbx_to_glb.py");

            // Ruta para los archivos GLB, ahora se guardarán en la carpeta "BIM2XR\GLBFiles"
            string glbFilePath1 = Path.Combine(Class1.bimFolderPath, "GLBFiles", $"{Path.GetFileNameWithoutExtension(fbx1)}.glb");
            string glbFilePath2 = Path.Combine(Class1.bimFolderPath, "GLBFiles", $"{Path.GetFileNameWithoutExtension(fbx2)}.glb");

            // Ruta para los archivos FBX, ahora se toman de la carpeta "BIM2XR\FBXFiles"
            string fbxFilePath1 = Path.Combine(Class1.bimFolderPath, "FBXFiles", Path.GetFileName(fbx1));
            string fbxFilePath2 = Path.Combine(Class1.bimFolderPath, "FBXFiles", Path.GetFileName(fbx2));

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
                }
            }
        }

        private void StartTCPServer()
        {
            string serverExePath = Path.Combine(Class1.bimFolderPath, @"Servidor\ServidorPCJose\bin\Release\ServidorPCJose.exe");
            if (File.Exists(serverExePath))
            {
                Process.Start(serverExePath);
            }
            else
            {
                TaskDialog.Show("Error", "No se encontró el servidor TCP.");
            }
        }
    }
}




