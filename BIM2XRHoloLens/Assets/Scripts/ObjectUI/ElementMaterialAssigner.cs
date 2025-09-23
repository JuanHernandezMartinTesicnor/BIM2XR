using System.Collections.Generic;
using UnityEngine;
using Microsoft.MixedReality.Toolkit.UI;

[System.Serializable]
public class ElementButtonConfig
{
    public ButtonConfigHelper buttonHelper; // el botón en el scroll
    public List<string> targetKeywords;      // palabras clave que buscan en los nombres de los objetos
}

public class ElementMaterialAssigner : MonoBehaviour
{
    [Header("Referencia al grupo de selección de materiales")]
    public PrintButtonLabel materialGroup; // primer grupo que guarda el material seleccionado

    [Header("Padre de los modelos GLB importados en runtime")]
    public GameObject dataParent;

    [Header("Configuración de botones y sus keywords")]
    public List<ElementButtonConfig> elementButtonConfigs;

    // Diccionario global de materiales originales por objeto
    private Dictionary<GameObject, Material> originalMaterials = new Dictionary<GameObject, Material>();

    void Start()
    {
        // Suscribimos todos los botones a su evento
        foreach (var config in elementButtonConfigs)
        {
            if (config.buttonHelper != null)
            {
                var interactable = config.buttonHelper.GetComponent<Interactable>();
                if (interactable != null)
                {
                    interactable.OnClick.AddListener(() => OnElementButtonClicked(config));
                }
            }
        }
    }

    private void OnElementButtonClicked(ElementButtonConfig config)
    {
        if (materialGroup == null || dataParent == null) return;

        string selectedMaterialName = materialGroup.CurrentSelectedButton; // material seleccionado
        if (string.IsNullOrEmpty(selectedMaterialName))
        {
            Debug.LogWarning("[FlexibleElementMaterialAssigner] No hay material seleccionado.");
            return;
        }

        Material selectedMaterial = null;
        bool applyOriginal = selectedMaterialName.ToLower() == "original";

        if (!applyOriginal)
        {
            // Cargar material desde Resources/Materiales
            selectedMaterial = Resources.Load<Material>("Materiales/" + selectedMaterialName);
            if (selectedMaterial == null)
            {
                Debug.LogError($"[FlexibleElementMaterialAssigner] No se encontró el material: {selectedMaterialName}");
                return;
            }
        }

        // Recorrer jerarquía Data > proyecto > disciplina > elementos
        foreach (Transform proyecto in dataParent.transform)
        {
            foreach (Transform disciplina in proyecto)
            {
                foreach (Transform elemento in disciplina)
                {
                    string nombreElemento = elemento.name.ToLower();
                    bool match = false;

                    // Comprobar todas las keywords asignadas a este botón
                    foreach (var keyword in config.targetKeywords)
                    {
                        if (nombreElemento.Contains(keyword.ToLower()))
                        {
                            match = true;
                            break;
                        }
                    }

                    if (!match) continue;

                    Renderer r = elemento.GetComponent<Renderer>();
                    if (r == null) continue;

                    // Guardar material original si no se ha guardado todavía
                    if (!originalMaterials.ContainsKey(elemento.gameObject))
                    {
                        originalMaterials[elemento.gameObject] = r.material;
                    }

                    // Aplicar material seleccionado o restaurar original
                    if (applyOriginal)
                    {
                        r.material = originalMaterials[elemento.gameObject];
                    }
                    else
                    {
                        r.material = selectedMaterial;
                    }
                }
            }
        }

        Debug.Log($"[FlexibleElementMaterialAssigner] Aplicado material '{selectedMaterialName}' a '{config.buttonHelper.MainLabelText}'");
    }
}