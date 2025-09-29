using System.Collections;
using System.Collections.Generic;
using Microsoft.MixedReality.Toolkit.UI;
using UnityEngine;

public class PrefabManager : MonoBehaviour
{
    public List<GameObject> prefabs;
    public List<GameObject> prefabButtons;

    public InteractionButton interactorButton;

    private List<PrefabInstanciator> prefabInstanciators;
    private int currentPrefabView = 1;
    private int totalViews;

    [HideInInspector]
    public GameObject currentPrefab;

    public void Start()
    {
        totalViews = prefabs.Count / prefabButtons.Count;
        if (prefabs.Count % prefabButtons.Count > 0)
        {
            totalViews++;
        }
        prefabInstanciators = new List<PrefabInstanciator>();
        int prefaIndex = 0;
        foreach (var button in prefabButtons)
        {
            var instanciator = button.GetComponent<PrefabInstanciator>();
            prefabInstanciators.Add(instanciator);
            instanciator.prefab = prefabs[prefaIndex];
            instanciator.InicialicePrefab(prefabs[prefaIndex]);
            instanciator.prefabManager = this;
            prefaIndex++;
        }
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

        int prefabIndex = 0;
        foreach (var prefabInstanciator in prefabInstanciators)
        {
            if (prefabs.Count <= prefabIndex + (currentPrefabView - 1) * totalViews)
            {
                prefabInstanciator.InicialicePrefab(null);
                prefabIndex++;
                continue;
            }
            prefabInstanciator.prefab = prefabs[prefabIndex + (currentPrefabView - 1) * totalViews];
            prefabInstanciator.InicialicePrefab(prefabs[prefabIndex + (currentPrefabView - 1) * totalViews]);
            prefabIndex++;
        }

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

        int prefabIndex = 0;
        foreach (var prefabInstanciator in prefabInstanciators)
        {
            if (prefabs.Count <= prefabIndex + (currentPrefabView - 1) * totalViews)
            {
                prefabInstanciator.InicialicePrefab(null);
                prefabIndex++;
                continue;
            }
            prefabInstanciator.prefab = prefabs[prefabIndex + (currentPrefabView - 1) * totalViews];
            prefabInstanciator.InicialicePrefab(prefabs[prefabIndex + (currentPrefabView - 1) * totalViews]);
            prefabIndex++;
        }

    }

    public void DeactivateObjectManipulator()
    {
        if (currentPrefab != null)
        {
            currentPrefab.GetComponent<ObjectManipulator>().enabled = false;
        }
    }
}
