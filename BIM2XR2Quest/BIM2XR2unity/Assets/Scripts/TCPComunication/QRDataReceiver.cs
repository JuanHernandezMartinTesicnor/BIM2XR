using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Net.Sockets;
using UnityEngine;
using System.Globalization;

public class QRDataReceiver
{
    public Vector3 QRPosition;
    public Vector3 QRRotation;
    public string serverIP;
    public int serverPort;

    public ServerConexion serverConexion;

    public IEnumerator ReceiveQRDataLocal()
    {
        TcpClient client = null;
        NetworkStream stream = null;
        StreamReader reader = null;

        QRPosition = Vector3.zero;
        QRRotation = Vector3.zero;

        try
        {
            client = new TcpClient(serverIP, serverPort);
            stream = client.GetStream();
            reader = new StreamReader(stream);

            string data = reader.ReadLine();
            UnityEngine.Debug.Log($"Datos de posicion y rotacion recibidos: {data}");
            string[] parts = data.Split(';');

            string positionString = parts[0];
            string[] positionParts = positionString.Split(',');
            QRPosition.x = float.Parse(positionParts[0], CultureInfo.InvariantCulture);
            QRPosition.y = float.Parse(positionParts[1], CultureInfo.InvariantCulture);
            QRPosition.z = float.Parse(positionParts[2], CultureInfo.InvariantCulture);

            string rotationString = parts[1];
            string[] rotationParts = rotationString.Split(',');
            QRRotation.x = float.Parse(rotationParts[0], CultureInfo.InvariantCulture);
            QRRotation.y = float.Parse(rotationParts[1], CultureInfo.InvariantCulture);
            QRRotation.z = float.Parse(rotationParts[2], CultureInfo.InvariantCulture);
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

        yield return null;
    }

    public IEnumerator ReceiveQRDataFromServer()
    {
        yield return serverConexion.RequestFromServer(ServerRequestType.getQRData);
        string json = serverConexion.textResponse;

        QRPosition.x = GetFloat(json, "\"px\"");
        QRPosition.y = GetFloat(json, "\"py\"");
        QRPosition.z = GetFloat(json, "\"pz\"");

        QRRotation.x = GetFloat(json, "\"rx\"");
        QRRotation.y = GetFloat(json, "\"ry\"");
        QRRotation.z = GetFloat(json, "\"rz\"");

        Debug.Log($"Received QR Data from server - Position: {QRPosition}, Rotation: {QRRotation}");
    }

    private float GetFloat(string json, string key)
    {
        int index = json.IndexOf(key);
        if (index == -1)
            throw new Exception("Key not found: " + key);

        index = json.IndexOf(':', index) + 1;
        int end = json.IndexOfAny(new char[] { ',', '}' }, index);

        string value = json.Substring(index, end - index).Trim();

        return float.Parse(value, CultureInfo.InvariantCulture);
    }
}
