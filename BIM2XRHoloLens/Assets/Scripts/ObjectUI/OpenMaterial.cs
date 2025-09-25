using Microsoft.MixedReality.Toolkit.UI;
using UnityEngine;

public class OpenMaterial : MonoBehaviour
{
    public GameObject materialList;
    public Interactable changeMaterialInteractable;
    [HideInInspector]
    public bool isVisible = false;

    public void Start()
    {
        materialList.GetComponent<AssignButtonMaterials>().Initialice();
    }

    public void ToggleMaterialList()
    {
        isVisible = !isVisible;
        materialList.SetActive(isVisible);

        if (isVisible)
        {
            materialList.GetComponent<AssignButtonMaterials>().RefreshReset();
        }
    }
}

