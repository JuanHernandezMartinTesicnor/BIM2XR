using Microsoft.MixedReality.Toolkit.UI;
using TMPro;
using UnityEngine;

public class AssignButtonMaterials : MonoBehaviour
{
    [Header("Objeto padre que contiene los botones (PrefabsButtons)")]
    public Transform buttonsParent; // Asigna aqui PrefabsButtons en el inspector

    [Header("Objeto Text donde esta el nombre seleccionado")]
    public TextMeshPro selectedObjectText; // Asigna aqui ObjectUI > ObjectText > IconAndText > TextMeshPro

    [Header("Nodo raiz donde esten los GLB importados (Data)")]
    public Transform dataRoot; // Asigna aqui el objeto "Data"

    private Transform lastSelectedButton = null;

    void Start()
    {
        if (buttonsParent == null)
        {
            Debug.LogError("[AssignButtonMaterials] No se asigno buttonsParent.");
            return;
        }

        foreach (Transform button in buttonsParent)
        {
            // 1. Asignar textura al Quad del BackPlate segun TextMeshPro
            AssignBackPlateMaterial(button);

            // 2. Escuchar click en el boton
            var interactable = button.GetComponent<Interactable>();
            if (interactable != null)
            {
                interactable.OnClick.AddListener(() => OnButtonClicked(button));
            }
            else
            {
                Debug.LogWarning($"[AssignButtonMaterials] El boton {button.name} no tiene Interactable.");
            }
        }
    }

    private void AssignBackPlateMaterial(Transform button)
    {
        var textMesh = button.Find("IconAndText/TextMeshPro")?.GetComponent<TextMeshPro>();
        if (textMesh == null) return;

        string label = textMesh.text;
        if (string.IsNullOrEmpty(label)) return;

        Material mat = Resources.Load<Material>("Materiales/" + label);
        if (mat == null)
        {
            Debug.LogWarning($"[AssignButtonMaterials] No se encontro material con el nombre: {label}");
            return;
        }

        Transform quadT = button.Find("BackPlate/Quad");
        if (quadT == null)
        {
            foreach (Transform child in button.GetComponentsInChildren<Transform>(true))
            {
                if (child.name.ToLower().Contains("quad"))
                {
                    quadT = child;
                    break;
                }
            }
        }

        if (quadT != null)
        {
            var renderer = quadT.GetComponent<Renderer>();
            if (renderer != null)
            {
                var mats = renderer.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                    mats[i] = mat;
                renderer.sharedMaterials = mats;
            }
        }
    }

    private void OnButtonClicked(Transform button)
    {
        if (lastSelectedButton != null)
        {
            RestoreButton(lastSelectedButton);
        }

        HighlightButton(button);
        AssignMaterialToSelectedObject(button);

        lastSelectedButton = button;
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

    private void AssignMaterialToSelectedObject(Transform button)
    {
        if (selectedObjectText == null || dataRoot == null)
        {
            Debug.LogWarning("[AssignButtonMaterials] Falta asignar selectedObjectText o dataRoot.");
            return;
        }

        // Obtener nombre del objeto seleccionado
        string objectName = selectedObjectText.text;
        if (string.IsNullOrEmpty(objectName))
        {
            Debug.LogWarning("[AssignButtonMaterials] El TextMeshPro de ObjectText est� vac�o.");
            return;
        }

        // Obtener material desde el bot�n
        var textMesh = button.Find("IconAndText/TextMeshPro")?.GetComponent<TextMeshPro>();
        if (textMesh == null) return;

        Material mat = Resources.Load<Material>("Materiales/" + textMesh.text);
        if (mat == null)
        {
            Debug.LogWarning($"[AssignButtonMaterials] No se encontr� el material: {textMesh.text}");
            return;
        }

        // Buscar recursivamente el objeto dentro de Data
        Transform targetObject = FindChildRecursive(dataRoot, objectName);
        if (targetObject == null)
        {
            Debug.LogWarning($"[AssignButtonMaterials] No se encontr� el objeto con nombre: {objectName}");
            return;
        }

        // Asignar material
        var renderer = targetObject.GetComponent<Renderer>();
        if (renderer != null)
        {
            var mats = renderer.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
                mats[i] = mat;
            renderer.sharedMaterials = mats;
        }
    }

    private Transform FindChildRecursive(Transform parent, string name)
    {
        foreach (Transform child in parent)
        {
            if (child.name == name)
                return child;

            Transform found = FindChildRecursive(child, name);
            if (found != null)
                return found;
        }
        return null;
    }
}


