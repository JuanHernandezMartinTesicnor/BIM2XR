using System.Collections.Generic;
using Microsoft.MixedReality.Toolkit.UI;
using TMPro;
using UnityEngine;

public class AssignButtonMaterials : MonoBehaviour
{
    public List<Material> materials;
    public List<GameObject> materialButtons;

    public InteractionButton interactionButton;

    private GameObject lastSelectedButton = null;

    void Start()
    {
        int matIndex = 0;
        for (int currButIndex = 1; currButIndex < materialButtons.Count; currButIndex++)
        {
            GameObject matButton = materialButtons[currButIndex];
            ReferenceToBackPlate buttonConfig = matButton.GetComponent<ReferenceToBackPlate>();
            buttonConfig.backPlateRenderer.material = materials[matIndex];
            buttonConfig.buttonText.text = materials[matIndex].name;
            matIndex++;
            Interactable interactable = matButton.GetComponent<Interactable>();
            interactable.OnClick.AddListener(() => OnButtonClicked(matButton));
            RestoreButton(matButton);
        }
    }

    public void SetOriginalMatButton()
    {
        GameObject firstButton = materialButtons[0];
        ReferenceToBackPlate firstButtonfig = firstButton.GetComponent<ReferenceToBackPlate>();
        firstButtonfig.backPlateRenderer.material = interactionButton.objectInteracted.GetComponent<Renderer>().material;
        firstButtonfig.buttonText.text = interactionButton.objectInteracted.GetComponent<Renderer>().material.name;
        Interactable firstButtoninteractable = firstButton.GetComponent<Interactable>();
        firstButtoninteractable.OnClick.AddListener(() => OnButtonClicked(firstButton));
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
        ReferenceToBackPlate buttonConfig = button.GetComponent<ReferenceToBackPlate>();
        buttonConfig.iconMeshRenderer.enabled = false;
    }

    private void HighlightButton(GameObject button)
    {
        ReferenceToBackPlate buttonConfig = button.GetComponent<ReferenceToBackPlate>();
        buttonConfig.iconMeshRenderer.enabled = true;
    }

    private void AssignMaterialToSelectedObject(int buttonIndex)
    {
        if (buttonIndex == 0)
        {
            Material originalMat = interactionButton.objectsInScene.Find(m => m.gameObject == interactionButton.objectInteracted).originalMaterial;
            GameObject targetObject = interactionButton.objectInteracted;
            interactionButton.objectsInScene.Find(m => m.gameObject == targetObject).activeMaterial = originalMat;
            targetObject.GetComponent<Renderer>().material = originalMat;
            return;
        }
        else
        {
            Material mat = materials[buttonIndex - 1];
            GameObject targetObject = interactionButton.objectInteracted;
            interactionButton.objectsInScene.Find(m => m.gameObject == targetObject).activeMaterial = mat;
            targetObject.GetComponent<Renderer>().material = mat;
        }
    }

}


