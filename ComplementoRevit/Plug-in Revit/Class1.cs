// Importación de bibliotecas necesarias para interactuar con Revit, archivos, rutas, y realizar operaciones en segundo plano.
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Microsoft.VisualBasic;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Controls;
using System.Windows.Forms;
using System.Windows.Media.Imaging;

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

            // =============================
            // CREAR ESTRUCTURAS DE CARPETAS
            // =============================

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

            // ============================
            // DEFINIR VISTAS 3D A EXPORTAR
            // ============================

            // 1. Solicitar nombres de vistas 3D dinámicamente
            List<View3D> selectedViews = new List<View3D>();

            while (true)
            {
                string input = Interaction.InputBox(
                    "Introduce el nombre de una vista 3D.Pulsa ACEPTAR cuando estén todas introducidas",
                    "Seleccionar vistas");

                // Si se pulsa Cancelar (devuelve cadena vacía), salir del bucle
                if (input == "")
                    break;

                // Si se pulsa Aceptar pero sin escribir nada, volver a pedir
                if (string.IsNullOrWhiteSpace(input))
                    continue;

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

            View3D vistaRealidad = selectedViews.FirstOrDefault(v => v.Name.Equals(closestToReality, StringComparison.OrdinalIgnoreCase));

            // =====================
            // COPIA Y FILTRO "_Arq"
            // =====================

            // Copiar las vistas 3D con sufijo "_Arq"
            List<View3D> copiedViews = new List<View3D>();

            using (Transaction txCopy = new Transaction(doc, "Copiar vistas 3D con sufijo _Arq"))
            {
                txCopy.Start();

                foreach (var originalView in selectedViews)
                {
                    string newViewName = originalView.Name + "_Arq";
                    bool viewExists = new FilteredElementCollector(doc)
                        .OfClass(typeof(View3D))
                        .Cast<View3D>()
                        .Any(v => v.Name.Equals(newViewName, StringComparison.OrdinalIgnoreCase));

                    if (viewExists)
                    {
                        MessageBox.Show($"Ya existe una vista con el nombre '{newViewName}', se omitirá la copia para esta vista.");
                        continue;
                    }

                    ElementId newViewId = doc.GetElement(originalView.Duplicate(ViewDuplicateOption.Duplicate))?.Id;

                    if (newViewId != null && newViewId != ElementId.InvalidElementId)
                    {
                        View3D newView = doc.GetElement(newViewId) as View3D;
                        if (newView != null)
                        {
                            newView.Name = newViewName;
                            copiedViews.Add(newView);
                        }
                    }
                }

                txCopy.Commit();
            }



            // Construimos la ruta al archivo de filtros
            string filtrosFolder = Path.Combine(bim2xrPath, "Filtros");
            string arquitecturaFilePath = Path.Combine(filtrosFolder, "Arquitectura.txt");

            // 1. Leer las categorías permitidas desde el archivo
            HashSet<string> categoriasPermitidas = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            if (File.Exists(arquitecturaFilePath))
            {
                foreach (string line in File.ReadAllLines(arquitecturaFilePath))
                {
                    string categoria = line.Trim();
                    if (!string.IsNullOrEmpty(categoria))
                        categoriasPermitidas.Add(categoria);
                }
            }
            else
            {
                MessageBox.Show($"No se encontró el archivo {arquitecturaFilePath}");
                return Result.Failed;
            }

            // 2. Aplicar el filtro a cada vista copiada
            using (Transaction txFilter = new Transaction(doc, "Aplicar filtro categorías"))
            {
                txFilter.Start();

                foreach (View3D view in copiedViews)
                {
                    // Ocultar todas las categorías de modelo que puedan ser ocultadas
                    Categories allCategories = doc.Settings.Categories;
                    foreach (Category cat in allCategories)
                    {
                        if (cat.CategoryType == CategoryType.Model && view.CanCategoryBeHidden(cat.Id))
                        {
                            view.SetCategoryHidden(cat.Id, true);
                        }
                    }

                    // Mostrar solo las categorías indicadas en el archivo Arquitectura.txt
                    foreach (string categoriaNombre in categoriasPermitidas)
                    {
                        Category cat = allCategories.get_Item(categoriaNombre);
                        if (cat != null && cat.CategoryType == CategoryType.Model && view.CanCategoryBeHidden(cat.Id))
                        {
                            view.SetCategoryHidden(cat.Id, false);
                        }
                    }
                }

                txFilter.Commit();
            }


            // =====================
            // COPIA Y FILTRO "_Est"
            // =====================

            // Copiar las vistas 3D con sufijo "_Est"
            List<View3D> copiedViewsEst = new List<View3D>();

            using (Transaction txCopyEst = new Transaction(doc, "Copiar vistas 3D con sufijo _Est"))
            {
                txCopyEst.Start();

                foreach (var originalView in selectedViews)
                {
                    string newViewName = originalView.Name + "_Est";
                    bool viewExists = new FilteredElementCollector(doc)
                        .OfClass(typeof(View3D))
                        .Cast<View3D>()
                        .Any(v => v.Name.Equals(newViewName, StringComparison.OrdinalIgnoreCase));

                    if (viewExists)
                    {
                        MessageBox.Show($"Ya existe una vista con el nombre '{newViewName}', se omitirá la copia para esta vista.");
                        continue;
                    }

                    ElementId newViewId = doc.GetElement(originalView.Duplicate(ViewDuplicateOption.Duplicate))?.Id;

                    if (newViewId != null && newViewId != ElementId.InvalidElementId)
                    {
                        View3D newView = doc.GetElement(newViewId) as View3D;
                        if (newView != null)
                        {
                            newView.Name = newViewName;
                            copiedViewsEst.Add(newView);
                        }
                    }
                }

                txCopyEst.Commit();
            }

            // Ruta al archivo de filtros Estructura.txt
            string estructuraFilePath = Path.Combine(filtrosFolder, "Estructura.txt");

            // Leer las categorías permitidas para estructura
            HashSet<string> categoriasEstructura = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            if (File.Exists(estructuraFilePath))
            {
                foreach (string line in File.ReadAllLines(estructuraFilePath))
                {
                    string categoria = line.Trim();
                    if (!string.IsNullOrEmpty(categoria))
                        categoriasEstructura.Add(categoria);
                }
            }
            else
            {
                MessageBox.Show($"No se encontró el archivo {estructuraFilePath}");
                return Result.Failed;
            }

            // Aplicar el filtro a las vistas copiadas con sufijo _Est
            using (Transaction txFilterEst = new Transaction(doc, "Aplicar filtro categorías estructura"))
            {
                txFilterEst.Start();

                foreach (View3D view in copiedViewsEst)
                {
                    // Ocultar todas las categorías de modelo
                    Categories allCategories = doc.Settings.Categories;
                    foreach (Category cat in allCategories)
                    {
                        if (cat.CategoryType == CategoryType.Model && view.CanCategoryBeHidden(cat.Id))
                        {
                            view.SetCategoryHidden(cat.Id, true);
                        }
                    }

                    // Mostrar solo las categorías indicadas en Estructura.txt
                    foreach (string categoriaNombre in categoriasEstructura)
                    {
                        Category cat = allCategories.get_Item(categoriaNombre);
                        if (cat != null && cat.CategoryType == CategoryType.Model && view.CanCategoryBeHidden(cat.Id))
                        {
                            view.SetCategoryHidden(cat.Id, false);
                        }
                    }
                }

                txFilterEst.Commit();
            }

            // =====================
            // COPIA Y FILTRO "_MEP"
            // =====================

            // Copiar las vistas 3D con sufijo "_MEP"
            List<View3D> copiedViewsMEP = new List<View3D>();

            using (Transaction txCopyMEP = new Transaction(doc, "Copiar vistas 3D con sufijo _MEP"))
            {
                txCopyMEP.Start();

                foreach (var originalView in selectedViews)
                {
                    string newViewName = originalView.Name + "_MEP";
                    bool viewExists = new FilteredElementCollector(doc)
                        .OfClass(typeof(View3D))
                        .Cast<View3D>()
                        .Any(v => v.Name.Equals(newViewName, StringComparison.OrdinalIgnoreCase));

                    if (viewExists)
                    {
                        MessageBox.Show($"Ya existe una vista con el nombre '{newViewName}', se omitirá la copia para esta vista.");
                        continue;
                    }

                    ElementId newViewId = doc.GetElement(originalView.Duplicate(ViewDuplicateOption.Duplicate))?.Id;

                    if (newViewId != null && newViewId != ElementId.InvalidElementId)
                    {
                        View3D newView = doc.GetElement(newViewId) as View3D;
                        if (newView != null)
                        {
                            newView.Name = newViewName;
                            copiedViewsMEP.Add(newView);
                        }
                    }
                }

                txCopyMEP.Commit();
            }

            // Ruta al archivo de filtros MEP.txt
            string MEPFilePath = Path.Combine(filtrosFolder, "MEP.txt");

            // Leer las categorías permitidas para MEP
            HashSet<string> categoriasMEP = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            if (File.Exists(MEPFilePath))
            {
                foreach (string line in File.ReadAllLines(MEPFilePath))
                {
                    string categoria = line.Trim();
                    if (!string.IsNullOrEmpty(categoria))
                        categoriasMEP.Add(categoria);
                }
            }
            else
            {
                MessageBox.Show($"No se encontró el archivo {MEPFilePath}");
                return Result.Failed;
            }

            // Aplicar el filtro a las vistas copiadas con sufijo _MEP
            using (Transaction txFilterMEP = new Transaction(doc, "Aplicar filtro categorías MEP"))
            {
                txFilterMEP.Start();

                foreach (View3D view in copiedViewsMEP)
                {
                    // Ocultar todas las categorías de modelo
                    Categories allCategories = doc.Settings.Categories;
                    foreach (Category cat in allCategories)
                    {
                        if (cat.CategoryType == CategoryType.Model && view.CanCategoryBeHidden(cat.Id))
                        {
                            view.SetCategoryHidden(cat.Id, true);
                        }
                    }

                    // Mostrar solo las categorías indicadas en MEP.txt
                    foreach (string categoriaNombre in categoriasMEP)
                    {
                        Category cat = allCategories.get_Item(categoriaNombre);
                        if (cat != null && cat.CategoryType == CategoryType.Model && view.CanCategoryBeHidden(cat.Id))
                        {
                            view.SetCategoryHidden(cat.Id, false);
                        }
                    }
                }

                txFilterMEP.Commit();
            }

            // =====================
            // COPIA Y FILTRO "_Coord"
            // =====================

            // Copiar las vistas 3D con sufijo "_Coord"
            List<View3D> copiedViewsCoord = new List<View3D>();

            using (Transaction txCopyCoord = new Transaction(doc, "Copiar vistas 3D con sufijo _Coord"))
            {
                txCopyCoord.Start();

                foreach (var originalView in selectedViews)
                {
                    string newViewName = originalView.Name + "_Coord";
                    bool viewExists = new FilteredElementCollector(doc)
                        .OfClass(typeof(View3D))
                        .Cast<View3D>()
                        .Any(v => v.Name.Equals(newViewName, StringComparison.OrdinalIgnoreCase));

                    if (viewExists)
                    {
                        MessageBox.Show($"Ya existe una vista con el nombre '{newViewName}', se omitirá la copia para esta vista.");
                        continue;
                    }

                    ElementId newViewId = doc.GetElement(originalView.Duplicate(ViewDuplicateOption.Duplicate))?.Id;

                    if (newViewId != null && newViewId != ElementId.InvalidElementId)
                    {
                        View3D newView = doc.GetElement(newViewId) as View3D;
                        if (newView != null)
                        {
                            newView.Name = newViewName;
                            copiedViewsCoord.Add(newView);
                        }
                    }
                }

                txCopyCoord.Commit();
            }

            // Ruta al archivo de filtros Coordinacion.txt
            string coordFilePath = Path.Combine(filtrosFolder, "Coordinacion.txt");

            // Leer las categorías permitidas para Coordinación
            HashSet<string> categoriasCoord = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            if (File.Exists(coordFilePath))
            {
                foreach (string line in File.ReadAllLines(coordFilePath))
                {
                    string categoria = line.Trim();
                    if (!string.IsNullOrEmpty(categoria))
                        categoriasCoord.Add(categoria);
                }
            }
            else
            {
                MessageBox.Show($"No se encontró el archivo {coordFilePath}");
                return Result.Failed;
            }

            // Aplicar el filtro a las vistas copiadas con sufijo _Coord
            using (Transaction txFilterCoord = new Transaction(doc, "Aplicar filtro categorías Coordinación"))
            {
                txFilterCoord.Start();

                foreach (View3D view in copiedViewsCoord)
                {
                    // Ocultar todas las categorías de modelo
                    Categories allCategories = doc.Settings.Categories;
                    foreach (Category cat in allCategories)
                    {
                        if (cat.CategoryType == CategoryType.Model && view.CanCategoryBeHidden(cat.Id))
                        {
                            view.SetCategoryHidden(cat.Id, true);
                        }
                    }

                    // Mostrar solo las categorías indicadas en Coordinacion.txt
                    foreach (string categoriaNombre in categoriasCoord)
                    {
                        Category cat = allCategories.get_Item(categoriaNombre);
                        if (cat != null && cat.CategoryType == CategoryType.Model && view.CanCategoryBeHidden(cat.Id))
                        {
                            view.SetCategoryHidden(cat.Id, false);
                        }
                    }
                }

                txFilterCoord.Commit();
            }


            // =====================
            // COPIA Y FILTRO "_Obra"
            // =====================

            // Copiar las vistas 3D con sufijo "_Obra"
            List<View3D> copiedViewsObra = new List<View3D>();

            using (Transaction txCopyObra = new Transaction(doc, "Copiar vistas 3D con sufijo _Obra"))
            {
                txCopyObra.Start();

                foreach (var originalView in selectedViews)
                {
                    string newViewName = originalView.Name + "_Obra";
                    bool viewExists = new FilteredElementCollector(doc)
                        .OfClass(typeof(View3D))
                        .Cast<View3D>()
                        .Any(v => v.Name.Equals(newViewName, StringComparison.OrdinalIgnoreCase));

                    if (viewExists)
                    {
                        MessageBox.Show($"Ya existe una vista con el nombre '{newViewName}', se omitirá la copia para esta vista.");
                        continue;
                    }

                    ElementId newViewId = doc.GetElement(originalView.Duplicate(ViewDuplicateOption.Duplicate))?.Id;

                    if (newViewId != null && newViewId != ElementId.InvalidElementId)
                    {
                        View3D newView = doc.GetElement(newViewId) as View3D;
                        if (newView != null)
                        {
                            newView.Name = newViewName;
                            copiedViewsObra.Add(newView);
                        }
                    }
                }

                txCopyObra.Commit();
            }

            // Ruta al archivo de filtros Obra_Civil.txt
            string obraFilePath = Path.Combine(filtrosFolder, "Obra_Civil.txt");

            // Leer las categorías permitidas para Obra Civil
            HashSet<string> categoriasObra = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            if (File.Exists(obraFilePath))
            {
                foreach (string line in File.ReadAllLines(obraFilePath))
                {
                    string categoria = line.Trim();
                    if (!string.IsNullOrEmpty(categoria))
                        categoriasObra.Add(categoria);
                }
            }
            else
            {
                MessageBox.Show($"No se encontró el archivo {obraFilePath}");
                return Result.Failed;
            }

            // Aplicar el filtro a las vistas copiadas con sufijo _Obra
            using (Transaction txFilterObra = new Transaction(doc, "Aplicar filtro categorías Obra Civil"))
            {
                txFilterObra.Start();

                foreach (View3D view in copiedViewsObra)
                {
                    // Ocultar todas las categorías de modelo
                    Categories allCategories = doc.Settings.Categories;
                    foreach (Category cat in allCategories)
                    {
                        if (cat.CategoryType == CategoryType.Model && view.CanCategoryBeHidden(cat.Id))
                        {
                            view.SetCategoryHidden(cat.Id, true);
                        }
                    }

                    // Mostrar solo las categorías indicadas en Obra_Civil.txt
                    foreach (string categoriaNombre in categoriasObra)
                    {
                        Category cat = allCategories.get_Item(categoriaNombre);
                        if (cat != null && cat.CategoryType == CategoryType.Model && view.CanCategoryBeHidden(cat.Id))
                        {
                            view.SetCategoryHidden(cat.Id, false);
                        }
                    }
                }

                txFilterObra.Commit();
            }

            // =====================
            // COORDENADAS QR
            // =====================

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


            // ============
            // GENERAR FBX
            // ============

            // 1. Crear carpeta de destino
            string fbxDirectoryPath = Path.Combine(projectFolder, "FBXFiles");

            if (!Directory.Exists(fbxDirectoryPath))
            {
                Directory.CreateDirectory(fbxDirectoryPath);
            }
            else
            {
                // Si ya existe, eliminar todos los archivos dentro
                string[] existingFiles = Directory.GetFiles(fbxDirectoryPath);
                foreach (string file in existingFiles)
                {
                    try
                    {
                        File.Delete(file);
                    }
                    catch (Exception ex)
                    {
                        TaskDialog.Show("Error", $"No se pudo eliminar el archivo {file}:\n{ex.Message}");
                    }
                }
            }

            // Declarar lista para almacenar rutas FBX
            List<string> fbxFilePaths = new List<string>();

            // Aquí exportas las vistas copias y la vista "realidad"
            using (Transaction tx = new Transaction(doc, "Exportar Vistas a FBX"))
            {
                tx.Start();

                FBXExportOptions exportOptions = new FBXExportOptions();

                // Añadir todas las listas de vistas copiadas, incluida Obra y Coordinación
                List<List<View3D>> allCopiedViews = new List<List<View3D>>
                    {
                        copiedViews,        // General
                        copiedViewsEst,     // Estructura
                        copiedViewsMEP,     // Instalaciones
                        copiedViewsCoord,   // Coordinación
                        copiedViewsObra     // Obra Civil
                    };

                foreach (var viewGroup in allCopiedViews)
                {
                    foreach (View3D view in viewGroup)
                    {
                        string fileName = view.Name;
                        string fbxFilePath = Path.Combine(fbxDirectoryPath, fileName + ".fbx");
                        ViewSet viewSet = new ViewSet();
                        viewSet.Insert(view);

                        doc.Export(fbxDirectoryPath, fileName, viewSet, exportOptions);
                        fbxFilePaths.Add(fbxFilePath);
                    }
                }

                // Exportar la vista 3D más cercana a la realidad
                if (vistaRealidad != null)
                {
                    string fbxFilePathRealidad = Path.Combine(fbxDirectoryPath, $"{vistaRealidad.Name}.fbx");
                    ViewSet viewSetRealidad = new ViewSet();
                    viewSetRealidad.Insert(vistaRealidad);

                    doc.Export(fbxDirectoryPath, $"{vistaRealidad.Name}.fbx", viewSetRealidad, exportOptions);
                    fbxFilePaths.Add(fbxFilePathRealidad);
                }
                else
                {
                    MessageBox.Show("No se ha definido la vista más cercana a la realidad (vistaRealidad).");
                }

                tx.Commit();
            }

            // 3. Convertir todos los FBX a GLB
            ConvertFBXListToGLB(doc, fbxFilePaths, projectFolder, closestToReality);

            // 4. Eliminar vistas copiadas
            DeleteCopiedViews(doc, new List<List<View3D>> { copiedViews, copiedViewsEst, copiedViewsMEP, copiedViewsCoord, copiedViewsObra });

            TaskDialog.Show("Exportación", "Fases exportadas y convertidas a GLB.");

            return Result.Succeeded;
        }


        // =====================
        // PASAR DE FBX A GLB
        // =====================
        List<View3D> copiedViews = new List<View3D>(); // Llenar con las vistas reales
        List<View3D> copiedViewsEst = new List<View3D>();
        List<View3D> copiedViewsMEP = new List<View3D>();
        List<View3D> copiedViewsCoord = new List<View3D>();
        List<View3D> copiedViewsObra = new List<View3D>();
        private async void ConvertFBXListToGLB(Document doc, List<string> fbxPaths, string projectFolder, string closestToReality)
        {
            // Ruta del script Python
            string scriptPath = Path.Combine(Class1.bimFolderPath, "ComplementoRevit", "convert_fbx_to_glb.py");

            // Carpetas de salida GLB
            string glbDirectory = Path.Combine(projectFolder, "GLBFiles");
            string closerGLBDirectory = Path.Combine(projectFolder, "CloserGLBToReality");

            // Asegurar que las carpetas están vacías y listas para usarse
            EnsureCleanDirectory(glbDirectory);
            EnsureCleanDirectory(closerGLBDirectory);

            // Función auxiliar para limpiar o crear la carpeta
            void EnsureCleanDirectory(string path)
            {
                if (Directory.Exists(path))
                {
                    // Eliminar todos los archivos
                    foreach (var file in Directory.GetFiles(path))
                    {
                        File.Delete(file);
                    }

                    // Eliminar todas las subcarpetas
                    foreach (var dir in Directory.GetDirectories(path))
                    {
                        Directory.Delete(dir, true); // true = elimina recursivamente
                    }
                }
                else
                {
                    Directory.CreateDirectory(path);
                }
            }

            // Crear argumentos para Blender
            List<string> arguments = new List<string> { "-b", "-P", $"\"{scriptPath}\"", "--" };
            Dictionary<string, string> fbxToGlb = new Dictionary<string, string>();

            foreach (string fbxPath in fbxPaths)
            {
                string fbxName = Path.GetFileNameWithoutExtension(fbxPath);
                string glbPath = fbxName.Equals(closestToReality, StringComparison.OrdinalIgnoreCase)
                    ? Path.Combine(closerGLBDirectory, $"{fbxName}.glb")
                    : Path.Combine(glbDirectory, $"{fbxName}.glb");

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
        }

        // ==============================
        // BORRAR COPIAS DE LAS VISTAS 3D
        // ==============================
        private void DeleteCopiedViews(Document doc, List<List<View3D>> viewGroups)
        {
            using (Transaction txDelete = new Transaction(doc, "Eliminar vistas copiadas"))
            {
                txDelete.Start();

                foreach (var viewList in viewGroups)
                {
                    foreach (View3D view in viewList)
                    {
                        try
                        {
                            if (view != null && !view.IsTemplate)
                            {
                                doc.Delete(view.Id);
                            }
                        }
                        catch (Exception ex)
                        {
                            TaskDialog.Show("Advertencia", $"No se pudo eliminar la vista '{view.Name}':\n{ex.Message}");
                        }
                    }
                }

                txDelete.Commit();
            }
        }
    }
}




