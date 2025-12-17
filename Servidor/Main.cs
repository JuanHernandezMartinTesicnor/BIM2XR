using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using Servidor;

class Program
{
    static string fbxPath;
    static string registryPointsPath;
    static string roomPointsPath;
    static string QRDataPath;
    static string executablePath = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"..\..\..\..\SeparadorDeSalas\x64\Release\RoomDivision.exe"));
    static List<string> fbxFiles = new List<string>();

    static void Main(string[] args)
    {
        // cuando no hay argumentos, significa que se está ejecutando en modo servidor online
        if (args.Length == 0)
        {
            RunOnlineServer();
        }
        else
        {
            RunLocalServer(args);
        }

        //wait for user input
        Console.ReadLine();
        return;
    }

    public static void RunOnlineServer()
    {
        Console.WriteLine("BIM2XR ONLINE SERVER STARTING");
        Console.ReadLine();
        ServerConection.StartHandshakeServer();
    }


    public static void RunLocalServer(string[] args)
    {
        // Rutas de los archivos de entrada
        fbxPath = Path.GetFullPath(args[0]);
        registryPointsPath = Path.GetFullPath(args[1]);
        QRDataPath = Path.GetFullPath(args[2]);
        roomPointsPath = null;
        if (args.Length > 3)
        {
            roomPointsPath = Path.GetFullPath(args[3]);
        }

        // Rutas de los archivos GLB de las fases
        fbxFiles = FileReader.GetAllFilesInFolder(fbxPath);

        List<string> QRDataFiles = FileReader.GetAllFilesInFolder(QRDataPath);
        string QRFilePath = QRDataFiles[0];

        // Muestra las rutas para verificar
        for (int i = 0; i < fbxFiles.Count; i++)
        {
            Console.WriteLine("Ruta Fase " + (i + 1) + " GLB: " + fbxFiles[i]);
        }
        Console.WriteLine("Ruta del archivo ModeloDeEstudio: " + QRFilePath);

        // Configura la difusión UDP
        //Thread udpBroadcastThread = new Thread(() => HololensConection.SendBroadcast());
        Thread udpBroadcastThread = new Thread(() => DNSConexion.SendMDNS());
        udpBroadcastThread.Start();

        //Acepta la conexión y envia lo datos de entrada: archivos glb, posiciones y rotaciones.
        HololensConection.AcceptConexionAndSendData(fbxFiles, QRFilePath, registryPointsPath, roomPointsPath);
        //HololensConection.sendPointData(server, pointsPath);
    }

    static int GeneratePointCloud(string glbFilePath)
    {
        DeletePrePointsData();
        System.Diagnostics.Process process = new System.Diagnostics.Process();
        System.Diagnostics.ProcessStartInfo startInfo = new System.Diagnostics.ProcessStartInfo();
        startInfo.WindowStyle = System.Diagnostics.ProcessWindowStyle.Hidden;
        startInfo.FileName = "powershell.exe";
        startInfo.Arguments = $"-Command \"& '{executablePath}' '{glbFilePath}' '{registryPointsPath}'\"";
        process.StartInfo = startInfo;
        process.Start();
        process.WaitForExit();
        string status = process.ExitCode == 0 ? "SUCCESS" : "FAILED";
        Console.WriteLine($"Generación de nube de puntos completada con estado: ({status})");
        return process.ExitCode;
    }
    

    public static string GetFavGLBPathFromQRData()
    {
        List<string> QRDataFiles = FileReader.GetAllFilesInFolder(QRDataPath);
        string modelStudyPath = QRDataFiles[0];

        // Name of GLB file is in first line
        string[] lines = File.ReadAllLines(modelStudyPath);
        string fbxFileName = lines[0];
        fbxFileName = fbxFileName + ".glb";
        fbxFileName = Path.Combine(fbxPath, fbxFileName);

        // get the path of the chosen GLB file
        return fbxFileName;
    }


    public static void DeletePrePointsData()
    {
        string[] files = Directory.GetFiles(registryPointsPath, "*");
        foreach (string file in files)
        {
            File.Delete(file);
        }
    }
}

