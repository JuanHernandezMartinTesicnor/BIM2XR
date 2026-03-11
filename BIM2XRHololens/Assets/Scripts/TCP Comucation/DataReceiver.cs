using UnityEngine;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Globalization;
using System;
using System.Linq;

/// <summary>
/// Clase GLBReceiver que recibe modelos GLB y datos de posición y rotación desde un servidor a través de UDP y TCP,
/// asigna materiales específicos según la fase, y aplica la posición y rotación en la escena.
/// </summary>
/// 

[Serializable]
public class Room
{
    public double[] smashedPoints;
    public double[][] points;
    public double[][] normals;
    public double[] smashedNormals;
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
            smashedPoints[i * 3 + 2] = -points[i][2];   // Invert Z coordinate. It seems to be needed.
        }
    }

    public void CalculateSmashedNormals()
    {
        smashedNormals = new double[numPoints * 3];
        for (int i = 0; i < numPoints; i++)
        {
            smashedNormals[i * 3] = normals[i][0];
            smashedNormals[i * 3 + 1] = normals[i][1];
            smashedNormals[i * 3 + 2] = -normals[i][2];   // Invert Z coordinate. It seems to be needed.
        }
    }
}

[Serializable]
public class PointCloud
{
    public List<Room> rooms;
}

[System.Serializable]
public class PhaseMaterials
{
    public List<Material> materialList;

    public Material muroMat;

    public Material sueloMat;
    public Material sueloPiedraMat;
    public Material sueloMaderaMat;
    public Material sueloPorcelanaMat;

    public Material ventanaMat;
    public Material puertaMat;
    public Material techoMat;
    public Material cristalMat;
    public Material barandillaMat;

    //MEP
    public Material inodoroMat;

    //MOBILIARIO
    public Material camaMat;
    public Material mesaMat;
    public Material sillaMat;
    public Material sofaMat;

    public void InitMaterialList()
    {
        materialList = new List<Material>
        {
            muroMat,
            sueloMat,
            sueloPiedraMat,
            sueloMaderaMat,
            sueloPorcelanaMat,
            ventanaMat,
            puertaMat,
            techoMat,
            cristalMat,
            barandillaMat,
            inodoroMat,
            camaMat,
            mesaMat,
            sillaMat,
            sofaMat
        };
    }

}

public class DataReceiver : MonoBehaviour
{
    public ProjectSelection projectSelection;
    private ServerConexion onlineServer;
    [HideInInspector]
    public int currentRoom;

    public InteractionButton interactionButton;
    public LayerButtons layerButtons;
    public PhaseButtons phaseButtons;
    public int serverPort = 8888;
    [HideInInspector]
    public int numberOfModels = 0;
    public ServerText serverText;
    public ManualRoomSelector manualRoomSelector;

    private UdpClient udpClient;
    private IPEndPoint endPoint;
    private string serverIP;
    public PointCloud pointCloud;
    public RegAlgorithmStateManager regAlgorithmStateManager;

    public PhaseMaterials phaseMaterials;
    public List<GameObject> models = new List<GameObject>();

    [HideInInspector]
    public GLBModelReceiver glbModelReceiver = new GLBModelReceiver();
    [HideInInspector]
    public QRDataReceiver qrDataReceiver = new QRDataReceiver();
    private PointDataReceiver pointDataReceiver = new PointDataReceiver();
    private MdnsReceiver mdnsReceiver = new MdnsReceiver();
    //[HideInInspector]
    public RoomCenterReceiver roomCenterReceiver = new RoomCenterReceiver();

    public void Start()
    {
        onlineServer = gameObject.GetComponent<ServerConexion>();
        currentRoom = -1;
        regAlgorithmStateManager.InitStateManager();
        //StartListeningMDNS();
    }

    public async void StartListeningOnline()
    {
        onlineServer.dataReceiver = this;
        StartCoroutine(onlineServer.StartProjectSelection());
    }

    public async void StartListeningMDNS()
    {
        serverText.gameObject.SetActive(true);
        /*
        udpClient = new UdpClient(8889);
        udpClient.EnableBroadcast = true;
        endPoint = new IPEndPoint(IPAddress.Any, 8889);
        UnityEngine.Debug.Log("Escuchando en el puerto 8889 para mensajes de difusión.");
        StartCoroutine(ListenForBroadcast());
        */

        await mdnsReceiver.ListenForService("BIM2XR._server._udp.local");
        serverIP = mdnsReceiver.GetServiceIP();
        StartCoroutine(ReceiveDataLocal());
    }

    private IEnumerator ListenForBroadcast()
    {
        bool messageSended = false;

        while (!messageSended)
        {
            try
            {
                if (udpClient.Available > 0)
                {
                    messageSended = true;
                    byte[] buffer = udpClient.Receive(ref endPoint);
                    string message = Encoding.UTF8.GetString(buffer);
                    if (message.StartsWith("SERVER_IP:"))
                    {
                        serverIP = endPoint.Address.ToString();
                        UnityEngine.Debug.Log($"IP del servidor obtenida: {serverIP}");
                        StartCoroutine(ReceiveDataLocal());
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

    public IEnumerator ReceiveDataFromServer()  
    {
        InitReceivers();
        phaseMaterials.InitMaterialList();
        yield return qrDataReceiver.ReceiveQRDataFromServer();
        yield return glbModelReceiver.ReceiveModelsFromServer();
        models = glbModelReceiver.PhaseParents;
        Debug.Log("Receiving point data from server...");
        yield return pointDataReceiver.ReceivePointsDataFromServer();
        Debug.Log("Receiving room data from server...");
        yield return roomCenterReceiver.ReceiveRoomCentersFromServer();
        onlineServer.projectSelection.gameObject.SetActive(false);
        SetUpScene();
    }

    private IEnumerator ReceiveDataLocal()
    {
        InitReceivers();
        serverText.ChangeText("descargando datos...");
        phaseMaterials.InitMaterialList();
        yield return qrDataReceiver.ReceiveQRData();
        yield return glbModelReceiver.ReceiveModels();
        models = glbModelReceiver.PhaseParents;
        yield return pointDataReceiver.ReceivePointsData();
        yield return roomCenterReceiver.ReceiveRoomCenters(serverIP, serverPort);
        SetUpScene();
    }

    public void SetUpScene()
    {
        layerButtons.CreateLayerButtons(GetChildGameObjects(glbModelReceiver.PhaseParents[glbModelReceiver.PhaseParents.Count - 1]));
        phaseButtons.CreatePhaseButtons(glbModelReceiver.PhaseParents);
        phaseButtons.ChooseLayer(glbModelReceiver.PhaseParents[glbModelReceiver.PhaseParents.Count - 1]);
        serverText.DataReceived();
        manualRoomSelector.CreateRoomCenters();
        manualRoomSelector.InitMaquete();
        glbModelReceiver.SetModelsVisibility();
        glbModelReceiver.DisableFloorColliders();
        interactionButton.ToogleInteraction();

        //debug Rooms
        //foreach (Room room in pointCloud.rooms)
        //{
        //    Debug.Log($"Room with {room.smashedPoints.Length/3} points and {room.smashedNormals.Length/3} normals.");
        //    Debug.Log($"First point: ({room.points[0][0]}, {room.points[0][1]}, {room.points[0][2]})");
        //    Debug.Log($"First normal: ({room.smashedNormals[0]}, {room.smashedNormals[1]}, {room.smashedNormals[2]})");
        //}
    }

    public void ResetScene()
    {
        currentRoom = -1;
        regAlgorithmStateManager.InitStateManager();
        manualRoomSelector.DeleteRoomCenters();
        manualRoomSelector.DeleteMaquete();
        roomCenterReceiver.ResetRoomCenters();
        pointDataReceiver.Reset();
        foreach (GameObject model in models)
        {
            Destroy(model);
        }
        glbModelReceiver.Reset();
        //projectSelection.BackToProjectSelection();
    }

    public void InitReceivers()
    {
        glbModelReceiver.serverIP = serverIP;
        glbModelReceiver.serverPort = serverPort;
        glbModelReceiver.phaseMaterials = phaseMaterials;
        glbModelReceiver.parent = gameObject;
        glbModelReceiver.serverConexion = onlineServer;

        pointDataReceiver.serverIP = serverIP;
        pointDataReceiver.serverPort = serverPort;
        pointDataReceiver.regAlgorithmStateManager = regAlgorithmStateManager;
        pointDataReceiver.pointCloud = pointCloud;
        pointDataReceiver.serverConexion = onlineServer;

        qrDataReceiver.serverIP = serverIP;
        qrDataReceiver.serverPort = serverPort;
        qrDataReceiver.serverConexion = onlineServer;
        roomCenterReceiver.serverConexion = onlineServer;
    }

    public List<GameObject> HideModels()
    {
        List<GameObject> currentlyActiveModels = new List<GameObject>();
        foreach (GameObject model in models)
        {
            if (model.activeSelf)
            {
                currentlyActiveModels.Add(model);
            }
            model.SetActive(false);
        }

        return currentlyActiveModels;
    }

    public void ShowAllModels()
    {
        phaseButtons.ChooseLayer(glbModelReceiver.PhaseParents[glbModelReceiver.PhaseParents.Count - 1]);
    }

    public void ShowModels(List<GameObject> modelsToShow)
    {
        foreach (GameObject model in models)
        {
            model.SetActive(false);
        }

        foreach (GameObject model in modelsToShow)
        {
            model.SetActive(true);
        }
    }

    public List<GameObject> GetAllModels()
    {
        return models;
    }

    public bool IsAnyModelActive()
    {
        foreach (GameObject model in models)
        {
            if (model.activeSelf)
            {
                return true;
            }
        }
        return false;
    }

    List<GameObject> GetChildGameObjects(GameObject parent)
    {
        List<GameObject> children = new List<GameObject>();
        for (int i = 0; i < parent.transform.childCount; i++)
        {
            children.Add(parent.transform.GetChild(i).gameObject);
        }
        return children;
    }

}