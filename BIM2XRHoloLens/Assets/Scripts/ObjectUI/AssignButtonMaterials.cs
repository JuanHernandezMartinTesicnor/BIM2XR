using UnityEngine;
using TMPro;

public class AssignButtonMaterials : MonoBehaviour
{
    [Header("Objeto padre que contiene los botones (PrefabsButtons)")]
    public Transform buttonsParent; // Asigna aquí PrefabsButtons en el inspector

    void Start()
    {
        if (buttonsParent == null)
        {
            Debug.LogError("[AssignButtonMaterials] No se asignó buttonsParent.");
            return;
        }

        foreach (Transform button in buttonsParent)
        {
            // Buscar el TextMeshPro dentro de IconAndText
            var textMesh = button.Find("IconAndText/TextMeshPro")?.GetComponent<TextMeshPro>();
            if (textMesh == null)
            {
                Debug.LogWarning($"[AssignButtonMaterials] No se encontró TextMeshPro en {button.name}");
                continue;
            }

            string materialName = textMesh.text.Trim();
            if (string.IsNullOrEmpty(materialName))
            {
                Debug.LogWarning($"[AssignButtonMaterials] El botón {button.name} no tiene texto válido.");
                continue;
            }

            // Cargar el material desde Resources/Materiales
            Material mat = Resources.Load<Material>("Materiales/" + materialName);
            if (mat == null)
            {
                Debug.LogError($"[AssignButtonMaterials] No se encontró el material '{materialName}' en Resources/Materiales");
                continue;
            }

            // Buscar el Quad dentro de BackPlate
            var quad = button.Find("BackPlate/Quad")?.GetComponent<Renderer>();
            if (quad == null)
            {
                Debug.LogWarning($"[AssignButtonMaterials] No se encontró BackPlate/Quad en {button.name}");
                continue;
            }

            // Asignar material
            quad.sharedMaterial = mat;

            Debug.Log($"[AssignButtonMaterials] Asignado material '{materialName}' al botón {button.name}");
        }
    }
}

