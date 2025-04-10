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

    public static async void SendMDNS()
    {
        const int MdnsPort = 5353;
        IPAddress MdnsMulticastAddress = IPAddress.Parse("224.0.0.251");
        const string serviceName = "BIM2XR._server._udp.local";

        using (var udpClient = new UdpClient())
        {
            // Permitir que varios procesos escuchen en el mismo puerto
            udpClient.ExclusiveAddressUse = false;
            var localEP = new IPEndPoint(IPAddress.Any, MdnsPort);
            udpClient.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
            udpClient.Client.Bind(localEP);
            udpClient.JoinMulticastGroup(MdnsMulticastAddress);

            // Construir y enviar la consulta mDNS
            byte[] query = BuildMdnsQuery(serviceName);
            while (!stopBroadcasting)
            {
                await udpClient.SendAsync(query, query.Length, new IPEndPoint(MdnsMulticastAddress, MdnsPort));
                Console.WriteLine($"Consulta mDNS del servicio {serviceName} enviada.");
                await Task.Delay(5000);
            }
            Console.WriteLine($"Difusión mDNS del servicio {serviceName} finalizada.");
        }
    }

    private static byte[] BuildMdnsQuery(string serviceName)
    {
        using (var stream = new MemoryStream())
        using (var writer = new BinaryWriter(stream))
        {
            // Cabecera DNS (12 bytes)
            writer.Write((ushort)0);    // ID (0 para mDNS)
            writer.Write((ushort)0);    // Flags
            writer.Write((ushort)1);    // QDCOUNT: 1 pregunta
            writer.Write((ushort)0);    // ANCOUNT: 0 respuestas
            writer.Write((ushort)0);    // NSCOUNT
            writer.Write((ushort)0);    // ARCOUNT

            // Nombre de consulta (formato DNS)
            foreach (var part in serviceName.Split('.'))
            {
                byte len = (byte)part.Length;
                writer.Write(len);
                writer.Write(Encoding.UTF8.GetBytes(part));
            }
            writer.Write((byte)0); // Terminador del nombre

            // Tipo de consulta: PTR (12) y Clase: IN (1)
            writer.Write((ushort)12); // QTYPE PTR
            writer.Write((ushort)1);  // QCLASS IN

            return stream.ToArray();
        }
    }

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
            string favNameData = coordinatesAndRotations[6];
            string combinedData = $"{positionData};{rotationData};{favNameData}";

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
                }
                else if (glbFilesRemaining > 0)
                {
                    int nextGLBFileIndex = fbxFiles.Count - glbFilesRemaining;
                    SendGLBFile(client, fbxFiles[nextGLBFileIndex]);
                    client.Close();
                    Thread.Sleep(100);
                    client = server.AcceptTcpClient();
                    sendNameOfModels(client, fbxFiles[nextGLBFileIndex]);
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

    private static void sendNameOfModels(TcpClient client, string modelPath )
    {
        string modelName = Path.GetFileNameWithoutExtension(modelPath);

        try
        {
            NetworkStream stream = client.GetStream();

            // Convertir el string a bytes
            byte[] stringBytes = System.Text.Encoding.UTF8.GetBytes(modelName);
            int length = stringBytes.Length;

            // Enviar la longitud del string primero (int = 4 bytes)
            byte[] lengthBuffer = BitConverter.GetBytes(length);
            stream.Write(lengthBuffer, 0, lengthBuffer.Length);

            // Enviar los datos del string
            stream.Write(stringBytes, 0, stringBytes.Length);
            stream.Flush();

            Console.WriteLine($"Enviado nombre de modelo: {modelName} al cliente.");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error al enviar datos: {ex.Message}");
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

        for (int pointFileIndex = 0; pointFileIndex < pointFiles.Count; pointFileIndex++)
        {
            ReadBinaryPlyFile(pointFiles[pointFileIndex], allPoints, pointFileIndex);
            Console.WriteLine("puntos leidos del PLY: " + pointFiles[pointFileIndex]);
        }

        List<double[][]> pointsArrays = ConvertPointListToArray(allPoints);

        Console.WriteLine("puntos convertidos a array tamanio: " + pointsArrays.Count + " " + pointsArrays[0].Length + " " + pointsArrays[0][0].Length);

        SendNumRooms(client, pointsArrays.Count);
        for (int currRoom = 0; currRoom < pointsArrays.Count; currRoom++)
        {
            SendRoomData(client, pointsArrays[currRoom]);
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

    private static void ReadBinaryPlyFile(string filePath, List<List<List<double>>> allPoints, int pointFileIndex)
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


    private static List<double[][]> ConvertPointListToArray(List<List<List<double>>> list)
    {
        List<double[][]> pointsArrays = new List<double[][]>();
        int numRooms = list.Count;
        pointsArrays = new List<double[][]>();

        for (int currRoom = 0; currRoom < numRooms; currRoom++)
        {
            int numPoints = list[currRoom].Count;
            pointsArrays.Add(new double[numPoints][]);
            Console.WriteLine("room: " + currRoom + " numpoints: " + numPoints);
            for (int currPoint = 0; currPoint < numPoints; currPoint++)
            {
                pointsArrays[currRoom][currPoint] = list[currRoom][currPoint].ToArray();
            }
        }

        return pointsArrays;
    }

    private static void SendNumRooms(TcpClient client, int numRooms)
    {
        try
        {
            NetworkStream stream = client.GetStream();

            // Enviar filas y columnas primero (cada uno como un int = 4 bytes)
            byte[] sizeBuffer = new byte[4]; // 1 int32 = 4 bytes
            Buffer.BlockCopy(BitConverter.GetBytes(numRooms), 0, sizeBuffer, 0, 4);
            stream.Write(sizeBuffer, 0, sizeBuffer.Length);
            stream.Flush();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error al enviar datos: {ex.Message}");
        }
    }

    private static void SendRoomData(TcpClient client, double[][] roomPoints)
    {
        try
        {
            NetworkStream stream = client.GetStream();

            int numPoints = roomPoints.Length;
            int pointDimensions = (numPoints > 0) ? roomPoints[0].Length : 0;

            // Enviar filas y columnas primero (cada uno como un int = 4 bytes)
            byte[] sizeBuffer = new byte[8]; // 2 int32 = 8 bytes
            Buffer.BlockCopy(BitConverter.GetBytes(numPoints), 0, sizeBuffer, 0, 4);
            Buffer.BlockCopy(BitConverter.GetBytes(pointDimensions), 0, sizeBuffer, 4, 4);
            stream.Write(sizeBuffer, 0, sizeBuffer.Length);

            // Enviar el contenido del array (double = 8 bytes cada uno)
            byte[] dataBuffer = new byte[numPoints * pointDimensions * sizeof(double)];

            int offset = 0;

            for (int i = 0; i < numPoints; i++)
            {
                for (int j = 0; j < pointDimensions; j++)
                {
                    byte[] doubleBytes = BitConverter.GetBytes(roomPoints[i][j]);
                    Buffer.BlockCopy(doubleBytes, 0, dataBuffer, offset, sizeof(double));
                    offset += sizeof(double);
                }
            }


            stream.Write(dataBuffer, 0, dataBuffer.Length);
            stream.Flush();

            Console.WriteLine($"Enviado array de {numPoints}x{pointDimensions} al cliente.");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error al enviar datos: {ex.Message}");
        }
    }
}


