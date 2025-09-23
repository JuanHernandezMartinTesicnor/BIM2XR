using Microsoft.MixedReality.Toolkit.UI;
using UnityEngine;

public class OpenMaterialGroup : MonoBehaviour
{
    private Interactable changeMaterialButton;
    private GameObject materialList;

    private bool isVisible = false;

    void Start()
    {
        // Buscar ChangeMaterial dentro del prefab
        var changeMaterialTransform = transform.Find("MaterialGroup");
        if (changeMaterialTransform == null)
        {
            Debug.LogError("[OpenMaterial] No se encontró MaterialGroup en " + gameObject.name);
            return;
        }

        changeMaterialButton = changeMaterialTransform.GetComponent<Interactable>();
        if (changeMaterialButton == null)
        {
            Debug.LogError("[OpenMaterial] ChangeMaterial no tiene componente Interactable.");
            return;
        }

        // Buscar MaterialList dentro de ChangeMaterial
        var materialListTransform = changeMaterialTransform.Find("MaterialList");
        if (materialListTransform == null)
        {
            Debug.LogError("[OpenMaterial] No se encontró MaterialList dentro de ChangeMaterial.");
            return;
        }

        materialList = materialListTransform.gameObject;
        materialList.SetActive(false); // Oculto al inicio

        // Escuchar clicks
        changeMaterialButton.OnClick.AddListener(ToggleMaterialList);
    }

    private void ToggleMaterialList()
    {
        isVisible = !isVisible;
        materialList.SetActive(isVisible);
    }
}

