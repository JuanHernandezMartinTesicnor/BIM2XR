using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Sockets;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.IO;
using System.Security.Cryptography.X509Certificates;
using System.Globalization;
using System.Reflection;


internal class HololensConection
{
    static bool stopBroadcasting = false;

    //Envía el mensaje de difusión por el puerto 8889 con la dirección IP de la red en bucle cada dos segundos.
    public static void SendBroadcast()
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
    public static void SendGLBFile(TcpClient client, string filePath)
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

    //Obtiene la dirección IP de la red a la que está conectado el PC.
    public static string GetLocalIPAddress()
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

    //Envía la posición y rotación a través del servidor.
    public static void SendPositionAndRotationData(TcpClient client, string fbxPath, string modelStudyPath)
    {
        try
        {
            // Leer el archivo ModeloDeEstudio.txt para obtener el nombre del archivo de coordenadas y rotaciones
            if (!File.Exists(modelStudyPath))
            {
                Console.WriteLine("El archivo ModeloDeEstudio.txt no se encuentra en la ruta especificada: " + modelStudyPath);
                return;
            }

            // Leer las posiciones y rotaciones desde el archivo
            string[] coordinatesAndRotations = File.ReadAllLines(modelStudyPath);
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
            Console.WriteLine("Datos de posición y rotación enviados al cliente." + combinedData);
        }
        catch (Exception ex)
        {
            Console.WriteLine("Error al enviar los datos de posición y rotación: " + ex.Message);
        }
    }

    public static void AcceptConexionAndSendData(TcpListener server, List<string> fbxFiles, string fbxPath, string modelStudyPath, string pointsPath)
    {
        bool numberOfModelsSent = false;
        bool positionAndRotationSent = false;
        bool pointDataSent = false;
        int glbFilesRemaining = fbxFiles.Count;

        while (!stopBroadcasting)
        {
            try
            {
                // Aceptar conexión entrante
                TcpClient client = server.AcceptTcpClient();
                Console.WriteLine("Cliente conectado.");


                if (!numberOfModelsSent)
                {
                    sendNumberOfModels(client, fbxFiles.Count);
                    numberOfModelsSent = true;
                    Console.WriteLine("numero de puntos enviado");
                }
                else if (glbFilesRemaining > 0)
                {
                    int nextGLBFileIndex = fbxFiles.Count - glbFilesRemaining;
                    SendGLBFile(client, fbxFiles[nextGLBFileIndex]);
                    Console.WriteLine(fbxFiles[nextGLBFileIndex] + " enviado");
                    glbFilesRemaining--;
                }
                else if (!positionAndRotationSent)
                {
                    SendPositionAndRotationData(client, fbxPath, modelStudyPath);
                    positionAndRotationSent = true;
                    Console.WriteLine("posicion y rotacion enviado");
                }
                else if (!pointDataSent)
                {
                    sendPointDataAsArray(client, pointsPath);
                    pointDataSent = true;
                    Console.WriteLine("puntos enviados");
                }

                
                client.Close();
            }
            catch (Exception ex)
            {
                Console.WriteLine("Error: " + ex.Message);
            }

            // Detener la difusión si toda la información ha sido enviada
            if (pointDataSent)
            {
                stopBroadcasting = true;
            }

            Thread.Sleep(500); // Esperar 0.5 segundos antes de aceptar la siguiente conexión
        }
    }


    private static void sendPointData(TcpClient client, string pointsPath)
    {
        List<string> pointFiles = Program.GetAllFilesInFolder(pointsPath);
        List<List<double>> allPoints = new List<List<double>>();

        try
        {
            foreach (var filePath in pointFiles)
            {
                Console.WriteLine(filePath);

                // Leer el archivo GLB en bytes
                byte[] fileData = File.ReadAllBytes(filePath);

                if (fileData.Length == 0)
                {
                    Console.WriteLine($"El archivo PLY ({Path.GetFileName(filePath)}) está vacío o no se pudo leer.");
                    return;
                }

                // Enviar el archivo al cliente
                NetworkStream stream = client.GetStream();
                stream.Write(fileData, 0, fileData.Length);
                Console.WriteLine($"Datos del archivo PLY ({Path.GetFileName(filePath)}) enviados al cliente.");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine("Error al enviar el archivo PLY: " + ex.Message);
        }
    }

    private static void sendNumberOfModels(TcpClient client, int numberOfModels)
    {
        try
        {
            NetworkStream stream = client.GetStream();

            // Enviar numberOfModels (int = 4 bytes)
            byte[] sizeBuffer = new byte[4]; // 1 int32 = 4 bytes
            Buffer.BlockCopy(BitConverter.GetBytes(numberOfModels), 0, sizeBuffer, 0, 4);
            stream.Write(sizeBuffer, 0, sizeBuffer.Length);
            stream.Flush();

            Console.WriteLine($"Enviado numero de modelos: {numberOfModels} al cliente.");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error al enviar datos: {ex.Message}");
        }
    }

    private static void sendPointDataAsArray(TcpClient client, string pointsPath)
    {
        List<string> pointFiles = Program.GetAllFilesInFolder(pointsPath);
        List<List<List<double>>> allPoints = new List<List<List<double>>>();

        for (int pointFileIndex = 0; pointFileIndex < pointFiles.Count; pointFileIndex++ )
        {
            ReadBinaryPlyFile(pointFiles[pointFileIndex], allPoints, pointFileIndex);
            Console.WriteLine("puntos leidos del PLY: " + pointFiles[pointFileIndex]);
        }

        double[][][] pointsArray = null;
        pointsArray = ConvertPointListToArray(allPoints, pointsArray);
        Console.WriteLine("puntos convertidos a array tamanio: " + pointsArray.Length + " " + pointsArray[0].Length + " " + pointsArray[0][0].Length);

        try
        {
            NetworkStream stream = client.GetStream();

            int numRooms = pointsArray.Length;
            int numPoints = (numRooms > 0) ? pointsArray[0].Length : 0;
            int pointDimensions = (numPoints > 0) ? pointsArray[0][0].Length : 0;

            // Enviar filas y columnas primero (cada uno como un int = 4 bytes)
            byte[] sizeBuffer = new byte[12]; // 3 int32 = 12 bytes
            Buffer.BlockCopy(BitConverter.GetBytes(numRooms), 0, sizeBuffer, 0, 4);
            Buffer.BlockCopy(BitConverter.GetBytes(numPoints), 0, sizeBuffer, 4, 4);
            Buffer.BlockCopy(BitConverter.GetBytes(pointDimensions), 0, sizeBuffer, 8, 4);
            stream.Write(sizeBuffer, 0, sizeBuffer.Length);

            // Enviar el contenido del array (double = 8 bytes cada uno)
            byte[] dataBuffer = new byte[numRooms * numPoints * pointDimensions * sizeof(double)];

            int offset = 0;
            for (int i = 0; i < numRooms; i++)
            {
                for (int j = 0; j < numPoints; j++)
                {
                    for (int k = 0; k < pointDimensions; k++)
                    {
                        byte[] doubleBytes = BitConverter.GetBytes(pointsArray[i][j][k]);
                        Buffer.BlockCopy(doubleBytes, 0, dataBuffer, offset, sizeof(double));
                        offset += sizeof(double);
                    }
                }
            }

            stream.Write(dataBuffer, 0, dataBuffer.Length);
            stream.Flush();

            Console.WriteLine($"Enviado array de {numRooms}x{numPoints}x{pointDimensions} al cliente.");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error al enviar datos: {ex.Message}");
        }
    }

    private static string ReadAsciiLine(BinaryReader reader)
    {
        List<byte> bytes = new List<byte>();
        byte b;
        while ((b = reader.ReadByte()) != '\n')
        {
            bytes.Add(b);
        }
        return System.Text.Encoding.ASCII.GetString(bytes.ToArray());
    }

    private static void ReadBinaryPlyFile(string filePath, List<List<List<double>>> allPoints, int pointFileIndex )
    {
        allPoints.Add(new List<List<double>>());
        using (var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read))
        using (var reader = new BinaryReader(stream))
        {
            bool headerEnded = false;
            int vertexCount = 0;

            while (!headerEnded)
            {
                string line = ReadAsciiLine(reader);
                if (line.StartsWith("element vertex"))
                {
                    var parts = line.Split(' ');
                    vertexCount = int.Parse(parts[2]);
                }
                else if (line.Trim() == "end_header")
                {
                    headerEnded = true;
                }
            }

            for (int i = 0; i < vertexCount; i++)
            {
                double x = reader.ReadDouble();
                double y = reader.ReadDouble();
                double z = reader.ReadDouble();

                reader.ReadDouble(); // nx
                reader.ReadDouble(); // ny
                reader.ReadDouble(); // nz

                reader.ReadByte(); // red
                reader.ReadByte(); // green
                reader.ReadByte(); // blue

                allPoints[pointFileIndex].Add(new List<double> { x, y, z });
            }
        }
    }


    private static double[][][] ConvertPointListToArray(List<List<List<double>>> list, double[][][] pointsArray)
    {
        int numRooms = list.Count;
        int numPoints = (numRooms > 0) ? list[0].Count : 0;
        pointsArray = new double[numRooms][][];

        for (int currRoom = 0; currRoom < numRooms; currRoom++)
        {
            pointsArray[currRoom] = new double[numPoints][];
            for (int currPoint = 0; currPoint < numPoints; currPoint++)
            {
                pointsArray[currRoom][currPoint] = list[currRoom][currPoint].ToArray();
            }
        }

        return pointsArray;
    }
}


