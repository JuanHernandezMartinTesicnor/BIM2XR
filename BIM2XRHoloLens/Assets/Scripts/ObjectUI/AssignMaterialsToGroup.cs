using System.Collections.Generic;
using Microsoft.MixedReality.Toolkit.UI;
using TMPro;
using UnityEngine;


[System.Serializable]
public class Group
{
    public List<string> names;
}

[System.Serializable]
public class GroupList
{
    public List<Group> groupList;
}

public class AssignMaterialsToGroup : MonoBehaviour
{
    public Material defaultMaterial;
    public List<Material> materials;
    public List<GameObject> materialButtons;
    [SerializeField]
    GroupList groups;

    public InteractionButton interactionButton;

    private GameObject lastSelectedButton = null;
    private Group selectedGroup = null;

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
        selectedGroup = GetGroupFromObjectName(interactionButton.objectInteracted.name);
        GameObject firstButton = materialButtons[0];
        ReferenceToBackPlate firstButtonfig = firstButton.GetComponent<ReferenceToBackPlate>();
        MaterialsObjectInteracted matsOfObject = interactionButton.objectsInScene.Find(m => m.gameObject == interactionButton.objectInteracted);
        firstButtonfig.backPlateRenderer.material = matsOfObject.originalMaterial;
        firstButtonfig.buttonText.text = matsOfObject.originalMaterial.name;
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
        buttonIndex = buttonIndex + (currentPrefabView - 1) * materialButtons.Count;
        if (buttonIndex == 0)
        {
            AssignOriginalMaterialToGroup(selectedGroup.names);
            return;
        }
        else
        {
            if( buttonIndex >= materials.Count )
            {
                RestoreButton(materialButtons[buttonIndex]);
                return;
            }
            Material mat = materials[buttonIndex];
            AssignMaterialToGroup(selectedGroup.names, mat);
        }
    }

    private void AssignMaterialToGroup(List<string> keyword, Material mat)
    {
        foreach (MaterialsObjectInteracted sceneObj in interactionButton.objectsInScene)
        {
            foreach (string key in keyword)
            {
                if (sceneObj.gameObject.name.ToLower().Contains(key.ToLower()))
                {
                    sceneObj.objectRenderer.material = mat;
                    sceneObj.activeMaterial = mat;
                }
            }
        }
    }

    private void AssignOriginalMaterialToGroup(List<string> keyword)
    {
        foreach (MaterialsObjectInteracted sceneObj in interactionButton.objectsInScene)
        {
            foreach (string key in keyword)
            {
                if (sceneObj.gameObject.name.ToLower().Contains(key.ToLower()))
                {
                    Material mat = sceneObj.originalMaterial;
                    sceneObj.objectRenderer.material = mat;
                    sceneObj.activeMaterial = mat;
                }
            }
        }
    }


    Group GetGroupFromObjectName(string objectName)
    {
        objectName = objectName.ToLower();
        print("Searching group for object: " + objectName);
        foreach (Group group in groups.groupList)
        {
            foreach (string keyword in group.names)
            {
                print("Checking keyword: " + keyword);
                if (objectName.Contains(keyword.ToLower()))
                {
                    print("Group found for object: " + objectName);
                    return group;
                }
            }
        }

        print("No group found for object: " + objectName);
        return null;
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
                ReferenceToBackPlate buttonConfig = matButton.GetComponent<ReferenceToBackPlate>();
                buttonConfig.backPlateRenderer.material = defaultMaterial;
                buttonConfig.buttonText.text = "";
                prefabIndex++;
                continue;
            }
            ReferenceToBackPlate buttonConfig2 = matButton.GetComponent<ReferenceToBackPlate>();
            buttonConfig2.backPlateRenderer.material = materials[prefabIndex + (currentPrefabView - 1) * materialButtons.Count];
            buttonConfig2.buttonText.text = materials[prefabIndex + (currentPrefabView - 1) * materialButtons.Count].name;
            prefabIndex++;
        }
    }

}


