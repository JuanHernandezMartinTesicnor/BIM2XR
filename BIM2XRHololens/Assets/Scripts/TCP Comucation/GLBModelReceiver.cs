using Microsoft.MixedReality.Toolkit;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Net.Sockets;
using UniGLTF;
using UnityEngine;

public class GLBModelReceiver
{
    public List<GameObject> models = new List<GameObject>();
    public PhaseMaterials phaseMaterials;
    public List<MeshCollider> floorColliders = new List<MeshCollider>();
    public string serverIP;
    public int serverPort;
    public GameObject parent;

    private int numberOfModels = 0;

    public IEnumerator ReceiveModels()
    {
        yield return ReceiveNumberOfModels();
        for (int i = 0; i < numberOfModels; i++)
        {
            yield return ReceiveAndProcessModel(i);
            yield return ReadNameOfModel(models[i]);
        }

        //SetModelsVisibility();
        yield return null;
    }

    public IEnumerator ReceiveNumberOfModels()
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
            context.Root.transform.SetParent(parent.transform, false);
            AssignMaterialsToModel(context.Root);

            context.Root.name = phaseName;
            context.Root.transform.position = Vector3.zero;
            context.Root.transform.rotation = Quaternion.identity;
            models.Add(context.Root);
        }

        UnityEngine.Debug.Log($"Modelo GLB {phaseName} recibido y cargado con exito.");
    }

    private void AssignMaterialsToModel(GameObject model)
    {
        Renderer[] renderers = model.GetComponentsInChildren<Renderer>();

        foreach (var renderer in renderers)
        {
            string gameObjectName = renderer.gameObject.name.ToLower();

            Material assignedMaterial = null;

            switch (true)
            {
                case true when (gameObjectName.Contains("muro") || gameObjectName.Contains("pilar")) && !gameObjectName.Contains("cristal") && !gameObjectName.Contains("porce") && !gameObjectName.Contains("piedra") && !gameObjectName.Contains("barandilla"):
                    assignedMaterial = phaseMaterials.muroMat;
                    break;

                case true when gameObjectName.Contains("piedra"):
                    assignedMaterial = phaseMaterials.sueloPiedraMat;
                    break;
                
                case true when gameObjectName.Contains("porce"):
                    assignedMaterial = phaseMaterials.sueloPorcelanaMat;
                    break;

                case true when gameObjectName.Contains("suelo"):
                    assignedMaterial = phaseMaterials.sueloMat;
                    InitialiceFloorColliders(renderer.gameObject);
                    break;

                case true when gameObjectName.Contains("ventana"):
                    assignedMaterial = phaseMaterials.ventanaMat;
                    break;

                case true when gameObjectName.Contains("pu_") || gameObjectName.Contains("puerta"):
                    assignedMaterial = phaseMaterials.puertaMat;
                    break;

                case true when gameObjectName.Contains("cubierta") || gameObjectName.Contains("techo"):
                    assignedMaterial = phaseMaterials.techoMat;
                    break;

                case true when gameObjectName.Contains("cristal"):
                    assignedMaterial = phaseMaterials.cristalMat;
                    break;

                case true when gameObjectName.Contains("barandilla") || gameObjectName.Contains("barandal"):
                    assignedMaterial = phaseMaterials.barandillaMat;
                    break;

                case true when gameObjectName.Contains("cama"):
                    assignedMaterial = phaseMaterials.camaMat;
                    break;

                // MOBILIARIO
                case true when gameObjectName.Contains("cama"):
                    assignedMaterial = phaseMaterials.camaMat;
                    break;

                case true when gameObjectName.Contains("mesa"):
                    assignedMaterial = phaseMaterials.mesaMat;
                    break;

                case true when gameObjectName.Contains("silla"):
                    assignedMaterial = phaseMaterials.sillaMat;
                    break;

                case true when gameObjectName.Contains("sofa"):
                    assignedMaterial = phaseMaterials.sofaMat;
                    break;

                case true when gameObjectName.Contains("puff"):
                    assignedMaterial = phaseMaterials.sofaMat;
                    break;
                    
                case true when gameObjectName.Contains("armario"):
                    assignedMaterial = phaseMaterials.mesaMat;
                    break;
            }

            if (assignedMaterial != null)
            {
                renderer.material = assignedMaterial;
            }
        }
    }

    private IEnumerator ReadNameOfModel(GameObject model)
    {
        TcpClient client = null;
        NetworkStream stream = null;
        MemoryStream ms = null;

        try
        {
            client = new TcpClient(serverIP, serverPort);
            stream = client.GetStream();
            ms = new MemoryStream();
            // Leer la longitud del string (int = 4 bytes)
            byte[] lengthBuffer = new byte[4];
            stream.Read(lengthBuffer, 0, lengthBuffer.Length);
            int length = BitConverter.ToInt32(lengthBuffer, 0);

            // Leer los datos del string
            byte[] stringBuffer = new byte[length];
            stream.Read(stringBuffer, 0, stringBuffer.Length);

            model.name = System.Text.Encoding.UTF8.GetString(stringBuffer);

        }
        catch (System.Exception ex)
        {
            UnityEngine.Debug.LogError($"Error al recibir el nombre del archivo GLB para {model.name}: {ex.Message}");
        }
        finally
        {
            if (stream != null) stream.Close();
            if (client != null) client.Close();
            if (ms != null) ms.Close();
        }

        yield return null;
    }

    public void SetModelsVisibility()
    {
        parent.SetChildrenActive(false);
    }


    private void InitialiceFloorColliders(GameObject model)
    {
        model.AddComponent<MeshCollider>();
        MeshCollider meshCollider = model.GetComponent<MeshCollider>();
        //meshCollider.enabled = false;
        floorColliders.Add(meshCollider);
        model.layer = LayerMask.NameToLayer("Floor");
    }

    public void DisableFloorColliders()
    {
        foreach (MeshCollider meshCollider in floorColliders)
        {
            meshCollider.enabled = false;
        }
    }
}
