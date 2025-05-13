using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Net.Sockets;
using UnityEngine;

public class QRDataReceiver
{
    public Vector3 QRPosition;
    public Vector3 QRRotation;
    public string serverIP;
    public int serverPort;

    public IEnumerator ReceiveQRData()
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
            QRPosition.x = float.Parse(positionString.Split(',')[0]);
            QRPosition.y = float.Parse(positionString.Split(',')[1]);
            QRPosition.z = float.Parse(positionString.Split(',')[2]);

            string rotationString = parts[1];
            QRRotation.x = float.Parse(rotationString.Split(',')[0]);
            QRRotation.y = float.Parse(rotationString.Split(',')[1]);
            QRRotation.z = float.Parse(rotationString.Split(',')[2]);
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
}
