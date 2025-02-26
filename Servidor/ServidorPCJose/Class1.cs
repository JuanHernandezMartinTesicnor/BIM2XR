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
    static string fbxPath = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"..\..\..\..\testMeshes\"));
    static string pointsPath = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"..\..\..\..\pointsGenerated\"));
    static string QRDataPath = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"..\..\..\..\QRdata\"));
    static string executablePath = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"..\..\..\..\SeparadorDeSalas\x64\Release\RoomDivision.exe"));

    static List<string> fbxFiles = new List<string>();
    static List<string> points = new List<string>();

    static void Main(string[] args)
    {
        // Rutas de los archivos GLB de las fases
        string phase1FilePath = Path.Combine(fbxPath, "Fase 1.glb");
        string phase2FilePath = Path.Combine(fbxPath, "Fase 2.glb");
        string modelStudyPath = Path.Combine(QRDataPath, "ModeloDeEstudio.txt");

        // Muestra las rutas para verificar
        Console.WriteLine("Ruta Fase 1 GLB: " + phase1FilePath);
        Console.WriteLine("Ruta Fase 2 GLB: " + phase2FilePath);
        Console.WriteLine("Ruta del archivo ModeloDeEstudio: " + modelStudyPath);



        // Genera la nube de puntos
        GeneratePointCloud(phase1FilePath);
        GeneratePointCloud(phase2FilePath);

        Console.Write("Press <Enter> to exit... ");
        while (Console.ReadKey().Key != ConsoleKey.Enter) { }

        /*
        // Configura la difusión UDP
        Thread udpBroadcastThread = new Thread(() => HololensConection.SendBroadcast());
        udpBroadcastThread.Start();

        // Inicia la conexión con el servidor TCP
        TcpListener server = new TcpListener(IPAddress.Any, 8888);
        server.Start();
        Console.WriteLine("Servidor TCP iniciado. Esperando conexiones...");

        //Acepta la conexión y envia lo datos de entrada: archivos glb, posiciones y rotaciones.
        HololensConection.AcceptConexionAndSendData(server, phase1FilePath, phase2FilePath, fbxPath, modelStudyPath);
        */
    }

    static void GeneratePointCloud(string glbFilePath)
    {
        try
        {
            string glbFileName = Path.GetFileName(glbFilePath);
            glbFileName = glbFileName.Substring(0, glbFileName.Length - 4);
            glbFileName = glbFileName.Replace(" ", "");
            Console.WriteLine(glbFileName);

            if (!Directory.Exists(pointsPath + glbFileName))
            {
                Directory.CreateDirectory(pointsPath + glbFileName);
            }

            System.Diagnostics.Process process = new System.Diagnostics.Process();
            System.Diagnostics.ProcessStartInfo startInfo = new System.Diagnostics.ProcessStartInfo();
            startInfo.WindowStyle = System.Diagnostics.ProcessWindowStyle.Hidden;
            startInfo.FileName = "powershell.exe";
            startInfo.Arguments = $"-Command \"& '{executablePath}' '{glbFilePath}' '{pointsPath + glbFileName + "\\"}'\"";
            process.StartInfo = startInfo;
            process.Start();
            process.WaitForExit();
            Console.WriteLine("Generación de nube de puntos completada.");
        }
        catch (Exception ex)
        {
            Console.WriteLine("Error al generar la nube de puntos: " + ex.Message);
        }
    }

    static List<string> GetAllFilesInFolder(string folder)
    {
        List<string> relativePaths = new List<string>();

        if (Directory.Exists(folder))
        {
            string[] files = Directory.GetFiles(folder, "*");
            foreach (string file in files)
            {
                relativePaths.Add(file.Replace(folder, "").TrimStart(Path.DirectorySeparatorChar));
            }
        }
        else
        {
            Console.WriteLine("The folder does not exist.");
        }

        return relativePaths;
    }
}











