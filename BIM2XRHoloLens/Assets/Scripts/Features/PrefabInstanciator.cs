using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class PrefabInstanciator : MonoBehaviour
{
    public GameObject prefab;
    public TextMeshPro buttonText;
    public Transform instancePos;
    public float iconScale = 0.5f;
    public Vector3 iconRotation = new Vector3(0, -20, 0);

    private GameObject icon3D;
    private Transform iconPos;

    public void Start()
    {
        if (buttonText != null && prefab != null)
        {
            buttonText.text = prefab.name;
        }

        iconPos = transform;

        if (iconPos != null && prefab != null)
        {
            icon3D = Instantiate(prefab, iconPos.position, Quaternion.identity);
            icon3D.transform.localScale = Vector3.one * iconScale;
            icon3D.transform.SetParent(iconPos);
            //icon3D.transform.rotation = Quaternion.Euler(30, -45, 0);

            // RemoveAssetOptions objectManipulator first if exists
            var manipulator = icon3D.GetComponent<Microsoft.MixedReality.Toolkit.UI.ObjectManipulator>();
            if (manipulator != null)
            {
                Destroy(manipulator);
            }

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
        Instantiate(prefab, instancePos.position, Quaternion.identity);
    }
}
