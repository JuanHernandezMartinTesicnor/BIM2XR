using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net.Sockets;
using UnityEngine;

public class QRDataReceiver
{
    public string serverIP;
    public int serverPort;
    public GameObject modelParent;
    public Vector3 originalPosition;
    public Vector3 originalRotation;
    private string[] QRdata;

    public void setParentData(GameObject parent)
    {
        modelParent = parent;
        originalPosition = modelParent.transform.position;
        originalRotation = modelParent.transform.eulerAngles;
    }

    public IEnumerator ReceivePositionAndRotationData()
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
                QRdata = data.Split(';');
                if (QRdata.Length != 2)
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

    public void ApplyPositionAndRotationData()
    {
        string[] positionParts = QRdata[0].Split(',');
        string[] rotationParts = QRdata[1].Split(',');

        CultureInfo invariantCulture = CultureInfo.InvariantCulture;

        if (rotationParts.Length == 3 &&
            float.TryParse(rotationParts[0], NumberStyles.Float, invariantCulture, out float rotX) &&
            float.TryParse(rotationParts[1], NumberStyles.Float, invariantCulture, out float rotY) &&
            float.TryParse(rotationParts[2], NumberStyles.Float, invariantCulture, out float rotZ))
        {
            float rotacionBY = PlayerPrefs.GetFloat("RotacionBY");
            Vector3 rotacionB = new Vector3(0, rotacionBY, 0);
            Vector3 newRotation = new Vector3(rotX, rotY, rotZ);
            modelParent.transform.eulerAngles = rotacionB + newRotation;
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
            Quaternion modelRotation = modelParent.transform.rotation;
            Vector3 globalServerPosition = modelRotation * serverPosition;
            Vector3 finalPosition = puntoB + globalServerPosition;
            modelParent.transform.position = finalPosition;

            Camera mainCamera = Camera.main;
            if (mainCamera != null)
            {
                mainCamera.transform.position = puntoB;
            }
        }
    }

    public void ResetPositionAndRotation()
    {
        modelParent.transform.position = originalPosition;
        modelParent.transform.eulerAngles = originalRotation;
    }
}
