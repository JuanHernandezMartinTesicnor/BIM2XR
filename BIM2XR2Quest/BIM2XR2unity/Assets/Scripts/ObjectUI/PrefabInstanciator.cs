using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class PrefabInstanciator : MonoBehaviour
{
    public Material backgroundMaterial;
    public GameObject prefab;
    public Transform instancePos;
    public float iconScale = 0.5f;
    public Vector3 iconRotation = new Vector3(0, -20, 0);

    [HideInInspector]
    public PrefabManager prefabManager;

    private ButtonElements buttElems;
    private GameObject icon3D;
    private Transform iconPos;
    private bool isEmpty = false;

    public void Awake()
    {
        buttElems = GetComponent<ButtonElements>();
        InicialicePrefab(prefab);

        if (backgroundMaterial != null)
        {
            //buttElems.BackplateImage.material = backgroundMaterial;
        }
    }

    public void InicialicePrefab(GameObject newPrefab)
    {
        if (newPrefab == null)
        {
            buttElems.buttonText.text = "";
            isEmpty = true;
            Destroy(icon3D);
            return;
        }

        isEmpty = false;
        buttElems.buttonText.text = prefab.name;


        iconPos = transform;

        if (iconPos != null && prefab != null)
        {
            if (icon3D != null)
            {
                Destroy(icon3D);
            }
            GameObject prefabIcon = prefab.GetComponent<PrefabReferences>().prefabIcon;
            icon3D = Instantiate(prefabIcon, iconPos.position, Quaternion.identity);
            icon3D.transform.localScale = Vector3.one * iconScale;
            icon3D.transform.SetParent(iconPos);

            //icon3D.transform.rotation = Quaternion.Euler(30, -45, 0);

            // RemoveAssetOptions objectManipulator first if exists
            //var manipulator = icon3D.GetComponent<Microsoft.MixedReality.Toolkit.UI.ObjectManipulator>();
            //if (manipulator != null)
            //{
            //    Destroy(manipulator);
            //}

            //remove scripts and coliders from icon3D
            foreach (var comp in icon3D.GetComponentsInChildren<MonoBehaviour>())
            {
                Destroy(comp);
            }
            foreach (var comp in icon3D.GetComponentsInChildren<Collider>())
            {
                Destroy(comp);
            }
        }

    }

    public void Update()
    {
        if (icon3D != null)
        {
            icon3D.transform.Rotate(iconRotation * Time.deltaTime);
        }
    }

    public void OnButtonPress()
    {
        if (!isEmpty)
        {
            prefabManager.DeactivateObjectManipulator();
            prefabManager.currentPrefab = Instantiate(prefab, instancePos.position, Quaternion.identity);
            Renderer prefabRender = prefabManager.currentPrefab.GetComponent<PrefabReferences>().prefabRenderer;
            prefabManager.interactorButton.AddObjectToScene(prefabManager.currentPrefab, prefabRender);
        }

    }
}
