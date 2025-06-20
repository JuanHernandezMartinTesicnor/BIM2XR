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

    public static void AcceptConexionAndSendData(TcpListener server, List<string> fbxFiles, string fbxPath, string QRFilePath, string registryPointsPath, string roomPointsPath = null)
    {
        bool QRDataSent = false;
        bool numberOfModelsSent = false;
        bool registryPointDataSent = false;
        bool roomPointsDataSent = false;
        int glbFilesRemaining = fbxFiles.Count;

        while (!DNSConexion.stopBroadcasting)
        {
            try
            {
                // Aceptar conexión entrante
                TcpClient client = server.AcceptTcpClient();
                Console.WriteLine("Cliente conectado.");

                if (!QRDataSent)
                {
                    SendQRData(client, QRFilePath);
                    QRDataSent = true;
                    Console.WriteLine("Datos de posición y rotación enviados.");
                }
                else if (!numberOfModelsSent)
                {
                    DNSConexion.SendInt(client, fbxFiles.Count);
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
                else if (!registryPointDataSent)
                {
                    sendPointDataAsArray(client, registryPointsPath);
                    registryPointDataSent = true;
                    Console.WriteLine("puntos de registro enviados");
                }
                



                client.Close();
            }
            catch (Exception ex)
            {
                Console.WriteLine("Error: " + ex.Message);
            }

            if (registryPointDataSent && roomPointsPath != null)
            {
                SendRoomCenters(roomPointsPath);
                roomPointsDataSent = true;
                Console.WriteLine("puntos de registro enviados");
            }

            // Detener la difusión si toda la información ha sido enviada
            if (registryPointDataSent)
            {
                DNSConexion.stopBroadcasting = true;
            }

            Thread.Sleep(500); // Esperar 0.5 segundos antes de aceptar la siguiente conexión
        }
    }

    private static void sendNameOfModels(TcpClient client, string modelPath)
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

    private static void sendPointDataAsArray(TcpClient client, string pointsPath)
    {
        List<string> pointFiles = FileReader.GetAllFilesInFolder(pointsPath);
        List<List<List<double>>> allPoints = new List<List<List<double>>>();

        for (int pointFileIndex = 0; pointFileIndex < pointFiles.Count; pointFileIndex++)
        {
            ReadBinaryPlyFile(pointFiles[pointFileIndex], allPoints, pointFileIndex);
            Console.WriteLine("puntos leidos del PLY: " + pointFiles[pointFileIndex]);
        }

        List<double[][]> pointsArrays = ConvertPointListToArray(allPoints);

        Console.WriteLine("puntos convertidos a array tamanio: " + pointsArrays.Count + " " + pointsArrays[0].Length + " " + pointsArrays[0][0].Length);

        //SendNumRooms(client, pointsArrays.Count);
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

    private static void SendQRData(TcpClient client, string QRFilePath)
    {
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
    }

    private static void SendRoomCenters(string roomPointsPath)
    {
        List<string> pointFiles = FileReader.GetAllFilesInFolder(roomPointsPath);
        List<List<List<double>>> allPoints = new List<List<List<double>>>();

        for (int pointFileIndex = 0; pointFileIndex < pointFiles.Count; pointFileIndex++)
        {
            ReadBinaryPlyFile(pointFiles[pointFileIndex], allPoints, pointFileIndex);
            Console.WriteLine("puntos leidos del PLY: " + pointFiles[pointFileIndex]);
        }

        int numRooms = pointFiles.Count;

        //DNSConexion.SendInt(client, numRooms);
        for (int currRoom = 0; currRoom < numRooms; currRoom++)
        {
            List<double> currRoomCenter = GetRoomCenter(allPoints[currRoom]);
            //DNSConexion.SendDouble(client, currRoomCenter[0]);
            //DNSConexion.SendDouble(client, currRoomCenter[1]);
            //DNSConexion.SendDouble(client, currRoomCenter[2]);
            Console.WriteLine("Enviando centro de la habitación " + currRoom + ": " + currRoomCenter[0] + ", " + currRoomCenter[1] + ", " + currRoomCenter[2]);
        }
    }


    private static List<double> GetRoomCenter(List<List<double>> points)
    {
        List<double> roomCenter = new List<double>();

        roomCenter.Add(0.0);
        roomCenter.Add(0.0);
        roomCenter.Add(0.0);

        for (int i = 0; i < points.Count; i++)
        {
            roomCenter[0] += points[i][0];
            roomCenter[1] += points[i][1];
            roomCenter[2] -= points[i][2];
        }
        roomCenter[0] = roomCenter[0] / points.Count;
        roomCenter[1] = roomCenter[1] / points.Count;
        roomCenter[2] = roomCenter[2] / points.Count;

        return roomCenter;
    }

}


