using UnityEngine;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UniGLTF;
using System.Globalization;
using System.Linq;
using System;

/// <summary>
/// Clase GLBReceiver que recibe modelos GLB y datos de posición y rotación desde un servidor a través de UDP y TCP,
/// asigna materiales específicos según la fase, y aplica la posición y rotación en la escena.
/// </summary>
/// 

[Serializable]
public class Room
{
    public double[]smashedPoints;
    public double[][] points;
    public int numPoints;

    public void CalculateNumPoints()
    {
        numPoints = points.Length;
    }

    public void CalculateSmashedPoints()
    {
        smashedPoints = new double[numPoints * 3];
        for (int i = 0; i < numPoints; i++)
        {
            smashedPoints[i * 3] = points[i][0];
            smashedPoints[i * 3 + 1] = points[i][1];
            smashedPoints[i * 3 + 2] = points[i][2];
        }
    }
}

[Serializable]
public class PointCloud
{
    public List<Room> rooms;
}



public class DataReceiver : MonoBehaviour
{
    public LayerButtons layerButtons;
    public int serverPort = 8888;
    [HideInInspector]
    public int numberOfModels = 0;

    private UdpClient udpClient;
    private IPEndPoint endPoint;
    private string serverIP;
    public PointCloud pointCloud;
    public RegAlgorithmStateManager regAlgorithmStateManager;

    [System.Serializable]
    public class PhaseMaterials
    {
        public Material materialMuro;
        public Material materialSuelo;
        public Material materialVentana;
        public Material materialPuerta;
        public Material materialTecho;
        public Material materialCristal;
        public Material materialBarandilla;
    }

    public List<PhaseMaterials> phaseMaterialsList;
    private List<GameObject> models = new List<GameObject>();

    public void Start()
    {
        regAlgorithmStateManager.InitStateManager();
        StartListening();
        layerButtons.models = models;
    }

    void StartListening()
    {
        udpClient = new UdpClient(8889);
        udpClient.EnableBroadcast = true;
        endPoint = new IPEndPoint(IPAddress.Any, 8889);
        UnityEngine.Debug.Log("Escuchando en el puerto 8889 para mensajes de difusión.");
        StartCoroutine(ListenForBroadcast());
    }

    private IEnumerator ListenForBroadcast()
    {
        bool mesajeSended = false;

        while (!mesajeSended)
        {
            try
            {
                if (udpClient.Available > 0)
                {
                    mesajeSended = true;
                    byte[] buffer = udpClient.Receive(ref endPoint);
                    string message = Encoding.UTF8.GetString(buffer);
                    UnityEngine.Debug.Log($"Mensaje recibido: {message}");
                    if (message.StartsWith("SERVER_IP:"))
                    {
                        serverIP = message.Substring("SERVER_IP:".Length);
                        UnityEngine.Debug.Log($"IP del servidor obtenida: {serverIP}");
                        StartCoroutine(ReceiveGLBModels());
                    }
                }
            }
            catch (System.Exception ex)
            {
                UnityEngine.Debug.LogError($"Error al recibir el mensaje de difusión: {ex.Message}");
            }

            yield return null;
        }
    }

    private IEnumerator ReceiveGLBModels()
    {
        yield return ReceiveNumberOfModels();
        for (int i = 0; i < numberOfModels; i++)
        {
            yield return ReceiveAndProcessModel(i);
        }

        yield return ReceivePositionAndRotationData();
        yield return ReceivePointsData();

        if (models.Count > 0)
        {
            SetModelVisibility(models[0], true);
            for (int i = 1; i < models.Count; i++)
            {
                SetModelVisibility(models[i], false);
            }
        }
    }

    private IEnumerator ReceiveAndProcessModel(int phaseIndex)
    {
        string phaseName = "Fase " + (phaseIndex + 1);
        TcpClient client = null;
        NetworkStream stream = null;
        MemoryStream ms = null;
        byte[] fileData = null;

        try
        {
            client = new TcpClient(serverIP, serverPort);
            stream = client.GetStream();
            ms = new MemoryStream();

            byte[] buffer = new byte[4096];
            int bytesRead;
            while ((bytesRead = stream.Read(buffer, 0, buffer.Length)) > 0)
            {
                ms.Write(buffer, 0, bytesRead);
            }

            fileData = ms.ToArray();
        }
        catch (System.Exception ex)
        {
            UnityEngine.Debug.LogError($"Error al recibir el archivo GLB para {phaseName}: {ex.Message}");
        }
        finally
        {
            if (stream != null) stream.Close();
            if (client != null) client.Close();
            if (ms != null) ms.Close();
        }

        if (fileData != null)
        {
            yield return ProcessGLBModel(fileData, phaseIndex);
        }
    }

    private IEnumerator ProcessGLBModel(byte[] fileData, int phaseIndex)
    {
        string phaseName = "Fase " + (phaseIndex + 1);
        var context = new ImporterContext();
        context.ParseGlb(fileData);

        yield return null;

        context.Load();
        context.ShowMeshes();

        if (context.Root != null)
        {
            context.Root.transform.SetParent(this.transform, false);
            AssignMaterialsToModel(context.Root, phaseIndex);

            context.Root.name = phaseName;
            models.Add(context.Root);
        }

        UnityEngine.Debug.Log($"Modelo GLB {phaseName} recibido y cargado con éxito.");
    }

    private IEnumerator ReceiveNumberOfModels()
    {
        TcpClient client = null;
        NetworkStream stream = null;
        MemoryStream ms = null;

        try
        {
            client = new TcpClient(serverIP, serverPort);
            stream = client.GetStream();

            byte[] sizeBuffer = new byte[4]; // 1 int32 = 4 bytes
            stream.Read(sizeBuffer, 0, sizeBuffer.Length);

            numberOfModels = BitConverter.ToInt32(sizeBuffer, 0);
            Debug.Log($"Numero de Modelos: {numberOfModels}");
        }
        catch (System.Exception ex)
        {
            UnityEngine.Debug.LogError($"Error al recibir el numero de modelos: {ex.Message}");
        }
        finally
        {
            stream?.Close();
            client?.Close();
            ms?.Close();
        }

        yield return null;
    }

    private IEnumerator ReceivePointsData()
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
            print("Rooms: " + numRooms);

            for (int i = 0; i < numRooms; i++)
            {
                Room room = new Room();
                pointCloud.rooms.Add(ReadRoomPoints(stream, room));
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

        yield return null;
    }

    private IEnumerator ReceivePositionAndRotationData()
    {
        TcpClient client = null;
        NetworkStream stream = null;
        StreamReader reader = null;

        try
        {
            client = new TcpClient(serverIP, serverPort);
            stream = client.GetStream();
            reader = new StreamReader(stream);

            string data = reader.ReadLine();
            UnityEngine.Debug.Log($"Datos de posición y rotación recibidos: {data}");

            if (!string.IsNullOrEmpty(data))
            {
                string[] parts = data.Split(';');
                if (parts.Length == 2)
                {
                    ApplyPositionAndRotationData(parts[0], parts[1]);
                }
                else
                {
                    UnityEngine.Debug.LogError("Datos de posición y rotación no válidos.");
                }
            }
            else
            {
                UnityEngine.Debug.LogError("Datos de posición y rotación vacíos.");
            }
        }
        catch (System.Exception ex)
        {
            UnityEngine.Debug.LogError($"Error al recibir los datos de posición y rotación: {ex.Message}");
        }
        finally
        {
            if (reader != null) reader.Close();
            if (stream != null) stream.Close();
            if (client != null) client.Close();
        }

        yield return null;
    }

    private void ApplyPositionAndRotationData(string positionData, string rotationData)
    {
        string[] positionParts = positionData.Split(',');
        string[] rotationParts = rotationData.Split(',');

        CultureInfo invariantCulture = CultureInfo.InvariantCulture;

        if (rotationParts.Length == 3 &&
            float.TryParse(rotationParts[0], NumberStyles.Float, invariantCulture, out float rotX) &&
            float.TryParse(rotationParts[1], NumberStyles.Float, invariantCulture, out float rotY) &&
            float.TryParse(rotationParts[2], NumberStyles.Float, invariantCulture, out float rotZ))
        {
            float rotacionBY = PlayerPrefs.GetFloat("RotacionBY");
            Vector3 rotacionB = new Vector3(0, rotacionBY, 0);
            Vector3 newRotation = new Vector3(rotX, rotY, rotZ);

            foreach (var model in models)
            {
                model.transform.eulerAngles = rotacionB + newRotation;
            }

            Camera.main.transform.eulerAngles = rotacionB;
        }

        if (positionParts.Length == 3 &&
            float.TryParse(positionParts[0], NumberStyles.Float, invariantCulture, out float x) &&
            float.TryParse(positionParts[1], NumberStyles.Float, invariantCulture, out float y) &&
            float.TryParse(positionParts[2], NumberStyles.Float, invariantCulture, out float z))
        {
            float puntoBX = PlayerPrefs.GetFloat("PuntoBX");
            float puntoBY = PlayerPrefs.GetFloat("PuntoBY");
            float puntoBZ = PlayerPrefs.GetFloat("PuntoBZ");
            Vector3 puntoB = new Vector3(puntoBX, puntoBY, puntoBZ);

            Vector3 serverPosition = new Vector3(x, y, z);

            foreach (var model in models)
            {
                Quaternion modelRotation = model.transform.rotation;
                Vector3 globalServerPosition = modelRotation * serverPosition;
                Vector3 finalPosition = puntoB + globalServerPosition;

                model.transform.position = finalPosition;
            }

            Camera mainCamera = Camera.main;
            if (mainCamera != null)
            {
                mainCamera.transform.position = puntoB;
            }
        }
    }

    private void SetModelVisibility(GameObject model, bool isVisible)
    {
        if (model != null)
        {
            model.SetActive(isVisible);
        }
    }

    private void AssignMaterialsToModel(GameObject model, int phaseIndex)
    {
        string phaseName = "Fase " + (phaseIndex + 1);
        Renderer[] renderers = model.GetComponentsInChildren<Renderer>();
        if( phaseIndex >= phaseMaterialsList.Count )
        {
            phaseIndex = 0;
            return;
        }
        var phaseMaterials = phaseMaterialsList[phaseIndex];

        if (phaseMaterials == null)
        {
            UnityEngine.Debug.LogError($"No se encontraron materiales para la fase: {phaseName}");
            return;
        }

        foreach (var renderer in renderers)
        {
            string objectName = renderer.gameObject.name.ToLower();

            if ((objectName.Contains("muro") || objectName.Contains("pilar")) && !objectName.Contains("cristal"))
            {
                renderer.material = phaseMaterials.materialMuro;
            }
            else if (objectName.Contains("suelo"))
            {
                renderer.material = phaseMaterials.materialSuelo;
            }
            else if (objectName.Contains("ventana"))
            {
                renderer.material = phaseMaterials.materialVentana;
            }
            else if (objectName.Contains("puerta"))
            {
                renderer.material = phaseMaterials.materialPuerta;
            }
            else if (objectName.Contains("cubierta"))
            {
                renderer.material = phaseMaterials.materialTecho;
            }
            else if (objectName.Contains("cristal"))
            {
                renderer.material = phaseMaterials.materialCristal;
            }
            else if ((objectName.Contains("barandilla")) || objectName.Contains("barandal"))
            {
                renderer.material = phaseMaterials.materialBarandilla;
            }
        }
    }


    private int ReadNumRooms(NetworkStream stream)
    {
        byte[] sizeBuffer = new byte[4]; // 1 int32 = 4 bytes
        stream.Read(sizeBuffer, 0, sizeBuffer.Length);
        return BitConverter.ToInt32(sizeBuffer, 0);
    }

    private Room ReadRoomPoints(NetworkStream stream, Room room)
    {
        // Leer las dimensiones del array primero (suponiendo que son 2 enteros: filas y columnas)
        byte[] sizeBuffer = new byte[8]; // 2 int32 = 12 bytes
        stream.Read(sizeBuffer, 0, sizeBuffer.Length);
        int numPoints = BitConverter.ToInt32(sizeBuffer, 0);
        int numDimensions = BitConverter.ToInt32(sizeBuffer, 4);

        // Ahora leer todos los datos de puntos (rows * cols * 8 bytes cada uno)
        int totalDoubles = numPoints * numDimensions;
        int totalBytes = totalDoubles * sizeof(double); // Cada double son 8 bytes

        byte[] fileData = new byte[totalBytes];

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
        
        room.CalculateNumPoints();
        room.CalculateSmashedPoints();
        regAlgorithmStateManager.ReceivePoints(room.smashedPoints);
        return room;
    }
}