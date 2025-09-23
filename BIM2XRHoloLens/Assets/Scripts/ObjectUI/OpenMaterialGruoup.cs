using Microsoft.MixedReality.Toolkit.UI;
using UnityEngine;

public class OpenMaterialGruoup : MonoBehaviour
{
    public GameObject materialList;
    public Interactable changeMaterialInteractable;
    private bool isVisible = false;

    public void ToggleMaterialList()
    {
        isVisible = !isVisible;
        materialList.SetActive(isVisible);

        if (isVisible)
        {
            materialList.GetComponent<AssignMaterialsToGroup>().SetOriginalMatButton();
        }
    }
}

