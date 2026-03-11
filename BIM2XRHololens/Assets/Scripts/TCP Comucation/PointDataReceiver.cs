using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Net.Sockets;
using System.Threading.Tasks;
using UnityEngine;

[Serializable]
public class PointFileListResponse
{
    public string[] pointFiles;
}

public class PointDataReceiver
{
    public string serverIP;
    public int serverPort;
    public PointCloud pointCloud;
    public RegAlgorithmStateManager regAlgorithmStateManager;

    public ServerConexion serverConexion;

    public void Reset()
    {
        pointCloud = new PointCloud();
    }

    public IEnumerator ReceivePointsDataFromServer()
    {
        yield return serverConexion.RequestFromServer(ServerRequestType.getPointFileList);
        string json = serverConexion.textResponse;
        Debug.Log("Point file list JSON: " + json);
        PointFileListResponse pointFileList = JsonUtility.FromJson<PointFileListResponse>(json);
        int numberOfPintFiles = pointFileList.pointFiles.Length;
        pointCloud.rooms = new List<Room>();

        for (int i = 0; i < numberOfPintFiles; i++)
        {
            serverConexion.glbFileName = pointFileList.pointFiles[i];
            yield return serverConexion.RequestFromServer(ServerRequestType.getPointFile);
            pointCloud.rooms.Add(ReadRoomPointsOnline());
        }

        _ = UploadRooms();
        yield return null;
    }


    public IEnumerator ReceivePointsData()
    {
        TcpClient client = null;
        NetworkStream stream = null;
        MemoryStream ms = null;
        pointCloud.rooms = new List<Room>();

        try
        {
            client = new TcpClient(serverIP, serverPort);
            stream = client.GetStream();

            int numRooms = ReadNumRooms(stream);

            stream?.Close();
            client?.Close();
            client = new TcpClient(serverIP, serverPort);
            stream = client.GetStream();

            for (int i = 0; i < numRooms; i++)
            {
                pointCloud.rooms.Add(ReadRoomPointsLocal(stream));
            }
        }
        catch (System.Exception ex)
        {
            UnityEngine.Debug.LogError($"Error al recibir el array de puntos: {ex.Message}");
        }
        finally
        {
            stream?.Close();
            client?.Close();
            ms?.Close();
        }

        _ = UploadRooms();

        yield return null;
    }

    // Upload all rooms to the plugin asynchronously
    private async Task UploadRooms()
    {
        await Task.Run(() =>
        {
            foreach (Room room in pointCloud.rooms)
            {
                regAlgorithmStateManager.ReceivePoints(room.smashedPoints, room.smashedNormals);
            }
        });
    }

    private int ReadNumRooms(NetworkStream stream)
    {
        byte[] sizeBuffer = new byte[4]; // 1 int32 = 4 bytes
        stream.Read(sizeBuffer, 0, sizeBuffer.Length);
        return BitConverter.ToInt32(sizeBuffer, 0);
    }


    private Room ReadRoomPointsOnline()
    {
        Room room = new Room();
        byte[] data = serverConexion.binaryResponse;
        int offset = 0;

        // numPoints
        int numPoints = BitConverter.ToInt32(data, offset);
        offset += sizeof(int);

        // numDimensions
        int numDimensions = BitConverter.ToInt32(data, offset);
        offset += sizeof(int);

        int totalValues = numPoints * numDimensions;

        Debug.Log($"Reading room with {numPoints} points and {numDimensions} dimensions.");

        // Points
        room.points = new double[numPoints][];
        for (int i = 0; i < numPoints; i++)
        {
            room.points[i] = new double[numDimensions];
            for (int j = 0; j < numDimensions; j++)
            {
                room.points[i][j] = BitConverter.ToDouble(data, offset);
                offset += sizeof(double);
            }
        }

        // Normals
        room.normals = new double[numPoints][];
        for (int i = 0; i < numPoints; i++)
        {
            room.normals[i] = new double[numDimensions];
            for (int j = 0; j < numDimensions; j++)
            {
                room.normals[i][j] = BitConverter.ToDouble(data, offset);
                offset += sizeof(double);
            }
        }

        room.CalculateNumPoints();
        room.CalculateSmashedPoints();
        room.CalculateSmashedNormals();

        return room;
    }

    private Room ReadRoomPointsLocal(NetworkStream stream)
    {
        Room room = new Room();
        // Leer las dimensiones del array primero (suponiendo que son 2 enteros: filas y columnas)
        byte[] sizeBuffer = new byte[8]; // 2 int32 = 12 bytes
        stream.Read(sizeBuffer, 0, sizeBuffer.Length);
        int numPoints = BitConverter.ToInt32(sizeBuffer, 0);
        int numDimensions = BitConverter.ToInt32(sizeBuffer, 4);

        // Ahora leer todos los datos de puntos (rows * cols * 8 bytes cada uno)
        int totalDoubles = numPoints * numDimensions;
        int totalBytes = totalDoubles * sizeof(double); // Cada double son 8 bytes

        byte[] fileData = new byte[totalBytes];

        // Read points
        int totalRead = 0;
        while (totalRead < totalBytes)
        {
            int bytesRead = stream.Read(fileData, totalRead, totalBytes - totalRead);
            if (bytesRead <= 0) throw new System.Exception("Conexión cerrada prematuramente.");
            totalRead += bytesRead;
        }

        // Convertir el array de bytes en un array bidimensional de doubles
        room.points = new double[numPoints][];
        for (int pointIndex = 0; pointIndex < numPoints; pointIndex++)
        {
            room.points[pointIndex] = new double[numDimensions];
            for (int j = 0; j < numDimensions; j++)
            {
                int byteIndex = (pointIndex * numDimensions + j) * sizeof(double);
                room.points[pointIndex][j] = BitConverter.ToDouble(fileData, byteIndex);
            }
        }

        // Read normals
        totalRead = 0;
        while (totalRead < totalBytes)
        {
            int bytesRead = stream.Read(fileData, totalRead, totalBytes - totalRead);
            if (bytesRead <= 0) throw new System.Exception("Conexión cerrada prematuramente.");
            totalRead += bytesRead;
        }

        room.smashedNormals = new double[numPoints * numDimensions];
        for (int i = 0; i < room.smashedNormals.Length; i++)
        {
            room.smashedNormals[i] = BitConverter.ToDouble(fileData, i * sizeof(double));
        }

        room.CalculateNumPoints();
        room.CalculateSmashedPoints();
        return room;
    }
}
