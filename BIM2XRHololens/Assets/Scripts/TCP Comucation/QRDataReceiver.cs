using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net.Sockets;
using Microsoft.MixedReality.Toolkit.UI.HandCoach;
using UnityEngine;

public class QRDataReceiver
{
    public string serverIP;
    public int serverPort;
    public GameObject modelParent;
    public Vector3 originalPosition;
    public Vector3 originalRotation;

    public Vector3 QRoffset;
    public Vector3 QRrotationOffset;

    public bool isInitialiced = false;

    public void setParentData(GameObject parent)
    {
        modelParent = parent;
        originalPosition = modelParent.transform.position;
        originalRotation = modelParent.transform.eulerAngles;
    }

    public Vector3 GetVector3FromArray(string[] array)
    {
        if (array.Length != 3)
        {
            Debug.LogError("Array length is not 3.");
            return Vector3.zero;
        }

        float x = float.Parse(array[0], CultureInfo.InvariantCulture);
        float y = float.Parse(array[1], CultureInfo.InvariantCulture);
        float z = float.Parse(array[2], CultureInfo.InvariantCulture);

        return new Vector3(x, y, z);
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
            UnityEngine.Debug.Log($"Datos de posicion y rotacion recibidos: {data}");

            if (!string.IsNullOrEmpty(data))
            {
                string[] QRdata = data.Split(';');
                if (QRdata.Length != 2)
                {
                    UnityEngine.Debug.LogError("Datos de posicion y rotacion no válidos.");
                }
                QRoffset = GetVector3FromArray(QRdata[0].Split(','));
                QRrotationOffset = GetVector3FromArray(QRdata[1].Split(','));
            }
            else
            {
                UnityEngine.Debug.LogError("Datos de posicion y rotacion vacios.");
            }
        }
        catch (System.Exception ex)
        {
            UnityEngine.Debug.LogError($"Error al recibir los datos de posicion y rotacion: {ex.Message}");
        }
        finally
        {
            if (reader != null) reader.Close();
            if (stream != null) stream.Close();
            if (client != null) client.Close();
        }

        isInitialiced = true;
        yield return null;
    }

    public void ApplyPositionAndRotationData(Transform followCameraTransform)
    {
        MoveModel(followCameraTransform);
        RotateModel(followCameraTransform);
    }

    public void ResetPositionAndRotation()
    {
        modelParent.transform.position = originalPosition;
        modelParent.transform.eulerAngles = originalRotation;
    }


    public void RotateModel( Transform followCameraTransform )
    {
        modelParent.transform.eulerAngles = new Vector3();
        Vector3 newModelRotation = new Vector3();
        newModelRotation += originalRotation;
        newModelRotation += QRrotationOffset;
        newModelRotation += followCameraTransform.eulerAngles;

        float yRotation = followCameraTransform.eulerAngles.y;
        followCameraTransform.eulerAngles = new Vector3();
        modelParent.transform.SetParent(followCameraTransform);
        followCameraTransform.eulerAngles = newModelRotation;

        modelParent.transform.SetParent(null);
        followCameraTransform.eulerAngles = new Vector3(0, yRotation, 0);
    }

    public void MoveModel( Transform followCameraTransform )
    {
        Vector3 newModelPosition = new Vector3();
        newModelPosition += originalPosition;
        newModelPosition += QRoffset;
        newModelPosition += followCameraTransform.position;
        modelParent.transform.position = newModelPosition;
    }
}
