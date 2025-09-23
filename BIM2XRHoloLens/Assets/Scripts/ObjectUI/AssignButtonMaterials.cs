using System.Collections.Generic;
using Microsoft.MixedReality.Toolkit.UI;
using TMPro;
using UnityEngine;

public class AssignButtonMaterials : MonoBehaviour
{
    public List<Material> materials;
    public List<GameObject> materialButtons;

    public InteractionButton interactionButton;

    private Transform lastSelectedButton = null;

    void Start()
    {
        int matIndex = 0;
        foreach (GameObject matButton in materialButtons)
        {
            // 1. Asignar textura al backplate
            ReferenceToBackPlate buttonConfig = matButton.GetComponent<ReferenceToBackPlate>();
            buttonConfig.backPlateRenderer.material = materials[matIndex];
            buttonConfig.buttonText.text = materials[matIndex].name;
            matIndex++;
            Interactable interactable = matButton.GetComponent<Interactable>();
            interactable.OnClick.AddListener(() => OnButtonClicked(matButton.transform));
        }
    }

    public void OnButtonClicked(Transform buttonTransform)
    {
        if (lastSelectedButton != null)
        {
            RestoreButton(lastSelectedButton);
        }

        HighlightButton(buttonTransform);

        int buttonIndex = materialButtons.IndexOf(buttonTransform.gameObject);
        AssignMaterialToSelectedObject(buttonIndex);

        lastSelectedButton = buttonTransform;
    }

    private void RestoreButton(Transform button)
    {
        var textMesh = button.Find("IconAndText/TextMeshPro")?.GetComponent<TextMeshPro>();
        if (textMesh != null)
        {
            textMesh.color = Color.white;
        }

        var icon = button.Find("IconAndText/UIButtonSquareIcon")?.GetComponent<MeshRenderer>();
        if (icon != null)
        {
            icon.enabled = true;
        }
    }

    private void HighlightButton(Transform button)
    {
        var textMesh = button.Find("IconAndText/TextMeshPro")?.GetComponent<TextMeshPro>();
        if (textMesh != null)
        {
            textMesh.color = Color.red;
        }

        var icon = button.Find("IconAndText/UIButtonSquareIcon")?.GetComponent<MeshRenderer>();
        if (icon != null)
        {
            icon.enabled = false;
        }
    }

    private void AssignMaterialToSelectedObject(int buttonIndex)
    {
        Material mat = materials[buttonIndex];
        GameObject targetObject = interactionButton.objectInteracted;
        interactionButton.objectsInScene.Find(m => m.gameObject == targetObject).activeMaterial = mat;
        targetObject.GetComponent<Renderer>().material = mat;
    }

}


