using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Oculus.Interaction;
using TMPro;
using UnityEngine;

public class AssignButtonMaterials : MonoBehaviour
{
    public Material defaultMaterial;
    public List<Material> materials;
    public List<GameObject> materialButtons;

    public InteractionButton interactionButton;

    private GameObject lastSelectedButton = null;
    private int currentPrefabView = 1;
    private int totalViews;

    public void Initialice()
    {
        totalViews = materials.Count / materialButtons.Count;
        if (materials.Count % materialButtons.Count > 0)
        {
            totalViews++;
        }
        int matIndex = 0;
        for (int currButIndex = 0; currButIndex < materialButtons.Count; currButIndex++)
        {
            GameObject matButton = materialButtons[currButIndex];
            ButtonElements buttonConfig = matButton.GetComponent<ButtonElements>();
            buttonConfig.BackplateImage.material = materials[matIndex];
            buttonConfig.buttonText.text = materials[matIndex].name;
            matIndex++;
            //InteractableUn interactable = matButton.GetComponent<Interactable>();
            //interactable.OnClick.AddListener(() => OnButtonClicked(matButton));
            //hay que hacerlo para quest
            InteractableUnityEventWrapper interactableWrapper = matButton.GetComponent<InteractableUnityEventWrapper>();
            interactableWrapper.WhenSelect.AddListener(() => OnButtonClicked(matButton));
            RestoreButton(matButton);
        }
    }

    public void SetOriginalMatButton()
    {
        GameObject firstButton = materialButtons[0];
        ButtonElements firstButtonfig = firstButton.GetComponent<ButtonElements>();
        MaterialsObjectInteracted matsOfObject = interactionButton.objectsInScene.Find(m => m.gameObject == interactionButton.objectInteracted);
        firstButtonfig.BackplateImage.material = matsOfObject.originalMaterial;
        firstButtonfig.buttonText.text = matsOfObject.originalMaterial.name;
        //Interactable firstButtoninteractable = firstButton.GetComponent<Interactable>();
        //firstButtoninteractable.OnClick.AddListener(() => OnButtonClicked(firstButton));
        //hay que hacerlo para quest
        InteractableUnityEventWrapper firstButtoninteractableWrapper = firstButton.GetComponent<InteractableUnityEventWrapper>();
        firstButtoninteractableWrapper.WhenSelect.AddListener(() => OnButtonClicked(firstButton));
    }

    public void OnButtonClicked(GameObject button)
    {
        for (int i = 0; i < materialButtons.Count; i++)
        {
            RestoreButton(materialButtons[i]);
        }
        HighlightButton(button);
        int buttonIndex = materialButtons.IndexOf(button);
        AssignMaterialToSelectedObject(buttonIndex);

        lastSelectedButton = button;
    }

    private void RestoreButton(GameObject button)
    {
        ButtonElements buttonConfig = button.GetComponent<ButtonElements>();
        buttonConfig.iconRenderer.enabled = false;
    }

    private void HighlightButton(GameObject button)
    {
        ButtonElements buttonConfig = button.GetComponent<ButtonElements>();
        buttonConfig.iconRenderer.enabled = true;
    }

    private void AssignMaterialToSelectedObject(int buttonIndex)
    {
        buttonIndex = buttonIndex + (currentPrefabView - 1) * materialButtons.Count;
        if (buttonIndex == 0)
        {
            MaterialsObjectInteracted materialsObject = interactionButton.objectsInScene.Find(m => m.gameObject == interactionButton.objectInteracted);
            Material originalMat = materialsObject.originalMaterial;
            GameObject targetObject = interactionButton.objectInteracted;
            materialsObject.activeMaterial = originalMat;
            materialsObject.objectRenderer.material = originalMat;
            return;
        }
        else
        {
            if (buttonIndex >= materials.Count)
            {
                RestoreButton(materialButtons[buttonIndex]);
                return;
            }
            Material mat = materials[buttonIndex];
            MaterialsObjectInteracted materialsObject = interactionButton.objectsInScene.Find(m => m.gameObject == interactionButton.objectInteracted);
            materialsObject.activeMaterial = mat;
            materialsObject.objectRenderer.material = mat;
        }
    }


    public void RefreshRight()
    {
        if (currentPrefabView < totalViews)
        {
            currentPrefabView++;
        }
        else
        {
            currentPrefabView = 1;
        }

        UpdateButons();

    }

    public void RefreshLeft()
    {
        if (currentPrefabView > 1)
        {
            currentPrefabView--;
        }
        else
        {
            currentPrefabView = totalViews;
        }

        UpdateButons();

    }

    public void RefreshReset()
    {
        currentPrefabView = 1;
        UpdateButons();
    }

    private void UpdateButons()
    {
        int prefabIndex = 0;
        foreach (var matButton in materialButtons)
        {
            RestoreButton(matButton);

            if (prefabIndex == 0 && currentPrefabView == 1)
            {
                SetOriginalMatButton();
                prefabIndex++;
                continue;
            }

            if (prefabIndex + (currentPrefabView - 1) * materialButtons.Count > materials.Count - 1)
            {
                ButtonElements buttonConfig = matButton.GetComponent<ButtonElements>();
                buttonConfig.BackplateImage.material = defaultMaterial;
                buttonConfig.buttonText.text = "";
                prefabIndex++;
                continue;
            }
            ButtonElements buttonConfig2 = matButton.GetComponent<ButtonElements>();
            buttonConfig2.BackplateImage.material = materials[prefabIndex + (currentPrefabView - 1) * materialButtons.Count];
            buttonConfig2.buttonText.text = materials[prefabIndex + (currentPrefabView - 1) * materialButtons.Count].name;
            prefabIndex++;
        }
    }

}




