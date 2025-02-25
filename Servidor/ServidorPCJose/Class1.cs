using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

class Program
{
    static bool glbPhase1Sent = false;
    static bool glbPhase2Sent = false;
    static bool positionAndRotationSent = false;
    static bool stopBroadcasting = false;

    static void Main(string[] args)
    {
        // Obtiene el directorio de la carpeta BIMV.2
        string basePath = AppDomain.CurrentDomain.BaseDirectory;
        string fbxPath = Path.GetFullPath(Path.Combine(basePath, @"..\..\..\..\testMeshes\"));

        // Rutas de los archivos GLB de las fases
        string phase1FilePath = Path.Combine(fbxPath, "Fase 1.glb");
        string phase2FilePath = Path.Combine(fbxPath, "Fase 2.glb");
        string modelStudyPath = Path.Combine(fbxPath, "QR_Coordenadas", "ModeloDeEstudio.txt");

        // Muestra las rutas para verificar
        Console.WriteLine("Ruta Fase 1 GLB: " + phase1FilePath);
        Console.WriteLine("Ruta Fase 2 GLB: " + phase2FilePath);
        Console.WriteLine("Ruta del archivo ModeloDeEstudio: " + modelStudyPath);

        // Genera la nube de puntos
        GeneratePointCloud(phase1FilePath);
        GeneratePointCloud(phase2FilePath);

        // Configura la difusión UDP
        Thread udpBroadcastThread = new Thread(() => SendBroadcast());
        udpBroadcastThread.Start();

        // Inicia la conexión con el servidor TCP
        TcpListener server = new TcpListener(IPAddress.Any, 8888);
        server.Start();
        Console.WriteLine("Servidor TCP iniciado. Esperando conexiones...");
        //Acepta la conexión y envia lo datos de entrada: archivos glb, posiciones y rotaciones.
        while (true)
        {
            try
            {
                if (!glbPhase1Sent || !glbPhase2Sent || !positionAndRotationSent)
                {
                    // Aceptar conexión entrante
                    TcpClient client = server.AcceptTcpClient();
                    Console.WriteLine("Cliente conectado.");

                    if (!glbPhase1Sent)
                    {
                        SendGLBFile(client, phase1FilePath);
                        glbPhase1Sent = true;
                    }
                    else if (!glbPhase2Sent)
                    {
                        SendGLBFile(client, phase2FilePath);
                        glbPhase2Sent = true;
                    }
                    else if (!positionAndRotationSent)
                    {
                        SendPositionAndRotationData(client, fbxPath, modelStudyPath);
                        positionAndRotationSent = true;
                    }

                    client.Close();

                    // Detener la difusión si toda la información ha sido enviada
                    if (glbPhase1Sent && glbPhase2Sent && positionAndRotationSent)
                    {
                        stopBroadcasting = true;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Error: " + ex.Message);
            }

            
            Thread.Sleep(500); // Esperar 0.5 segundos antes de aceptar la siguiente conexión
        }
    }
    //Envía el mensaje de difusión por el puerto 8889 con la dirección IP de la red en bucle cada dos segundos.
    static void SendBroadcast()
    {
        try
        {
            UdpClient udpClient = new UdpClient();
            udpClient.EnableBroadcast = true;
            IPEndPoint endPoint = new IPEndPoint(IPAddress.Broadcast, 8889);
            string message = "SERVER_IP:" + GetLocalIPAddress();
            byte[] buffer = Encoding.UTF8.GetBytes(message);

            while (true)
            {
                if (stopBroadcasting)
                {
                    Console.WriteLine("Difusión detenida.");
                    break;
                }

                udpClient.Send(buffer, buffer.Length, endPoint);
                Console.WriteLine("Mensaje de difusión enviado: " + message);
                Thread.Sleep(2000); // Enviar mensaje cada 2 segundos
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine("Error al enviar el mensaje de difusión: " + ex.Message);
        }
    }
    //Envía los archivos GLB a través del servidor.
    static void SendGLBFile(TcpClient client, string filePath)
    {
        try
        {
            // Leer el archivo GLB en bytes
            byte[] fileData = File.ReadAllBytes(filePath);

            if (fileData.Length == 0)
            {
                Console.WriteLine($"El archivo GLB ({Path.GetFileName(filePath)}) está vacío o no se pudo leer.");
                return;
            }

            // Enviar el archivo al cliente
            NetworkStream stream = client.GetStream();
            stream.Write(fileData, 0, fileData.Length);
            Console.WriteLine($"Datos del archivo GLB ({Path.GetFileName(filePath)}) enviados al cliente.");
        }
        catch (Exception ex)
        {
            Console.WriteLine("Error al enviar el archivo GLB: " + ex.Message);
        }
    }
    //Envía la posición y rotación a través del servidor.
    static void SendPositionAndRotationData(TcpClient client, string fbxPath, string modelStudyPath)
    {
        try
        {
            // Leer el archivo ModeloDeEstudio.txt para obtener el nombre del archivo de coordenadas y rotaciones
            if (!File.Exists(modelStudyPath))
            {
                Console.WriteLine("El archivo ModeloDeEstudio.txt no se encuentra en la ruta especificada: " + modelStudyPath);
                return;
            }

            string coordinatesFileName = File.ReadAllLines(modelStudyPath)[0].Trim();
            string coordinatesFilePath = Path.Combine(fbxPath, "QR_Coordenadas", coordinatesFileName);

            if (!File.Exists(coordinatesFilePath))
            {
                Console.WriteLine("El archivo de coordenadas no se encuentra en la ruta especificada: " + coordinatesFilePath);
                return;
            }

            // Leer las posiciones y rotaciones desde el archivo
            string[] coordinatesAndRotations = File.ReadAllLines(coordinatesFilePath);
            if (coordinatesAndRotations.Length < 6)
            {
                Console.WriteLine("El archivo de coordenadas no tiene el formato esperado.");
                return;
            }

            string positionData = $"{coordinatesAndRotations[0].Trim()},{coordinatesAndRotations[1].Trim()},{coordinatesAndRotations[2].Trim()}";
            string rotationData = $"{coordinatesAndRotations[3].Trim()},{coordinatesAndRotations[4].Trim()},{coordinatesAndRotations[5].Trim()}";
            string combinedData = $"{positionData};{rotationData}";

            // Enviar los datos de posición y rotación
            NetworkStream stream = client.GetStream();
            StreamWriter writer = new StreamWriter(stream);
            writer.WriteLine(combinedData);
            writer.Flush();
            Console.WriteLine("Datos de posición y rotación enviados al cliente.");
        }
        catch (Exception ex)
        {
            Console.WriteLine("Error al enviar los datos de posición y rotación: " + ex.Message);
        }
    }
    //Obtiene la dirección IP de la red a la que está conectado el PC.
    static string GetLocalIPAddress()
    {
        var host = Dns.GetHostEntry(Dns.GetHostName());
        foreach (var ip in host.AddressList)
        {
            if (ip.AddressFamily == AddressFamily.InterNetwork)
            {
                return ip.ToString();
            }
        }
        throw new Exception("No network adapters with an IPv4 address in the system!");
    }

    static void GeneratePointCloud(string glbFilePath)
    {
        try
        {
            string basePath = AppDomain.CurrentDomain.BaseDirectory;
            string executablePath = Path.GetFullPath(Path.Combine(basePath, @"..\..\..\..\SeparadorDeSalas\x64\Release\RoomDivision.exe"));
            Process process = new Process();
            process.StartInfo.FileName = executablePath;
            //Console.WriteLine($"\"..\\..\\..\\..\\testMeshes\\{Path.GetFileName(glbFilePath)}\"");
            process.StartInfo.Arguments = $"\"..\\..\\..\\..\\testMeshes\\{Path.GetFileName(glbFilePath)}\"";
            process.StartInfo.UseShellExecute = false;
            process.StartInfo.RedirectStandardOutput = true;
            process.StartInfo.RedirectStandardError = true;
            process.Start();
            process.WaitForExit();
            Console.WriteLine("Generación de nube de puntos completada.");
        }
        catch (Exception ex)
        {
            Console.WriteLine("Error al generar la nube de puntos: " + ex.Message);
        }
    }
}











