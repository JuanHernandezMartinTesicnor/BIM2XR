using Microsoft.MixedReality.Toolkit.UI;
using TMPro;
using UnityEngine;

public class AssignMaterialsToGroup : MonoBehaviour
{
    [Header("Objeto padre que contiene los botones (PrefabsButtons)")]
    public Transform buttonsParent; // PrefabsButtons en el inspector

    [Header("Objeto Text donde está el nombre seleccionado")]
    public TextMeshPro selectedObjectText; // ObjectUI > ObjectText > IconAndText > TextMeshPro

    [Header("Nodo raíz donde están los GLB importados (Data)")]
    public Transform dataRoot; // Objeto "Data"

    private Transform lastSelectedButton = null;

    // Lista de palabras clave
    private readonly string[] keywords = { "suelo", "muro", "tabique", "techo", "mobiliario" };

    void Start()
    {
        if (buttonsParent == null)
        {
            Debug.LogError("[AssignButtonMaterials] No se asignó buttonsParent.");
            return;
        }

        foreach (Transform button in buttonsParent)
        {
            // 1. Asignar textura al Quad del BackPlate según TextMeshPro
            AssignBackPlateMaterial(button);

            // 2. Asegurar que los iconos estén ocultos al inicio
            var icon = button.Find("IconAndText/UIButtonSquareIcon")?.GetComponent<MeshRenderer>();
            if (icon != null) icon.enabled = false;

            // 3. Escuchar click en el botón
            var interactable = button.GetComponent<Interactable>();
            if (interactable != null)
            {
                interactable.OnClick.AddListener(() => OnButtonClicked(button));
            }
            else
            {
                Debug.LogWarning($"[AssignButtonMaterials] El botón {button.name} no tiene Interactable.");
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
            Debug.LogWarning($"[AssignButtonMaterials] No se encontró material con el nombre: {label}");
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
        AssignMaterialToGroup(button);

        lastSelectedButton = button;
    }

    private void HighlightButton(Transform button)
    {
        // Cambiar texto a rojo
        var textMesh = button.Find("IconAndText/TextMeshPro")?.GetComponent<TextMeshPro>();
        if (textMesh != null)
        {
            textMesh.color = Color.red;
        }

        // Mostrar MeshRenderer del icono
        var icon = button.Find("IconAndText/UIButtonSquareIcon")?.GetComponent<MeshRenderer>();
        if (icon != null)
        {
            icon.enabled = true;
        }
    }

    private void RestoreButton(Transform button)
    {
        // Restaurar texto a blanco
        var textMesh = button.Find("IconAndText/TextMeshPro")?.GetComponent<TextMeshPro>();
        if (textMesh != null)
        {
            textMesh.color = Color.white;
        }

        // Ocultar MeshRenderer del icono
        var icon = button.Find("IconAndText/UIButtonSquareIcon")?.GetComponent<MeshRenderer>();
        if (icon != null)
        {
            icon.enabled = false;
        }
    }

    private void AssignMaterialToGroup(Transform button)
    {
        if (selectedObjectText == null || dataRoot == null)
        {
            Debug.LogWarning("[AssignButtonMaterials] Falta asignar selectedObjectText o dataRoot.");
            return;
        }

        // Texto del objeto seleccionado
        string objectText = selectedObjectText.text.ToLower();
        if (string.IsNullOrEmpty(objectText))
        {
            Debug.LogWarning("[AssignButtonMaterials] El TextMeshPro de ObjectText está vacío.");
            return;
        }

        // Buscar si contiene alguna palabra clave
        string matchedKeyword = null;
        foreach (var keyword in keywords)
        {
            if (objectText.Contains(keyword))
            {
                matchedKeyword = keyword;
                break;
            }
        }

        if (matchedKeyword == null)
        {
            Debug.Log($"[AssignButtonMaterials] No se encontró ninguna palabra clave en '{objectText}'.");
            return;
        }

        // Obtener material desde el botón
        var textMesh = button.Find("IconAndText/TextMeshPro")?.GetComponent<TextMeshPro>();
        if (textMesh == null) return;

        Material mat = Resources.Load<Material>("Materiales/" + textMesh.text);
        if (mat == null)
        {
            Debug.LogWarning($"[AssignButtonMaterials] No se encontró el material: {textMesh.text}");
            return;
        }

        // Asignar material a todos los objetos que contengan la palabra clave
        AssignMaterialRecursive(dataRoot, matchedKeyword, mat);
    }

    private void AssignMaterialRecursive(Transform parent, string keyword, Material mat)
    {
        foreach (Transform child in parent)
        {
            if (child.name.ToLower().Contains(keyword))
            {
                var renderer = child.GetComponent<Renderer>();
                if (renderer != null)
                {
                    var mats = renderer.sharedMaterials;
                    for (int i = 0; i < mats.Length; i++)
                        mats[i] = mat;
                    renderer.sharedMaterials = mats;

                    Debug.Log($"[AssignButtonMaterials] Asignado material {mat.name} a {child.name}");
                }
            }

            // Recursivo en hijos
            AssignMaterialRecursive(child, keyword, mat);
        }
    }
}

