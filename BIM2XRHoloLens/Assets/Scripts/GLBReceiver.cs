using UnityEngine;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Collections;
using System.IO;
using UniGLTF;
using System.Globalization;
using System.Linq;
/// <summary>
/// Clase GLBReceiver que recibe modelos GLB y datos de posición y rotación desde un servidor a través de UDP y TCP,
/// asigna materiales específicos según la fase, y aplica la posición y rotación en la escena.
/// </summary>
public class GLBReceiver : MonoBehaviour
{   // Cliente UDP para recibir IP del servidor por broadcast
    private UdpClient udpClient;
    private IPEndPoint endPoint;
    private string serverIP; 
    public int serverPort = 8888; // Puerto del servidor TCP
    public Material materialMuroFase1; // Materiales de las distintas fases
    public Material materialSueloFase1;
    public Material materialVentanaFase1;
    public Material materialPuertaFase1;
    public Material materialTechoFase1;
    public Material materialCristalFase1;
    public Material materialBarandillaFase1;

    public Material materialMuroFase2; 
    public Material materialSueloFase2;
    public Material materialVentanaFase2;
    public Material materialPuertaFase2;
    public Material materialTechoFase2;
    public Material materialCristalFase2;
    public Material materialBarandillaFase2;

    private GameObject fase1Model; // Modelo de la Fase 1
    private GameObject fase2Model; // Modelo de la Fase 2

    private void Start()
    {
        StartListening(); // Inicia la escucha de mensajes de broadcast
    }
    /// <summary>
    /// Configura el cliente UDP para escuchar mensajes de broadcast en el puerto 8889 y lanza la escucha.
    /// </summary>
    void StartListening()
    {
        udpClient = new UdpClient(8889);
        udpClient.EnableBroadcast = true;
        endPoint = new IPEndPoint(IPAddress.Any, 8889);
        UnityEngine.Debug.Log("Escuchando en el puerto 8889 para mensajes de difusión.");
        StartCoroutine(ListenForBroadcast());
    }
    /// <summary>
    /// Corrutina para escuchar mensajes de broadcast en el puerto 8889.
    /// </summary>
    private IEnumerator ListenForBroadcast()
    {
        while (true)
        {
            try
            {
                if (udpClient.Available > 0)
                {
                    byte[] buffer = udpClient.Receive(ref endPoint);
                    string message = Encoding.UTF8.GetString(buffer);
                    UnityEngine.Debug.Log($"Mensaje recibido: {message}");
                    // Si se recibe IP del servidor, se inicia la recepción de modelos GLB
                    if (message.StartsWith("SERVER_IP:"))
                    {
                        serverIP = message.Substring("SERVER_IP:".Length);
                        UnityEngine.Debug.Log($"IP del servidor obtenida: {serverIP}");

                        // Iniciar la recepción de los modelos GLB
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
    /// <summary>
    /// Corrutina que recibe y procesa los modelos GLB y luego los datos de posición y rotación.
    /// </summary>
    private IEnumerator ReceiveGLBModels()
    {
        yield return ReceiveAndProcessModel("Fase 1");
        yield return ReceiveAndProcessModel("Fase 2");

        // Iniciar la recepción de los datos de posición y rotación
        yield return ReceivePositionAndRotationData();

        // Configura la visibilidad inicial de los modelos
        SetModelVisibility(fase1Model, true);
        SetModelVisibility(fase2Model, false);
    }
    /// <summary>
    /// Corrutina para recibir y procesar un modelo GLB específico por fase.
    /// </summary>
    private IEnumerator ReceiveAndProcessModel(string phaseName)
    {
        TcpClient client = null;
        NetworkStream stream = null;
        MemoryStream ms = null;
        byte[] fileData = null;

        try
        {
            client = new TcpClient(serverIP, serverPort);
            stream = client.GetStream();
            ms = new MemoryStream();

            // Recibe el archivo GLB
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
            yield return ProcessGLBModel(fileData, phaseName);
        }
    }
    /// <summary>
    /// Procesa un modelo GLB importando el archivo y asignando los materiales específicos.
    /// </summary>
    private IEnumerator ProcessGLBModel(byte[] fileData, string phaseName)
    {
        // Importa y carga el modelo GLB
        var context = new ImporterContext();
        context.ParseGlb(fileData);

        yield return null; // Permitir que Unity procese otros eventos mientras se carga el modelo

        context.Load();
        context.ShowMeshes();

        // Coloca el modelo en la jerarquía
        if (context.Root != null)
        {
            context.Root.transform.SetParent(this.transform, false);
            AssignMaterialsToModel(context.Root, phaseName);

            // Asignar el nombre al modelo
            context.Root.name = phaseName;

            // Asignar el modelo a la variable correspondiente según la fase
            if (phaseName == "Fase 1")
            {
                fase1Model = context.Root;
            }
            else if (phaseName == "Fase 2")
            {
                fase2Model = context.Root;
            }
        }

        UnityEngine.Debug.Log($"Modelo GLB {phaseName} recibido y cargado con éxito.");
    }
    /// <summary>
    /// Corrutina que recibe los datos de posición y rotación desde el servidor y los aplica a los modelos.
    /// </summary>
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
    /// <summary>
    /// Aplica los datos de posición y rotación a los modelos y la cámara principal.
    /// </summary>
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

            if (fase1Model != null && fase2Model != null)
            {
                fase1Model.transform.eulerAngles = rotacionB + newRotation;
                fase2Model.transform.eulerAngles = rotacionB + newRotation;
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

            if (fase1Model != null && fase2Model != null)
            {
                Quaternion modelRotation = fase1Model.transform.rotation;
                Vector3 globalServerPosition = modelRotation * serverPosition;
                Vector3 finalPosition = puntoB + globalServerPosition;

                fase1Model.transform.position = finalPosition;
                fase2Model.transform.position = finalPosition;
            }

            Camera mainCamera = Camera.main;
            if (mainCamera != null)
            {
                mainCamera.transform.position = puntoB;
            }
        }
    }
    /// <summary>
    /// Establece la visibilidad del modelo especificado.
    /// </summary>
    private void SetModelVisibility(GameObject model, bool isVisible)
    {
        if (model != null)
        {
            model.SetActive(isVisible);
        }
    }
    /// <summary>
    /// Asigna materiales específicos a las partes del modelo basado en su nombre y la fase.
    /// </summary>
    private void AssignMaterialsToModel(GameObject model, string phaseName)
    {
        Renderer[] renderers = model.GetComponentsInChildren<Renderer>();

        foreach (var renderer in renderers)
        {
            string objectName = renderer.gameObject.name.ToLower();

            if (phaseName == "Fase 1")
            {
                if ((objectName.Contains("muro") || objectName.Contains("pilar")) && !objectName.Contains("cristal"))
                {
                    renderer.material = materialMuroFase1;
                }
                else if (objectName.Contains("suelo"))
                {
                    renderer.material = materialSueloFase1;
                }
                else if (objectName.Contains("ventana"))
                {
                    renderer.material = materialVentanaFase1;
                }
                else if (objectName.Contains("puerta"))
                {
                    renderer.material = materialPuertaFase1;
                }
                else if (objectName.Contains("cubierta"))
                {
                    renderer.material = materialTechoFase1;
                }
                else if (objectName.Contains("cristal"))
                {
                    renderer.material = materialCristalFase1;
                }
                else if ((objectName.Contains("barandilla")) || objectName.Contains("barandal"))
                {
                    renderer.material = materialBarandillaFase1;
                }
            }
            else if (phaseName == "Fase 2")
            {
                if ((objectName.Contains("muro") || objectName.Contains("pilar")) && !objectName.Contains("cristal"))
                {
                    renderer.material = materialMuroFase2;
                }
                else if (objectName.Contains("suelo"))
                {
                    renderer.material = materialSueloFase2;
                }
                else if (objectName.Contains("ventana"))
                {
                    renderer.material = materialVentanaFase2;
                }
                else if (objectName.Contains("puerta"))
                {
                    renderer.material = materialPuertaFase2;
                }
                else if (objectName.Contains("cubierta"))
                {
                    renderer.material = materialTechoFase2;
                }
                else if (objectName.Contains("cristal"))
                {
                    renderer.material = materialCristalFase2;
                }
                else if (objectName.Contains("barandilla"))
                {
                    renderer.material = materialBarandillaFase2;
                }
            }
        }
    }
}
























