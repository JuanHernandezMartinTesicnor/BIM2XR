
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Net.Sockets;
using UnityEngine;
using System.Globalization;


public class RoomCenterReceiver
{
    public List<Vector3> roomCenters = new List<Vector3>();
    public bool thereAreRoomCenters = false;


    public IEnumerator ReceiveRoomCentersFromServer()
    {
        yield return null;
    }


    public IEnumerator ReceiveRoomCenters(string serverIP, int serverPort)
    {
        try
        {
            thereAreRoomCenters = false;
            TcpClient client = new TcpClient(serverIP, serverPort);
            NetworkStream stream = client.GetStream();
            MemoryStream ms = new MemoryStream();

            int numRoomCenters = ReadInt(stream);

            if (numRoomCenters == 0)
            {
                Debug.Log("No hay centros de habitacion para recibir.");
                yield break;
            }

            thereAreRoomCenters = true;
            for (int i = 0; i < numRoomCenters; i++)
            {
                float x = ReadFloat(stream);
                float y = ReadFloat(stream);
                float z = ReadFloat(stream);

                Vector3 center = new Vector3(x, y, z);
                roomCenters.Add(center);
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"Error al recibir centros de sala: {e.Message}");
        }

        //SetModelsVisibility();
        yield return null;
    }

    public int ReadInt(NetworkStream stream)
    {
        byte[] sizeBuffer = new byte[4];
        stream.Read(sizeBuffer, 0, sizeBuffer.Length);
        return BitConverter.ToInt32(sizeBuffer, 0);
    }

    public float ReadFloat(NetworkStream stream)
    {
        byte[] sizeBuffer = new byte[8];
        stream.Read(sizeBuffer, 0, sizeBuffer.Length);
        return (float)BitConverter.ToDouble(sizeBuffer, 0);
    }
}