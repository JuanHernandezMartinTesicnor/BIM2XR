using Microsoft.MixedReality.Toolkit;
using Microsoft.MixedReality.Toolkit.Examples.Demos.EyeTracking;
using Microsoft.MixedReality.Toolkit.UI;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Net.Sockets;
using UniGLTF;
using UnityEngine;

[Serializable]
public class GLBListResponse
{
    public string[] models;
}

public class GLBModelReceiver
{
    public List<GameObject> PhaseParents = new List<GameObject>();
    public List<GameObject> models = new List<GameObject>();
    public PhaseMaterials phaseMaterials;
    public List<MeshCollider> floorColliders = new List<MeshCollider>();
    public string serverIP;
    public int serverPort;
    public GameObject parent;

    private int numberOfModels = 0;

    public ServerConexion serverConexion;

    public void Reset()
    {
        models.Clear();
        PhaseParents.Clear();
        floorColliders.Clear();
        numberOfModels = 0;
    }

    public IEnumerator ReceiveModelsFromServer()
    {
        yield return serverConexion.RequestFromServer(ServerRequestType.getGLBList);
        string json = serverConexion.textResponse;
        Debug.Log("GLB List JSON: " + json);
        GLBListResponse modelList = JsonUtility.FromJson<GLBListResponse>(json);
        numberOfModels = modelList.models.Length;

        for (int modelIndex = 0; modelIndex < numberOfModels; modelIndex++)
        {
            serverConexion.glbFileName = modelList.models[modelIndex];
            Debug.Log("Requesting GLB File: " + serverConexion.glbFileName);
            yield return serverConexion.RequestFromServer(ServerRequestType.getGLBFile);
            byte[] fileData = serverConexion.binaryResponse;
            yield return ProcessGLBModel(fileData, modelIndex);
            models[modelIndex].name = modelList.models[modelIndex];
        }

        BuildContructivePhases();
        //SetModelsVisibility();
        yield return null;
    }


    public IEnumerator ReceiveModels()
    {
        yield return ReceiveNumberOfModels();
        for (int i = 0; i < numberOfModels; i++)
        {
            yield return ReceiveAndProcessModel(i);
            yield return ReadNameOfModel(models[i]);
        }

        BuildContructivePhases();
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
            AssignCollidersToModel(context.Root);

            context.Root.name = phaseName;
            context.Root.transform.position = Vector3.zero;
            context.Root.transform.rotation = Quaternion.identity;
            models.Add(context.Root);
        }
    }

    public void AssignMaterialsToModel(GameObject model)
    {
        Renderer[] renderers = model.GetComponentsInChildren<Renderer>();

        foreach (var renderer in renderers)
        {
            string gameObjectName = renderer.gameObject.name.ToLower();

            if (gameObjectName.Contains("suelo"))
            {
                InitialiceFloorColliders(renderer.gameObject);
            }

            Material[] materials = renderer.materials;

            // For game object with multiple materials
            // Fix for blender archimesh windows
            if (gameObjectName.Contains("window") && materials.Length > 1)
            {
                for (int i = 0; i < materials.Length; i++)
                {
                    if (materials[i].name.Contains("Glass")) materials[i] = phaseMaterials.cristalMat;
                    else if (materials[i].name.Contains("PVC")) materials[i] = phaseMaterials.sueloPiedraMat;
                    else if (materials[i].name.Contains("Plastic")) materials[i] = phaseMaterials.mesaMat;
                }

                renderer.materials = materials;
            }
            else
            {
                Material assignedMaterial = GetMaterialBasedOnName(gameObjectName);

                if (assignedMaterial != null)
                {
                    renderer.material = assignedMaterial;
                }
            }
        }
    }

    private void AssignCollidersToModel(GameObject model)
    {
        Renderer[] renderers = model.GetComponentsInChildren<Renderer>();

        foreach (var renderer in renderers)
        {
            GameObject child = renderer.gameObject;
            if (child.GetComponent<MeshCollider>() == null)
            {
                MeshCollider meshCollider = child.AddComponent<MeshCollider>();
                meshCollider.convex = true; // Si es necesario, ajustar según el modelo
                meshCollider.isTrigger = true; // Si es necesario, ajustar según el modelo
                //meshCollider.enabled = false;

                //modelInteraction.enabled = false;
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
            //meshCollider.enabled = false;
            meshCollider.convex = true;
            meshCollider.isTrigger = true;
        }
    }

    public void BuildContructivePhases()
    {

        for (int curModelIndex = 0; curModelIndex < models.Count; curModelIndex++)
        {
            string phaseName = GetPhaseName(models[curModelIndex].name);
            models[curModelIndex].name = GetDisciplineName(models[curModelIndex].name);

            bool phaseExists = false;
            for (int currPhaseIndex = 0; currPhaseIndex < PhaseParents.Count; currPhaseIndex++)
            {
                if (PhaseParents[currPhaseIndex].name == phaseName)
                {

                    models[curModelIndex].transform.SetParent(PhaseParents[currPhaseIndex].transform);
                    phaseExists = true;
                }
            }

            if (!phaseExists)
            {
                GameObject newPhase = new GameObject(phaseName);
                newPhase.transform.SetParent(parent.transform);
                PhaseParents.Add(newPhase);
                models[curModelIndex].transform.SetParent(newPhase.transform);
            }

        }
    }

    private string GetPhaseName(string modelName)
    {
        if (modelName.Contains("_Arq"))
        {
            modelName = modelName.Replace("_Arq", "");
            return modelName;
        }

        if (modelName.Contains("_Est"))
        {
            modelName = modelName.Replace("_Est", "");
            return modelName;
        }

        if (modelName.Contains("_MEP"))
        {
            modelName = modelName.Replace("_MEP", "");
            return modelName;
        }

        if (modelName.Contains("_Mobiliario"))
        {
            modelName = modelName.Replace("_Mobiliario", "");
            return modelName;
        }

        return modelName;
    }


    private string GetDisciplineName(string modelName)
    {
        if (modelName.Contains("_Arq"))
        {
            return "Arquitectura";
        }

        if (modelName.Contains("_Est"))
        {
            return "Estructura";
        }

        if (modelName.Contains("_MEP"))
        {
            return "MEP";
        }

        if (modelName.Contains("_Mobiliario"))
        {
            return "Mobiliario";
        }

        return "Desconocido";
    }

    public Material GetMaterialBasedOnName(string gameObjectName, PhaseMaterials curPhaseMat = null)
    {
        if (curPhaseMat == null)
        {
            curPhaseMat = phaseMaterials;
        }

        //MOBILIARIO
        if (gameObjectName.Contains("cama"))
        {
            return curPhaseMat.camaMat;
        }

        if (gameObjectName.Contains("sofa") || gameObjectName.Contains("puff"))
        {
            return curPhaseMat.sofaMat;
        }

        if (gameObjectName.Contains("mesa") || gameObjectName.Contains("escritorio") || gameObjectName.Contains("silla") || gameObjectName.Contains("armario") || gameObjectName.Contains("tv"))
        {
            return curPhaseMat.mesaMat;
        }

        // Fix for blender archimesh shelves
        if (gameObjectName.Contains("shelve"))
        {
            return curPhaseMat.mesaMat;
        }

        // PAREDES
        if (gameObjectName.Contains("madera"))
        {
            return curPhaseMat.sueloMaderaMat;
        }

        if (gameObjectName.Contains("piedra"))
        {
            return curPhaseMat.sueloPiedraMat;
        }

        if (gameObjectName.Contains("porce"))
        {
            return curPhaseMat.sueloPorcelanaMat;
        }

        if (gameObjectName.Contains("cristal") || gameObjectName.Contains("mampara") || gameObjectName.Contains("balconera") || gameObjectName.Contains("ventana"))
        {
            return curPhaseMat.cristalMat;
        }

        if (gameObjectName.Contains("suelo"))
        {
            return curPhaseMat.sueloMat;
        }

        if (gameObjectName.Contains("muro") || gameObjectName.Contains("pared") || gameObjectName.Contains("pilar"))
        {
            return curPhaseMat.muroMat;
        }

        if (gameObjectName.Contains("ventana") || gameObjectName.Contains("window"))
        {
            return curPhaseMat.ventanaMat;
        }

        if (gameObjectName.Contains("puerta") || gameObjectName.Contains("pu_"))
        {
            return curPhaseMat.puertaMat;
        }

        if (gameObjectName.Contains("techo") || gameObjectName.Contains("cubierta"))
        {
            return curPhaseMat.techoMat;
        }

        if (gameObjectName.Contains("barandilla") || gameObjectName.Contains("barandal"))
        {
            return curPhaseMat.barandillaMat;
        }

        if (gameObjectName.Contains("inodoro") || gameObjectName.Contains("lavavo") || gameObjectName.Contains("bañera") || gameObjectName.Contains("baño") || gameObjectName.Contains("cocina") || gameObjectName.Contains("ducha"))
        {
            return curPhaseMat.inodoroMat;
        }

        return null; // Si no se encuentra un material adecuado, retornar null
    }

}
