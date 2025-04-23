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
    public List<PhaseMaterials> phaseMaterialsList;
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
        InitialiceFloorColliders();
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
        string modelName = null;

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
            AssignMaterialsToModel(context.Root, phaseIndex);

            context.Root.name = phaseName;
            context.Root.transform.position = Vector3.zero;
            context.Root.transform.rotation = Quaternion.identity;
            models.Add(context.Root);
        }

        UnityEngine.Debug.Log($"Modelo GLB {phaseName} recibido y cargado con exito.");
    }

    private void AssignMaterialsToModel(GameObject model, int phaseIndex)
    {
        string phaseName = "Fase " + (phaseIndex + 1);
        Renderer[] renderers = model.GetComponentsInChildren<Renderer>();
        if (phaseIndex >= phaseMaterialsList.Count)
        {
            phaseIndex = 0;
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


    private void InitialiceFloorColliders()
    {
        Transform modelParent = null;

        foreach (Transform model in parent.transform)
        {
            if (!model.gameObject.name.ToLower().Contains("roomcenters"))
            {
                modelParent = model.gameObject.transform;
                break;
            }
        }

        foreach (Transform model in modelParent)
        {
            if (model.gameObject.name.ToLower().Contains("suelo"))
            {
                model.gameObject.AddComponent<MeshCollider>();
                MeshCollider meshCollider = model.gameObject.GetComponent<MeshCollider>();
                //meshCollider.enabled = false;
                floorColliders.Add(meshCollider);
                model.gameObject.layer = LayerMask.NameToLayer("Floor");
            }
        }
    }

    public void DisableFloorColliders()
    {
        foreach (MeshCollider meshCollider in floorColliders)
        {
            meshCollider.enabled = false;
        }
    }
}
