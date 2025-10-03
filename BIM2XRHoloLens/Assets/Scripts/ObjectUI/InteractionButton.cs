using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.InteropServices.WindowsRuntime;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEngine;

public class MaterialsObjectInteracted
{
    public GameObject gameObject;
    public Renderer objectRenderer;
    public Material activeMaterial;
    public Material originalMaterial;
}

public class InteractionButton : MonoBehaviour
{
    public OpenMaterial openMaterial;
    public OpenMaterialGruoup openMaterialGroup;
    public MoveObjectButton moveObjectButton;
    public OpenKeyboard openKeyboard;

    public GameObject interactorUI;
    public float yOffset;
    public float zOffset;
    public GameObject LsphereGameObject;
    public GameObject RsphereGameObject;
    public DataReceiver dataReceiver;

    public GameObject objectTextGameObject;
    public TextMeshPro objectText;

    private bool isAnyObjectInteracted = false;
    public GameObject objectInteracted;

    public Material nonInteractionMat;

    [HideInInspector]
    public List<MaterialsObjectInteracted> objectsInScene = new List<MaterialsObjectInteracted>();
    private bool isObjectsInSceneInitialized = false;

    public List<Material> materialPool;
    public List<ChangeMatButton> changeMatButtons;

    private ButtonsManager buttonsManager;

    public void Start()
    {
        LsphereGameObject.SetActive(false);
        RsphereGameObject.SetActive(false);
    }

    public void ToogleInteraction()
    {
        buttonsManager = GetComponent<ButtonsManager>();

        if (!isObjectsInSceneInitialized)
        {
            isObjectsInSceneInitialized = true;
            InitialiceObjectsInscene();
            InitaliceChangeMatButtons();
        }

        LsphereGameObject.SetActive(!LsphereGameObject.activeSelf);
        RsphereGameObject.SetActive(!RsphereGameObject.activeSelf);

        if (!RsphereGameObject.activeSelf)
        {
            ApplyActiveMaterials();
            isAnyObjectInteracted = false;
            objectInteracted = null;
            //objectTextGameObject.SetActive(false);
            SetActiveMatButtons(false);
        }
    }


    public void InteractWithObject(GameObject obj, Vector3 contactPoint)
    {
        openMaterial.materialList.SetActive(false);
        openMaterial.isVisible = false;
        openMaterialGroup.materialList.SetActive(false);
        openMaterialGroup.isVisible = false;
        moveObjectButton.DisableMovement();
        buttonsManager.ResetButtons();
        buttonsManager.buttonHiglighted = false;
        openKeyboard.toggle = true;

        if (isAnyObjectInteracted && objectInteracted == obj)
        {
            CloseUI();
            return;
        }

        isAnyObjectInteracted = true;
        objectInteracted = obj;
        //changeMatButtons[0].newMaterial = GetOriginalMaterial();
        //changeMatButtons[0].buttonText = "Material original";
        //changeMatButtons[0].ApplyMatToBackPlate();
        ApplyInteractionMaterials(obj);

        //objectTextGameObject.SetActive(true);
        objectText.SetText(obj.name);
        //SetActiveMatButtons(true);

        transform.position = contactPoint;
        transform.rotation = Quaternion.LookRotation(transform.position - Camera.main.transform.position);
        transform.position -= transform.forward * zOffset;
        transform.position += Vector3.up * yOffset;
        interactorUI.SetActive(true);
    }


    public void ApplyActiveMaterials()
    {
        for (int i = 0; i < objectsInScene.Count; i++)
        {
            MaterialsObjectInteracted materialsObject = objectsInScene[i];
            if (materialsObject.objectRenderer != null && materialsObject.activeMaterial != null)
            {
                materialsObject.objectRenderer.material = materialsObject.activeMaterial;
            }
        }
    }

    public void ApplyInteractionMaterials(GameObject objectToInteract)
    {
        for (int i = 0; i < objectsInScene.Count; i++)
        {
            MaterialsObjectInteracted materialsObject = objectsInScene[i];
            if (materialsObject.objectRenderer != null && materialsObject.activeMaterial != null)
            {
                if (materialsObject.gameObject == objectToInteract)
                {
                    materialsObject.objectRenderer.material = materialsObject.activeMaterial;
                }
                else
                {
                    materialsObject.objectRenderer.material = nonInteractionMat;
                }
            }
        }
    }

    public void InitialiceObjectsInscene()
    {
        List<GameObject> glbModels = dataReceiver.glbModelReceiver.models;
        for (int currentModelIndex = 0; currentModelIndex < glbModels.Count; currentModelIndex++)
        {
            Renderer[] renderers = glbModels[currentModelIndex].GetComponentsInChildren<Renderer>();

            foreach (var renderer in renderers)
            {
                MaterialsObjectInteracted materialsObject = new MaterialsObjectInteracted
                {
                    gameObject = renderer.gameObject,
                    objectRenderer = renderer,
                    activeMaterial = renderer.material,
                    originalMaterial = renderer.material
                };
                objectsInScene.Add(materialsObject);
            }
        }
    }

    public void SetActiveMatButtons(bool isActive)
    {
        for (int i = 0; i < changeMatButtons.Count; i++)
        {
            changeMatButtons[i].gameObject.SetActive(isActive);
        }
    }

    public void InitaliceChangeMatButtons()
    {
        for (int i = 0; i < changeMatButtons.Count; i++)
        {
            ChangeMatButton changeMatButton = changeMatButtons[i];
            changeMatButton.newMaterial = materialPool[i];
            changeMatButton.buttonText = materialPool[i].name;
        }
    }

    public void SelectMaterialToAply(int indexMat)
    {
        if (isAnyObjectInteracted && objectInteracted != null && indexMat < materialPool.Count)
        {
            Material selectedMaterial = materialPool[indexMat];
            MaterialsObjectInteracted materialsObject = objectsInScene.Find(obj => obj.gameObject == objectInteracted);

            if (indexMat == 0)
            {
                selectedMaterial = materialsObject.originalMaterial;
            }

            if (materialsObject != null)
            {
                materialsObject.activeMaterial = selectedMaterial;
                ApplyInteractionMaterials(objectInteracted);
                objectInteracted.GetComponent<Renderer>().material = selectedMaterial;
            }
        }
    }

    public Material GetOriginalMaterial()
    {
        if (isAnyObjectInteracted && objectInteracted != null)
        {
            MaterialsObjectInteracted materialsObject = objectsInScene.Find(obj => obj.gameObject == objectInteracted);
            if (materialsObject != null)
            {
                return materialsObject.originalMaterial;
            }
        }
        return null;
    }

    public void CloseUiButtonPressed()
    {
        InteractWithObject(objectInteracted, Vector3.zero);
    }

    public void CloseUI()
    {
        ApplyActiveMaterials();
        isAnyObjectInteracted = false;
        objectInteracted = null;
        SetActiveMatButtons(false);
        interactorUI.SetActive(false);
        moveObjectButton.DisableMovement();
    }

    public void AddObjectToScene(GameObject newObject, Renderer newObjectRenderer)
    {
        MaterialsObjectInteracted materialsObject = new MaterialsObjectInteracted
        {
            gameObject = newObject,
            objectRenderer = newObjectRenderer,
            activeMaterial = newObjectRenderer.material,
            originalMaterial = newObjectRenderer.material
        };
        objectsInScene.Add(materialsObject);
    }

}
