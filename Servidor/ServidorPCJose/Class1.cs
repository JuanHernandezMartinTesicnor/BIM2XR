using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

class Program
{
    static string fbxPath = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"..\..\..\..\GLBFiles\"));
    static string pointsPath = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"..\..\..\..\pointsGenerated\"));
    static string QRDataPath = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"..\..\..\..\QRdata\"));
    static string executablePath = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"..\..\..\..\SeparadorDeSalas\x64\Release\RoomDivision.exe"));
    static List<string> fbxFiles = new List<string>();

    static void Main(string[] args)
    {
        // Rutas de los archivos GLB de las fases
        fbxFiles = GetAllFilesInFolder(fbxPath);

        List<string> QRDataFiles = GetAllFilesInFolder(QRDataPath);
        string modelStudyPath = QRDataFiles[0];	

        // Muestra las rutas para verificar
        for (int i = 0; i < fbxFiles.Count; i++)
        {
            Console.WriteLine("Ruta Fase " + (i + 1) + " GLB: " + fbxFiles[i]);
        }
        Console.WriteLine("Ruta del archivo ModeloDeEstudio: " + modelStudyPath);

        string favGLBPath = GetFavGLBPathFromQRData();
        // Genera la nube de puntos
        if (GeneratePointCloud(favGLBPath) != 0)
        {
            Console.WriteLine("Fallo en la generación de salas. EJECUCIÓN ABORTADA");
            return;
        }

        // Configura la difusión UDP
        //Thread udpBroadcastThread = new Thread(() => HololensConection.SendBroadcast());
        Thread udpBroadcastThread = new Thread(() => HololensConection.SendMDNS());
        udpBroadcastThread.Start();

        // Inicia la conexión con el servidor TCP
        TcpListener server = new TcpListener(IPAddress.Any, 8888);
        server.Start();
        Console.WriteLine("Servidor TCP iniciado. Esperando conexiones...");

        //Acepta la conexión y envia lo datos de entrada: archivos glb, posiciones y rotaciones.
        HololensConection.AcceptConexionAndSendData(server, fbxFiles, fbxPath, modelStudyPath, pointsPath);
        //HololensConection.sendPointData(server, pointsPath);
    }

    static int GeneratePointCloud(string glbFilePath)
    {
        DeletePrePointsData();
        System.Diagnostics.Process process = new System.Diagnostics.Process();
        System.Diagnostics.ProcessStartInfo startInfo = new System.Diagnostics.ProcessStartInfo();
        startInfo.WindowStyle = System.Diagnostics.ProcessWindowStyle.Hidden;
        startInfo.FileName = "powershell.exe";
        startInfo.Arguments = $"-Command \"& '{executablePath}' '{glbFilePath}' '{pointsPath}'\"";
        process.StartInfo = startInfo;
        process.Start();
        process.WaitForExit();
        string status = process.ExitCode == 0 ? "SUCCESS" : "FAILED";
        Console.WriteLine($"Generación de nube de puntos completada con estado: ({status})");
        return process.ExitCode;
    }

    public static List<string> GetAllFilesInFolder(string folder)
    {
        List<string> filesInFolder = new List<string>();


        if (Directory.Exists(folder))
        {
            string[] files = Directory.GetFiles(folder, "*");
            foreach (string file in files)
            {
                string newFilePath = file.Replace(folder, "").TrimStart(Path.DirectorySeparatorChar);
                newFilePath = Path.Combine(folder, newFilePath);
                filesInFolder.Add(newFilePath);
            }
        }
        else
        {
            Console.WriteLine("The folder does not exist.");
        }

        return filesInFolder;
    }

    public static string GetFavGLBPathFromQRData()
    {
        List<string> QRDataFiles = GetAllFilesInFolder(QRDataPath);
        string modelStudyPath = QRDataFiles[0];

        // in the line 7 of the txt file is the name of the chosen GLB file
        string[] lines = File.ReadAllLines(modelStudyPath);
        string fbxFileName = lines[6];
        fbxFileName = fbxFileName + ".glb";
        fbxFileName = Path.Combine(fbxPath, fbxFileName);

        // get the path of the chosen GLB file
        return fbxFileName;
    }


    public static void DeletePrePointsData()
    {
        string[] files = Directory.GetFiles(pointsPath, "*");
        foreach (string file in files)
        {
            File.Delete(file);
        }
    }
}











