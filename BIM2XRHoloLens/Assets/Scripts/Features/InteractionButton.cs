using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.InteropServices.WindowsRuntime;
using TMPro;
using UnityEngine;

public class InteractionButton : MonoBehaviour
{
    public GameObject LsphereGameObject;
    public GameObject RsphereGameObject;
    public DataReceiver dataReceiver;

    public GameObject objectTextGameObject;
    public TextMeshPro objectText;

    private bool isAnyObjectInteracted = false;
    public GameObject objectInteracted;

    public Material interactionMat;
    public Material nonInteractionMat;

    public void Start()
    {
        LsphereGameObject.SetActive(false);
        RsphereGameObject.SetActive(false);
    }


    void OnApplicationQuit()
    {
        ResetMaterials();
    }

    public void OnButtonPressed()
    {
        LsphereGameObject.SetActive(!LsphereGameObject.activeSelf);
        RsphereGameObject.SetActive(!RsphereGameObject.activeSelf);

        if (!RsphereGameObject.activeSelf)
        {
            ResetMaterials();
            isAnyObjectInteracted = false;
            objectInteracted = null;
        }
    }


    public void InteractWithObject(GameObject obj)
    {
        if (isAnyObjectInteracted && objectInteracted == obj)
        {
            // If the same object is interacted again, reset interaction
            ResetMaterials();
            isAnyObjectInteracted = false;
            objectInteracted = null;

            objectTextGameObject.SetActive(false);
            return;
        }

        isAnyObjectInteracted = true;
        objectInteracted = obj;
        ApplyInteractionMaterials(obj);

        objectTextGameObject.SetActive(true);
        objectText.SetText(obj.name);
    }


    public void ResetMaterials()
    {
        for (int currentModelIndex = 0; currentModelIndex < dataReceiver.models.Count; currentModelIndex++)
        {
            GameObject model = dataReceiver.models[currentModelIndex];
            dataReceiver.glbModelReceiver.AssignMaterialsToModel(model);
        }
    }

    public void ApplyInteractionMaterials(GameObject objectToInteract)
    {
        List<GameObject> glbModels = dataReceiver.glbModelReceiver.models;
        for (int currentModelIndex = 0; currentModelIndex < glbModels.Count; currentModelIndex++)
        {
            Renderer[] renderers = glbModels[currentModelIndex].GetComponentsInChildren<Renderer>();

            foreach (var renderer in renderers)
            {
                renderer.material = nonInteractionMat;
            }
        }

        objectToInteract.GetComponent<Renderer>().material = interactionMat;
    }

}
