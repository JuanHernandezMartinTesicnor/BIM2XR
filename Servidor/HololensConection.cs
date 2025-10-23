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
using System.Diagnostics;


internal class HololensConection
{
    public static void AcceptConexionAndSendData(List<string> fbxFiles, string QRFilePath, string registryPointsPath, string roomPointsPath = null)
    {
        // Inicia la conexión con el servidor TCP
        TcpListener server = new TcpListener(IPAddress.Any, 8888);
        server.Start();
        Console.WriteLine("Servidor TCP iniciado. Esperando conexiones...\n");

        try
        {
            // send QR data
            SendQRData(server, QRFilePath);
            Console.WriteLine("Datos de posición y rotación enviados.\n");
            Thread.Sleep(200); // Esperar 0.2 segundos antes de aceptar la siguiente conexión

            //send number of models
            DNSConexion.SendInt(server, fbxFiles.Count);
            Thread.Sleep(200);

            //send glb files
            for (int currGLBFileIndex = 0; currGLBFileIndex < fbxFiles.Count; currGLBFileIndex++)
            {
                SendGLBFile(server, fbxFiles[currGLBFileIndex]);
                Thread.Sleep(100);
                string modelName = Path.GetFileNameWithoutExtension(fbxFiles[currGLBFileIndex]);
                DNSConexion.SendString(server, modelName);
                Console.WriteLine(fbxFiles[currGLBFileIndex] + " enviado");
            }
            Thread.Sleep(200);

            // send registry points
            sendPointDataAsArray(server, registryPointsPath);
            Console.WriteLine("puntos de registro enviados\n");
            Thread.Sleep(200);

            // send roomdata points ( opcional )
            SendRoomCenters(server, roomPointsPath);
            Console.WriteLine("puntos de sala enviados\n");

            Console.WriteLine("Todos los datos enviados correctamente.\n");

        }
        catch (Exception ex)
        {
            Console.WriteLine("Error: " + ex.Message);
        }

        // Detener la difusión si toda la información ha sido enviada
        DNSConexion.stopBroadcasting = true;
        server.Stop();
    }

    private static void sendPointDataAsArray(TcpListener server, string pointsPath)
    {
        List<string> pointFiles = FileReader.GetAllFilesInFolder(pointsPath);
        List<List<List<double>>> allPoints = new List<List<List<double>>>();
        List<List<List<double>>> allNormals = new List<List<List<double>>>();

        Console.WriteLine("\nLeyendo archivos PLY desde: " + pointsPath + " num: " + pointFiles.Count);

        for (int pointFileIndex = 0; pointFileIndex < pointFiles.Count; pointFileIndex++)
        {
            Console.WriteLine("voy a leer de PLY: " + pointFiles[pointFileIndex]);
            ReadBinaryPlyFile(pointFiles[pointFileIndex], allPoints, allNormals, pointFileIndex);
            Console.WriteLine("puntos leidos del PLY: " + pointFiles[pointFileIndex]);
        }

        List<double[][]> pointsArrays = ConvertPointListToArray(allPoints);
        List<double[][]> normalsArrays = ConvertPointListToArray(allNormals);

        Console.WriteLine("puntos convertidos a array tamanio: " + pointsArrays.Count + " " + pointsArrays[0].Length + " " + pointsArrays[0][0].Length);

        DNSConexion.SendInt(server, pointsArrays.Count);
        Thread.Sleep(500);

        TcpClient client = server.AcceptTcpClient();
        for (int currRoom = 0; currRoom < pointsArrays.Count; currRoom++)
        {
            Console.WriteLine("Enviando puntos de la habitación " + currRoom + " con " + pointsArrays[currRoom].Length + " puntos.");
            SendRoomData(client, pointsArrays[currRoom], normalsArrays[currRoom]);
            Console.WriteLine("Puntos de la habitación " + currRoom + " enviados correctamente.");
        }
        client.Close();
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

    private static void ReadBinaryPlyFile(string filePath, List<List<List<double>>> allPoints, List<List<List<double>>> allNormals, int pointFileIndex)
    {
        allPoints.Add(new List<List<double>>());
        allNormals.Add(new List<List<double>>());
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

                double nx = reader.ReadDouble(); // nx
                double ny = reader.ReadDouble(); // ny
                double nz = reader.ReadDouble(); // nz

                reader.ReadByte(); // red
                reader.ReadByte(); // green
                reader.ReadByte(); // blue

                allPoints[pointFileIndex].Add(new List<double> { x, y, z });
                allNormals[pointFileIndex].Add(new List<double> { nx, ny, nz });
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

    private static void SendRoomData(TcpClient client, double[][] roomPoints, double[][] roomNormals)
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

            // Send points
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

            // Send normals
            offset = 0;

            for (int i = 0; i < numPoints; i++)
            {
                for (int j = 0; j < pointDimensions; j++)
                {
                    byte[] doubleBytes = BitConverter.GetBytes(roomNormals[i][j]);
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

    private static void SendQRData(TcpListener server, string QRFilePath)
    {
        TcpClient client = server.AcceptTcpClient();
        try
        {
            // Leer las posiciones y rotaciones desde el archivo
            string[] coordinatesAndRotations = File.ReadAllLines(QRFilePath);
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
            Console.WriteLine($"Error al enviar datos: {ex.Message}");
        }
        client.Close();
    }

    private static void SendRoomCenters(TcpListener server, string roomPointsPath)
    {
        TcpClient client = server.AcceptTcpClient();
        NetworkStream stream = client.GetStream();
        try
        {
            if (roomPointsPath == null)
            {
                Console.WriteLine(client.Client.RemoteEndPoint + " no tiene puntos de sala, enviando 0 habitaciones");
                int codeForNoRooms = 0;
                Buffer.BlockCopy(BitConverter.GetBytes(codeForNoRooms), 0, new byte[4], 0, 4);
                stream.Write(new byte[4], 0, new byte[4].Length);
                stream.Flush();
                return;
            }

            List<string> pointFiles = FileReader.GetAllFilesInFolder(roomPointsPath);
            List<List<List<double>>> allPoints = new List<List<List<double>>>();
            List<List<List<double>>> allNormals = new List<List<List<double>>>(); 

            for (int pointFileIndex = 0; pointFileIndex < pointFiles.Count; pointFileIndex++)
            {
                ReadBinaryPlyFile(pointFiles[pointFileIndex], allPoints, allNormals, pointFileIndex);
                Console.WriteLine("puntos leidos del PLY: " + pointFiles[pointFileIndex]);
            }

            int numRooms = pointFiles.Count;
            byte[] sizeBuffer = new byte[4]; // 1 int32 = 4 bytes
            Buffer.BlockCopy(BitConverter.GetBytes(numRooms), 0, sizeBuffer, 0, 4);
            stream.Write(sizeBuffer, 0, sizeBuffer.Length);
            stream.Flush();

            for (int currRoom = 0; currRoom < numRooms; currRoom++)
            {
                List<double> currRoomCenter = GetRoomCenter(allPoints[currRoom]);
                DNSConexion.SendDouble(stream, currRoomCenter[0]);
                DNSConexion.SendDouble(stream, currRoomCenter[1]);
                DNSConexion.SendDouble(stream, currRoomCenter[2]);
                Console.WriteLine("Enviando centro de la habitación " + currRoom + ": " + currRoomCenter[0] + ", " + currRoomCenter[1] + ", " + currRoomCenter[2]);
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error al enviar datos: {ex.Message}");
        }
        stream.Close();
        client.Close();
    }


    private static List<double> GetRoomCenter(List<List<double>> points)
    {
        List<double> roomCenter = new List<double>();

        roomCenter.Add(0.0);
        roomCenter.Add(0.0);
        roomCenter.Add(0.0);

        double minYvalue = double.MaxValue;

        for (int i = 0; i < points.Count; i++)
        {
            roomCenter[0] += points[i][0];
            //roomCenter[1] += points[i][1];
            roomCenter[2] -= points[i][2];

            if (points[i][1] < minYvalue)
            {
                minYvalue = points[i][1];
            }
        }
        roomCenter[0] = roomCenter[0] / points.Count;
        roomCenter[1] = minYvalue;
        roomCenter[2] = roomCenter[2] / points.Count;

        return roomCenter;
    }

    //Envía los archivos GLB a través del servidor.
    public static void SendGLBFile(TcpListener server, string filePath)
    {
        TcpClient client = server.AcceptTcpClient();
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
        client.Close();
    }

}


